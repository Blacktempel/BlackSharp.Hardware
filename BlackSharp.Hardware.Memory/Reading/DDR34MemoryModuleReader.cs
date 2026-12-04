// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions;
using BlackSharp.Hardware.Memory.Access;
using BlackSharp.Hardware.Memory.Decoding;
using BlackSharp.Hardware.Memory.Enums;
using BlackSharp.Hardware.Memory.Models;

namespace BlackSharp.Hardware.Memory.Reading
{
    /// <summary>
    /// Reads DDR3/DDR4 memory module data from the underlying device or platform.
    /// </summary>
    sealed class DDR34MemoryModuleReader
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="DDR34MemoryModuleReader"/> class.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="options">The options that control the operation.</param>
        /// <param name="performanceMeasurements">The performance measurements used by the operation.</param>
        /// <param name="memoryType">The memory type used by the operation.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="access"/> is <see langword="null"/>.
        /// </exception>
        public DDR34MemoryModuleReader(
            IMemorySMBusAccess access,
            MemoryReaderOptions options,
            HardwarePerformanceMeasurementCollector performanceMeasurements,
            MemoryType memoryType)
        {
            _access = access ?? throw new ArgumentNullException(nameof(access));

            _options                 = (options ?? new MemoryReaderOptions()).Clone();
            _performanceMeasurements = performanceMeasurements;
            _dumpReader              = new SPDDumpReader(_access, _options, _performanceMeasurements);
            _memoryType              = memoryType;
            _SPDLength               = memoryType == MemoryType.DDR3 ? DDR3SPDDecoder.SPDLength : DDR4SPDDecoder.SPDLength;
            _temperatureSource       = memoryType == MemoryType.DDR3 ? "TSE2002av" : "TSE2004av";
        }

        #endregion

        #region Fields

        /// <summary>
        /// Identifies the hardware register used for TSOD temperature register.
        /// </summary>
        private const ushort TSODTemperatureRegister            = 0x05;

        /// <summary>
        /// Identifies the hardware register used for thermal sensor capabilities register.
        /// </summary>
        private const ushort ThermalSensorCapabilitiesRegister  = 0x00;

        /// <summary>
        /// Identifies the hardware register used for thermal sensor configuration register.
        /// </summary>
        private const ushort ThermalSensorConfigurationRegister = 0x01;

        /// <summary>
        /// Identifies the hardware register used for thermal sensor high limit register.
        /// </summary>
        private const ushort ThermalSensorHighLimitRegister     = 0x02;

        /// <summary>
        /// Identifies the hardware register used for thermal sensor low limit register.
        /// </summary>
        private const ushort ThermalSensorLowLimitRegister      = 0x03;

        /// <summary>
        /// Identifies the hardware register used for thermal sensor critical limit register.
        /// </summary>
        private const ushort ThermalSensorCriticalLimitRegister = 0x04;

        /// <summary>
        /// Identifies the hardware register used for thermal sensor manufacturer register.
        /// </summary>
        private const ushort ThermalSensorManufacturerRegister  = 0x06;

        /// <summary>
        /// Identifies the hardware register used for thermal sensor device ID register.
        /// </summary>
        private const ushort ThermalSensorDeviceIDRegister      = 0x07;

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
        /// Defines the expected size of SPD length.
        /// </summary>
        private readonly int                                     _SPDLength;

        /// <summary>
        /// Stores the memory type state associated with this instance.
        /// </summary>
        private readonly MemoryType                              _memoryType;

        /// <summary>
        /// Stores the temperature source state associated with this instance.
        /// </summary>
        private readonly string                                  _temperatureSource;

        #endregion

        #region Public

        /// <summary>
        /// Processes dump SPD for the DDR3/DDR4 memory module component.
        /// </summary>
        /// <param name="location">The location used by the operation.</param>
        /// <returns>The dump SPD entries.</returns>
        public byte[] DumpSPD(MemoryModuleLocation location)
        {
            return _dumpReader.DumpSPD(location, _SPDLength);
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

            if (SPD.Length == 0)
            {
                return null;
            }

            var staticData = _performanceMeasurements.MeasureOptional(
                measurementPrefix + " DecodeSPD",
                () => _memoryType == MemoryType.DDR3 ? DDR3SPDDecoder.Decode(SPD) : DDR4SPDDecoder.Decode(SPD));

            var thermalSensorProbe = _performanceMeasurements.MeasureOptional(
                measurementPrefix + " " + nameof(ProbeThermalSensor),
                () => ProbeThermalSensor(location));

            var probedLocation = location.WithThermalSensorProbe(thermalSensorProbe);

            var volatileData = _options.ReadVolatileData
                ? _performanceMeasurements.MeasureOptional(
                    measurementPrefix + " " + nameof(ReadVolatileData),
                    () => MemoryVolatileDataMerger.MergeProbeAndRefresh(thermalSensorProbe, ReadVolatileData(probedLocation)))
                : thermalSensorProbe;

            if (thermalSensorProbe.HasThermalSensor.HasValue)
            {
                staticData.HasThermalSensor = thermalSensorProbe.HasThermalSensor.Value;
            }

            return new MemoryModuleSnapshot(probedLocation, _memoryType, staticData, volatileData, SPD);
        }

        /// <summary>
        /// Probes thermal sensor.
        /// </summary>
        /// <param name="location">The location used by the operation.</param>
        /// <returns>The value produced by probe thermal sensor.</returns>
        public MemoryVolatileData ProbeThermalSensor(MemoryModuleLocation location)
        {
            var result = CreateMissingThermalSensorData();

            if (location?.ThermalSensorAddress == null)
            {
                return result;
            }

            // Read capabilities before temperature so unsupported or disabled TSOD devices remain explicitly unavailable.
            if (!TryReadWord(location, ThermalSensorCapabilitiesRegister, _options.SPDConfigurationRetries, out var capabilities))
            {
                return result;
            }

            result.HasThermalSensor                  = true;
            result.ThermalSensorEnabled              = true;
            result.ThermalSensorCapabilitiesRegister = capabilities;
            result.TemperatureResolutionCelsius      = 0.5 / (1 << ((capabilities & 0x18) >> 3));

            if (TryReadWord(location, ThermalSensorConfigurationRegister, _options.SPDConfigurationRetries, out var configuration))
            {
                result.ThermalSensorConfigurationRegister = configuration;
            }

            if (TryReadWord(location, ThermalSensorHighLimitRegister, _options.SPDConfigurationRetries, out var highLimit))
            {
                result.ThermalSensorHighLimitCelsius = SPDTemperatureConverter.ConvertTemperature(StripTemperatureStatusBits(highLimit));
            }

            if (TryReadWord(location, ThermalSensorLowLimitRegister, _options.SPDConfigurationRetries, out var lowLimit))
            {
                result.ThermalSensorLowLimitCelsius = SPDTemperatureConverter.ConvertTemperature(StripTemperatureStatusBits(lowLimit));
            }

            if (TryReadWord(location, ThermalSensorCriticalLimitRegister, _options.SPDConfigurationRetries, out var criticalLimit))
            {
                result.ThermalSensorCriticalLimitCelsius = SPDTemperatureConverter.ConvertTemperature(StripTemperatureStatusBits(criticalLimit));
            }

            if (TryReadWord(location, ThermalSensorManufacturerRegister, _options.SPDConfigurationRetries, out var manufacturerID))
            {
                result.ThermalSensorManufacturerID = manufacturerID;
            }

            if (TryReadWord(location, ThermalSensorDeviceIDRegister, _options.SPDConfigurationRetries, out var deviceID))
            {
                result.ThermalSensorDeviceID = deviceID;
            }

            return result;
        }

        /// <summary>
        /// Reads volatile data from the underlying device or platform.
        /// </summary>
        /// <param name="location">The location used by the operation.</param>
        /// <returns>The volatile data value read from the underlying device or platform.</returns>
        public MemoryVolatileData ReadVolatileData(MemoryModuleLocation location)
        {
            // Read volatile SPD pages separately from identity data because thermal and status registers can change between polls.
            var result = new MemoryVolatileData
            {
                HasThermalSensor     = location?.HasThermalSensor ?? false,
                ThermalSensorEnabled = location?.ThermalSensorEnabled,
                TemperatureSource    = _temperatureSource,
            };

            if (location?.ThermalSensorAddress == null
             || location.HasThermalSensor == false
             || location.ThermalSensorEnabled == false)
            {
                return result;
            }

            if (location.HasThermalSensor != true)
            {
                var probeData = ProbeThermalSensor(location);

                if (probeData.HasThermalSensor != true)
                {
                    return probeData;
                }

                return MemoryVolatileDataMerger.MergeProbeAndRefresh(
                    probeData,
                    ReadVolatileData(location.WithThermalSensorProbe(probeData)));
            }

            result.HasThermalSensor     = true;
            result.ThermalSensorEnabled = true;

            if (TryReadWord(location, TSODTemperatureRegister, _options.SPDThermalSensorRetries, out var raw))
            {
                raw                       = StripTemperatureStatusBits(raw);
                result.RawTemperature     = raw;
                result.TemperatureCelsius = SPDTemperatureConverter.ConvertTemperature(raw);
                result.TimestampUtc       = DateTime.UtcNow;
            }

            return result;
        }

        #endregion

        #region Private

        /// <summary>
        /// Removes thermal status flags from the register according to the memory generation.
        /// </summary>
        /// <param name="rawTemperature">The original thermal sensor register value.</param>
        /// <returns>The temperature bits without status flags.</returns>
        private ushort StripTemperatureStatusBits(ushort rawTemperature)
        {
            return _memoryType == MemoryType.DDR3
                 ? SPDTemperatureConverter.StripDDR3StatusBits(rawTemperature)
                 : SPDTemperatureConverter.StripDDR4StatusBits(rawTemperature);
        }

        /// <summary>
        /// Creates missing thermal sensor data.
        /// </summary>
        /// <returns>A new missing thermal sensor data instance.</returns>
        private MemoryVolatileData CreateMissingThermalSensorData()
        {
            return new MemoryVolatileData
            {
                HasThermalSensor     = false,
                ThermalSensorEnabled = false,
                TemperatureSource    = _temperatureSource,
            };
        }

        /// <summary>
        /// Attempts to read word.
        /// </summary>
        /// <param name="location">The location used by the operation.</param>
        /// <param name="register">The hardware register addressed by the operation.</param>
        /// <param name="retries">The retries used by the operation.</param>
        /// <param name="value">When this method returns, contains the value result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private bool TryReadWord(MemoryModuleLocation location, ushort register, int retries, out ushort value)
        {
            return SMBusReadHelper.TryReadUInt16LittleEndian(
                _access,
                _options,
                location.SMBusControllerIndex,
                location.ThermalSensorAddress.Value,
                register,
                MemorySMBusAccessKind.Default,
                MemorySMBusTransferFlags.WordSwap,
                retries,
                out value);
        }

        #endregion
    }
}
