// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions;
using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Abstractions.Units;
using BlackSharp.Hardware.Localization;
using BlackSharp.Hardware.Memory.Access;
using BlackSharp.Hardware.Memory.Decoding;
using BlackSharp.Hardware.Memory.Enums;
using BlackSharp.Hardware.Memory.Models;
using System.Globalization;

namespace BlackSharp.Hardware.Memory.Reading
{
    /// <summary>
    /// Reads DDR5 memory module data from the underlying device or platform.
    /// </summary>
    public sealed class DDR5MemoryModuleReader
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="DDR5MemoryModuleReader"/> class.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        public DDR5MemoryModuleReader(IMemorySMBusAccess access)
            : this(access, new MemoryReaderOptions())
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="DDR5MemoryModuleReader"/> class.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="options">The options that control the operation.</param>
        public DDR5MemoryModuleReader(IMemorySMBusAccess access, MemoryReaderOptions options)
            : this(access, options, null)
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="DDR5MemoryModuleReader"/> class.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="options">The options that control the operation.</param>
        /// <param name="performanceMeasurements">The performance measurements used by the operation.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="access"/> is <see langword="null"/>.
        /// </exception>
        internal DDR5MemoryModuleReader(
            IMemorySMBusAccess access,
            MemoryReaderOptions options,
            HardwarePerformanceMeasurementCollector performanceMeasurements)
        {
            _access = access ?? throw new ArgumentNullException(nameof(access));

            _options                 = (options ?? new MemoryReaderOptions()).Clone();
            _performanceMeasurements = performanceMeasurements;
            _dumpReader              = new SPDDumpReader(_access, _options, _performanceMeasurements);
        }

        #endregion

        #region Fields

        /// <summary>
        /// Identifies the hardware register used for PMIC total power measurement register.
        /// </summary>
        private const ushort PMICTotalPowerMeasurementRegister            = 0x0C;

        /// <summary>
        /// Identifies the hardware register used for PMIC power select register.
        /// </summary>
        private const ushort PMICPowerSelectRegister                      = 0x1A;

        /// <summary>
        /// Identifies the hardware register used for PMIC current or power meter select register.
        /// </summary>
        private const ushort PMICCurrentOrPowerMeterSelectRegister        = 0x1B;

        /// <summary>
        /// Identifies the hardware register used for PMICADC configuration register.
        /// </summary>
        private const ushort PMICADCConfigurationRegister                 = 0x30;

        /// <summary>
        /// Identifies the hardware register used for PMICADC read register.
        /// </summary>
        private const ushort PMICADCReadRegister                          = 0x31;

        /// <summary>
        /// Identifies the PMIC5030 register that selects the power measurement resolution.
        /// </summary>
        private const ushort PMIC5030ADCAccuracyRegister                  = 0x32;

        /// <summary>
        /// Identifies the hardware register used for PMIC revision ID register.
        /// </summary>
        private const ushort PMICRevisionIDRegister                       = 0x3B;

        /// <summary>
        /// Identifies the hardware register used for PMIC vendor ID 0 register.
        /// </summary>
        private const ushort PMICVendorID0Register                        = 0x3C;

        /// <summary>
        /// Identifies the hardware register used for PMIC vendor ID 1 register.
        /// </summary>
        private const ushort PMICVendorID1Register                        = 0x3D;

        /// <summary>
        /// Identifies the register that configures parallel regulator phases.
        /// </summary>
        private const ushort PMICPhaseConfigurationRegister               = 0x4F;

        /// <summary>
        /// Defines the bit mask used to extract PMICADC enable mask.
        /// </summary>
        private const byte   PMICADCEnableMask                            = 0x80;

        /// <summary>
        /// Defines the bit mask used to extract PMICADC selector mask.
        /// </summary>
        private const byte   PMICADCSelectorMask                          = 0x78;

        /// <summary>
        /// Selects the PMIC5030 power measurement resolution bits.
        /// </summary>
        private const byte   PMIC5030ADCAccuracyMask                      = 0x03;

        /// <summary>
        /// Defines the bit mask used to extract PMIC power meter select mask.
        /// </summary>
        private const byte   PMICPowerMeterSelectMask                     = 0x40;

        /// <summary>
        /// Defines the bit mask used to extract PMIC total power select mask.
        /// </summary>
        private const byte   PMICTotalPowerSelectMask                     = 0x02;

        /// <summary>
        /// Stores the access state associated with this instance.
        /// </summary>
        private readonly IMemorySMBusAccess                      _access;

        /// <summary>
        /// Stores the options state associated with this instance.
        /// </summary>
        private readonly MemoryReaderOptions                     _options;

        /// <summary>
        /// Stores the dump reader state associated with this instance.
        /// </summary>
        private readonly SPDDumpReader                           _dumpReader;

        /// <summary>
        /// Stores the performance measurements state associated with this instance.
        /// </summary>
        private readonly HardwarePerformanceMeasurementCollector _performanceMeasurements;

        /// <summary>
        /// Synchronizes access to state shared by concurrent operations.
        /// </summary>
        private readonly object                                  _PMICTelemetryCacheLock = new();

        /// <summary>
        /// Stores the known PMIC telemetry caches entries used by this component.
        /// </summary>
        private readonly Dictionary<string, PMICTelemetryCache>  _PMICTelemetryCaches    = new(StringComparer.Ordinal);

        #endregion

        #region Public

        /// <summary>
        /// Processes dump SPD for the DDR5 memory module component.
        /// </summary>
        /// <param name="location">The location used by the operation.</param>
        /// <returns>The dump SPD entries.</returns>
        public byte[] DumpSPD(MemoryModuleLocation location)
        {
            // DDR5 SPD is paged. Read the base section first because it contains the encoded total length and avoids
            // touching unsupported pages on smaller hubs.
            try
            {
                var measurementPrefix = MemoryModuleMeasurementUtilities.CreatePrefix(location);

                var SPD = _performanceMeasurements.MeasureOptional(
                    measurementPrefix + " DumpMinimumSPD",
                    () => _dumpReader.DumpSPD(location, DDR5SPDDecoder.MinimumSPDLength));

                var SPDLength = _performanceMeasurements.MeasureOptional(
                    measurementPrefix + " " + nameof(DDR5SPDDecoder.DecodeSPDLength),
                    () => DDR5SPDDecoder.DecodeSPDLength(SPD));

                if (SPDLength > SPD.Length)
                {
                    // Fetch the remaining pages only after the base section has supplied a plausible length.
                    SPD = _performanceMeasurements.MeasureOptional(
                        measurementPrefix + " DumpFullSPD",
                        () => _dumpReader.DumpSPD(location, SPDLength));
                }

                return SPD;
            }
            finally
            {
                // Leave the shared hub on page zero. Subsequent temperature-register accesses and other software
                // commonly assume the reset page without selecting it explicitly.
                _performanceMeasurements.MeasureOptional(
                    MemoryModuleMeasurementUtilities.CreatePrefix(location) + " " + nameof(TryResetSPDHubPage),
                    () => TryResetSPDHubPage(location));
            }
        }

        /// <summary>
        /// Reads module from the underlying device or platform.
        /// </summary>
        /// <param name="location">The location used by the operation.</param>
        /// <returns>The module value read from the underlying device or platform.</returns>
        public MemoryModuleSnapshot ReadModule(MemoryModuleLocation location)
        {
            var measurementPrefix = MemoryModuleMeasurementUtilities.CreatePrefix(location);
            var SPD = _performanceMeasurements.MeasureOptional(measurementPrefix + " " + nameof(DumpSPD), () => DumpSPD(location));

            // Reject erased, truncated and obviously misaddressed data before the decoder interprets offsets.
            if (!DDR5SPDDecoder.IsBaseSectionPlausible(SPD))
            {
                return null;
            }

            var staticData = _performanceMeasurements.MeasureOptional(
                measurementPrefix + " DecodeSPD",
                () => DDR5SPDDecoder.Decode(SPD));

            var thermalSensorProbe = _performanceMeasurements.MeasureOptional(
                measurementPrefix + " " + nameof(ProbeThermalSensor),
                () => ProbeThermalSensor(location));

            var probedLocation = location.WithThermalSensorProbe(thermalSensorProbe);

            // The validated SPD image identifies which PMIC addresses may be probed.
            if (_options.PMICTelemetryAccessMode != MemoryPMICTelemetryAccessMode.Disabled)
            {
                probedLocation = _performanceMeasurements.MeasureOptional(
                    measurementPrefix + " " + nameof(ProbePMICs),
                    () => probedLocation.WithPMICProbe(ProbePMICs(probedLocation, SPD)));
            }

            var volatileData = _options.ReadVolatileData
                ? _performanceMeasurements.MeasureOptional(
                    measurementPrefix + " " + nameof(ReadVolatileData),
                    () => MemoryVolatileDataMerger.MergeProbeAndRefresh(thermalSensorProbe, ReadVolatileData(probedLocation)))
                : thermalSensorProbe;

            // The SPD capability bit is not always programmed correctly. A successful live probe is stronger
            // evidence and enriches the decoded static description.
            if (thermalSensorProbe.HasThermalSensor == true)
            {
                staticData.HasThermalSensor = true;
            }

            return new MemoryModuleSnapshot(probedLocation, MemoryType.DDR5, staticData, volatileData, SPD);
        }

        /// <summary>
        /// Probes thermal sensor.
        /// </summary>
        /// <param name="location">The location used by the operation.</param>
        /// <returns>The value produced by probe thermal sensor.</returns>
        public MemoryVolatileData ProbeThermalSensor(MemoryModuleLocation location)
        {
            // Start with explicit negative capability values so callers can distinguish "not present" from fields
            // that were not read after a later register failure.
            var result = new MemoryVolatileData
            {
                HasThermalSensor             = false,
                ThermalSensorEnabled         = false,
                TemperatureResolutionCelsius = DDR5MemoryThermalReader.TemperatureResolutionCelsius,
                TemperatureSource            = "SPD5118 Hub",
            };

            if (location?.SPDHubAddress == null)
            {
                return result;
            }

            var access = new ThermalRegisterAccess(_access, _options, location, _options.SPDConfigurationRetries);
            DDR5MemoryThermalReader.Probe(result, true, access);

            return result;
        }

        /// <summary>
        /// Reads volatile data from the underlying device or platform.
        /// </summary>
        /// <param name="location">The location used by the operation.</param>
        /// <returns>The volatile data value read from the underlying device or platform.</returns>
        public MemoryVolatileData ReadVolatileData(MemoryModuleLocation location)
        {
            // Seed the result from discovery so normal refresh avoids repeating capability and configuration reads.
            var result = new MemoryVolatileData
            {
                HasThermalSensor             = location?.HasThermalSensor ?? false,
                ThermalSensorEnabled         = location?.ThermalSensorEnabled,
                TemperatureResolutionCelsius = DDR5MemoryThermalReader.TemperatureResolutionCelsius,
                TemperatureSource            = "SPD5118 Hub",
            };

            if (location == null)
            {
                return result;
            }

            if (location.SPDHubAddress != null
             && location.HasThermalSensor != false
             && location.ThermalSensorEnabled != false)
            {
                if (location.HasThermalSensor != true)
                {
                    // A location created outside normal discovery has unknown capability. Probe once, persist the
                    // result in a derived location and then re-enter the fast refresh path.
                    var probeData = ProbeThermalSensor(location);

                    if (probeData.HasThermalSensor == true)
                    {
                        return MemoryVolatileDataMerger.MergeProbeAndRefresh(
                            probeData,
                            ReadVolatileData(location.WithThermalSensorProbe(probeData)));
                    }

                    result.HasThermalSensor     = probeData.HasThermalSensor;
                    result.ThermalSensorEnabled = probeData.ThermalSensorEnabled;
                }
                else
                {
                    result.HasThermalSensor     = true;
                    result.ThermalSensorEnabled = true;

                    var access = new ThermalRegisterAccess(_access, _options, location, _options.SPDThermalSensorRetries);
                    DDR5MemoryThermalReader.ReadTemperature(result, access);
                }
            }

            // PMIC telemetry is independent of the hub thermal sensor and remains useful when that sensor is absent
            // or disabled.
            var PMICTelemetry = ReadPMICTelemetry(location);

            if (PMICTelemetry.Count > 0)
            {
                result.PMICTelemetry = PMICTelemetry;
                result.TimestampUtc  = DateTime.UtcNow;
            }

            return result;
        }

        #endregion

        #region Internal

        /// <summary>
        /// Processes decode thermal sensor status for the DDR5 memory module component.
        /// </summary>
        /// <param name="status">The status used by the operation.</param>
        /// <returns>The value produced by decode thermal sensor status.</returns>
        internal static ThermalSensorStatus DecodeThermalSensorStatus(byte status)
        {
            return DDR5MemoryThermalReader.DecodeThermalSensorStatus(status);
        }

        /// <summary>
        /// Retrieves PMIC telemetry cache.
        /// </summary>
        /// <param name="location">The location used by the operation.</param>
        /// <param name="PMICLocation">The PMIC location used by the operation.</param>
        /// <returns>The requested PMIC telemetry cache.</returns>
        internal PMICTelemetryCache GetPMICTelemetryCache(MemoryModuleLocation location, MemoryPMICLocation PMICLocation)
        {
            var key = CreatePMICTelemetryCacheKey(location, PMICLocation);

            lock (_PMICTelemetryCacheLock)
            {
                if (!_PMICTelemetryCaches.TryGetValue(key, out var cache))
                {
                    // The cache separates module positions and PMIC identities.
                    cache = new PMICTelemetryCache();

                    _PMICTelemetryCaches.Add(key, cache);
                }

                return cache;
            }
        }

        /// <summary>
        /// Selects the voltage channels to poll during the current cycle.
        /// </summary>
        /// <param name="cache">The cache used by the operation.</param>
        /// <param name="type">The validated PMIC type.</param>
        /// <returns>All selectors or the next round-robin selector.</returns>
        internal byte[] GetVoltageSelectorsForCurrentCycle(PMICTelemetryCache cache, DDR5PMICType type)
        {
            var selectors = DDR5PMICProfile.GetVoltageSelectors(type);

            if (selectors.IsEmpty || _options.PMICVoltageRefreshMode == MemoryPMICVoltageRefreshMode.AllChannels)
            {
                return selectors.ToArray();
            }

            // Advance round-robin state atomically. Concurrent refreshes must not repeatedly select the same rail.
            lock (_PMICTelemetryCacheLock)
            {
                var selectorIndex = cache.NextVoltageSelectorIndex;

                if (selectorIndex < 0 || selectorIndex >= selectors.Length)
                {
                    selectorIndex = 0;
                }

                byte selector = selectors[selectorIndex];

                cache.NextVoltageSelectorIndex = selectorIndex + 1;

                if (cache.NextVoltageSelectorIndex >= selectors.Length)
                {
                    cache.NextVoltageSelectorIndex = 0;
                }

                return new[] { selector };
            }
        }

        /// <summary>
        /// Updates cached PMIC voltage telemetry.
        /// </summary>
        /// <param name="PMICLocation">The PMIC location used by the operation.</param>
        /// <param name="cache">The cache used by the operation.</param>
        /// <param name="selector">The selector used by the operation.</param>
        /// <param name="rawValue">The raw value used by the operation.</param>
        internal void UpdateCachedPMICVoltageTelemetry(
            MemoryPMICLocation PMICLocation,
            PMICTelemetryCache cache,
            byte selector,
            byte rawValue)
        {
            lock (_PMICTelemetryCacheLock)
            {
                if (rawValue == 0 || rawValue == 0xFF)
                {
                    // Zero and all-ones are invalid/sentinel ADC results. Remove an older cached value instead of
                    // presenting stale telemetry as a current successful sample.
                    cache.VoltageTelemetry.Remove(selector);

                    return;
                }

                if (TryCreatePMICVoltageTelemetry(PMICLocation, selector, rawValue, out var data))
                {
                    cache.VoltageTelemetry[selector] = data;
                }
            }
        }

        /// <summary>
        /// Appends cached voltages in the PMIC profile's selector order.
        /// </summary>
        /// <param name="cache">The cache used by the operation.</param>
        /// <param name="type">The validated PMIC type.</param>
        /// <param name="result">The list receiving the cached measurements.</param>
        internal void AppendCachedPMICVoltageTelemetry(
            PMICTelemetryCache cache,
            DDR5PMICType type,
            List<MemoryPMICTelemetryData> result)
        {
            lock (_PMICTelemetryCacheLock)
            {
                // Emit cached values in selector order to keep the sensor layout stable.
                foreach (var selector in DDR5PMICProfile.GetVoltageSelectors(type))
                {
                    if (cache.VoltageTelemetry.TryGetValue(selector, out var data))
                    {
                        result.Add(data);
                    }
                }
            }
        }

        /// <summary>
        /// Updates cached PMIC total power telemetry.
        /// </summary>
        /// <param name="PMICLocation">The PMIC location used by the operation.</param>
        /// <param name="cache">The cache used by the operation.</param>
        /// <param name="rawPower">The raw power used by the operation.</param>
        internal void UpdateCachedPMICTotalPowerTelemetry(MemoryPMICLocation PMICLocation, PMICTelemetryCache cache, byte rawPower)
        {
            lock (_PMICTelemetryCacheLock)
            {
                if (rawPower == 0 || rawPower == 0xFF)
                {
                    // Invalidate a previous aggregate sample when the PMIC reports its sentinel values.
                    cache.TotalPowerTelemetry = null;

                    return;
                }

                cache.TotalPowerTelemetry = CreatePMICTotalPowerTelemetry(PMICLocation, rawPower);
            }
        }

        /// <summary>
        /// Processes append cached PMIC total power telemetry for the DDR5 memory module component.
        /// </summary>
        /// <param name="cache">The cache used by the operation.</param>
        /// <param name="result">The result produced by the operation.</param>
        internal void AppendCachedPMICTotalPowerTelemetry(PMICTelemetryCache cache, List<MemoryPMICTelemetryData> result)
        {
            lock (_PMICTelemetryCacheLock)
            {
                if (cache.TotalPowerTelemetry != null)
                {
                    result.Add(cache.TotalPowerTelemetry);
                }
            }
        }

        /// <summary>
        /// Creates PMICADC configuration.
        /// </summary>
        /// <param name="selector">The selector used by the operation.</param>
        /// <returns>A new PMICADC configuration instance.</returns>
        internal static byte CreatePMICADCConfiguration(byte selector)
        {
            return (byte)(PMICADCEnableMask | ((selector << 3) & PMICADCSelectorMask));
        }

        /// <summary>
        /// Attempts to create PMIC voltage telemetry.
        /// </summary>
        /// <param name="PMICLocation">The PMIC location used by the operation.</param>
        /// <param name="selector">The selector used by the operation.</param>
        /// <param name="rawValue">The raw value used by the operation.</param>
        /// <param name="data">When this method returns, contains the data result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        internal static bool TryCreatePMICVoltageTelemetry(
            MemoryPMICLocation PMICLocation,
            byte selector,
            byte rawValue,
            out MemoryPMICTelemetryData data)
        {
            if (PMICLocation.ValidatedType is not { } type
             || !DDR5PMICProfile.TryGetVoltageChannel(type, selector, out var railName, out var scale))
            {
                data = null;

                return false;
            }

            data = new MemoryPMICTelemetryData(
                CreatePMICTelemetryName(PMICLocation, CreatePMICVoltageName(railName)),
                SensorType.Voltage,
                rawValue * scale,
                HardwareUnits.Volts,
                PMICLocation.Address,
                PMICADCReadRegister,
                selector,
                rawValue,
                CreatePMICSource(PMICLocation, "R31 ADC readout"));

            return true;
        }

        /// <summary>
        /// Creates PMIC total power telemetry.
        /// </summary>
        /// <param name="PMICLocation">The PMIC location used by the operation.</param>
        /// <param name="rawPower">The raw power used by the operation.</param>
        /// <returns>A new PMIC total power telemetry instance.</returns>
        internal static MemoryPMICTelemetryData CreatePMICTotalPowerTelemetry(MemoryPMICLocation PMICLocation, byte rawPower)
        {
            return new MemoryPMICTelemetryData(
                CreatePMICTelemetryName(PMICLocation, new LocalizedSensorName(SensorNameKey.TotalPower)),
                SensorType.Power,
                rawPower * 0.125,
                HardwareUnits.Watts,
                PMICLocation.Address,
                PMICTotalPowerMeasurementRegister,
                null,
                rawPower,
                CreatePMICSource(PMICLocation, "R0C total power"));
        }

        /// <summary>
        /// Creates PMIC telemetry cache key.
        /// </summary>
        /// <param name="location">The location used by the operation.</param>
        /// <param name="PMICLocation">The PMIC location used by the operation.</param>
        /// <returns>A new PMIC telemetry cache key instance.</returns>
        internal static string CreatePMICTelemetryCacheKey(MemoryModuleLocation location, MemoryPMICLocation PMICLocation)
        {
            return HardwareIDUtilities.CombineSegments(
                location.SMBusControllerIndex.ToString(CultureInfo.InvariantCulture),
                location.SlotIndex.ToString(CultureInfo.InvariantCulture),
                location.SPDAddress.ToString("X2", CultureInfo.InvariantCulture),
                PMICLocation.Address.ToString("X2", CultureInfo.InvariantCulture),
                PMICLocation.ValidatedType?.ToString(),
                PMICLocation.VendorID0?.ToString("X2", CultureInfo.InvariantCulture),
                PMICLocation.VendorID1?.ToString("X2", CultureInfo.InvariantCulture));
        }

        /// <summary>
        /// Creates PMIC telemetry name.
        /// </summary>
        /// <param name="PMICLocation">The PMIC location used by the operation.</param>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <returns>A new PMIC telemetry name instance.</returns>
        internal static LocalizedSensorName CreatePMICTelemetryName(MemoryPMICLocation PMICLocation, LocalizedSensorName name)
        {
            return PMICLocation.Index == 0
                 ? name
                 : new LocalizedSensorName(
                     SensorNameKey.CombinedName,
                     "PMIC" + PMICLocation.Index.ToString(CultureInfo.InvariantCulture),
                     name);
        }

        /// <summary>
        /// Creates PMIC voltage name.
        /// </summary>
        /// <param name="railName">The rail name used by the operation.</param>
        /// <returns>A new PMIC voltage name instance.</returns>
        internal static LocalizedSensorName CreatePMICVoltageName(string railName)
        {
            return new LocalizedSensorName(
                SensorNameKey.CombinedName,
                railName,
                new LocalizedSensorName(SensorNameKey.Voltage));
        }

        /// <summary>
        /// Creates PMIC source.
        /// </summary>
        /// <param name="PMICLocation">The PMIC location used by the operation.</param>
        /// <param name="source">The source object or buffer from which data is copied.</param>
        /// <returns>A new PMIC source instance.</returns>
        internal static string CreatePMICSource(MemoryPMICLocation PMICLocation, string source)
        {
            return "PMIC" +
                   PMICLocation.Index.ToString() +
                   " 0x" +
                   PMICLocation.Address.ToString("X2") +
                   " " +
                   source;
        }

        #endregion

        #region Private

        /// <summary>
        /// Validates the identity of each supported PMIC declared in SPD.
        /// </summary>
        /// <param name="location">The module and its candidate PMIC addresses.</param>
        /// <param name="SPD">The module's CRC-checked SPD image.</param>
        /// <returns>The PMIC locations with matching identities.</returns>
        private IReadOnlyList<MemoryPMICLocation> ProbePMICs(MemoryModuleLocation location, byte[] SPD)
        {
            var result = new List<MemoryPMICLocation>();

            if (location?.PMICLocations == null)
            {
                return result;
            }

            // Check each candidate against its own SPD descriptor.
            foreach (var PMICLocation in location.PMICLocations)
            {
                if (!DDR5SPDDecoder.TryReadPMICDescriptor(
                        SPD,
                        PMICLocation.Index,
                        out var type,
                        out var expectedVendorID0,
                        out var expectedVendorID1)
                 || !TryReadPMICIdentity(location, PMICLocation.Address, type, out var revisionID, out var vendorID0, out var vendorID1)
                 || vendorID0 != expectedVendorID0
                 || vendorID1 != expectedVendorID1)
                {
                    continue;
                }

                result.Add(PMICLocation.WithValidatedProbeData(type, revisionID, vendorID0, vendorID1));
            }

            return result;
        }

        /// <summary>
        /// Reads the PMIC revision and manufacturer bytes.
        /// </summary>
        /// <param name="location">The module's SMBus location.</param>
        /// <param name="address">The PMIC SMBus address.</param>
        /// <param name="type">The PMIC type declared in SPD.</param>
        /// <param name="revisionID">The revision and capability byte.</param>
        /// <param name="vendorID0">The JEP106 continuation byte.</param>
        /// <param name="vendorID1">The JEP106 manufacturer code.</param>
        /// <returns><see langword="true"/> when the capability matches and both manufacturer bytes are readable.</returns>
        private bool TryReadPMICIdentity(
            MemoryModuleLocation location,
            ushort address,
            DDR5PMICType type,
            out byte revisionID,
            out byte vendorID0,
            out byte vendorID1)
        {
            vendorID0 = 0;
            vendorID1 = 0;

            // The revision fields use a different encoding from the SPD revision. Check only the capability bits.
            return TryReadPMICByte(location, address, PMICRevisionIDRegister, _options.PMICProbeRetries, out revisionID)
                && DDR5PMICProfile.MatchesCapability(type, revisionID)
                && TryReadPMICByte(location, address, PMICVendorID0Register, _options.PMICProbeRetries, out vendorID0)
                && TryReadPMICByte(location, address, PMICVendorID1Register, _options.PMICProbeRetries, out vendorID1);
        }

        /// <summary>
        /// Reads PMIC telemetry from the underlying device or platform.
        /// </summary>
        /// <param name="location">The location used by the operation.</param>
        /// <returns>The PMIC telemetry entries read from the underlying device or platform.</returns>
        private IReadOnlyList<MemoryPMICTelemetryData> ReadPMICTelemetry(MemoryModuleLocation location)
        {
            var result = new List<MemoryPMICTelemetryData>();

            if (_options.PMICTelemetryAccessMode == MemoryPMICTelemetryAccessMode.Disabled
             || location?.PMICLocations == null)
            {
                return result;
            }

            // Refresh identified PMICs.
            // Unprobed candidates must never reach the telemetry registers.
            foreach (var PMICLocation in location.PMICLocations)
            {
                if (PMICLocation.ValidatedType is not { } type)
                {
                    continue;
                }

                // A per-module/per-PMIC cache allows round-robin mode to expose previously sampled rails while each
                // refresh touches only one ADC selector.
                var cache = GetPMICTelemetryCache(location, PMICLocation);

                ReadPMICVoltageTelemetry(location, PMICLocation, type, cache);

                AppendCachedPMICVoltageTelemetry(cache, type, result);

                ReadPMICTotalPowerTelemetry(location, PMICLocation, type, cache);

                AppendCachedPMICTotalPowerTelemetry(cache, result);
            }

            return result;
        }

        /// <summary>
        /// Reads PMIC voltage telemetry from the underlying device or platform.
        /// </summary>
        /// <param name="location">The location used by the operation.</param>
        /// <param name="PMICLocation">The PMIC location used by the operation.</param>
        /// <param name="type">The validated PMIC type.</param>
        /// <param name="cache">The cache used by the operation.</param>
        private void ReadPMICVoltageTelemetry(
            MemoryModuleLocation location,
            MemoryPMICLocation PMICLocation,
            DDR5PMICType type,
            PMICTelemetryCache cache)
        {
            if (_options.PMICTelemetryAccessMode == MemoryPMICTelemetryAccessMode.ActiveTelemetry
             && _access is IMemorySMBusWriteAccess writeAccess)
            {
                ReadActivePMICVoltageTelemetry(location, PMICLocation, type, writeAccess, cache);

                return;
            }

            // Passive mode never changes PMIC configuration. It reports only the rail already selected and enabled
            // by firmware or another management agent.
            if (!TryReadPMICByte(
                    location,
                    PMICLocation.Address,
                    PMICADCConfigurationRegister,
                    _options.PMICTelemetryRetries,
                    out var ADCConfiguration)
             || (ADCConfiguration & PMICADCEnableMask) == 0)
            {
                return;
            }

            // Bits 6:3 select the ADC source.
            var selector = (byte)((ADCConfiguration & PMICADCSelectorMask) >> 3);

            if (DDR5PMICProfile.GetVoltageSelectors(type).IndexOf(selector) < 0)
            {
                return;
            }

            if (!IsPMICVoltageChannelAvailable(location, PMICLocation.Address, type, selector))
            {
                UpdateCachedPMICVoltageTelemetry(PMICLocation, cache, selector, 0);

                return;
            }

            if (!TryReadPMICByte(
                    location,
                    PMICLocation.Address,
                    PMICADCReadRegister,
                    _options.PMICTelemetryRetries,
                    out var rawValue))
            {
                return;
            }

            UpdateCachedPMICVoltageTelemetry(PMICLocation, cache, selector, rawValue);
        }

        /// <summary>
        /// Reads active PMIC voltage telemetry from the underlying device or platform.
        /// </summary>
        /// <param name="location">The location used by the operation.</param>
        /// <param name="PMICLocation">The PMIC location used by the operation.</param>
        /// <param name="type">The validated PMIC type.</param>
        /// <param name="writeAccess">The write access used by the operation.</param>
        /// <param name="cache">The cache used by the operation.</param>
        private void ReadActivePMICVoltageTelemetry(
            MemoryModuleLocation location,
            MemoryPMICLocation PMICLocation,
            DDR5PMICType type,
            IMemorySMBusWriteAccess writeAccess,
            PMICTelemetryCache cache)
        {
            if (!TryReadPMICByte(
                location,
                PMICLocation.Address,
                PMICADCConfigurationRegister,
                _options.PMICTelemetryRetries,
                out var currentADCConfiguration))
            {
                return;
            }

            // Preserve the update-rate bits and any register addressing mode when selecting ADC inputs.
            var preservedBits = currentADCConfiguration & ~(PMICADCEnableMask | PMICADCSelectorMask);

            // Select and sample either the next voltage channel or the full profile.
            foreach (var selector in GetVoltageSelectorsForCurrentCycle(cache, type))
            {
                if (!IsPMICVoltageChannelAvailable(location, PMICLocation.Address, type, selector))
                {
                    UpdateCachedPMICVoltageTelemetry(PMICLocation, cache, selector, 0);

                    continue;
                }

                var ADCConfiguration = (byte)(preservedBits | CreatePMICADCConfiguration(selector));

                if (!TryWritePMICByte(
                    writeAccess,
                    location,
                    PMICLocation.Address,
                    PMICADCConfigurationRegister,
                    ADCConfiguration))
                {
                    return;
                }

                if (_options.PMICADCSelectionDelayMilliseconds > 0)
                {
                    // PMIC ADC multiplexers need a conversion interval after changing selector.
                    Thread.Sleep(_options.PMICADCSelectionDelayMilliseconds);
                }

                if (!TryReadPMICByte(
                        location,
                        PMICLocation.Address,
                        PMICADCReadRegister,
                        _options.PMICTelemetryRetries,
                        out var rawValue))
                {
                    continue;
                }

                UpdateCachedPMICVoltageTelemetry(PMICLocation, cache, selector, rawValue);
            }
        }

        /// <summary>
        /// Checks whether the PMIC phase configuration enables a separate reading for the selected rail.
        /// </summary>
        /// <param name="location">The module's SMBus location.</param>
        /// <param name="address">The PMIC SMBus address.</param>
        /// <param name="type">The validated PMIC type.</param>
        /// <param name="selector">The voltage ADC selector.</param>
        /// <returns><see langword="true"/> when the selector has no phase restriction or its phase can be read separately.</returns>
        private bool IsPMICVoltageChannelAvailable(
            MemoryModuleLocation location,
            ushort address,
            DDR5PMICType type,
            byte selector)
        {
            var mask = DDR5PMICProfile.GetVoltagePhaseMask(type, selector);

            // Paralleled phases can make a selector undefined. Read the configuration only for affected rails.
            return mask == 0
                || (TryReadPMICByte(location, address, PMICPhaseConfigurationRegister, _options.PMICTelemetryRetries, out var configuration)
                 && (configuration & mask) == 0);
        }

        /// <summary>
        /// Reads aggregate PMIC output power in the standard byte format.
        /// </summary>
        /// <param name="location">The module's SMBus location.</param>
        /// <param name="PMICLocation">The PMIC location.</param>
        /// <param name="type">The validated PMIC type.</param>
        /// <param name="cache">The measurement cache for the identified PMIC.</param>
        private void ReadPMICTotalPowerTelemetry(
            MemoryModuleLocation location,
            MemoryPMICLocation PMICLocation,
            DDR5PMICType type,
            PMICTelemetryCache cache)
        {
            // PMIC5030 can place total power in the extended register space.
            if (type == DDR5PMICType.PMIC5030
             && (!TryReadPMICByte(
                    location,
                    PMICLocation.Address,
                    PMIC5030ADCAccuracyRegister,
                    _options.PMICTelemetryRetries,
                    out var ADCAccuracy)
              || (ADCAccuracy & PMIC5030ADCAccuracyMask) != 0))
            {
                UpdateCachedPMICTotalPowerTelemetry(PMICLocation, cache, 0);

                return;
            }

            if (_options.PMICTelemetryAccessMode == MemoryPMICTelemetryAccessMode.ActiveTelemetry
             && _access is IMemorySMBusWriteAccess writeAccess)
            {
                ReadActivePMICTotalPowerTelemetry(location, PMICLocation, writeAccess, cache);

                return;
            }

            // Passive reads are valid only when both the meter mode and total-power source were already selected.
            if (!TryReadPMICByte(
                    location,
                    PMICLocation.Address,
                    PMICCurrentOrPowerMeterSelectRegister,
                    _options.PMICTelemetryRetries,
                    out var currentOrPowerMeterSelect)
             || (currentOrPowerMeterSelect & PMICPowerMeterSelectMask) == 0
             || !TryReadPMICByte(
                    location,
                    PMICLocation.Address,
                    PMICPowerSelectRegister,
                    _options.PMICTelemetryRetries,
                    out var powerSelect)
             || (powerSelect & PMICTotalPowerSelectMask) == 0
             || !TryReadPMICByte(
                    location,
                    PMICLocation.Address,
                    PMICTotalPowerMeasurementRegister,
                    _options.PMICTelemetryRetries,
                    out var rawPower))
            {
                return;
            }

            UpdateCachedPMICTotalPowerTelemetry(PMICLocation, cache, rawPower);
        }

        /// <summary>
        /// Reads active PMIC total power telemetry from the underlying device or platform.
        /// </summary>
        /// <param name="location">The location used by the operation.</param>
        /// <param name="PMICLocation">The PMIC location used by the operation.</param>
        /// <param name="writeAccess">The write access used by the operation.</param>
        /// <param name="cache">The cache used by the operation.</param>
        private void ReadActivePMICTotalPowerTelemetry(
            MemoryModuleLocation location,
            MemoryPMICLocation PMICLocation,
            IMemorySMBusWriteAccess writeAccess,
            PMICTelemetryCache cache)
        {
            if (!TryReadPMICByte(
                    location,
                    PMICLocation.Address,
                    PMICCurrentOrPowerMeterSelectRegister,
                    _options.PMICTelemetryRetries,
                    out var currentOrPowerMeterSelect))
            {
                return;
            }

            if ((currentOrPowerMeterSelect & PMICPowerMeterSelectMask) == 0)
            {
                // Preserve unrelated register bits while switching the shared current/power meter into power mode.
                if (!TryWritePMICByte(
                    writeAccess,
                    location,
                    PMICLocation.Address,
                    PMICCurrentOrPowerMeterSelectRegister,
                    (byte)(currentOrPowerMeterSelect | PMICPowerMeterSelectMask)))
                {
                    return;
                }

                if (_options.PMICTotalPowerSelectionDelayMilliseconds > 0)
                {
                    Thread.Sleep(_options.PMICTotalPowerSelectionDelayMilliseconds);
                }
            }

            if (!TryReadPMICByte(
                    location,
                    PMICLocation.Address,
                    PMICPowerSelectRegister,
                    _options.PMICTelemetryRetries,
                    out var powerSelect))
            {
                return;
            }

            if ((powerSelect & PMICTotalPowerSelectMask) == 0)
            {
                // Select aggregate PMIC power rather than an individual rail measurement.
                if (!TryWritePMICByte(
                    writeAccess,
                    location,
                    PMICLocation.Address,
                    PMICPowerSelectRegister,
                    (byte)(powerSelect | PMICTotalPowerSelectMask)))
                {
                    return;
                }

                if (_options.PMICTotalPowerSelectionDelayMilliseconds > 0)
                {
                    Thread.Sleep(_options.PMICTotalPowerSelectionDelayMilliseconds);
                }
            }

            if (!TryReadPMICByte(
                    location,
                    PMICLocation.Address,
                    PMICTotalPowerMeasurementRegister,
                    _options.PMICTelemetryRetries,
                    out var rawPower))
            {
                return;
            }

            UpdateCachedPMICTotalPowerTelemetry(PMICLocation, cache, rawPower);
        }

        /// <summary>
        /// Attempts to read PMIC byte.
        /// </summary>
        /// <param name="location">The location used by the operation.</param>
        /// <param name="PMICAddress">The PMIC address used by the operation.</param>
        /// <param name="register">The hardware register addressed by the operation.</param>
        /// <param name="retries">The retries used by the operation.</param>
        /// <param name="value">When this method returns, contains the value result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private bool TryReadPMICByte(
            MemoryModuleLocation location,
            ushort PMICAddress,
            ushort register,
            int retries,
            out byte value)
        {
            value = 0;

            // PMICs are separate SMBus devices, so use their discovered address rather than the module's SPD hub address.
            if (!SMBusReadHelper.TryRead(
                _access,
                _options,
                location.SMBusControllerIndex,
                PMICAddress,
                register,
                sizeof(byte),
                MemorySMBusAccessKind.Default,
                MemorySMBusTransferFlags.None,
                retries,
                out var data)
             || data.Length < sizeof(byte))
            {
                return false;
            }

            value = data[0];

            return true;
        }

        /// <summary>
        /// Attempts to write PMIC byte.
        /// </summary>
        /// <param name="writeAccess">The write access used by the operation.</param>
        /// <param name="location">The location used by the operation.</param>
        /// <param name="PMICAddress">The PMIC address used by the operation.</param>
        /// <param name="register">The hardware register addressed by the operation.</param>
        /// <param name="value">The value to write to the target device or register.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private bool TryWritePMICByte(
            IMemorySMBusWriteAccess writeAccess,
            MemoryModuleLocation location,
            ushort PMICAddress,
            ushort register,
            byte value)
        {
            // Keep all active telemetry writes behind the optional write-capable interface. Read-only SMBus
            // implementations therefore cannot accidentally change PMIC state.
            return writeAccess != null
                && location != null
                && writeAccess.TryWriteSMBus(
                    location.SMBusControllerIndex,
                    PMICAddress,
                    register,
                    new[] { value },
                    MemorySMBusAccessKind.Default,
                    MemorySMBusTransferFlags.None,
                    out _);
        }

        /// <summary>
        /// Attempts to reset SPD hub page.
        /// </summary>
        /// <param name="location">The location used by the operation.</param>
        private void TryResetSPDHubPage(MemoryModuleLocation location)
        {
            if (location?.SPDHubAddress == null)
            {
                return;
            }

            SMBusReadHelper.TryRead(
                _access,
                _options,
                location.SMBusControllerIndex,
                location.SPDHubAddress.Value,
                0,
                sizeof(byte),
                MemorySMBusAccessKind.SPDHubRegister,
                MemorySMBusTransferFlags.None,
                1,
                out _);
        }

        #endregion

        #region Nested Types

        /// <summary>
        /// Reads the thermal registers for a selected SPD hub over SMBus.
        /// </summary>
        private sealed class ThermalRegisterAccess : IDDR5ThermalRegisterAccess
        {
            #region Constructor

            /// <summary>
            /// Binds thermal register reads to the selected hub.
            /// </summary>
            /// <param name="access">The SMBus access.</param>
            /// <param name="options">The SMBus read options.</param>
            /// <param name="location">The module location with an SPD hub address.</param>
            /// <param name="retries">The retry count for register reads.</param>
            internal ThermalRegisterAccess(
                IMemorySMBusAccess access,
                MemoryReaderOptions options,
                MemoryModuleLocation location,
                int retries)
            {
                _access   = access;
                _options  = options;
                _location = location;
                _retries  = retries;
            }

            #endregion

            #region Fields

            /// <summary>
            /// Stores the SMBus access used for register reads.
            /// </summary>
            private readonly IMemorySMBusAccess _access;

            /// <summary>
            /// Stores the SMBus read options.
            /// </summary>
            private readonly MemoryReaderOptions _options;

            /// <summary>
            /// Identifies the SMBus controller and SPD hub for the reads.
            /// </summary>
            private readonly MemoryModuleLocation _location;

            /// <summary>
            /// Defines the retry count for register reads.
            /// </summary>
            private readonly int _retries;

            #endregion

            #region Public

            /// <inheritdoc/>
            public bool TryReadByte(byte register, out byte value)
            {
                value = 0;

                // Hub control registers use the SPD hub access kind at the module's SPD address.
                if (!SMBusReadHelper.TryRead(
                    _access,
                    _options,
                    _location.SMBusControllerIndex,
                    _location.SPDHubAddress.Value,
                    register,
                    sizeof(byte),
                    MemorySMBusAccessKind.SPDHubRegister,
                    MemorySMBusTransferFlags.None,
                    _retries,
                    out var data)
                 || data.Length < sizeof(byte))
                {
                    return false;
                }

                value = data[0];

                return true;
            }

            /// <inheritdoc/>
            public bool TryReadWord(byte register, out ushort value)
            {
                return SMBusReadHelper.TryReadUInt16LittleEndian(
                    _access,
                    _options,
                    _location.SMBusControllerIndex,
                    _location.SPDHubAddress.Value,
                    register,
                    MemorySMBusAccessKind.SPDHubRegister,
                    MemorySMBusTransferFlags.None,
                    _retries,
                    out value);
            }

            #endregion
        }

        #endregion
    }
}
