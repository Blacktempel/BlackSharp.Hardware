// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Extensions;
using BlackSharp.Core.Numerics;
using BlackSharp.Hardware.Abstractions;
using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Abstractions.Models;
using BlackSharp.Hardware.PSU.Decoding;
using BlackSharp.Hardware.PSU.Enums;
using BlackSharp.Hardware.PSU.Interop;
using BlackSharp.Hardware.PSU.Models;
using BlackSharp.Hardware.PSU.Provider;

namespace BlackSharp.Hardware.PSU.Protocols
{
    /// <summary>
    /// Provides the Corsair link USB xpress PSU device implementation used by the hardware monitoring system.
    /// </summary>
    internal sealed class CorsairLinkUSBXpressPSUDevice : CorsairLinkPSUDeviceBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="CorsairLinkUSBXpressPSUDevice"/> class.
        /// </summary>
        /// <param name="deviceInfo">The device info involved in the operation.</param>
        /// <param name="options">The options that control the operation.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="options"/> is <see langword="null"/>.
        /// </exception>
        public CorsairLinkUSBXpressPSUDevice(USBXpressDeviceInfo deviceInfo, PSUHardwareProviderOptions options)
            : this(deviceInfo, options, null, Thread.Sleep)
        {
        }

        /// <summary>
        /// Initializes a PSU device with an explicit USBXpress protocol transport.
        /// </summary>
        internal CorsairLinkUSBXpressPSUDevice(
            USBXpressDeviceInfo deviceInfo,
            PSUHardwareProviderOptions options,
            ICorsairLinkUSBXpressTransport transport)
            : this(deviceInfo, options, transport, Thread.Sleep)
        {
        }

        /// <summary>
        /// Initializes a PSU device with an explicit transport and retry-delay boundary.
        /// </summary>
        /// <param name="deviceInfo">The device info involved in the operation.</param>
        /// <param name="options">The options that control the operation.</param>
        /// <param name="transport">The transport used by the operation.</param>
        /// <param name="delay">Waits between protocol operations.</param>
        internal CorsairLinkUSBXpressPSUDevice(
            USBXpressDeviceInfo deviceInfo,
            PSUHardwareProviderOptions options,
            ICorsairLinkUSBXpressTransport transport,
            Action<int> delay)
            : base(
                HardwareIDUtilities.CreatePathID(HardwareIDSegments.PSU, PSUProtocol.CorsairLinkUSBXpress.ToString(), deviceInfo.DevicePath),
                "Corsair Link Power Supply",
                "Corsair",
                "Corsair Link Power Supply",
                string.Empty,
                PSUProtocol.CorsairLinkUSBXpress)
        {
            _options = options ?? throw new ArgumentNullException(nameof(options));

            _controller = new CorsairLinkUSBXpressController(deviceInfo, options, transport, delay);

            if (IsFanControlSupported(deviceInfo.ProductID))
            {
                _fanControl = AddFanControl(
                    "FanControl",
                    "Fan",
                    FanSensor.ID,
                    options.EnableFanControlWrites,
                    options.CorsairUSBXpressZeroRPMDutyThresholdPercent,
                    CreateFanControlSafetyNote(options.CorsairUSBXpressZeroRPMDutyThresholdPercent));
            }
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed fan power command value used by this component.
        /// </summary>
        private const byte FanPowerCommand         = 0x3B;

        /// <summary>
        /// Defines the fixed fan control mode command value used by this component.
        /// </summary>
        private const byte FanControlModeCommand   = 0xF0;

        /// <summary>
        /// Defines the fixed automatic fan control mode value used by this component.
        /// </summary>
        private const byte AutomaticFanControlMode = 0x00;

        /// <summary>
        /// Defines the fixed manual fan control mode value used by this component.
        /// </summary>
        private const byte ManualFanControlMode    = 0x01;

        /// <summary>
        /// Stores the known fan control product IDs entries used by this component.
        /// </summary>
        private static readonly int[] s_fanControlProductIDs =
        {
            PSUUSBProductIDs.CorsairLinkUSBComDongleRevision1,
            PSUUSBProductIDs.CorsairAX1500iOrLinkUSBComDongleRevision3,
            PSUUSBProductIDs.CorsairAX850i,
            PSUUSBProductIDs.CorsairAX1000i,
            PSUUSBProductIDs.CorsairAX1300i,
            PSUUSBProductIDs.CorsairAX1600i,
        };

        /// <summary>
        /// Stores the controller state associated with this instance.
        /// </summary>
        private readonly CorsairLinkUSBXpressController _controller;

        /// <summary>
        /// Stores the options state associated with this instance.
        /// </summary>
        private readonly PSUHardwareProviderOptions     _options;

        /// <summary>
        /// Stores the fan control state associated with this instance.
        /// </summary>
        private readonly PSUFanControlChannel           _fanControl;

        /// <summary>
        /// Stores the original fan control mode captured before the first write.
        /// </summary>
        private FanControlMode _initialFanControlMode = FanControlMode.Unknown;

        /// <summary>
        /// Stores the original manual fan duty captured before the first write.
        /// </summary>
        private int? _initialFanDutyPercent;

        /// <summary>
        /// Stores whether the original fan-control state was captured successfully.
        /// </summary>
        private bool _fanControlStateCaptured;

        /// <summary>
        /// Stores whether this instance changed the fan-control state.
        /// </summary>
        private bool _fanControlStateChanged;

        #endregion

        #region Public

        /// <inheritdoc/>
        public override void Dispose()
        {
            TryRestoreInitialFanControlState();

            _controller.Dispose();
        }

        /// <inheritdoc/>
        public override bool Initialize()
        {
            if (!_controller.Initialize() || !_controller.ReadModel(out var model))
            {
                return false;
            }

            Model = model;
            Name  = model;

            TryCaptureInitialFanControlState();

            return true;
        }

        /// <summary>
        /// Determines whether supported.
        /// </summary>
        /// <param name="deviceInfo">The device info involved in the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        public static bool IsSupported(USBXpressDeviceInfo deviceInfo)
        {
            return deviceInfo != null
                && USBXpressDeviceInfo.IsSupported(deviceInfo.VendorID, deviceInfo.ProductID);
        }

        /// <inheritdoc/>
        public override bool TrySetManualFanDutyPercent(PSUFanControlChannel control, int dutyPercent)
        {
            // USBXpress treats duties below the configured zero-RPM threshold as automatic mode;
            // write the duty first and the matching mode byte second.
            if (!IsFanControl(control) || !control.CanSetManualDuty)
            {
                return false;
            }

            if (!TryCaptureInitialFanControlState())
            {
                return false;
            }

            dutyPercent = MathEx.Clamp(dutyPercent, 0, 100);

            byte duty      = checked((byte)dutyPercent);
            bool automatic = dutyPercent < _options.CorsairUSBXpressZeroRPMDutyThresholdPercent;
            byte mode      = automatic ? AutomaticFanControlMode : ManualFanControlMode;

            _fanControlStateChanged = true;

            if (!_controller.WriteByte(FanPowerCommand      , duty)
             || !_controller.WriteByte(FanControlModeCommand, mode))
            {
                return false;
            }

            control.CurrentDutyPercent = automatic ? (double?)null : dutyPercent;
            control.CurrentMode        = automatic ? FanControlMode.Automatic : FanControlMode.ManualDuty;

            return true;
        }

        /// <inheritdoc/>
        public override bool TrySetFanControlMode(PSUFanControlChannel control, FanControlMode mode)
        {
            // Automatic mode has a dedicated command. Entering manual mode reuses the current duty
            // so changing only the mode never produces an unexpected speed jump.
            if (!IsFanControl(control))
            {
                return false;
            }

            if (!TryCaptureInitialFanControlState())
            {
                return false;
            }

            if (mode == FanControlMode.Automatic)
            {
                return TrySetAutomaticFanControl(control);
            }

            if (mode != FanControlMode.ManualDuty
             || !control.CanSetManualDuty
             || !control.CurrentDutyPercent.HasValue)
            {
                return false;
            }

            _fanControlStateChanged = true;

            if (!_controller.WriteByte(FanControlModeCommand, ManualFanControlMode))
            {
                return false;
            }

            control.CurrentMode = FanControlMode.ManualDuty;

            return true;
        }

        /// <inheritdoc/>
        public override bool TrySetAutomaticFanControl(PSUFanControlChannel control)
        {
            if (!IsFanControl(control) || !control.CanSetAutomaticMode)
            {
                return false;
            }

            if (!TryCaptureInitialFanControlState())
            {
                return false;
            }

            _fanControlStateChanged = true;

            _controller.WriteByte(FanPowerCommand, 0);

            var modeSucceeded = _controller.WriteByte(FanControlModeCommand, AutomaticFanControlMode);

            if (!modeSucceeded)
            {
                return false;
            }

            control.CurrentDutyPercent = null;
            control.CurrentMode        = FanControlMode.Automatic;

            return true;
        }

        #endregion

        #region Protected

        /// <inheritdoc/>
        protected override bool TryReadValue(byte page, byte register, out double value)
        {
            value = 0;

            if (!_controller.ReadWord(page, register, out var rawValue))
            {
                return false;
            }

            value = PSUValueDecoder.DecodeLinear11(rawValue);

            return SensorValue.IsValid(value);
        }

        #endregion

        #region Private

        /// <summary>
        /// Attempts to capture the fan-control state before the first write.
        /// </summary>
        /// <returns><see langword="true"/> when a restorable state is available; otherwise, <see langword="false"/>.</returns>
        private bool TryCaptureInitialFanControlState()
        {
            if (_fanControl == null)
            {
                return false;
            }

            if (_fanControlStateCaptured)
            {
                return true;
            }

            if (!_controller.ReadByte(0, FanControlModeCommand, out var mode))
            {
                return false;
            }

            // Capture the initial fan control state based on the current mode.
            switch (mode)
            {
                case AutomaticFanControlMode:
                {
                    _initialFanControlMode          = FanControlMode.Automatic;
                    _initialFanDutyPercent          = null;
                    _fanControl.CurrentMode         = FanControlMode.Automatic;
                    _fanControl.CurrentDutyPercent  = null;
                } break;
                case ManualFanControlMode:
                {
                    if (!_controller.ReadByte(0, FanPowerCommand, out var duty))
                    {
                        return false;
                    }

                    _initialFanControlMode          = FanControlMode.ManualDuty;
                    _initialFanDutyPercent          = MathEx.Clamp((int)duty, 0, 100);
                    _fanControl.CurrentMode         = FanControlMode.ManualDuty;
                    _fanControl.CurrentDutyPercent  = _initialFanDutyPercent;
                } break;
                default:
                    return false;
            }

            _fanControlStateCaptured = true;

            return true;
        }

        /// <summary>
        /// Attempts to restore the fan-control state captured before the first write.
        /// </summary>
        private void TryRestoreInitialFanControlState()
        {
            if (_fanControl == null
             || !_fanControlStateChanged
             || !_fanControlStateCaptured)
            {
                return;
            }

            bool restored;

            // Restore the initial fan control state based on the captured mode and duty.
            if (_initialFanControlMode == FanControlMode.ManualDuty && _initialFanDutyPercent.HasValue)
            {
                restored = _controller.WriteByte(FanPowerCommand, checked((byte)_initialFanDutyPercent.Value))
                        && _controller.WriteByte(FanControlModeCommand, ManualFanControlMode);

                if (restored)
                {
                    _fanControl.CurrentDutyPercent = _initialFanDutyPercent;
                    _fanControl.CurrentMode        = FanControlMode.ManualDuty;
                }
            }
            else
            {
                _controller.WriteByte(FanPowerCommand, 0);

                restored = _controller.WriteByte(FanControlModeCommand, AutomaticFanControlMode);

                if (restored)
                {
                    _fanControl.CurrentDutyPercent = null;
                    _fanControl.CurrentMode        = FanControlMode.Automatic;
                }
            }

            _fanControlStateChanged = !restored;
        }

        /// <summary>
        /// Creates fan control safety note.
        /// </summary>
        /// <param name="zeroRPMDutyThresholdPercent">The zero RPM duty threshold percent used by the operation.</param>
        /// <returns>A new fan control safety note instance.</returns>
        private static string CreateFanControlSafetyNote(int zeroRPMDutyThresholdPercent)
        {
            return $"Changing the PSU fan duty can reduce cooling. Values below {zeroRPMDutyThresholdPercent}% restore automatic fan control.";
        }

        /// <summary>
        /// Determines whether fan control supported.
        /// </summary>
        /// <param name="productID">The product identifier.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool IsFanControlSupported(int productID)
        {
            return productID.Any(s_fanControlProductIDs);
        }

        #endregion
    }
}
