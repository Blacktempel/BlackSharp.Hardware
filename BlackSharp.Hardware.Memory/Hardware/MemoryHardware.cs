// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions;
using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Abstractions.Interfaces;
using BlackSharp.Hardware.Abstractions.Models;
using BlackSharp.Hardware.Abstractions.Units;
using BlackSharp.Hardware.Localization;
using BlackSharp.Hardware.Memory.Models;
using BlackSharp.Hardware.Memory.Reading;
using BlackSharp.Hardware.Memory.Reporting;
using System.Globalization;

namespace BlackSharp.Hardware.Memory.Hardware
{
    /// <summary>
    /// Provides the memory hardware implementation used by the hardware monitoring system.
    /// </summary>
    public sealed class MemoryHardware :
        IHardware,
        IHardwareRefreshStatus,
        IHardwareReportProvider
    {
        #region Constructor

        /// <summary>
        /// Creates module hardware with a reader for live data.
        /// </summary>
        /// <param name="snapshot">The decoded module snapshot.</param>
        /// <param name="reader">The module's live-data reader.</param>
        /// <param name="sensorLifecycleOptions">The lifecycle settings for the module sensors. Null uses the defaults.</param>
        /// <exception cref="ArgumentNullException">Thrown when the snapshot or reader is null.</exception>
        internal MemoryHardware(
            MemoryModuleSnapshot snapshot,
            IMemoryVolatileDataReader reader,
            SensorLifecycleOptions sensorLifecycleOptions = null)
        {
            Snapshot = snapshot ?? throw new ArgumentNullException(nameof(snapshot));
            _reader  = reader   ?? throw new ArgumentNullException(nameof(reader  ));

            _sensors = new SensorLifecycleCollection(sensorLifecycleOptions);
            _id      = CreateHardwareID(Snapshot.Location);

            LocalizedSensorName sensorName;

            if (Snapshot.Location.SlotName == null)
            {
                sensorName = new LocalizedSensorName(SensorNameKey.DimmNumber, Snapshot.Location.SlotIndex);
            }
            else
            {
                sensorName = LocalizedSensorName.FromDefaultText(Snapshot.Location.SlotName);
            }

            _temperatureSensor = new MemorySensor(
                HardwareIDUtilities.CombineSegments(_id, "Temperature"),
                sensorName,
                SensorType.Temperature,
                null,
                HardwareUnits.Celsius);

            _information                  = MemoryHardwareInformationFactory.Create(Snapshot);
            _informationCultureName       = HardwareLocalization.CurrentCulture.Name;
            _informationThermalCapability = Snapshot.GetThermalCapability();

            SynchronizeSensors();
        }

        #endregion

        #region Fields

        /// <summary>
        /// Stores the sensors state associated with this instance.
        /// </summary>
        private readonly SensorLifecycleCollection _sensors;

        /// <summary>
        /// Stores the stable hardware identifier associated with this instance.
        /// </summary>
        private readonly string                    _id;

        /// <summary>
        /// Stores the stable module temperature sensor associated with this instance.
        /// </summary>
        private readonly MemorySensor              _temperatureSensor;

        /// <summary>
        /// Stores the finite set of PMIC telemetry sensors by their stable identifiers.
        /// </summary>
        private readonly Dictionary<(ushort Address, ushort Register, byte? Selector), MemorySensor> _pmicSensors = new();

        /// <summary>
        /// Stores the finite set of thermal configuration sensors by their stable identifiers.
        /// </summary>
        private readonly Dictionary<string, MemorySensor> _thermalConfigurationSensors = new(StringComparer.OrdinalIgnoreCase);

        /// <summary>
        /// Stores sensor candidates and is reused between refreshes.
        /// </summary>
        private readonly List<ISensor>              _sensorCandidates = new();

        /// <summary>
        /// Supplies live measurements for this module.
        /// </summary>
        private readonly IMemoryVolatileDataReader  _reader;

        /// <summary>
        /// Synchronizes access to state shared by concurrent operations.
        /// </summary>
        private readonly object                    _informationSyncRoot = new();

        /// <summary>
        /// Stores the known information entries used by this component.
        /// </summary>
        private IReadOnlyList<IHardwareInformation> _information;

        /// <summary>
        /// Stores the information culture name state associated with this instance.
        /// </summary>
        private string                              _informationCultureName;

        /// <summary>
        /// Stores the thermal capability used to build the information list.
        /// </summary>
        private bool?                               _informationThermalCapability;

        #endregion

        #region Properties

        /// <summary>
        /// Gets the snapshot.
        /// </summary>
        public MemoryModuleSnapshot Snapshot { get; }

        /// <inheritdoc/>
        public string ID => _id;

        /// <inheritdoc/>
        public string Name => string.IsNullOrWhiteSpace(Snapshot.StaticData.ModulePartNumber)
            ? Snapshot.MemoryType + " " + (Snapshot.Location.SlotName ?? SensorNameTranslation.GetText(SensorNameKey.DimmNumber, Snapshot.Location.SlotIndex))
            : Snapshot.StaticData.ModulePartNumber;

        /// <inheritdoc/>
        public HardwareType HardwareType => HardwareType.Memory;

        /// <inheritdoc/>
        public string Manufacturer => Snapshot.StaticData.ModuleManufacturer;

        /// <inheritdoc/>
        public string Model => Snapshot.StaticData.ModulePartNumber;

        /// <inheritdoc/>
        public string SerialNumber => Snapshot.StaticData.ModuleSerialNumber;

        /// <inheritdoc/>
        public IReadOnlyList<IHardwareInformation> Information
        {
            get
            {
                lock (_informationSyncRoot)
                {
                    var cultureName       = HardwareLocalization.CurrentCulture.Name;
                    var thermalCapability = Snapshot.GetThermalCapability();

                    // Rebuild the information when the culture changes or a thermal probe updates the capability.
                    if (!StringComparer.Ordinal.Equals(_informationCultureName, cultureName)
                     || _informationThermalCapability != thermalCapability)
                    {
                        _information                  = MemoryHardwareInformationFactory.Create(Snapshot);
                        _informationCultureName       = cultureName;
                        _informationThermalCapability = thermalCapability;
                    }

                    return _information;
                }
            }
        }

        /// <inheritdoc/>
        public bool LastRefreshSucceeded { get; private set; } = true;

        /// <summary>
        /// Gets or sets the last refresh utc.
        /// </summary>
        public DateTime? LastRefreshUtc { get; private set; }

        /// <inheritdoc/>
        public IReadOnlyList<ISensor> Sensors => _sensors.Sensors;

        /// <inheritdoc/>
        public IReadOnlyList<IControl> Controls => Array.Empty<IControl>();

        /// <inheritdoc/>
        public IReadOnlyList<IHardware> SubHardware => Array.Empty<IHardware>();

        #endregion

        #region Public

        /// <inheritdoc/>
        public string GetReport()
        {
            return MemoryHardwareReportBuilder.Build(Snapshot);
        }

        /// <inheritdoc/>
        public void Refresh()
        {
            try
            {
                // Retain the decoded static SPD snapshot and update only live thermal/PMIC data during refresh.
                var volatileData = _reader.ReadVolatileData(Snapshot);

                Snapshot.UpdateVolatileData(volatileData);

                SynchronizeSensors();
                LastRefreshSucceeded = true;
            }
            catch
            {
                LastRefreshSucceeded = false;

                // A failed live read must not remove the thermal configuration limits discovered with the module.
                SynchronizeSensors(false);
            }
            finally
            {
                LastRefreshUtc = DateTime.UtcNow;
            }
        }

        #endregion

        #region Internal

        /// <summary>
        /// Creates hardware ID.
        /// </summary>
        /// <param name="location">The location used by the operation.</param>
        /// <returns>A new hardware ID instance.</returns>
        internal static string CreateHardwareID(MemoryModuleLocation location)
        {
            return HardwareIDUtilities.CombineSegments(
                HardwareIDSegments.Memory,
                location.SlotName ?? location.SlotIndex.ToString(CultureInfo.InvariantCulture));
        }

        /// <summary>
        /// Processes mark not present for the memory hardware component.
        /// </summary>
        internal void MarkNotPresent()
        {
            LastRefreshSucceeded = false;
            LastRefreshUtc       = DateTime.UtcNow;

            _sensors.MarkAllMissing();
        }

        #endregion

        #region Private

        /// <summary>
        /// Processes synchronize sensors for the memory hardware component.
        /// </summary>
        /// <param name="includeLiveMeasurements">
        /// <see langword="true"/> to include the current temperature and PMIC measurements;
        /// otherwise, <see langword="false"/>.
        /// </param>
        private void SynchronizeSensors(bool includeLiveMeasurements = true)
        {
            var volatileData = Snapshot.VolatileData;

            _sensorCandidates.Clear();

            if (volatileData != null)
            {
                if (includeLiveMeasurements)
                {
                    _temperatureSensor.Value = volatileData.TemperatureCelsius;

                    _sensorCandidates.Add(_temperatureSensor);
                }

                AddThermalConfigurationSensors(volatileData);
            }

            if (!includeLiveMeasurements || volatileData == null)
            {
                _sensors.Synchronize(_sensorCandidates);

                return;
            }

            // Convert every dynamic PMIC telemetry sample into a sensor-lifecycle candidate.
            foreach (var telemetry in volatileData.PMICTelemetry ?? Array.Empty<MemoryPMICTelemetryData>())
            {
                // PMIC channels are discovered dynamically; synchronize by stable IDs so vanished selectors are marked
                // missing instead of leaving stale values behind.
                var sensorKey = (telemetry.Address, telemetry.Register, telemetry.Selector);

                if (!_pmicSensors.TryGetValue(sensorKey, out var sensor))
                {
                    sensor = new MemorySensor(
                        CreatePMICTelemetrySensorID(telemetry),
                        telemetry.LocalizedName,
                        telemetry.SensorType,
                        telemetry.Value,
                        telemetry.Unit);

                    _pmicSensors.Add(sensorKey, sensor);
                }
                else
                {
                    sensor.Update(telemetry.LocalizedName, telemetry.SensorType, telemetry.Value, telemetry.Unit);
                }

                _sensorCandidates.Add(sensor);
            }

            _sensors.Synchronize(_sensorCandidates);
        }

        /// <summary>
        /// Adds the available thermal sensor configuration values.
        /// </summary>
        /// <param name="data">The volatile memory data containing the thermal configuration.</param>
        private void AddThermalConfigurationSensors(MemoryVolatileData data)
        {
            if (data.HasThermalSensor == false)
            {
                return;
            }

            AddThermalConfigurationSensorCandidate(
                HardwareSensorID.TemperaturePrefix + "Resolution",
                SensorNameKey.TemperatureSensorResolution,
                SensorType.Temperature,
                data.TemperatureResolutionCelsius,
                HardwareUnits.Celsius);
            AddThermalConfigurationSensorCandidate(
                HardwareSensorID.TemperaturePrefix + "LowLimit",
                SensorNameKey.ThermalSensorLowLimit,
                SensorType.Temperature,
                data.ThermalSensorLowLimitCelsius,
                HardwareUnits.Celsius);
            AddThermalConfigurationSensorCandidate(
                HardwareSensorID.TemperaturePrefix + "HighLimit",
                SensorNameKey.ThermalSensorHighLimit,
                SensorType.Temperature,
                data.ThermalSensorHighLimitCelsius,
                HardwareUnits.Celsius);
            AddThermalConfigurationSensorCandidate(
                HardwareSensorID.TemperaturePrefix + "CriticalLimit",
                SensorNameKey.ThermalSensorCriticalLimit,
                SensorType.Temperature,
                data.ThermalSensorCriticalLimitCelsius,
                HardwareUnits.Celsius);
            AddThermalConfigurationSensorCandidate(
                HardwareSensorID.TemperaturePrefix + "CriticalLowLimit",
                SensorNameKey.ThermalSensorCriticalLowLimit,
                SensorType.Temperature,
                data.ThermalSensorCriticalLowLimitCelsius,
                HardwareUnits.Celsius);
            AddThermalConfigurationSensorCandidate(
                HardwareSensorID.TemperaturePrefix + "CriticalHighLimit",
                SensorNameKey.ThermalSensorCriticalHighLimit,
                SensorType.Temperature,
                data.ThermalSensorCriticalHighLimitCelsius,
                HardwareUnits.Celsius);
        }

        /// <summary>
        /// Adds a thermal configuration sensor candidate using a stable identifier relative to this module.
        /// </summary>
        /// <param name="suffix">The stable sensor identifier suffix.</param>
        /// <param name="name">The human-readable sensor name.</param>
        /// <param name="sensorType">The sensor type.</param>
        /// <param name="value">The sensor value.</param>
        /// <param name="unit">The sensor value unit.</param>
        private void AddThermalConfigurationSensorCandidate(
            string suffix,
            LocalizedSensorName name,
            SensorType sensorType,
            double? value,
            string unit)
        {
            if (!_thermalConfigurationSensors.TryGetValue(suffix, out var sensor))
            {
                sensor = new MemorySensor(
                    HardwareIDUtilities.CombineSegments(_id, suffix),
                    name,
                    sensorType,
                    value,
                    unit);

                _thermalConfigurationSensors.Add(suffix, sensor);
            }
            else
            {
                sensor.Update(name, sensorType, value, unit);
            }

            _sensorCandidates.Add(sensor);
        }

        /// <summary>
        /// Creates PMIC telemetry sensor ID.
        /// </summary>
        /// <param name="telemetry">The telemetry used by the operation.</param>
        /// <returns>A new PMIC telemetry sensor ID instance.</returns>
        private string CreatePMICTelemetrySensorID(MemoryPMICTelemetryData telemetry)
        {
            var selector = telemetry.Selector.HasValue
                ? telemetry.Selector.Value.ToString("X2", CultureInfo.InvariantCulture)
                : "None";

            return HardwareIDUtilities.CombineSegments(
                ID,
                "PMIC",
                telemetry.Address.ToString("X2", CultureInfo.InvariantCulture),
                telemetry.Register.ToString("X2", CultureInfo.InvariantCulture),
                selector);
        }

        #endregion
    }
}
