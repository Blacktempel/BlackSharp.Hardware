// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Extensions;
using BlackSharp.Core.Numerics;
using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Abstractions.Units;
using BlackSharp.Hardware.Localization;
using BlackSharp.Hardware.PSU.Decoding;
using BlackSharp.Hardware.PSU.Devices;
using BlackSharp.Hardware.PSU.Enums;
using BlackSharp.Hardware.PSU.Interop;
using BlackSharp.Hardware.PSU.Models;
using BlackSharp.Hardware.PSU.Provider;
using BlackSharp.IO.HID;

namespace BlackSharp.Hardware.PSU.Protocols
{
    /// <summary>
    /// Provides the Corsair R mi PSU device implementation used by the hardware monitoring system.
    /// </summary>
    internal sealed class CorsairRMiPSUDevice : HIDPSUDeviceBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="CorsairRMiPSUDevice"/> class.
        /// </summary>
        /// <param name="deviceInfo">The device info involved in the operation.</param>
        /// <param name="options">The options that control the operation.</param>
        public CorsairRMiPSUDevice(HIDDevice deviceInfo, PSUHardwareProviderOptions options)
            : base(
                deviceInfo,
                options,
                "Corsair",
                deviceInfo.GetProductNameOrDefault("Power Supply"),
                PSUProtocol.CorsairRMiHID)
        {
            AddSensor("InputVoltage", SensorNameKey.InputVoltage, SensorType.Voltage, HardwareUnits.Volts);

            AddRailSensors("12V", "12V" );
            AddRailSensors("5V" , "5V"  );
            AddRailSensors("3V3", "3.3V");

            AddSensor("OutputPower"        , SensorNameKey.OutputPower        , SensorType.Power      , HardwareUnits.Watts  );
            AddSensor("EstimatedInputPower", SensorNameKey.EstimatedInputPower, SensorType.Power      , HardwareUnits.Watts  );
            AddSensor("Efficiency"         , SensorNameKey.Efficiency         , SensorType.Level      , HardwareUnits.Percent);
            AddSensor("Temperature"        , SensorNameKey.Temperature        , SensorType.Temperature, HardwareUnits.Celsius);
            AddSensor("AmbientTemperature" , SensorNameKey.AmbientTemperature , SensorType.Temperature, HardwareUnits.Celsius);

            var fanSensor = AddSensor("Fan", SensorNameKey.Fan, SensorType.Fan, HardwareUnits.RevolutionsPerMinute);

            _fanControl = AddFanControl(
                "FanControl",
                "Fan",
                fanSensor.ID,
                options.EnableFanControlWrites,
                options.CorsairHIDZeroRPMDutyThresholdPercent,
                CreateFanControlSafetyNote(options.CorsairHIDZeroRPMDutyThresholdPercent));
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed read command mode value used by this component.
        /// </summary>
        private const byte ReadCommandMode                = 0x03;

        /// <summary>
        /// Defines the fixed write command mode value used by this component.
        /// </summary>
        private const byte WriteCommandMode               = 0x02;

        /// <summary>
        /// Defines the fixed handshake command value used by this component.
        /// </summary>
        private const byte HandshakeCommand               = 0xFE;

        /// <summary>
        /// Defines the fixed fan power command value used by this component.
        /// </summary>
        private const byte FanPowerCommand                = 0x3B;

        /// <summary>
        /// Defines the fixed fan control mode command value used by this component.
        /// </summary>
        private const byte FanControlModeCommand          = 0xF0;

        /// <summary>
        /// Defines the fixed automatic fan control mode value used by this component.
        /// </summary>
        private const byte AutomaticFanControlMode        = 0x00;

        /// <summary>
        /// Defines the fixed manual fan control mode value used by this component.
        /// </summary>
        private const byte ManualFanControlMode           = 0x01;

        /// <summary>
        /// Defines the fixed page select verification attempts value used by this component.
        /// </summary>
        private const int  PageSelectVerificationAttempts = 2;

        /// <summary>
        /// Synchronizes access to state shared by concurrent operations.
        /// </summary>
        private readonly object               _syncRoot = new();

        /// <summary>
        /// Stores the fan control state associated with this instance.
        /// </summary>
        private readonly PSUFanControlChannel _fanControl;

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
        }

        /// <inheritdoc/>
        public override bool Initialize()
        {
            if (Exchange(HandshakeCommand, ReadCommandMode, 0, out var payload))
            {
                var model = payload.ReadNullTerminatedASCIIString(0, payload.Length);

                if (!string.IsNullOrWhiteSpace(model))
                {
                    Model = model;
                    Name  = model;
                }
            }

            TryCaptureInitialFanControlState();

            return true;
        }

        /// <inheritdoc/>
        public override bool Refresh()
        {
            ClearSensorValues();

            bool succeeded = false;

            double? inputVoltage        = null;
            double? power12             = null;
            double? power5              = null;
            double? power3V3            = null;
            double? reportedOutputPower = null;

            if (!PSUAccessMutexes.TryAcquireCorsairLinkAccess(Options.CorsairLinkAccessMutex, out var guard))
            {
                return false;
            }

            using (guard)
            {
                lock (_syncRoot)
                {
                    if (TryOpenStream(out var stream))
                    {
                        using (stream)
                        {
                            // Page state is deliberately scoped to this one locked refresh. Another application may
                            // select a different PMBus page after the stream closes, so the next refresh starts unknown.
                            byte? selectedPage = null;

                            succeeded |= ReadAndSet(stream, ref selectedPage, 0, 0x88, "InputVoltage", out inputVoltage);

                            succeeded |= ReadRail(stream, ref selectedPage, 0, "12V", out power12 );
                            succeeded |= ReadRail(stream, ref selectedPage, 1, "5V" , out power5  );
                            succeeded |= ReadRail(stream, ref selectedPage, 2, "3V3", out power3V3);

                            succeeded |= ReadAndSet(stream, ref selectedPage, 0, 0xEE, "OutputPower"       , out reportedOutputPower);
                            succeeded |= ReadAndSet(stream, ref selectedPage, 0, 0x8D, "Temperature"       , out _                  );
                            succeeded |= ReadAndSet(stream, ref selectedPage, 0, 0x8E, "AmbientTemperature", out _                  );
                            succeeded |= ReadAndSet(stream, ref selectedPage, 0, 0x90, "Fan"               , out _                  );
                        }
                    }
                }
            }

            var outputPower = CorsairPSUPowerUtilities.CalculateOutputPower(reportedOutputPower, power12, power5, power3V3);

            CorsairPSUPowerUtilities.UpdateEstimatedPowerSensors(
                Model,
                Device.ProductID,
                inputVoltage,
                outputPower,
                SetSensorValue);

            return succeeded;
        }

        /// <inheritdoc/>
        public override bool TrySetManualFanDutyPercent(PSUFanControlChannel control, int dutyPercent)
        {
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
            bool automatic = dutyPercent < Options.CorsairHIDZeroRPMDutyThresholdPercent;
            byte mode      = automatic ? AutomaticFanControlMode : ManualFanControlMode;

            _fanControlStateChanged = true;

            // Zero-RPM-capable firmware interprets very low duty requests more reliably through automatic mode.
            // Program the requested duty first, then switch mode so a manual transition never uses a stale value.
            if (!Exchange(WriteCommandMode, FanPowerCommand      , duty, out _)
             || !Exchange(WriteCommandMode, FanControlModeCommand, mode, out _))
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

            if (!Exchange(WriteCommandMode, FanControlModeCommand, ManualFanControlMode, out _))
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

            Exchange(WriteCommandMode, FanPowerCommand, 0, out _);

            var modeSucceeded = Exchange(WriteCommandMode, FanControlModeCommand, AutomaticFanControlMode, out _);

            if (!modeSucceeded)
            {
                return false;
            }

            control.CurrentDutyPercent = null;
            control.CurrentMode        = FanControlMode.Automatic;

            return true;
        }

        #endregion

        #region Internal

        /// <summary>
        /// Determines whether page echo.
        /// </summary>
        /// <param name="pageResponse">The page response used by the operation.</param>
        /// <param name="page">The page used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        internal static bool IsPageEcho(byte[] pageResponse, byte page)
        {
            return pageResponse != null
                && pageResponse.Length >= 1
                && pageResponse[0] == page;
        }

        #endregion

        #region Private

        /// <summary>
        /// Attempts to capture the fan-control state before the first write.
        /// </summary>
        /// <returns><see langword="true"/> when a restorable state is available; otherwise, <see langword="false"/>.</returns>
        private bool TryCaptureInitialFanControlState()
        {
            if (_fanControlStateCaptured)
            {
                return true;
            }

            // The fan control state is captured only once, before the first write.
            if (!Exchange(ReadCommandMode, FanControlModeCommand, 0, out var modePayload)
             || modePayload == null
             || modePayload.Length < 1)
            {
                return false;
            }

            switch (modePayload[0])
            {
                case AutomaticFanControlMode:
                {
                    _initialFanControlMode         = FanControlMode.Automatic;
                    _initialFanDutyPercent         = null;
                    _fanControl.CurrentMode        = FanControlMode.Automatic;
                    _fanControl.CurrentDutyPercent = null;
                } break;
                case ManualFanControlMode:
                {
                    if (!Exchange(ReadCommandMode, FanPowerCommand, 0, out var dutyPayload)
                     || dutyPayload == null
                     || dutyPayload.Length < 1)
                    {
                        return false;
                    }

                    _initialFanControlMode         = FanControlMode.ManualDuty;
                    _initialFanDutyPercent         = MathEx.Clamp((int)dutyPayload[0], 0, 100);
                    _fanControl.CurrentMode        = FanControlMode.ManualDuty;
                    _fanControl.CurrentDutyPercent = _initialFanDutyPercent;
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
            if (!_fanControlStateChanged || !_fanControlStateCaptured)
            {
                return;
            }

            bool restored;

            if (_initialFanControlMode == FanControlMode.ManualDuty && _initialFanDutyPercent.HasValue)
            {
                var duty = checked((byte)_initialFanDutyPercent.Value);

                restored = Exchange(WriteCommandMode, FanPowerCommand, duty, out _)
                        && Exchange(WriteCommandMode, FanControlModeCommand, ManualFanControlMode, out _);

                if (restored)
                {
                    _fanControl.CurrentDutyPercent = _initialFanDutyPercent;
                    _fanControl.CurrentMode = FanControlMode.ManualDuty;
                }
            }
            else
            {
                Exchange(WriteCommandMode, FanPowerCommand, 0, out _);

                restored = Exchange(WriteCommandMode, FanControlModeCommand, AutomaticFanControlMode, out _);

                if (restored)
                {
                    _fanControl.CurrentDutyPercent = null;
                    _fanControl.CurrentMode = FanControlMode.Automatic;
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
            return
                $"Changing the PSU fan duty can reduce cooling. Values below {zeroRPMDutyThresholdPercent}% " +
                "restore automatic fan control.";
        }

        /// <summary>
        /// Reads rail from the underlying device or platform.
        /// </summary>
        /// <param name="stream">The stream used by the operation.</param>
        /// <param name="selectedPage">The page selected within the current refresh.</param>
        /// <param name="page">The page used by the operation.</param>
        /// <param name="localID">The local identifier.</param>
        /// <param name="power">When this method returns, contains the power result.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private bool ReadRail(Stream stream, ref byte? selectedPage, byte page, string localID, out double? power)
        {
            power = null;

            var voltageOK = TryReadWord(stream, ref selectedPage, page, 0x8B, out var voltage);
            var currentOK = TryReadWord(stream, ref selectedPage, page, 0x8C, out var current);

            if (voltageOK)
            {
                SetSensorValue(localID + "Voltage", voltage);
            }

            if (currentOK)
            {
                SetSensorValue(localID + "Current", current);
            }

            if (voltageOK && currentOK)
            {
                power = voltage * current;

                SetSensorValue(localID + "Power", power);
            }

            return voltageOK || currentOK;
        }

        /// <summary>
        /// Reads and set from the underlying device or platform.
        /// </summary>
        /// <param name="stream">The stream used by the operation.</param>
        /// <param name="selectedPage">The page selected within the current refresh.</param>
        /// <param name="page">The page used by the operation.</param>
        /// <param name="command">The command used by the operation.</param>
        /// <param name="localID">The local identifier.</param>
        /// <param name="value">When this method returns, contains the value result.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private bool ReadAndSet(Stream stream, ref byte? selectedPage, byte page, byte command, string localID, out double? value)
        {
            value = null;

            if (!TryReadWord(stream, ref selectedPage, page, command, out var readValue))
            {
                return false;
            }

            value = readValue;

            SetSensorValue(localID, value);

            return true;
        }

        /// <summary>
        /// Attempts to read word.
        /// </summary>
        /// <param name="stream">The stream used by the operation.</param>
        /// <param name="selectedPage">The page selected within the current refresh.</param>
        /// <param name="page">The page used by the operation.</param>
        /// <param name="command">The command used by the operation.</param>
        /// <param name="value">When this method returns, contains the value result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private bool TryReadWord(Stream stream, ref byte? selectedPage, byte page, byte command, out double value)
        {
            value = 0;

            if (selectedPage != page && SelectPageBestEffortCore(stream, page))
            {
                selectedPage = page;
            }

            if (!ExchangeCore(stream, ReadCommandMode, command, 0, out var response) || response.Length < 2)
            {
                return false;
            }

            value = PSUValueDecoder.DecodeLinear11(ReadUInt16LittleEndian(response, 0));

            return true;
        }

        /// <summary>
        /// Processes exchange for the Corsair R mi PSU device component.
        /// </summary>
        /// <param name="commandMode">The command mode used by the operation.</param>
        /// <param name="command">The command used by the operation.</param>
        /// <param name="argument">The argument used by the operation.</param>
        /// <param name="payload">When this method returns, contains the payload result.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private bool Exchange(byte commandMode, byte command, byte argument, out byte[] payload)
        {
            payload = null;

            if (!PSUAccessMutexes.TryAcquireCorsairLinkAccess(Options.CorsairLinkAccessMutex, out var guard))
            {
                return false;
            }

            using (guard)
            {
                lock (_syncRoot)
                {
                    return ExchangeCore(commandMode, command, argument, out payload);
                }
            }
        }

        /// <summary>
        /// Processes exchange core for the Corsair R mi PSU device component.
        /// </summary>
        /// <param name="commandMode">The command mode used by the operation.</param>
        /// <param name="command">The command used by the operation.</param>
        /// <param name="argument">The argument used by the operation.</param>
        /// <param name="payload">When this method returns, contains the payload result.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private bool ExchangeCore(byte commandMode, byte command, byte argument, out byte[] payload)
        {
            return ExchangeCore(null, commandMode, command, argument, out payload);
        }

        /// <summary>
        /// Processes exchange core using an optional caller-owned stream.
        /// </summary>
        /// <param name="stream">The caller-owned stream, or <see langword="null"/> to open per exchange.</param>
        /// <param name="commandMode">The command mode used by the operation.</param>
        /// <param name="command">The command used by the operation.</param>
        /// <param name="argument">The argument used by the operation.</param>
        /// <param name="payload">When this method returns, contains the payload result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private bool ExchangeCore(Stream stream, byte commandMode, byte command, byte argument, out byte[] payload)
        {
            payload = null;

            var request = new byte[] { 0, commandMode, command, argument };

            byte[] response;
            bool succeeded;

            if (commandMode == HandshakeCommand && command == ReadCommandMode)
            {
                // Do not prefix the handshake itself; it is the command that establishes the next transaction.
                succeeded = TryExchange(request, 4, value => IsValidResponse(request, value), 10, 0, out response);
            }
            else
            {
                // RMi firmware requires a read handshake immediately before every ordinary command. Keeping both
                // reports in one locked exchange prevents another client from consuming that handshake state.
                var handshakeRequest = new byte[] { 0, HandshakeCommand, ReadCommandMode, 0 };

                if (stream == null)
                {
                    succeeded = TryExchangeWithPreamble(
                        handshakeRequest,
                        4,
                        value => IsValidResponse(handshakeRequest, value),
                        request,
                        4,
                        value => IsValidResponse(request, value),
                        10,
                        0,
                        out response);
                }
                else
                {
                    succeeded = TryExchangeWithPreamble(
                        stream,
                        handshakeRequest,
                        4,
                        value => IsValidResponse(handshakeRequest, value),
                        request,
                        4,
                        value => IsValidResponse(request, value),
                        10,
                        0,
                        out response);
                }
            }

            if (!succeeded)
            {
                return false;
            }

            payload = new byte[Math.Max(0, response.Length - 3)];

            if (payload.Length > 0)
            {
                Buffer.BlockCopy(response, 3, payload, 0, payload.Length);
            }

            return true;
        }

        /// <summary>
        /// Processes select page best effort core for the Corsair R mi PSU device component.
        /// </summary>
        /// <param name="stream">The stream used by the operation.</param>
        /// <param name="page">The page used by the operation.</param>
        /// <returns><see langword="true"/> when the page selection was verified; otherwise, <see langword="false"/>.</returns>
        private bool SelectPageBestEffortCore(Stream stream, byte page)
        {
            // Retry page selection until the PSU readback confirms that the requested PMBus page is active.
            for (int attempt = 0; attempt < PageSelectVerificationAttempts; ++attempt)
            {
                if (ExchangeCore(stream, WriteCommandMode, 0x00, page, out _)
                 && ExchangeCore(stream, ReadCommandMode , 0x00, 0, out var pageResponse)
                 && IsPageEcho(pageResponse, page))
                {
                    return true;
                }

                Thread.Sleep(50);
            }

            return false;
        }

        /// <summary>
        /// Determines whether valid response.
        /// </summary>
        /// <param name="request">The request used by the operation.</param>
        /// <param name="response">The response used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool IsValidResponse(byte[] request, byte[] response)
        {
            if (response == null || response.Length < 4)
            {
                return false;
            }

            if (response[1] == 0xFE && response[3] == 0xFE)
            {
                return false;
            }

            return response[2] != 0xFE
                && response[1] == request[1]
                && response[2] == request[2];
        }

        #endregion
    }
}
