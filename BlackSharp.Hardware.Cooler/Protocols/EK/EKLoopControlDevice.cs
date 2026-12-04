// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions;
using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Abstractions.Units;
using BlackSharp.Hardware.Cooler.Devices;
using BlackSharp.Hardware.Cooler.Interop;
using BlackSharp.Hardware.Cooler.Models;
using BlackSharp.Hardware.Cooler.Provider;
using BlackSharp.Hardware.Localization;
using BlackSharp.IO.Ports.Models;
using System.Text;

namespace BlackSharp.Hardware.Cooler.Protocols.EK
{
    /// <summary>
    /// Provides the EK loop control device implementation used by the hardware monitoring system.
    /// </summary>
    internal sealed class EKLoopControlDevice : SerialCoolerDeviceBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="EKLoopControlDevice"/> class.
        /// </summary>
        /// <param name="deviceInfo">The device info involved in the operation.</param>
        /// <param name="options">The options that control the operation.</param>
        /// <param name="serialPort">The serial port opener, or <see langword="null"/> for the system opener.</param>
        public EKLoopControlDevice(
            SerialDeviceInfo deviceInfo,
            CoolerHardwareProviderOptions options,
            ICoolerSerialPort serialPort = null)
            : base(deviceInfo, options, "EK", "EK Loop Control", CoolerProtocol.EKLoopControl, serialPort)
        {
            Name = "EK Loop Control";
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed baud rate value used by this component.
        /// </summary>
        private const uint   BaudRate              = 115200;

        /// <summary>
        /// Defines the fixed status command value used by this component.
        /// </summary>
        private const byte   StatusCommand         = 6;

        /// <summary>
        /// Defines the expected size of identity minimum length.
        /// </summary>
        private const int    IdentityMinimumLength = 15;

        /// <summary>
        /// Defines the expected size of identity buffer length.
        /// </summary>
        private const int    IdentityBufferLength  = 64;

        /// <summary>
        /// Defines the expected size of status length.
        /// </summary>
        private const int    StatusLength          = 40;

        /// <summary>
        /// Defines the stable prefix used when creating identity prefix identifiers.
        /// </summary>
        private const string IdentityPrefix        = "EK-Loop Control";

        /// <summary>
        /// Stores the known fault IDs entries used by this component.
        /// </summary>
        private static readonly string[] FaultIDs =
        {
            nameof(SensorNameKey.TemperatureLimitExceededSensor),
            nameof(SensorNameKey.TemperatureSensor             ),
            nameof(SensorNameKey.TemperatureLimitExceeded      ),
            nameof(SensorNameKey.FanNotConnected               ),
            nameof(SensorNameKey.PumpNotConnected              ),
            nameof(SensorNameKey.Fan1NotConnected              ),
            nameof(SensorNameKey.Fan2NotConnected              ),
            nameof(SensorNameKey.Fan3NotConnected              ),
            nameof(SensorNameKey.Fan4NotConnected              ),
            nameof(SensorNameKey.Pump1NotConnected             ),
            nameof(SensorNameKey.Pump2NotConnected             ),
            nameof(SensorNameKey.Fan1Stalled                   ),
            nameof(SensorNameKey.Fan2Stalled                   ),
            nameof(SensorNameKey.Fan3Stalled                   ),
            nameof(SensorNameKey.Fan4Stalled                   ),
            nameof(SensorNameKey.Pump1Stalled                  ),
            nameof(SensorNameKey.Pump2Stalled                  ),
        };

        /// <summary>
        /// Stores the known fault name keys entries used by this component.
        /// </summary>
        private static readonly SensorNameKey[] FaultNameKeys =
        {
            SensorNameKey.TemperatureLimitExceededSensor,
            SensorNameKey.TemperatureSensor,
            SensorNameKey.TemperatureLimitExceeded,
            SensorNameKey.FanNotConnected,
            SensorNameKey.PumpNotConnected,
            SensorNameKey.Fan1NotConnected,
            SensorNameKey.Fan2NotConnected,
            SensorNameKey.Fan3NotConnected,
            SensorNameKey.Fan4NotConnected,
            SensorNameKey.Pump1NotConnected,
            SensorNameKey.Pump2NotConnected,
            SensorNameKey.Fan1Stalled,
            SensorNameKey.Fan2Stalled,
            SensorNameKey.Fan3Stalled,
            SensorNameKey.Fan4Stalled,
            SensorNameKey.Pump1Stalled,
            SensorNameKey.Pump2Stalled,
        };

        /// <summary>
        /// Stores the known fan controls entries used by this component.
        /// </summary>
        private readonly CoolerFanControlChannel[] _fanControls  = new CoolerFanControlChannel[4];

        /// <summary>
        /// Stores the known pump controls entries used by this component.
        /// </summary>
        private readonly CoolerFanControlChannel[] _pumpControls = new CoolerFanControlChannel[2];

        #endregion

        #region Public

        /// <inheritdoc/>
        public override bool Initialize()
        {
            // Identity probing also confirms the protocol variant before its fixed channel topology is registered.
            if (!TryReadIdentity())
            {
                return false;
            }

            InitializeSensorModel();

            return Refresh();
        }

        /// <inheritdoc/>
        public override bool Refresh()
        {
            if (!TryReadStatus(out var data))
            {
                ClearSensorValues();

                return false;
            }

            Update(DecodeStatus(data));

            return true;
        }

        /// <summary>
        /// Determines whether supported.
        /// </summary>
        /// <param name="deviceInfo">The device info involved in the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        public static bool IsSupported(SerialDeviceInfo deviceInfo)
        {
            return deviceInfo != null
                && CoolerSerialHardwareIDs.IsEKLoopControl(deviceInfo.HardwareID);
        }

        #endregion

        #region Internal

        /// <summary>
        /// Creates the fixed EK Loop Control sensor topology after identity validation.
        /// </summary>
        internal void InitializeSensorModel()
        {
            AddSensor(HardwareSensorID.TemperaturePrefix + "Sensor1", SensorNameKey.TemperatureSensor1, SensorType.Temperature, HardwareUnits.Celsius);
            AddSensor(HardwareSensorID.TemperaturePrefix + "Chip"   , SensorNameKey.ChipTemperature   , SensorType.Temperature, HardwareUnits.Celsius);
            AddSensor(HardwareSensorID.VoltagePrefix     + "Supply" , SensorNameKey.SupplyVoltage     , SensorType.Voltage    , HardwareUnits.Volts  );

            for (int i = 0; i < _fanControls.Length; ++i)
            {
                var name = new LocalizedSensorName(SensorNameKey.FanNumber, i + 1);

                var fanSensor = AddSensor(HardwareSensorID.FanPrefix + (i + 1), name, SensorType.Fan, HardwareUnits.RevolutionsPerMinute);

                _fanControls[i] = AddReadOnlyFanControl(HardwareControlID.ControlPrefix + "Fan" + (i + 1), new LocalizedSensorName(SensorNameKey.ControlName, name), fanSensor.ID, ControlType.Fan);
            }

            for (int i = 0; i < _pumpControls.Length; ++i)
            {
                var name = new LocalizedSensorName(SensorNameKey.PumpNumber, i + 1);

                var pumpSensor = AddSensor(HardwareSensorID.FanPrefix + "Pump" + (i + 1), name, SensorType.Fan, HardwareUnits.RevolutionsPerMinute);

                _pumpControls[i] = AddReadOnlyFanControl(HardwareControlID.ControlPrefix + "Pump" + (i + 1), new LocalizedSensorName(SensorNameKey.ControlName, name), pumpSensor.ID, ControlType.Pump);
            }

            // Expose current status and persistent fault-log bits as separate diagnostic groups.
            AddFaultSensors("Status", SensorNameKey.FaultsStatus);
            AddFaultSensors("Log"   , SensorNameKey.FaultsLog   );
        }

        /// <summary>
        /// Processes decode status for the EK loop control device component.
        /// </summary>
        /// <param name="data">The raw data to process.</param>
        /// <returns>The value produced by decode status.</returns>
        internal static EKLoopControlStatus DecodeStatus(byte[] data)
        {
            // Decode the complete status report into temporary values before publishing sensors, avoiding a partially updated device snapshot.
            if (data == null || data.Length < StatusLength)
            {
                return null;
            }

            var status = new EKLoopControlStatus();

            var temperatureSensor1 = ReadInt16LittleEndian(data, 0);

            status.TemperatureSensor1Celsius = temperatureSensor1 == short.MaxValue
                ? (double?)null
                : temperatureSensor1 / 10.0;

            var chipTemperature = ReadInt16LittleEndian(data, 2);

            status.ChipTemperatureCelsius = chipTemperature == 0
                ? (double?)null
                : chipTemperature;

            var supplyVoltage = ReadUInt16LittleEndian(data, 4);

            status.SupplyVoltage = supplyVoltage == 0
                ? (double?)null
                : supplyVoltage / 1000.0;

            for (int i = 0; i < status.FansRpm.Length; ++i)
            {
                status.FansRpm[i] = ReadUInt16LittleEndian(data, 8 + i * 4);
            }

            for (int i = 0; i < status.PumpsRpm.Length; ++i)
            {
                status.PumpsRpm[i] = ReadUInt16LittleEndian(data, 24 + i * 4);
            }

            status.FaultStatusMask = ReadUInt32LittleEndian(data, 32);
            status.FaultLogMask    = ReadUInt32LittleEndian(data, 36);

            return status;
        }

        /// <summary>
        /// Applies a decoded status snapshot to the registered EK sensor model.
        /// </summary>
        /// <param name="status">The status used by the operation.</param>
        internal void Update(EKLoopControlStatus status)
        {
            if (status == null)
            {
                // A missing status frame invalidates every value from the previous refresh.
                ClearSensorValues();

                return;
            }

            SetSensorValue(HardwareSensorID.TemperaturePrefix + "Sensor1", status.TemperatureSensor1Celsius);
            SetSensorValue(HardwareSensorID.TemperaturePrefix + "Chip"   , status.ChipTemperatureCelsius   );
            SetSensorValue(HardwareSensorID.VoltagePrefix     + "Supply" , status.SupplyVoltage            );

            for (int i = 0; i < status.FansRpm.Length; ++i)
            {
                SetSensorValue(HardwareSensorID.FanPrefix + (i + 1), status.FansRpm[i]);

                _fanControls[i].CurrentMode = FanControlMode.Unknown;
            }

            for (int i = 0; i < status.PumpsRpm.Length; ++i)
            {
                SetSensorValue(HardwareSensorID.FanPrefix + "Pump" + (i + 1), status.PumpsRpm[i]);

                _pumpControls[i].CurrentMode = FanControlMode.Unknown;
            }

            // Decode active and latched fault masks independently for troubleshooting intermittent failures.
            UpdateFaultSensors("Status", status.FaultStatusMask);
            UpdateFaultSensors("Log"   , status.FaultLogMask   );
        }

        #endregion

        #region Private

        /// <summary>
        /// Adds fault sensors.
        /// </summary>
        /// <param name="groupID">The group identifier.</param>
        /// <param name="groupName">The group name used by the operation.</param>
        private void AddFaultSensors(string groupID, LocalizedSensorName groupName)
        {
            for (int i = 0; i < FaultIDs.Length; ++i)
            {
                AddSensor(HardwareSensorID.Fault(HardwareSensorID.CombineSegments(groupID, FaultIDs[i])), new LocalizedSensorName(SensorNameKey.CombinedName, groupName, new LocalizedSensorName(FaultNameKeys[i])), SensorType.Level, string.Empty);
            }
        }

        /// <summary>
        /// Attempts to read identity.
        /// </summary>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private bool TryReadIdentity()
        {
            using (var stream = Open(BaudRate, true, false))
            {
                if (stream == null
                 || !stream.ReadAtLeast(
                        IdentityMinimumLength,
                        IdentityBufferLength,
                        Options.IOTimeoutMilliseconds,
                        out var data))
                {
                    return false;
                }

                var identity = Encoding.ASCII.GetString(data, 0, Math.Min(data.Length, IdentityPrefix.Length));

                return identity.StartsWith(IdentityPrefix, StringComparison.Ordinal);
            }
        }

        /// <summary>
        /// Attempts to read status.
        /// </summary>
        /// <param name="data">When this method returns, contains the data result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private bool TryReadStatus(out byte[] data)
        {
            data = null;

            using (var stream = Open(BaudRate))
            {
                if (stream == null)
                {
                    return false;
                }

                byte[] request = { StatusCommand };

                if (!stream.Write(request, Options.IOTimeoutMilliseconds, out var bytesWritten)
                 || bytesWritten != request.Length)
                {
                    return false;
                }

                return stream.ReadAtLeast(StatusLength, StatusLength, Options.IOTimeoutMilliseconds, out data);
            }
        }

        /// <summary>
        /// Updates fault sensors.
        /// </summary>
        /// <param name="groupID">The group identifier.</param>
        /// <param name="mask">The mask used by the operation.</param>
        private void UpdateFaultSensors(string groupID, uint mask)
        {
            for (int i = 0; i < FaultIDs.Length; ++i)
            {
                SetSensorValue(
                    HardwareSensorID.Fault(HardwareIDUtilities.CombineSegments(groupID, FaultIDs[i])),
                    (mask & (1u << i)) != 0 ? 1 : 0);
            }
        }

        #endregion
    }
}
