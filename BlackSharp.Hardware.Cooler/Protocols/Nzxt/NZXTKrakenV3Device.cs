// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Extensions;
using BlackSharp.Hardware.Abstractions;
using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Abstractions.Units;
using BlackSharp.Hardware.Cooler.Devices;
using BlackSharp.Hardware.Cooler.Models;
using BlackSharp.Hardware.Cooler.Provider;
using BlackSharp.Hardware.Localization;
using BlackSharp.IO.HID;

namespace BlackSharp.Hardware.Cooler.Protocols.Nzxt
{
    /// <summary>
    /// Provides the NZXT kraken V 3 device implementation used by the hardware monitoring system.
    /// </summary>
    internal sealed class NZXTKrakenV3Device : HIDCoolerDeviceBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="NZXTKrakenV3Device"/> class.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="options">The options that control the operation.</param>
        public NZXTKrakenV3Device(HIDDevice device, CoolerHardwareProviderOptions options)
            : base(device, options, "NZXT", GetModelName(device), CoolerProtocol.NZXTKrakenV3)
        {
            ProductID = device.ProductID;

            ConfigureProduct(device.ProductID);
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the expected size of report length.
        /// </summary>
        private const int ReportLength = 64;

        /// <summary>
        /// Identifies NZXT USB devices.
        /// </summary>
        private const int VendorID = 0x1E71;

        /// <summary>
        /// Identifies the Kraken Z3.
        /// </summary>
        private const int KrakenZ3ProductID = 0x3008;

        /// <summary>
        /// Identifies the Kraken Elite.
        /// </summary>
        private const int KrakenEliteProductID = 0x300C;

        /// <summary>
        /// Identifies the standard Kraken V3 model.
        /// </summary>
        private const int KrakenProductID = 0x300E;

        /// <summary>
        /// Identifies the second-generation Kraken Elite.
        /// </summary>
        private const int KrakenEliteV2ProductID = 0x3012;

        /// <summary>
        /// Stores the known get firmware info entries used by this component.
        /// </summary>
        private static readonly byte[] s_getFirmwareInfo = { 0x10, 0x01 };

        /// <summary>
        /// Stores the known status request entries used by this component.
        /// </summary>
        private static readonly byte[] s_statusRequest   = { 0x74, 0x01 };

        /// <summary>
        /// Stores the fan control supported state associated with this instance.
        /// </summary>
        private bool                    _fanControlSupported;

        /// <summary>
        /// Stores the fan control state associated with this instance.
        /// </summary>
        private CoolerFanControlChannel _fanControl;

        /// <summary>
        /// Stores the is controlling fans state associated with this instance.
        /// </summary>
        private bool                    _isControllingFans;

        /// <summary>
        /// Stores the is controlling pump state associated with this instance.
        /// </summary>
        private bool                    _isControllingPump;

        /// <summary>
        /// Stores the pump control state associated with this instance.
        /// </summary>
        private CoolerFanControlChannel _pumpControl;

        /// <summary>
        /// Stores the known set fan target entries used by this component.
        /// </summary>
        private byte[]                  _setFanTarget;

        /// <summary>
        /// Stores the known set pump target entries used by this component.
        /// </summary>
        private byte[]                  _setPumpTarget;

        #endregion

        #region Properties

        /// <summary>
        /// Gets the product identifier.
        /// </summary>
        public int ProductID { get; }

        #endregion

        #region Public

        /// <inheritdoc/>
        public override bool Initialize()
        {
            if (!TryReadFirmwareVersion(s_getFirmwareInfo, ReportLength, 0x11, 0x01, 0x11, 0x12, 0x13, 10))
            {
                return false;
            }

            InitializeSensorModel();

            Refresh();

            return true;
        }

        /// <inheritdoc/>
        public override bool Refresh()
        {
            if (!Connection.TryOpenStream(out var stream))
            {
                ClearSensorValues();

                return false;
            }

            // Read all available Kraken report types from one stream so temperature, pump, and fan values form one snapshot.
            using (stream)
            {
                if (!TryWrite(stream, s_statusRequest))
                {
                    return false;
                }

                byte[] data = null;

                // Skip unrelated startup reports until the Kraken identification response is available.
                for (int attempt = 0; attempt < 10; ++attempt)
                {
                    if (TryReadInput(stream, ReportLength, out data)
                     && data[0] == 0x75
                     && data[1] == 0x01)
                    {
                        break;
                    }

                    data = null;
                }

                if (data == null)
                {
                    return false;
                }

                UpdateTelemetry(data);

                UpdateControlState(stream, _pumpControl, _setPumpTarget, data[19], ref _isControllingPump);

                if (_fanControlSupported)
                {
                    UpdateControlState(stream, _fanControl, _setFanTarget, data[25], ref _isControllingFans);
                }
            }

            return true;
        }

        /// <inheritdoc/>
        public override bool TrySetManualFanDutyPercent(CoolerFanControlChannel control, int dutyPercent)
        {
            if (!IsFanControl(control) || !control.CanSetManualDuty)
            {
                return false;
            }

            var value  = (byte)ClampDuty(dutyPercent, control.MinimumDutyPercent);
            var target = ReferenceEquals(control, _pumpControl) ? _setPumpTarget : _setFanTarget;

            if (target == null)
            {
                return false;
            }

            FillTargetArray(target, value);

            // Kraken V3 firmware expects the complete temperature curve even for a fixed duty. Fill every curve
            // point with the same value so the result remains constant across coolant temperatures.
            if (!TryWrite(target))
            {
                return false;
            }

            control.CurrentMode        = FanControlMode.ManualDuty;
            control.CurrentDutyPercent = value;

            if (ReferenceEquals(control, _pumpControl))
            {
                // Status reports do not distinguish a host-programmed curve from the device default, so remember
                // ownership locally until automatic mode is restored.
                _isControllingPump = true;
            }
            else
            {
                _isControllingFans = true;
            }

            return true;
        }

        /// <summary>
        /// Determines whether supported.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        public static bool IsSupported(HIDDevice device)
        {
            if (device == null || device.VendorID != VendorID)
            {
                return false;
            }

            switch (device.ProductID)
            {
                case 0x2007:
                case 0x2014:
                case KrakenZ3ProductID:
                case KrakenEliteProductID:
                case KrakenProductID:
                case KrakenEliteV2ProductID:
                    return true;
                default:
                    return false;
            }
        }

        #endregion

        #region Internal

        /// <summary>
        /// Creates target.
        /// </summary>
        /// <param name="prefix">The prefix used by the operation.</param>
        /// <param name="value">The value to use for create target.</param>
        /// <returns>The newly created target entries.</returns>
        internal static byte[] CreateTarget(byte[] prefix, byte value)
        {
            var target = new byte[ReportLength];

            Buffer.BlockCopy(prefix, 0, target, 0, prefix.Length);

            FillTargetArray(target, value);

            return target;
        }

        /// <summary>
        /// Processes fill target array for the NZXT kraken V 3 device component.
        /// </summary>
        /// <param name="target">The logical processor targeted by the operation.</param>
        /// <param name="value">The value to use for fill target array.</param>
        internal static void FillTargetArray(byte[] target, byte value)
        {
            if (target == null)
            {
                return;
            }

            for (int i = 4; i < target.Length; ++i)
            {
                target[i] = value;
            }
        }

        /// <summary>
        /// Retrieves model name.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <returns>The requested model name.</returns>
        internal static string GetModelName(HIDDevice device)
        {
            if (device == null)
            {
                return "NZXT Kraken";
            }

            switch (device.ProductID)
            {
                case KrakenZ3ProductID:
                    return "NZXT Kraken Z3";
                case KrakenEliteProductID:
                    return "NZXT Kraken Elite";
                case KrakenEliteV2ProductID:
                    return "NZXT Kraken Elite v2";
                case KrakenProductID:
                    return "NZXT Kraken";
                default:
                    return "NZXT Kraken X3";
            }
        }

        /// <summary>
        /// Creates the product-specific Kraken V3 sensor and control topology.
        /// </summary>
        internal void InitializeSensorModel()
        {
            AddSensor(HardwareSensorID.TemperaturePrefix + "Liquid", SensorNameKey.Liquid, SensorType.Temperature, HardwareUnits.Celsius);

            var pumpSensor = AddSensor(HardwareSensorID.FanPrefix + "Pump", SensorNameKey.Pump, SensorType.Fan, HardwareUnits.RevolutionsPerMinute);

            _pumpControl =
                AddFanControl(HardwareControlID.ControlPrefix + "Pump",
                SensorNameKey.PumpControl,
                pumpSensor.ID,
                ControlType.Pump,
                true,
                false,
                Options.EnableFanControlWrites,
                20,
                "NZXT Kraken V3 pump writes use fixed duty arrays; there is no true automatic restore command.");

            if (_fanControlSupported)
            {
                var fanSensor = AddSensor(HardwareSensorID.FanPrefix + "Fans", SensorNameKey.Fans, SensorType.Fan, HardwareUnits.RevolutionsPerMinute);

                _fanControl =
                    AddFanControl(HardwareControlID.ControlPrefix + "Fans",
                    SensorNameKey.FansControl,
                    fanSensor.ID,
                    ControlType.Fan,
                    true,
                    false,
                    Options.EnableFanControlWrites,
                    20,
                    "NZXT Kraken V3 fan writes use fixed duty arrays; there is no true automatic restore command.");
            }
        }

        /// <summary>
        /// Applies the telemetry fields from a validated Kraken V3 status report.
        /// </summary>
        /// <param name="data">The raw status report.</param>
        internal void UpdateTelemetry(byte[] data)
        {
            SetSensorValue(HardwareSensorID.TemperaturePrefix + "Liquid", data[15] + data[16] / 10.0   );
            SetSensorValue(HardwareSensorID.FanPrefix         + "Pump"  , data.ToUInt16LittleEndian(17));

            if (_fanControlSupported)
            {
                SetSensorValue(HardwareSensorID.FanPrefix + "Fans", data.ToUInt16LittleEndian(23));
            }
        }

        #endregion

        #region Private

        /// <summary>
        /// Processes configure product for the NZXT kraken V 3 device component.
        /// </summary>
        /// <param name="productID">The product identifier.</param>
        private void ConfigureProduct(int productID)
        {
            // Select endpoints and report layouts from the product identifier before the first transfer; Kraken generations are not wire-compatible.
            switch (productID)
            {
                case KrakenZ3ProductID:
                {
                    Name                 = "NZXT Kraken Z3";
                    _fanControlSupported = true;
                    _setPumpTarget       = CreateTarget(new byte[] { 0x72, 0x01, 0x00, 0x00 }, 60);
                    _setFanTarget        = CreateTarget(new byte[] { 0x72, 0x02, 0x00, 0x00 }, 40);
                } break;
                case KrakenEliteProductID:
                {
                    Name                 = "NZXT Kraken Elite";
                    _fanControlSupported = true;
                    _setPumpTarget       = CreateTarget(new byte[] { 0x72, 0x01, 0x01, 0x00 }, 60);
                    _setFanTarget        = CreateTarget(new byte[] { 0x72, 0x02, 0x01, 0x01 }, 40);
                } break;
                case KrakenEliteV2ProductID:
                {
                    Name                 = "NZXT Kraken Elite v2";
                    _fanControlSupported = true;
                    _setPumpTarget       = CreateTarget(new byte[] { 0x72, 0x01, 0x01, 0x00 }, 60);
                    _setFanTarget        = CreateTarget(new byte[] { 0x72, 0x02, 0x01, 0x01 }, 40);
                } break;
                case KrakenProductID:
                {
                    Name                 = "NZXT Kraken";
                    _fanControlSupported = true;
                    _setPumpTarget       = CreateTarget(new byte[] { 0x72, 0x01, 0x01, 0x00 }, 60);
                    _setFanTarget        = CreateTarget(new byte[] { 0x72, 0x02, 0x01, 0x01 }, 40);
                } break;
                default:
                {
                    Name                 = "NZXT Kraken X3";
                    _fanControlSupported = false;
                    _setPumpTarget       = CreateTarget(new byte[] { 0x72, 0x01, 0x00, 0x00 }, 60);
                    _setFanTarget        = null;
                } break;
            }
        }

        /// <summary>
        /// Updates control state.
        /// </summary>
        /// <param name="stream">The stream used by the operation.</param>
        /// <param name="control">The control used by the operation.</param>
        /// <param name="target">The logical processor targeted by the operation.</param>
        /// <param name="reportedDuty">The reported duty used by the operation.</param>
        /// <param name="controlling">The controlling used by the operation.</param>
        private void UpdateControlState(
            Stream stream,
            CoolerFanControlChannel control,
            byte[] target,
            byte reportedDuty,
            ref bool controlling)
        {
            if (control == null)
            {
                return;
            }

            if (!controlling)
            {
                // Use the reported duty when there is no pending write. Initialize an unknown mode as manual duty.
                control.CurrentDutyPercent = reportedDuty;

                if (control.CurrentMode == FanControlMode.Unknown)
                {
                    control.CurrentMode = FanControlMode.ManualDuty;
                }

                return;
            }

            // Resend the target curve when the reported duty differs from the requested duty.
            if (control.CurrentDutyPercent.HasValue
             && (byte)control.CurrentDutyPercent.Value != reportedDuty)
            {
                FillTargetArray(target, (byte)control.CurrentDutyPercent.Value);

                TryWrite(stream, target);
            }
            else
            {
                controlling = false;
            }
        }

        #endregion
    }
}
