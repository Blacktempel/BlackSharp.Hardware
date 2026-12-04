// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Abstractions.Units;
using BlackSharp.Hardware.Localization;
using BlackSharp.Hardware.PowerMonitor.Devices;
using BlackSharp.Hardware.PowerMonitor.Enums;
using BlackSharp.Hardware.PowerMonitor.Provider;
using BlackSharp.IO.HID;
using System.Globalization;

namespace BlackSharp.Hardware.PowerMonitor.Protocols.AquaComputer
{
    /// <summary>
    /// Provides the Aqua Computer AMPINEL device implementation used by the hardware monitoring system.
    /// </summary>
    internal sealed class AquaComputerAmpinelDevice : HIDPowerMonitorDeviceBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="AquaComputerAmpinelDevice"/> class.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="options">The options that control the operation.</param>
        /// <param name="connection">An optional report connection for this device.</param>
        public AquaComputerAmpinelDevice(HIDDevice device, PowerMonitorHardwareProviderOptions options, IHIDReportConnection connection = null)
            : base(device, options, "Aqua Computer", "AMPINEL", PowerMonitorProtocol.AquaComputerAmpinelHID)
        {
            _featureReportLength = device.MaximumFeatureReportLength;
            _connection          = connection ?? new HIDDeviceConnection(device, options.IOTimeoutMilliseconds);

            AddSensors();
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed Aqua Computer vendor ID value used by this component.
        /// </summary>
        private const int AquaComputerVendorID = 0x0C70;

        /// <summary>
        /// Synchronizes access to state shared by concurrent operations.
        /// </summary>
        private readonly object _syncRoot = new();

        /// <summary>
        /// Defines the expected size of feature report length.
        /// </summary>
        private readonly int    _featureReportLength;

        /// <summary>
        /// Supplies the report stream for each snapshot request.
        /// </summary>
        private readonly IHIDReportConnection _connection;

        /// <summary>
        /// Stores the names state associated with this instance.
        /// </summary>
        private AmpinelNames    _names = AmpinelNames.Default;

        /// <summary>
        /// Stores the pending snapshot state associated with this instance.
        /// </summary>
        private AmpinelSnapshot _pendingSnapshot;

        #endregion

        #region Properties

        /// <summary>
        /// Gets the names currently used for AMPINEL sensor channels.
        /// </summary>
        internal AmpinelNames Names => _names;

        /// <summary>
        /// Gets or sets the snapshot retained between initialization and the first refresh.
        /// </summary>
        internal AmpinelSnapshot PendingSnapshot
        {
            get => _pendingSnapshot;
            set => _pendingSnapshot = value;
        }

        #endregion

        #region Public

        /// <summary>
        /// Determines whether supported.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        public static bool IsSupported(HIDDevice device)
        {
            // Match the dedicated interface and verify report capacities before opening the device;
            // composite Aqua Computer products can share the same vendor identity.
            if (device == null
             || device.VendorID != AquaComputerVendorID
             || device.ProductID != AmpinelProtocol.KnownProductID
             || device.InterfaceNumber.HasValue && device.InterfaceNumber.Value != 1)
            {
                return false;
            }

            try
            {
                return device.MaximumInputReportLength >= AmpinelProtocol.ParsedInputLength
                    && device.MaximumFeatureReportLength >= AmpinelProtocol.RequiredNamesFeatureReportLength;
            }
            catch (IOException)
            {
                return false;
            }
            catch (UnauthorizedAccessException)
            {
                return false;
            }
            catch (NotSupportedException)
            {
                return false;
            }
        }

        /// <inheritdoc/>
        public override bool Initialize()
        {
            lock (_syncRoot)
            {
                if (!_connection.TryOpenStream(out var stream))
                {
                    return false;
                }

                using (stream)
                {
                    // Native HID streams expose optional channel names through a feature report.
                    if (stream is HIDStream hidStream)
                    {
                        TryReadNamesFeatureReportCore(hidStream.GetFeature);
                    }

                    if (!TryReadSnapshot(stream, out var snapshot))
                    {
                        return false;
                    }

                    ApplyDeviceInformation(snapshot.DeviceInfo);

                    _pendingSnapshot = snapshot;

                    return true;
                }
            }
        }

        /// <inheritdoc/>
        public override bool Refresh()
        {
            ClearSensorValues();

            lock (_syncRoot)
            {
                // Initialization can leave one already-read snapshot; consume it before issuing another HID read.
                var snapshot = _pendingSnapshot;

                _pendingSnapshot = null;

                if (snapshot == null)
                {
                    if (!_connection.TryOpenStream(out var stream))
                    {
                        return false;
                    }

                    using (stream)
                    {
                        if (!TryReadSnapshot(stream, out snapshot))
                        {
                            return false;
                        }
                    }
                }

                // Apply identity and measurements from the same report to avoid mixing device generations.
                ApplyDeviceInformation(snapshot.DeviceInfo);

                ApplySnapshot(snapshot);

                return true;
            }
        }

        #endregion

        #region Internal

        /// <summary>
        /// Determines whether a device path identifies the AMPINEL interface.
        /// </summary>
        /// <param name="devicePath">The platform-specific path identifying the device.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        internal static bool IsAmpinelInterface(string devicePath)
        {
            return !string.IsNullOrEmpty(devicePath)
                && devicePath.IndexOf("PID_F015", StringComparison.OrdinalIgnoreCase) >= 0
                && devicePath.IndexOf("MI_01"   , StringComparison.OrdinalIgnoreCase) >= 0;
        }

        /// <summary>
        /// Attempts to read snapshot.
        /// </summary>
        /// <param name="stream">The stream used by the operation.</param>
        /// <param name="snapshot">When this method returns, contains the snapshot result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        internal bool TryReadSnapshot(Stream stream, out AmpinelSnapshot snapshot)
        {
            snapshot = null;
            try
            {
                // The device can have unrelated input reports queued. Inspect up to four reports
                // until the AMPINEL parser recognizes a complete measurement frame.
                for (int attempt = 0; attempt < 4; ++attempt)
                {
                    var buffer = new byte[InputReportLength];

                    var bytesRead = stream.Read(buffer, 0, buffer.Length);

                    if (bytesRead <= 0)
                    {
                        return false;
                    }

                    if (bytesRead != buffer.Length)
                    {
                        Array.Resize(ref buffer, bytesRead);
                    }

                    if (AmpinelProtocol.TryParseInputReport(buffer, _names, out snapshot, out _))
                    {
                        return true;
                    }
                }

                return false;
            }
            catch (IOException)
            {
                return false;
            }
            catch (TimeoutException)
            {
                return false;
            }
            catch (UnauthorizedAccessException)
            {
                return false;
            }
        }

        /// <summary>
        /// Reads and applies the optional custom names feature report.
        /// </summary>
        /// <param name="getFeature">Retrieves the feature report into the supplied buffer.</param>
        internal void TryReadNamesFeatureReportCore(Action<byte[]> getFeature)
        {
            if (_featureReportLength < AmpinelProtocol.RequiredNamesFeatureReportLength)
            {
                return;
            }

            try
            {
                var report = new byte[_featureReportLength];

                report[0] = AmpinelProtocol.NamesFeatureReportID;

                getFeature(report);

                if (AmpinelProtocol.TryParseNamesFeatureReport(report, out var parsedNames, out _))
                {
                    _names = parsedNames;
                }
            }
            catch (IOException)
            {
                // The HID interface vanished between enumeration and the first AMPINEL report.
            }
            catch (TimeoutException)
            {
                // A silent AMPINEL candidate is not usable, so leave the device unopened.
            }
            catch (UnauthorizedAccessException)
            {
                // Another process owns the AMPINEL interface; skip it without failing discovery.
            }
            catch (NotSupportedException)
            {
                // Unsupported interfaces are skipped during capability probing.
            }
        }

        /// <summary>
        /// Applies device information.
        /// </summary>
        /// <param name="deviceInfo">The device info involved in the operation.</param>
        internal void ApplyDeviceInformation(AmpinelDeviceInfo deviceInfo)
        {
            if (deviceInfo == null)
            {
                return;
            }

            // Refresh the mutable identity values reported by the same snapshot as the measurements.
            Name  = "AMPINEL";
            Model = "AMPINEL";

            if (string.IsNullOrWhiteSpace(SerialNumber))
            {
                SerialNumber = deviceInfo.SerialNumber.ToString(CultureInfo.InvariantCulture);
            }

            HardwareVersion = deviceInfo.HardwareVersion.ToString(CultureInfo.InvariantCulture);
            FirmwareVersion = deviceInfo.FirmwareVersion.ToString(CultureInfo.InvariantCulture);
        }

        /// <summary>
        /// Applies snapshot.
        /// </summary>
        /// <param name="snapshot">The snapshot used by the operation.</param>
        internal void ApplySnapshot(AmpinelSnapshot snapshot)
        {
            // Decode the unit code before publishing each generic sensor because it determines type, unit, and fixed-point scale.
            for (int index = 0; index < snapshot.Sensors.Length; ++index)
            {
                var sensor = snapshot.Sensors[index];
                var value = AmpinelScaling.DecodeSensor(sensor.RawValue, sensor.UnitCode, out var sensorType, out var unit);

                var sensorID = GetGenericSensorID(index);

                UpdateSensorMetadata(sensorID, sensor.Name, sensorType, unit);

                SetSensorValue(sensorID, value);
            }

            // Publish all per-channel snapshot values under their corresponding stable sensor IDs.
            for (int channel = 0; channel < AmpinelProtocol.ChannelCount; ++channel)
            {
                var prefix = "Channel" + (channel + 1);

                SetSensorValue(prefix + "Current"         , AmpinelScaling.DecodeCurrent(snapshot.CurrentLowPass[channel])     );
                SetSensorValue(prefix + "VoltageIn"       , AmpinelScaling.DecodeVoltage(snapshot.VoltageInLowPass[channel])   );
                SetSensorValue(prefix + "VoltageOut"      , AmpinelScaling.DecodeVoltage(snapshot.VoltageOutLowPass[channel])  );
                SetSensorValue(prefix + "Power"           , AmpinelScaling.DecodePower(snapshot.PowerLowPass[channel])         );
                SetSensorValue(prefix + "PowerLoss"       , AmpinelScaling.DecodePower(snapshot.PowerLossLowPass[channel])     );
                SetSensorValue(prefix + "MosfetResistance", AmpinelScaling.DecodeResistance(snapshot.MosfetResistance[channel]));

                SetSensorValue("Counter" + (channel + 1), snapshot.Counter[channel]);
            }

            SetSensorValue("PowerTotal"         , AmpinelScaling.DecodePower  (snapshot.PowerTotalLowPass        ));
            SetSensorValue("PowerTotalMaximum"  , AmpinelScaling.DecodePower  (snapshot.PowerTotalMaximum        ));
            SetSensorValue("PowerLossTotal"     , AmpinelScaling.DecodePower  (snapshot.PowerLossTotalLowPass    ));
            SetSensorValue("CurrentTotal"       , AmpinelScaling.DecodeCurrent(snapshot.CurrentTotalLowPass      ));
            SetSensorValue("CurrentTotalMaximum", AmpinelScaling.DecodeCurrent(snapshot.CurrentTotalMaximum      ));
            SetSensorValue("CurrentDeviation"   , AmpinelScaling.DecodeCurrent(snapshot.CurrentDeviationLowPass  ));
            SetSensorValue("VoltageInAverage"   , AmpinelScaling.DecodeVoltage(snapshot.VoltageInAverage         ));
            SetSensorValue("BalancePowerLimit"  , AmpinelScaling.DecodePower  (snapshot.BalancePowerLimit        ));
            SetSensorValue("BalanceCurrentLimit", AmpinelScaling.DecodeCurrent(snapshot.BalancePowerLimitCurrent ));

            SetSensorValue("TemperatureConnectorIn" , AmpinelScaling.DecodeTemperature(snapshot.TemperatureConnectorIn ));
            SetSensorValue("TemperatureConnectorOut", AmpinelScaling.DecodeTemperature(snapshot.TemperatureConnectorOut));
            SetSensorValue("TemperaturePcb1"        , AmpinelScaling.DecodeTemperature(snapshot.TemperaturePcb1        ));
            SetSensorValue("TemperaturePcb2"        , AmpinelScaling.DecodeTemperature(snapshot.TemperaturePcb2        ));
            SetSensorValue("TemperatureExternal"    , AmpinelScaling.DecodeTemperature(snapshot.TemperatureExternal    ));
            SetSensorValue("TemperatureHotspot"     , AmpinelScaling.DecodeTemperature(snapshot.TemperatureHotspot     ));
            SetSensorValue("TemperatureHotspotPcb"  , AmpinelScaling.DecodeTemperature(snapshot.TemperatureHotspotPcb  ));
            SetSensorValue("HotspotMaximum"         , AmpinelScaling.DecodeTemperature(snapshot.HotspotMaximum         ));

            SetSensorValue("ProfileID"      , snapshot.ProfileID      );
            SetSensorValue("SettingsChanged", snapshot.SettingsChanged);
            SetSensorValue("ControlMode"    , snapshot.ControlMode    );
            SetSensorValue("SensorMode"     , snapshot.SensorMode     );
            SetSensorValue("AlarmLevel"     , snapshot.AlarmLevel     );
            SetSensorValue("AlarmTimer"     , snapshot.AlarmTimer     );
            SetSensorValue("Alarm1"         , snapshot.Alarm1         );
            SetSensorValue("Alarm2"         , snapshot.Alarm2         );
            SetSensorValue("AlarmBuffer1"   , snapshot.AlarmBuffer1   );
            SetSensorValue("AlarmBuffer2"   , snapshot.AlarmBuffer2   );
        }

        #endregion

        #region Private

        /// <summary>
        /// Adds sensors.
        /// </summary>
        private void AddSensors()
        {
            // Pre-create all protocol-defined channels so later unit/name discovery can update metadata without replacing sensors.
            for (int index = 0; index < AmpinelProtocol.SensorCount; ++index)
            {
                AddSensor(GetGenericSensorID(index), AmpinelNames.Default.GetSensorName(index), SensorType.Unknown, HardwareUnits.None);
            }

            // Register the complete electrical sensor set for every AMPINEL channel.
            for (int channel = 1; channel <= AmpinelProtocol.ChannelCount; ++channel)
            {
                AddSensor("Channel" + channel + "Current"         , new LocalizedSensorName(SensorNameKey.ChannelCurrentNumber         , channel), SensorType.Current, HardwareUnits.Amperes  );
                AddSensor("Channel" + channel + "VoltageIn"       , new LocalizedSensorName(SensorNameKey.ChannelInputVoltageNumber    , channel), SensorType.Voltage, HardwareUnits.Volts    );
                AddSensor("Channel" + channel + "VoltageOut"      , new LocalizedSensorName(SensorNameKey.ChannelOutputVoltageNumber   , channel), SensorType.Voltage, HardwareUnits.Volts    );
                AddSensor("Channel" + channel + "Power"           , new LocalizedSensorName(SensorNameKey.ChannelPowerNumber           , channel), SensorType.Power  , HardwareUnits.Watts    );
                AddSensor("Channel" + channel + "PowerLoss"       , new LocalizedSensorName(SensorNameKey.ChannelPowerLossNumber       , channel), SensorType.Power  , HardwareUnits.Watts    );
                AddSensor("Channel" + channel + "MosfetResistance", new LocalizedSensorName(SensorNameKey.ChannelMosfetResistanceNumber, channel), SensorType.Other  , HardwareUnits.Milliohms);
            }

            AddSensor("PowerTotal"         , SensorNameKey.TotalPower         , SensorType.Power  , HardwareUnits.Watts  );
            AddSensor("PowerTotalMaximum"  , SensorNameKey.MaximumTotalPower  , SensorType.Power  , HardwareUnits.Watts  );
            AddSensor("PowerLossTotal"     , SensorNameKey.TotalPowerLoss     , SensorType.Power  , HardwareUnits.Watts  );
            AddSensor("CurrentTotal"       , SensorNameKey.TotalCurrent       , SensorType.Current, HardwareUnits.Amperes);
            AddSensor("CurrentTotalMaximum", SensorNameKey.MaximumTotalCurrent, SensorType.Current, HardwareUnits.Amperes);
            AddSensor("CurrentDeviation"   , SensorNameKey.CurrentDeviation   , SensorType.Current, HardwareUnits.Amperes);
            AddSensor("VoltageInAverage"   , SensorNameKey.AverageInputVoltage, SensorType.Voltage, HardwareUnits.Volts  );
            AddSensor("BalancePowerLimit"  , SensorNameKey.BalancePowerLimit  , SensorType.Power  , HardwareUnits.Watts  );
            AddSensor("BalanceCurrentLimit", SensorNameKey.BalanceCurrentLimit, SensorType.Current, HardwareUnits.Amperes);

            AddSensor("TemperatureConnectorIn" , SensorNameKey.ConnectorInputTemperature , SensorType.Temperature, HardwareUnits.Celsius);
            AddSensor("TemperatureConnectorOut", SensorNameKey.ConnectorOutputTemperature, SensorType.Temperature, HardwareUnits.Celsius);
            AddSensor("TemperaturePcb1"        , SensorNameKey.Pcb1Temperature           , SensorType.Temperature, HardwareUnits.Celsius);
            AddSensor("TemperaturePcb2"        , SensorNameKey.Pcb2Temperature           , SensorType.Temperature, HardwareUnits.Celsius);
            AddSensor("TemperatureExternal"    , SensorNameKey.ExternalTemperature       , SensorType.Temperature, HardwareUnits.Celsius);
            AddSensor("TemperatureHotspot"     , SensorNameKey.HotspotTemperature        , SensorType.Temperature, HardwareUnits.Celsius);
            AddSensor("TemperatureHotspotPcb"  , SensorNameKey.PcbHotspotTemperature     , SensorType.Temperature, HardwareUnits.Celsius);
            AddSensor("HotspotMaximum"         , SensorNameKey.MaximumHotspotTemperature , SensorType.Temperature, HardwareUnits.Celsius);

            AddSensor("ProfileID"      , SensorNameKey.ActiveProfile  , SensorType.Level, HardwareUnits.None);
            AddSensor("SettingsChanged", SensorNameKey.SettingsChanged, SensorType.Level, HardwareUnits.None);
            AddSensor("ControlMode"    , SensorNameKey.ControlMode    , SensorType.Level, HardwareUnits.None);
            AddSensor("SensorMode"     , SensorNameKey.SensorMode     , SensorType.Level, HardwareUnits.None);
            AddSensor("AlarmLevel"     , SensorNameKey.AlarmLevel     , SensorType.Level, HardwareUnits.None);
            AddSensor("AlarmTimer"     , SensorNameKey.AlarmTimer     , SensorType.Level, HardwareUnits.None);
            AddSensor("Alarm1"         , SensorNameKey.AlarmState1    , SensorType.Level, HardwareUnits.None);
            AddSensor("Alarm2"         , SensorNameKey.AlarmState2    , SensorType.Level, HardwareUnits.None);
            AddSensor("AlarmBuffer1"   , SensorNameKey.AlarmBuffer1   , SensorType.Level, HardwareUnits.None);
            AddSensor("AlarmBuffer2"   , SensorNameKey.AlarmBuffer2   , SensorType.Level, HardwareUnits.None);

            for (int counter = 1; counter <= AmpinelProtocol.ChannelCount; ++counter)
            {
                AddSensor("Counter" + counter, new LocalizedSensorName(SensorNameKey.CounterNumber, counter), SensorType.Level, HardwareUnits.None);
            }
        }

        /// <summary>
        /// Retrieves generic sensor ID.
        /// </summary>
        /// <param name="index">The zero-based index of the target entry.</param>
        /// <returns>The requested generic sensor ID.</returns>
        private static string GetGenericSensorID(int index)
        {
            return "Sensor" + (index + 1);
        }

        #endregion
    }
}
