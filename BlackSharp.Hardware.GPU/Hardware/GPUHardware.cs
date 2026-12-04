// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Converters;
using BlackSharp.Core.Converters.Enums;
using BlackSharp.Core.Numerics;
using BlackSharp.Core.Utilities;
using BlackSharp.Hardware.Abstractions;
using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Abstractions.Interfaces;
using BlackSharp.Hardware.Abstractions.Models;
using BlackSharp.Hardware.Abstractions.Monitoring;
using BlackSharp.Hardware.Abstractions.Units;
using BlackSharp.Hardware.GPU.Detection;
using BlackSharp.Hardware.GPU.FanControl;
using BlackSharp.Hardware.GPU.Interop.Nvidia;
using BlackSharp.Hardware.GPU.Models;
using BlackSharp.Hardware.GPU.Sensors;
using BlackSharp.Hardware.GPU.Sensors.Windows;
using BlackSharp.Hardware.Localization;
using System.Globalization;
using System.Text;

namespace BlackSharp.Hardware.GPU.Hardware
{
    /// <summary>
    /// Provides the GPU hardware implementation used by the hardware monitoring system.
    /// </summary>
    public sealed class GPUHardware :
        IHardware,
        IHardwareRefreshStatus,
        IHardwareReportProvider,
        IFanControlController,
        IFanControlRefreshableHardware
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="GPUHardware"/> class.
        /// </summary>
        /// <param name="identity">The identity used by the operation.</param>
        /// <param name="databaseMatch">The database match used by the operation.</param>
        internal GPUHardware(GPUDeviceIdentity identity, GPUDeviceDatabaseMatch databaseMatch)
            : this(identity, databaseMatch, new WindowsGPUSensorReader(), false, null)
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="GPUHardware"/> class.
        /// </summary>
        /// <param name="identity">The identity used by the operation.</param>
        /// <param name="databaseMatch">The database match used by the operation.</param>
        /// <param name="sensorReader">The sensor reader used by the operation.</param>
        internal GPUHardware(
            GPUDeviceIdentity identity,
            GPUDeviceDatabaseMatch databaseMatch,
            IGPUSensorReader sensorReader)
            : this(identity, databaseMatch, sensorReader, false, null)
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="GPUHardware"/> class.
        /// </summary>
        /// <param name="identity">The identity used by the operation.</param>
        /// <param name="databaseMatch">The database match used by the operation.</param>
        /// <param name="sensorReader">The sensor reader used by the operation.</param>
        /// <param name="enableFanControlWrites">The enable fan control writes used by the operation.</param>
        internal GPUHardware(
            GPUDeviceIdentity identity,
            GPUDeviceDatabaseMatch databaseMatch,
            IGPUSensorReader sensorReader,
            bool enableFanControlWrites)
            : this(identity, databaseMatch, sensorReader, enableFanControlWrites, null)
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="GPUHardware"/> class.
        /// </summary>
        /// <param name="identity">The identity used by the operation.</param>
        /// <param name="databaseMatch">The database match used by the operation.</param>
        /// <param name="sensorReader">The sensor reader used by the operation.</param>
        /// <param name="enableFanControlWrites">The enable fan control writes used by the operation.</param>
        /// <param name="sensorLifecycleOptions">The sensor lifecycle options used by the operation.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="identity"/> is <see langword="null"/>.
        /// </exception>
        internal GPUHardware(
            GPUDeviceIdentity identity,
            GPUDeviceDatabaseMatch databaseMatch,
            IGPUSensorReader sensorReader,
            bool enableFanControlWrites,
            SensorLifecycleOptions sensorLifecycleOptions)
        {
            _identity = identity ?? throw new ArgumentNullException(nameof(identity));

            _databaseMatch = databaseMatch ?? new GPUDeviceDatabaseMatch(null, GPUDeviceDatabaseMatchKind.None);

            _sensorReader = sensorReader ?? throw new ArgumentNullException(nameof(sensorReader));

            _enableFanControlWrites = enableFanControlWrites;

            _sensors = new SensorLifecycleCollection(sensorLifecycleOptions);
            _id      = CreateHardwareID(identity);

            // Create the complete stable sensor surface once. Individual providers then activate only the readings they
            // can supply, while sensor identity remains unchanged across refreshes and provider fallbacks.
            _coreTemperature                   = CreateSensor("CoreTemperature"                  , SensorNameKey.GpuCore          , SensorType.Temperature, HardwareUnits.Celsius);
            _hotSpotTemperature                = CreateSensor("HotSpotTemperature"               , SensorNameKey.GpuHotSpot       , SensorType.Temperature, HardwareUnits.Celsius);
            _memoryTemperature                 = CreateSensor("MemoryTemperature"                , SensorNameKey.GpuMemory        , SensorType.Temperature, HardwareUnits.Celsius);
            _memoryJunctionTemperature         = CreateSensor("MemoryJunctionTemperature"        , SensorNameKey.GpuMemoryJunction, SensorType.Temperature, HardwareUnits.Celsius);
            _socTemperature                    = CreateSensor("SocTemperature"                   , SensorNameKey.GpuSoc           , SensorType.Temperature, HardwareUnits.Celsius);
            _boardTemperature                  = CreateSensor("BoardTemperature"                 , SensorNameKey.GpuBoard         , SensorType.Temperature, HardwareUnits.Celsius);
            _voltageRegulatorTemperature       = CreateSensor("VoltageRegulatorTemperature"      , SensorNameKey.GpuVrm           , SensorType.Temperature, HardwareUnits.Celsius);
            _memoryVoltageRegulatorTemperature = CreateSensor("MemoryVoltageRegulatorTemperature", SensorNameKey.GpuVramVrm       , SensorType.Temperature, HardwareUnits.Celsius);
            _socVoltageRegulatorTemperature    = CreateSensor("SocVoltageRegulatorTemperature"   , SensorNameKey.GpuSocVrm        , SensorType.Temperature, HardwareUnits.Celsius);
            _liquidTemperature                 = CreateSensor("LiquidTemperature"                , SensorNameKey.GpuLiquid        , SensorType.Temperature, HardwareUnits.Celsius);
            _plxTemperature                    = CreateSensor("PlxTemperature"                   , SensorNameKey.GpuPlx           , SensorType.Temperature, HardwareUnits.Celsius);

            _dispIOTemperature       = CreateSensor("DispIOTemperature"      , SensorNameKey.GpuDispIOTemperature, SensorType.Temperature, HardwareUnits.Celsius);
            _thermalDiodeTemperature = CreateSensor("ThermalDiodeTemperature", SensorNameKey.GpuThermalDiode     , SensorType.Temperature, HardwareUnits.Celsius);
            _thermalLimit            = CreateSensor("ThermalLimit"           , SensorNameKey.GpuThermalLimit     , SensorType.Temperature, HardwareUnits.Celsius);

            // Legacy aggregate fan sensors are retained alongside the per-fan controls populated during refresh.
            _fanRpm  = CreateSensor("FanRpm" , SensorNameKey.GpuFan    , SensorType.Fan  , HardwareUnits.RevolutionsPerMinute);
            _fanDuty = CreateSensor("FanDuty", SensorNameKey.GpuFanDuty, SensorType.Level, HardwareUnits.Percent             );

            // Power domains are intentionally separate because vendors expose different subsets of package, board,
            // core, and SoC telemetry.
            _packagePower = CreateSensor("PackagePower", SensorNameKey.GpuPackage, SensorType.Power, HardwareUnits.Watts);
            _boardPower   = CreateSensor("BoardPower"  , SensorNameKey.GpuBoard  , SensorType.Power, HardwareUnits.Watts);
            _corePower    = CreateSensor("CorePower"   , SensorNameKey.GpuCore   , SensorType.Power, HardwareUnits.Watts);
            _socPower     = CreateSensor("SocPower"    , SensorNameKey.GpuSoc    , SensorType.Power, HardwareUnits.Watts);

            _powerLimit        = CreateSensor("PowerLimit"       , SensorNameKey.GpuPowerLimit       , SensorType.Power, HardwareUnits.Watts);
            _defaultPowerLimit = CreateSensor("DefaultPowerLimit", SensorNameKey.GpuPowerLimitDefault, SensorType.Power, HardwareUnits.Watts);
            _maximumPowerLimit = CreateSensor("MaximumPowerLimit", SensorNameKey.GpuPowerLimitMaximum, SensorType.Power, HardwareUnits.Watts);

            _powerRailSensors = new GPUPowerRailSensors(ID);

            // Requested clocks and independently measured clocks are not interchangeable, so both groups receive stable
            // sensor identities even when a provider exposes only one of them.
            _coreClock   = CreateSensor("CoreClock"  , SensorNameKey.GpuCore  , SensorType.Clock, HardwareUnits.Hertz);
            _memoryClock = CreateSensor("MemoryClock", SensorNameKey.GpuMemory, SensorType.Clock, HardwareUnits.Hertz);
            _shaderClock = CreateSensor("ShaderClock", SensorNameKey.GpuShader, SensorType.Clock, HardwareUnits.Hertz);
            _videoClock  = CreateSensor("VideoClock" , SensorNameKey.GpuVideo , SensorType.Clock, HardwareUnits.Hertz);
            _socClock    = CreateSensor("SocClock"   , SensorNameKey.GpuSoc   , SensorType.Clock, HardwareUnits.Hertz);

            _measuredCoreClock     = CreateSensor("MeasuredCoreClock"    , SensorNameKey.GpuMeasuredCoreClock    , SensorType.Clock, HardwareUnits.Hertz);
            _measuredMemoryClock   = CreateSensor("MeasuredMemoryClock"  , SensorNameKey.GpuMeasuredMemoryClock  , SensorType.Clock, HardwareUnits.Hertz);
            _measuredCrossbarClock = CreateSensor("MeasuredCrossbarClock", SensorNameKey.GpuMeasuredCrossbarClock, SensorType.Clock, HardwareUnits.Hertz);

            // Voltage, utilization, and memory counters follow the same lifecycle collection so values can disappear
            // cleanly when the active provider changes or a driver temporarily stops reporting them.
            _coreVID       = CreateSensor("CoreVID"      , SensorNameKey.GpuCoreVID, SensorType.Voltage, HardwareUnits.Volts);
            _coreVoltage   = CreateSensor("CoreVoltage"  , SensorNameKey.GpuCore   , SensorType.Voltage, HardwareUnits.Volts);
            _memoryVoltage = CreateSensor("MemoryVoltage", SensorNameKey.GpuMemory , SensorType.Voltage, HardwareUnits.Volts);
            _socVoltage    = CreateSensor("SocVoltage"   , SensorNameKey.GpuSoc    , SensorType.Voltage, HardwareUnits.Volts);

            _coreLoad        = CreateSensor("CoreLoad"       , SensorNameKey.GpuCoreLoad    , SensorType.Load, HardwareUnits.Percent);
            _memoryLoad      = CreateSensor("MemoryLoad"     , SensorNameKey.GpuMemoryLoad  , SensorType.Load, HardwareUnits.Percent);
            _threeDLoad      = CreateSensor("ThreeDLoad"     , SensorNameKey.Gpu3DLoad      , SensorType.Load, HardwareUnits.Percent);
            _computeLoad     = CreateSensor("ComputeLoad"    , SensorNameKey.GpuComputeLoad , SensorType.Load, HardwareUnits.Percent);
            _copyLoad        = CreateSensor("CopyLoad"       , SensorNameKey.GpuCopyLoad    , SensorType.Load, HardwareUnits.Percent);
            _videoDecodeLoad = CreateSensor("VideoDecodeLoad", SensorNameKey.VideoDecodeLoad, SensorType.Load, HardwareUnits.Percent);
            _videoEncodeLoad = CreateSensor("VideoEncodeLoad", SensorNameKey.VideoEncodeLoad, SensorType.Load, HardwareUnits.Percent);

            _gtLoad    = CreateSensor("GTLoad"   , SensorNameKey.GpuGTUsage        , SensorType.Load, HardwareUnits.Percent);
            _mediaLoad = CreateSensor("MediaLoad", SensorNameKey.GpuMediaEngineLoad, SensorType.Load, HardwareUnits.Percent);

            _dedicatedMemoryUsed = CreateSensor("DedicatedMemoryUsed", SensorNameKey.DedicatedMemoryUsed, SensorType.Data, HardwareUnits.Bytes);
            _sharedMemoryUsed    = CreateSensor("SharedMemoryUsed"   , SensorNameKey.SharedMemoryUsed   , SensorType.Data, HardwareUnits.Bytes);

            _memoryReadBandwidth  = CreateSensor("MemoryReadBandwidth" , SensorNameKey.GpuMemoryRead     , SensorType.Throughput, HardwareUnits.BytesPerSecond);
            _memoryWriteBandwidth = CreateSensor("MemoryWriteBandwidth", SensorNameKey.GpuMemoryWrite    , SensorType.Throughput, HardwareUnits.BytesPerSecond);
            _memoryBandwidth      = CreateSensor("MemoryBandwidth"     , SensorNameKey.GpuMemoryBandwidth, SensorType.Throughput, HardwareUnits.BytesPerSecond);

            _pciRxThroughput  = CreateSensor("PciRxThroughput" , SensorNameKey.PcieRx           , SensorType.Throughput, HardwareUnits.BytesPerSecond);
            _pciTxThroughput  = CreateSensor("PciTxThroughput" , SensorNameKey.PcieTx           , SensorType.Throughput, HardwareUnits.BytesPerSecond);
            _pciLinkBandwidth = CreateSensor("PciLinkBandwidth", SensorNameKey.PcieLinkBandwidth, SensorType.Throughput, HardwareUnits.BytesPerSecond);
            _pciLinkWidth     = CreateSensor("PciLinkWidth"    , SensorNameKey.PcieLinkWidth    , SensorType.Data      , HardwareTextTranslation.GetText(HardwareTextKey.LaneUnit));
            _pciLinkStatus    = CreateSensor("PciLinkStatus"   , SensorNameKey.PcieLinkStatus   , SensorType.Other     , string.Empty                    );

            // Optional board-management telemetry is modelled separately from the GPU die sensors because it may be
            // sourced from an auxiliary controller rather than the display driver.
            _powerSupplyTemperature   = CreateSensor("PowerSupplyTemperature"  , SensorNameKey.GpuPsu             , SensorType.Temperature, HardwareUnits.Celsius);
            _powerSupplyCurrent       = CreateSensor("PowerSupplyCurrent"      , SensorNameKey.GpuPsu             , SensorType.Current    , HardwareUnits.Amperes);
            _powerSupplyFanFault      = CreateSensor("PowerSupplyFanFault"     , SensorNameKey.GpuPsuFanFault     , SensorType.Other      , string.Empty         );
            _powerSupplyVoltageStatus = CreateSensor("PowerSupplyVoltageStatus", SensorNameKey.GpuPsuVoltageStatus, SensorType.Other      , string.Empty         );

            _powerConnectorTotalPower = CreateSensor("PowerConnectorTotalPower", SensorNameKey.Gpu12VHPWRConnectorTotalPower, SensorType.Power, HardwareUnits.Watts);
            _deviceResetReasons       = CreateSensor("DeviceResetReasons"      , SensorNameKey.GpuResetReasons              , SensorType.Other, string.Empty       );
            _deviceRepairStatus       = CreateSensor("DeviceRepairStatus"      , SensorNameKey.GpuRepairStatus              , SensorType.Other, string.Empty       );

            // Populate initial values before exposing fan controls so control discovery can use the current provider and
            // device state established by the first sensor refresh.
            Refresh();

            RefreshFanControls();
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the number of hertz in one megahertz.
        /// </summary>
        private const double HertzPerMegahertz = 1_000_000.0;

        /// <summary>
        /// Stores the compute load state associated with this instance.
        /// </summary>
        private readonly GPUSensor                     _computeLoad;

        /// <summary>
        /// Stores the copy load state associated with this instance.
        /// </summary>
        private readonly GPUSensor                     _copyLoad;

        /// <summary>
        /// Holds the load sensor for GT slice activity.
        /// </summary>
        private readonly GPUSensor                     _gtLoad;

        /// <summary>
        /// Stores the GPU media engine utilization sensor.
        /// </summary>
        private readonly GPUSensor                     _mediaLoad;

        /// <summary>
        /// Synchronizes access to state shared by concurrent operations.
        /// </summary>
        private readonly GPUSensor                     _coreClock;

        /// <summary>
        /// Stores the core power state associated with this instance.
        /// </summary>
        private readonly GPUSensor                     _corePower;

        /// <summary>
        /// Stores the core temperature state associated with this instance.
        /// </summary>
        private readonly GPUSensor                     _coreTemperature;

        /// <summary>
        /// Holds the sensor for the GPU core's requested voltage.
        /// </summary>
        private readonly GPUSensor                     _coreVID;

        /// <summary>
        /// Stores the core voltage state associated with this instance.
        /// </summary>
        private readonly GPUSensor                     _coreVoltage;

        /// <summary>
        /// Stores the database match state associated with this instance.
        /// </summary>
        private readonly GPUDeviceDatabaseMatch        _databaseMatch;

        /// <summary>
        /// Stores the dedicated memory used state associated with this instance.
        /// </summary>
        private readonly GPUSensor                     _dedicatedMemoryUsed;

        /// <summary>
        /// Stores the enable fan control writes state associated with this instance.
        /// </summary>
        private readonly bool                          _enableFanControlWrites;

        /// <summary>
        /// Stores the fan duty state associated with this instance.
        /// </summary>
        private readonly GPUSensor                     _fanDuty;

        private readonly List<GPUFanControlChannel>    _fanControls                     = new();

        /// <summary>
        /// Stores the fan control state restorer used by this instance.
        /// </summary>
        private readonly FanControlStateRestorer       _fanControlStateRestorer          = new();

        /// <summary>
        /// Stores the known additional fan duty sensors entries used by this component.
        /// </summary>
        private readonly SortedDictionary<int, GPUSensor> _additionalFanDutySensors     = new();

        /// <summary>
        /// Stores the known additional fan RPM sensors entries used by this component.
        /// </summary>
        private readonly SortedDictionary<int, GPUSensor> _additionalFanRpmSensors      = new();

        /// <summary>
        /// Stores the fan RPM state associated with this instance.
        /// </summary>
        private readonly GPUSensor                     _fanRpm;

        /// <summary>
        /// Stores the hot spot temperature state associated with this instance.
        /// </summary>
        private readonly GPUSensor                     _hotSpotTemperature;

        /// <summary>
        /// Stores the known hot spot temperature sensors entries used by this component.
        /// </summary>
        private readonly SortedDictionary<int, GPUSensor> _hotSpotTemperatureSensors    = new();

        private readonly string                        _id;

        /// <summary>
        /// Stores the identity state associated with this instance.
        /// </summary>
        private readonly GPUDeviceIdentity             _identity;

        /// <summary>
        /// Synchronizes access to state shared by concurrent operations.
        /// </summary>
        private readonly GPUSensor                     _memoryClock;

        /// <summary>
        /// Stores the memory bandwidth state associated with this instance.
        /// </summary>
        private readonly GPUSensor                     _memoryBandwidth;

        /// <summary>
        /// Stores the memory load state associated with this instance.
        /// </summary>
        private readonly GPUSensor                     _memoryLoad;

        /// <summary>
        /// Stores the memory read bandwidth state associated with this instance.
        /// </summary>
        private readonly GPUSensor                     _memoryReadBandwidth;

        /// <summary>
        /// Stores the memory temperature state associated with this instance.
        /// </summary>
        private readonly GPUSensor                     _memoryTemperature;

        /// <summary>
        /// Stores the memory junction temperature reported by the GPU driver.
        /// </summary>
        private readonly GPUSensor                     _memoryJunctionTemperature;

        /// <summary>
        /// Stores the known memory temperature sensors entries used by this component.
        /// </summary>
        private readonly SortedDictionary<string, GPUSensor> _memoryTemperatureSensors = new(StringComparer.Ordinal);

        /// <summary>
        /// Stores the memory voltage state associated with this instance.
        /// </summary>
        private readonly GPUSensor                     _memoryVoltage;

        /// <summary>
        /// Stores the memory voltage regulator temperature state associated with this instance.
        /// </summary>
        private readonly GPUSensor                     _memoryVoltageRegulatorTemperature;

        /// <summary>
        /// Stores the package power state associated with this instance.
        /// </summary>
        private readonly GPUSensor                     _packagePower;

        /// <summary>
        /// Holds the active GPU power-limit sensor.
        /// </summary>
        private readonly GPUSensor                     _powerLimit;

        /// <summary>
        /// Holds the default GPU power-limit sensor.
        /// </summary>
        private readonly GPUSensor                     _defaultPowerLimit;

        /// <summary>
        /// Holds the maximum configurable GPU power-limit sensor.
        /// </summary>
        private readonly GPUSensor                     _maximumPowerLimit;

        /// <summary>
        /// Holds the voltage, current and power sensors for reported electrical rails.
        /// </summary>
        private readonly GPUPowerRailSensors _powerRailSensors;

        /// <summary>
        /// Stores additional NVIDIA power-policy sensors by native domain.
        /// </summary>
        private readonly SortedDictionary<int, GPUSensor> _powerPolicySensors = new();

        /// <summary>
        /// Stores the PCI link bandwidth state associated with this instance.
        /// </summary>
        private readonly GPUSensor                     _pciLinkBandwidth;

        /// <summary>
        /// Stores the PCI link status state associated with this instance.
        /// </summary>
        private readonly GPUSensor                     _pciLinkStatus;

        /// <summary>
        /// Stores the PCI link width state associated with this instance.
        /// </summary>
        private readonly GPUSensor                     _pciLinkWidth;

        /// <summary>
        /// Stores the PCI rx throughput state associated with this instance.
        /// </summary>
        private readonly GPUSensor                     _pciRxThroughput;

        /// <summary>
        /// Stores the PCI tx throughput state associated with this instance.
        /// </summary>
        private readonly GPUSensor                     _pciTxThroughput;

        /// <summary>
        /// Stores the sensor reader state associated with this instance.
        /// </summary>
        private readonly IGPUSensorReader              _sensorReader;

        /// <summary>
        /// Stores sensor candidates and is reused between refreshes.
        /// </summary>
        private readonly List<ISensor>                 _sensorCandidates = new();

        /// <summary>
        /// Stores the preferred name state associated with this instance.
        /// </summary>
        private string                                 _preferredName                   = string.Empty;

        /// <summary>
        /// Stores the sensors state associated with this instance.
        /// </summary>
        private readonly SensorLifecycleCollection     _sensors;

        /// <summary>
        /// Stores the board power state associated with this instance.
        /// </summary>
        private readonly GPUSensor                     _boardPower;

        /// <summary>
        /// Stores the board temperature state associated with this instance.
        /// </summary>
        private readonly GPUSensor                     _boardTemperature;

        /// <summary>
        /// Stores the device repair status state associated with this instance.
        /// </summary>
        private readonly GPUSensor                     _deviceRepairStatus;

        /// <summary>
        /// Stores the device reset reasons state associated with this instance.
        /// </summary>
        private readonly GPUSensor                     _deviceResetReasons;

        /// <summary>
        /// Stores the liquid temperature state associated with this instance.
        /// </summary>
        private readonly GPUSensor                     _liquidTemperature;

        /// <summary>
        /// Synchronizes access to state shared by concurrent operations.
        /// </summary>
        private readonly GPUSensor                     _shaderClock;

        /// <summary>
        /// Stores the shared memory used state associated with this instance.
        /// </summary>
        private readonly GPUSensor                     _sharedMemoryUsed;

        /// <summary>
        /// Synchronizes access to state shared by concurrent operations.
        /// </summary>
        private readonly GPUSensor                     _socClock;

        /// <summary>
        /// Stores the soc power state associated with this instance.
        /// </summary>
        private readonly GPUSensor                     _socPower;

        /// <summary>
        /// Stores the soc temperature state associated with this instance.
        /// </summary>
        private readonly GPUSensor                     _socTemperature;

        /// <summary>
        /// Stores the soc voltage state associated with this instance.
        /// </summary>
        private readonly GPUSensor                     _socVoltage;

        /// <summary>
        /// Stores the soc voltage regulator temperature state associated with this instance.
        /// </summary>
        private readonly GPUSensor                     _socVoltageRegulatorTemperature;

        /// <summary>
        /// Stores the core load state associated with this instance.
        /// </summary>
        private readonly GPUSensor                     _coreLoad;

        /// <summary>
        /// Stores the plx temperature state associated with this instance.
        /// </summary>
        private readonly GPUSensor                     _plxTemperature;

        /// <summary>
        /// Holds the display I/O thermal sensor for the GPU.
        /// </summary>
        private readonly GPUSensor                     _dispIOTemperature;

        /// <summary>
        /// Holds the thermal diode sensor for the GPU.
        /// </summary>
        private readonly GPUSensor                     _thermalDiodeTemperature;

        /// <summary>
        /// Stores the sensor for the configured GPU thermal policy target.
        /// </summary>
        private readonly GPUSensor                     _thermalLimit;

        /// <summary>
        /// Stores the power supply current state associated with this instance.
        /// </summary>
        private readonly GPUSensor                     _powerSupplyCurrent;

        /// <summary>
        /// Stores the power supply fan fault state associated with this instance.
        /// </summary>
        private readonly GPUSensor                     _powerSupplyFanFault;

        /// <summary>
        /// Stores the power supply temperature state associated with this instance.
        /// </summary>
        private readonly GPUSensor                     _powerSupplyTemperature;

        /// <summary>
        /// Stores the power supply voltage status state associated with this instance.
        /// </summary>
        private readonly GPUSensor                     _powerSupplyVoltageStatus;

        /// <summary>
        /// Stores the known power connector pin current sensors entries used by this component.
        /// </summary>
        private readonly SortedDictionary<int, GPUSensor> _powerConnectorPinCurrentSensors = new();

        /// <summary>
        /// Stores the known power connector pin power sensors entries used by this component.
        /// </summary>
        private readonly SortedDictionary<int, GPUSensor> _powerConnectorPinPowerSensors = new();

        /// <summary>
        /// Stores the known power connector pin voltage sensors entries used by this component.
        /// </summary>
        private readonly SortedDictionary<int, GPUSensor> _powerConnectorPinVoltageSensors = new();

        /// <summary>
        /// Stores the power connector total power state associated with this instance.
        /// </summary>
        private readonly GPUSensor                     _powerConnectorTotalPower;

        /// <summary>
        /// Stores the three D load state associated with this instance.
        /// </summary>
        private readonly GPUSensor                     _threeDLoad;

        /// <summary>
        /// Stores the video decode load state associated with this instance.
        /// </summary>
        private readonly GPUSensor                     _videoDecodeLoad;

        /// <summary>
        /// Synchronizes access to state shared by concurrent operations.
        /// </summary>
        private readonly GPUSensor                     _videoClock;

        /// <summary>
        /// Stores the video encode load state associated with this instance.
        /// </summary>
        private readonly GPUSensor                     _videoEncodeLoad;

        /// <summary>
        /// Stores the voltage regulator temperature state associated with this instance.
        /// </summary>
        private readonly GPUSensor                     _voltageRegulatorTemperature;

        /// <summary>
        /// Stores the memory write bandwidth state associated with this instance.
        /// </summary>
        private readonly GPUSensor                     _memoryWriteBandwidth;

        /// <summary>
        /// Synchronizes access to state shared by concurrent operations.
        /// </summary>
        private readonly GPUSensor                     _measuredCoreClock;

        /// <summary>
        /// Synchronizes access to state shared by concurrent operations.
        /// </summary>
        private readonly GPUSensor                     _measuredCrossbarClock;

        /// <summary>
        /// Synchronizes access to state shared by concurrent operations.
        /// </summary>
        private readonly GPUSensor                     _measuredMemoryClock;

        /// <summary>
        /// Stores the disposed state associated with this instance.
        /// </summary>
        private bool                                   _disposed;

        #endregion

        #region Properties

        /// <inheritdoc/>
        public IReadOnlyList<IControl> Controls => _fanControls;

        /// <inheritdoc/>
        public HardwareType HardwareType => HardwareType.GPU;

        /// <inheritdoc/>
        public string ID => _id;

        /// <inheritdoc/>
        public IReadOnlyList<IHardwareInformation> Information => Array.Empty<IHardwareInformation>();

        /// <inheritdoc/>
        public bool LastRefreshSucceeded { get; private set; }

        /// <summary>
        /// Gets or sets the last refresh utc.
        /// </summary>
        public DateTime? LastRefreshUtc { get; private set; }

        /// <inheritdoc/>
        public string Manufacturer => GPUValueDecoder.GetVendorName(_identity.VendorID);

        /// <inheritdoc/>
        public string Model => GetModelName(_identity, _preferredName);

        /// <inheritdoc/>
        public string Name => Model;

        /// <inheritdoc/>
        public string SerialNumber => string.Empty;

        /// <inheritdoc/>
        public IReadOnlyList<ISensor> Sensors => _sensors.Sensors;

        /// <inheritdoc/>
        public IReadOnlyList<IHardware> SubHardware => Array.Empty<IHardware>();

        #endregion

        #region Public

        /// <summary>
        /// Prepares vendor-backed sensor readers for a serialized hardware rediscovery pass.
        /// </summary>
        internal void PrepareForRediscovery()
        {
            if (!_disposed
             && _sensorReader is IGPUVendorApiRecovery recovery)
            {
                recovery.PrepareForRediscovery();
            }
        }

        /// <inheritdoc/>
        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _fanControlStateRestorer.TryRestore(this, Controls);

            // Stop further refreshes before releasing the platform reader. Some readers own native library
            // sessions whose handles become invalid as soon as Dispose returns.
            _disposed = true;

            if (_sensorReader is IDisposable disposable)
            {
                disposable.Dispose();
            }
        }

        /// <inheritdoc/>
        public string GetReport()
        {
            var builder = new StringBuilder();

            // Keep the identity section usable even when live telemetry is unavailable. Reports are often
            // collected precisely because a vendor sensor API could not be initialized.
            builder.Append("Name: ").AppendLine(Name);
            builder.Append("Manufacturer: ").AppendLine(Manufacturer);
            builder.Append("PCI Device: ").Append(StringUtilities.FormatHex(_identity.VendorID)).Append(':').AppendLine(StringUtilities.FormatHex(_identity.DeviceID));

            if (_identity.PciAddress != null)
            {
                builder.Append("PCI Address: ").AppendLine(_identity.PciAddress.ToString());
            }

            if (_identity.RegistryData.MemorySizeBytes.HasValue)
            {
                builder.Append("Memory Capacity: ").AppendLine(GPUValueDecoder.FormatMemorySize(_identity.RegistryData.MemorySizeBytes.Value));
            }

            builder.Append("Adapter Match: ").AppendLine(_databaseMatch.MatchKind.ToString());

            if (_databaseMatch.Entry != null)
            {
                // Database metadata describes the selected provider implementation, not a fresh hardware read.
                builder.Append("Adapter Class: "      ).AppendLine(StringUtilities.FormatHex(_databaseMatch.Entry.DeviceClass));
                builder.Append("Adapter Family Code: ").AppendLine(StringUtilities.FormatHex(_databaseMatch.Entry.DeviceFamilyCode));
                builder.Append("Provider Family: "    ).AppendLine(FormatProviderFamily(_databaseMatch.Entry.ProviderFamily));
            }

            return builder.ToString();
        }

        /// <inheritdoc/>
        public void Refresh()
        {
            if (_disposed)
            {
                return;
            }

            GPULiveSensorSnapshot snapshot;
            bool readSucceeded;

            try
            {
                snapshot = _sensorReader.Read(_identity.Index) ?? new GPULiveSensorSnapshot();
                readSucceeded = true;
            }
            catch
            {
                snapshot = new GPULiveSensorSnapshot();
                readSucceeded = false;
            }

            ApplySnapshot(snapshot);

            LastRefreshSucceeded = readSucceeded;
            LastRefreshUtc       = DateTime.UtcNow;

            SynchronizeSensors(snapshot);
        }

        /// <inheritdoc/>
        public void RefreshFanControls()
        {
            if (_disposed)
            {
                return;
            }

            try
            {
                if (_sensorReader is not IGPUFanControlSource fanControlSource)
                {
                    _fanControls.Clear();

                    return;
                }

                var controls = fanControlSource.GetFanControls(ID, GetFanSensorID, _enableFanControlWrites) ?? Array.Empty<GPUFanControlChannel>();

                _fanControls.Clear();

                _fanControls.AddRange(controls.Where(control => control != null));
            }
            catch
            {
            }
        }

        #endregion

        #region Internal

        /// <summary>
        /// Creates hardware ID.
        /// </summary>
        /// <param name="identity">The identity used by the operation.</param>
        /// <returns>A new hardware ID instance.</returns>
        internal static string CreateHardwareID(GPUDeviceIdentity identity)
        {
            var address          = identity.PciAddress != null
                ? identity.PciAddress.ToString()
                : HardwareIDUtilities.SanitizeSegment(identity.DeviceInstanceID);

            var deviceIdentifier = "VEN_" + identity.VendorID.ToString("X4", CultureInfo.InvariantCulture) + "&DEV_" + identity.DeviceID.ToString("X4", CultureInfo.InvariantCulture);

            return HardwareIDUtilities.CombineSegments(
                HardwareIDSegments.GPU,
                identity.Index.ToString(CultureInfo.InvariantCulture),
                deviceIdentifier,
                HardwareIDUtilities.SanitizeSegment(address));
        }

        #endregion

        #region Private

        /// <summary>
        /// Applies snapshot.
        /// </summary>
        /// <param name="snapshot">The snapshot used by the operation.</param>
        private void ApplySnapshot(GPULiveSensorSnapshot snapshot)
        {
            // Normalize sparse vendor fan indices before using index zero as the primary fan channel.
            snapshot.NormalizeFanSlots();

            // Dynamic sensors remain registered between refreshes so their IDs stay stable. Clear only their
            // values here; channels reported by the new snapshot will be populated again below.
            ClearAdditionalFanSensors();

            if (!snapshot.HotSpotTemperatureSampleSkipped)
            {
                ClearHotSpotTemperatureSensors();
            }

            if (!snapshot.MemoryTemperatureSampleSkipped)
            {
                ClearMemoryTemperatureSensors();
            }

            ClearPowerConnectorPinSensors();

            _preferredName = SelectMoreCompleteModelName(_preferredName, snapshot.DeviceName);

            // Temperatures are grouped by physical origin. Vendor-specific arrays are projected into dynamic
            // sensors while the common values keep their stable cross-vendor sensor IDs.
            _coreTemperature   .Value = snapshot.CoreTemperature;
            _hotSpotTemperature.Value = snapshot.HotSpotTemperatureSensors.Max() ?? snapshot.HotSpotTemperature
                ?? (snapshot.HotSpotTemperatureSampleSkipped ? _hotSpotTemperatureSensors.Values.Max(sensor => sensor.Value) : null);

            ApplyHotSpotTemperatureSensors(snapshot);

            ApplyMemoryTemperatureSensors(snapshot);

            // Keep the common aggregate aligned with the hottest individual probe on every platform.
            _memoryTemperature        .Value = snapshot.MemoryTemperatureSensors.Max(sensor => sensor?.Temperature) ?? snapshot.MemoryTemperature
                ?? (snapshot.MemoryTemperatureSampleSkipped ? _memoryTemperatureSensors.Values.Max(sensor => sensor.Value) : null);
            _memoryJunctionTemperature.Value = snapshot.MemoryJunctionTemperature;

            _socTemperature                   .Value = snapshot.SocTemperature;
            _boardTemperature                 .Value = snapshot.BoardTemperature;
            _voltageRegulatorTemperature      .Value = snapshot.VoltageRegulatorTemperature;
            _memoryVoltageRegulatorTemperature.Value = snapshot.MemoryVoltageRegulatorTemperature;
            _socVoltageRegulatorTemperature   .Value = snapshot.SocVoltageRegulatorTemperature;
            _liquidTemperature                .Value = snapshot.LiquidTemperature;
            _plxTemperature                   .Value = snapshot.PlxTemperature;
            _dispIOTemperature                .Value = snapshot.DispIOTemperature;
            _thermalDiodeTemperature          .Value = snapshot.ThermalDiodeTemperature;
            _thermalLimit                     .Value = snapshot.ThermalLimit;

            _fanRpm .Value = snapshot.FanRpm;
            _fanDuty.Value = snapshot.FanDuty;

            // Fan zero uses the fixed sensors above; only additional channels need to be created on demand.
            ApplyAdditionalFanSensors(snapshot);

            // Power, clocks and voltages are assigned as one snapshot so SynchronizeSensors observes a coherent
            // set of nullable values from the same vendor API call.
            _packagePower     .Value = snapshot.PackagePower;
            _boardPower       .Value = snapshot.BoardPower;
            _corePower        .Value = snapshot.CorePower;
            _socPower         .Value = snapshot.SocPower;
            _powerLimit       .Value = snapshot.PowerLimit;
            _defaultPowerLimit.Value = snapshot.DefaultPowerLimit;
            _maximumPowerLimit.Value = snapshot.MaximumPowerLimit;

            _powerRailSensors.Apply(snapshot.PowerRails);

            ApplyPowerPolicySensors(snapshot);

            // Convert the reader's clock values from megahertz to hertz.
            _coreClock  .Value = snapshot.CoreClock   * HertzPerMegahertz;
            _memoryClock.Value = snapshot.MemoryClock * HertzPerMegahertz;
            _shaderClock.Value = snapshot.ShaderClock * HertzPerMegahertz;
            _videoClock .Value = snapshot.VideoClock  * HertzPerMegahertz;
            _socClock   .Value = snapshot.SocClock    * HertzPerMegahertz;

            _measuredCoreClock    .Value = snapshot.MeasuredCoreClock     * HertzPerMegahertz;
            _measuredMemoryClock  .Value = snapshot.MeasuredMemoryClock   * HertzPerMegahertz;
            _measuredCrossbarClock.Value = snapshot.MeasuredCrossbarClock * HertzPerMegahertz;

            _coreVID      .Value = snapshot.CoreVID;
            _coreVoltage  .Value = snapshot.CoreVoltage;
            _memoryVoltage.Value = snapshot.MemoryVoltage;
            _socVoltage   .Value = snapshot.SocVoltage;

            _coreLoad       .Value = snapshot.CoreLoad;
            _memoryLoad     .Value = snapshot.MemoryLoad;
            _threeDLoad     .Value = snapshot.ThreeDLoad;
            _computeLoad    .Value = snapshot.ComputeLoad;
            _copyLoad       .Value = snapshot.CopyLoad;
            _videoDecodeLoad.Value = snapshot.VideoDecodeLoad;
            _videoEncodeLoad.Value = snapshot.VideoEncodeLoad;
            _gtLoad         .Value = snapshot.GTLoad;
            _mediaLoad      .Value = snapshot.MediaLoad;

            double bytesPerMegabyte = (double)DataUnitConverter.ToByte(1m, DataUnit.MegaByte);

            // Convert memory amounts to bytes and bandwidth readings to bytes per second.
            _dedicatedMemoryUsed.Value = snapshot.DedicatedMemoryUsedMB * bytesPerMegabyte;
            _sharedMemoryUsed   .Value = snapshot.SharedMemoryUsedMB    * bytesPerMegabyte;

            _memoryReadBandwidth .Value = snapshot.MemoryReadBandwidthMBPerSecond  * bytesPerMegabyte;
            _memoryWriteBandwidth.Value = snapshot.MemoryWriteBandwidthMBPerSecond * bytesPerMegabyte;
            _memoryBandwidth     .Value = snapshot.MemoryBandwidthMBPerSecond      * bytesPerMegabyte;

            _pciRxThroughput .Value = snapshot.PciRxThroughputMBPerSecond  * bytesPerMegabyte;
            _pciTxThroughput .Value = snapshot.PciTxThroughputMBPerSecond  * bytesPerMegabyte;
            _pciLinkBandwidth.Value = snapshot.PciLinkBandwidthMBPerSecond * bytesPerMegabyte;
            _pciLinkWidth    .Value = snapshot.PciLinkWidth;
            _pciLinkStatus   .Value = snapshot.PciLinkStatus;

            _powerSupplyTemperature  .Value = snapshot.PowerSupplyTemperature;
            _powerSupplyCurrent      .Value = snapshot.PowerSupplyCurrent;
            _powerSupplyFanFault     .Value = snapshot.PowerSupplyFanFault;
            _powerSupplyVoltageStatus.Value = snapshot.PowerSupplyVoltageStatus;

            ApplyPowerConnectorPinSensors(snapshot);

            _powerConnectorTotalPower.Value = snapshot.PowerConnectorTotalPower;

            _deviceResetReasons.Value = snapshot.DeviceResetReasons;
            _deviceRepairStatus.Value = snapshot.DeviceRepairStatus;
        }

        /// <summary>
        /// Applies additional fan sensors.
        /// </summary>
        /// <param name="snapshot">The snapshot used by the operation.</param>
        private void ApplyAdditionalFanSensors(GPULiveSensorSnapshot snapshot)
        {
            // Channel zero is represented by the primary Fan/Fan Duty sensors and must not be duplicated.
            for (int i = 1; i < snapshot.Fans.Count; ++i)
            {
                var fan = snapshot.Fans[i];

                if (fan == null)
                {
                    continue;
                }

                if (fan.Rpm.HasValue)
                {
                    GetAdditionalFanRpmSensor(i).Value = fan.Rpm;
                }

                if (fan.Duty.HasValue)
                {
                    GetAdditionalFanDutySensor(i).Value = fan.Duty;
                }
            }
        }

        /// <summary>
        /// Applies hot spot temperature sensors.
        /// </summary>
        /// <param name="snapshot">The snapshot used by the operation.</param>
        private void ApplyHotSpotTemperatureSensors(GPULiveSensorSnapshot snapshot)
        {
            // Vendors may expose several hotspot probes. Preserve their array index because it forms part of the
            // persistent sensor ID and therefore must not shift when an intermediate value is missing.
            for (int i = 0; i < snapshot.HotSpotTemperatureSensors.Count; ++i)
            {
                var temperature = snapshot.HotSpotTemperatureSensors[i];

                if (temperature.HasValue)
                {
                    GetHotSpotTemperatureSensor(i).Value = temperature;
                }
            }
        }

        /// <summary>
        /// Applies memory temperature sensors.
        /// </summary>
        /// <param name="snapshot">The snapshot used by the operation.</param>
        private void ApplyMemoryTemperatureSensors(GPULiveSensorSnapshot snapshot)
        {
            // Memory probes use the vendor-provided logical ID instead of enumeration order. Some APIs reorder
            // these entries between samples.
            foreach (var memorySensor in snapshot.MemoryTemperatureSensors)
            {
                if (memorySensor == null
                 || !memorySensor.Temperature.HasValue)
                {
                    continue;
                }

                GetMemoryTemperatureSensor(memorySensor).Value = memorySensor.Temperature;
            }
        }

        /// <summary>
        /// Clears additional fan sensors.
        /// </summary>
        private void ClearAdditionalFanSensors()
        {
            foreach (var sensor in _additionalFanRpmSensors.Values)
            {
                sensor.Value = null;
            }

            foreach (var sensor in _additionalFanDutySensors.Values)
            {
                sensor.Value = null;
            }
        }

        /// <summary>
        /// Clears hot spot temperature sensors.
        /// </summary>
        private void ClearHotSpotTemperatureSensors()
        {
            foreach (var sensor in _hotSpotTemperatureSensors.Values)
            {
                sensor.Value = null;
            }
        }

        /// <summary>
        /// Clears memory temperature sensors.
        /// </summary>
        private void ClearMemoryTemperatureSensors()
        {
            foreach (var sensor in _memoryTemperatureSensors.Values)
            {
                sensor.Value = null;
            }
        }

        /// <summary>
        /// Clears power connector pin sensors.
        /// </summary>
        private void ClearPowerConnectorPinSensors()
        {
            foreach (var sensor in _powerConnectorPinVoltageSensors.Values)
            {
                sensor.Value = null;
            }

            foreach (var sensor in _powerConnectorPinCurrentSensors.Values)
            {
                sensor.Value = null;
            }

            foreach (var sensor in _powerConnectorPinPowerSensors.Values)
            {
                sensor.Value = null;
            }
        }

        /// <summary>
        /// Creates sensor.
        /// </summary>
        /// <param name="sensorID">The sensor identifier.</param>
        /// <param name="nameKey">The name key used by the operation.</param>
        /// <param name="sensorType">The sensor type used by the operation.</param>
        /// <param name="unit">The unit used by the operation.</param>
        /// <returns>A new sensor instance.</returns>
        private GPUSensor CreateSensor(string sensorID, SensorNameKey nameKey, SensorType sensorType, string unit)
        {
            return CreateSensor(sensorID, new LocalizedSensorName(nameKey), sensorType, unit);
        }

        /// <summary>
        /// Creates sensor.
        /// </summary>
        /// <param name="sensorID">The sensor identifier.</param>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <param name="sensorType">The sensor type used by the operation.</param>
        /// <param name="unit">The unit used by the operation.</param>
        /// <returns>A new sensor instance.</returns>
        private GPUSensor CreateSensor(string sensorID, LocalizedSensorName name, SensorType sensorType, string unit)
        {
            return new GPUSensor(HardwareIDUtilities.CombineSegments(ID, HardwareIDSegments.Sensor, sensorID), name, sensorType, unit);
        }

        /// <summary>
        /// Retrieves additional fan duty sensor.
        /// </summary>
        /// <param name="channelIndex">The channel index used by the operation.</param>
        /// <returns>The requested additional fan duty sensor.</returns>
        private GPUSensor GetAdditionalFanDutySensor(int channelIndex)
        {
            return GetOrCreateIndexedSensor(
                _additionalFanDutySensors,
                channelIndex,
                () => CreateSensor("Fan" + (channelIndex + 1).ToString(CultureInfo.InvariantCulture) + "Duty", new LocalizedSensorName(SensorNameKey.GpuFanDutyNumber, channelIndex + 1), SensorType.Level, HardwareUnits.Percent));
        }

        /// <summary>
        /// Retrieves additional fan RPM sensor.
        /// </summary>
        /// <param name="channelIndex">The channel index used by the operation.</param>
        /// <returns>The requested additional fan RPM sensor.</returns>
        private GPUSensor GetAdditionalFanRpmSensor(int channelIndex)
        {
            return GetOrCreateIndexedSensor(
                _additionalFanRpmSensors,
                channelIndex,
                () => CreateSensor("Fan" + (channelIndex + 1).ToString(CultureInfo.InvariantCulture) + "Rpm", new LocalizedSensorName(SensorNameKey.GpuFanNumber, channelIndex + 1), SensorType.Fan, HardwareUnits.RevolutionsPerMinute));
        }

        /// <summary>
        /// Retrieves hot spot temperature sensor.
        /// </summary>
        /// <param name="channelIndex">The channel index used by the operation.</param>
        /// <returns>The requested hot spot temperature sensor.</returns>
        private GPUSensor GetHotSpotTemperatureSensor(int channelIndex)
        {
            return GetOrCreateIndexedSensor(
                _hotSpotTemperatureSensors,
                channelIndex,
                () => CreateSensor("HotSpotTemperatureSensor" + (channelIndex + 1).ToString(CultureInfo.InvariantCulture), new LocalizedSensorName(SensorNameKey.GpuHotSpotSensorNumber, channelIndex + 1), SensorType.Temperature, HardwareUnits.Celsius));
        }

        /// <summary>
        /// Retrieves memory temperature sensor.
        /// </summary>
        /// <param name="memorySensor">The memory sensor used by the operation.</param>
        /// <returns>The requested memory temperature sensor.</returns>
        private GPUSensor GetMemoryTemperatureSensor(GPUMemoryTemperatureSensorSnapshot memorySensor)
        {
            if (!_memoryTemperatureSensors.TryGetValue(memorySensor.ID, out var sensor))
            {
                // Delay registration until the provider actually reports a value. This avoids empty sensors for
                // optional memory junctions that the adapter never implements.
                sensor = CreateSensor(
                    "MemoryTemperatureSensor" + HardwareIDUtilities.SanitizeSegment(memorySensor.ID),
                    memorySensor.Name,
                    SensorType.Temperature,
                    HardwareUnits.Celsius);

                _memoryTemperatureSensors.Add(memorySensor.ID, sensor);
            }

            return sensor;
        }

        /// <summary>
        /// Retrieves power connector pin current sensor.
        /// </summary>
        /// <param name="pinIndex">The pin index used by the operation.</param>
        /// <returns>The requested power connector pin current sensor.</returns>
        private GPUSensor GetPowerConnectorPinCurrentSensor(int pinIndex)
        {
            return GetOrCreateIndexedSensor(
                _powerConnectorPinCurrentSensors,
                pinIndex,
                () => CreateSensor("PowerConnectorPin" + (pinIndex + 1).ToString(CultureInfo.InvariantCulture) + "Current", new LocalizedSensorName(SensorNameKey.Gpu12VHPWRPinCurrentNumber, pinIndex + 1), SensorType.Current, HardwareUnits.Amperes));
        }

        /// <summary>
        /// Retrieves a stable sensor for one additional GPU power-policy domain.
        /// </summary>
        /// <param name="measurement">The domain measurement.</param>
        /// <returns>The sensor for the native domain.</returns>
        private GPUSensor GetPowerPolicySensor(GPUPowerPolicySensorSnapshot measurement)
        {
            if (_powerPolicySensors.TryGetValue(measurement.Domain, out var sensor))
            {
                return sensor;
            }

            LocalizedSensorName name;

            switch (measurement.Domain)
            {
                case NvidiaGpuPowerPolicyDomain.BoardPower1:
                    name = new LocalizedSensorName(SensorNameKey.GpuBoardPowerNumber, 1);
                    break;
                case NvidiaGpuPowerPolicyDomain.BoardPower2:
                    name = new LocalizedSensorName(SensorNameKey.GpuBoardPowerNumber, 2);
                    break;
                case NvidiaGpuPowerPolicyDomain.BoardInputCurrent:
                    name = new LocalizedSensorName(SensorNameKey.GpuBoardInputCurrent);
                    break;
                case NvidiaGpuPowerPolicyDomain.MsvddCurrent:
                    name = new LocalizedSensorName(SensorNameKey.GpuMsvddCurrent);
                    break;
                case NvidiaGpuPowerPolicyDomain.NvvddCurrent:
                    name = new LocalizedSensorName(SensorNameKey.GpuNvvddCurrent);
                    break;
                default:
                    name = new LocalizedSensorName(SensorNameKey.GpuPowerPolicyNumber, measurement.Domain);
                    break;
            }

            sensor = CreateSensor(
                "PowerPolicy" + measurement.Domain.ToString(CultureInfo.InvariantCulture),
                name,
                measurement.Type,
                measurement.Type == SensorType.Current ? HardwareUnits.Amperes : HardwareUnits.Watts);

            _powerPolicySensors.Add(measurement.Domain, sensor);

            return sensor;
        }

        /// <summary>
        /// Retrieves power connector pin power sensor.
        /// </summary>
        /// <param name="pinIndex">The pin index used by the operation.</param>
        /// <returns>The requested power connector pin power sensor.</returns>
        private GPUSensor GetPowerConnectorPinPowerSensor(int pinIndex)
        {
            return GetOrCreateIndexedSensor(
                _powerConnectorPinPowerSensors,
                pinIndex,
                () => CreateSensor("PowerConnectorPin" + (pinIndex + 1).ToString(CultureInfo.InvariantCulture) + "Power", new LocalizedSensorName(SensorNameKey.Gpu12VHPWRPinPowerNumber, pinIndex + 1), SensorType.Power, HardwareUnits.Watts));
        }

        /// <summary>
        /// Retrieves power connector pin voltage sensor.
        /// </summary>
        /// <param name="pinIndex">The pin index used by the operation.</param>
        /// <returns>The requested power connector pin voltage sensor.</returns>
        private GPUSensor GetPowerConnectorPinVoltageSensor(int pinIndex)
        {
            return GetOrCreateIndexedSensor(
                _powerConnectorPinVoltageSensors,
                pinIndex,
                () => CreateSensor("PowerConnectorPin" + (pinIndex + 1).ToString(CultureInfo.InvariantCulture) + "Voltage", new LocalizedSensorName(SensorNameKey.Gpu12VHPWRPinVoltageNumber, pinIndex + 1), SensorType.Voltage, HardwareUnits.Volts));
        }

        /// <summary>
        /// Retrieves or create indexed sensor.
        /// </summary>
        /// <param name="sensors">The sensors used by the operation.</param>
        /// <param name="index">The zero-based index of the target entry.</param>
        /// <param name="createSensor">The create sensor used by the operation.</param>
        /// <returns>The requested or create indexed sensor.</returns>
        private static GPUSensor GetOrCreateIndexedSensor(
            IDictionary<int, GPUSensor> sensors,
            int index,
            Func<GPUSensor> createSensor)
        {
            if (!sensors.TryGetValue(index, out var sensor))
            {
                // Cache the sensor object: UI bindings and persisted settings identify a channel by object ID and
                // should survive a temporary telemetry gap.
                sensor = createSensor();

                sensors.Add(index, sensor);
            }

            return sensor;
        }

        /// <summary>
        /// Retrieves fan sensor ID.
        /// </summary>
        /// <param name="channelIndex">The channel index used by the operation.</param>
        /// <returns>The requested fan sensor ID.</returns>
        private string GetFanSensorID(int channelIndex)
        {
            return channelIndex <= 0
                 ? _fanRpm.ID
                 : GetAdditionalFanRpmSensor(channelIndex).ID;
        }

        /// <summary>
        /// Formats provider family.
        /// </summary>
        /// <param name="handlerFamily">The handler family used by the operation.</param>
        /// <returns>The formatted provider family text.</returns>
        private static string FormatProviderFamily(uint handlerFamily)
        {
            // Provider family numbers originate in Windows performance-counter instance names; map
            // known values to vendors while retaining unknown numeric families for diagnostics.
            switch (handlerFamily)
            {
                case 12:
                    return "NVIDIA (12)";
                case 13:
                    return "NVIDIA (13)";
                case 37:
                    return "Intel (37)";
                case 49:
                    return "AMD (49)";
                case 61:
                    return "Intel (61)";
                case 68:
                    return "Intel (68)";
                case 69:
                    return "AMD (69)";
                default:
                    return handlerFamily.ToString(CultureInfo.InvariantCulture);
            }
        }

        /// <summary>
        /// Retrieves model name.
        /// </summary>
        /// <param name="identity">The identity used by the operation.</param>
        /// <param name="preferredName">The preferred name used by the operation.</param>
        /// <returns>The requested model name.</returns>
        private static string GetModelName(GPUDeviceIdentity identity, string preferredName)
        {
            // Registry and PnP names vary in completeness across drivers. The longest non-empty candidate usually
            // retains the board suffix that shorter Windows descriptions omit.
            var name = new[]
                {
                    preferredName,
                    identity.RegistryData.AdapterString,
                    identity.FriendlyName,
                    identity.Description,
                }
                .Where(value => !string.IsNullOrWhiteSpace(value))
                .Select(StringUtilities.TrimNullPadding)
                .Where(value => !string.IsNullOrWhiteSpace(value))
                .OrderByDescending(value => value.Length)
                .FirstOrDefault();

            if (!string.IsNullOrWhiteSpace(name))
            {
                return name;
            }

            return "PCI GPU " +
                StringUtilities.FormatHex(identity.VendorID) +
                ":" +
                StringUtilities.FormatHex(identity.DeviceID);
        }

        /// <summary>
        /// Processes select more complete model name for the GPU hardware component.
        /// </summary>
        /// <param name="current">The current used by the operation.</param>
        /// <param name="candidate">The candidate used by the operation.</param>
        /// <returns>The value produced by select more complete model name.</returns>
        private static string SelectMoreCompleteModelName(string current, string candidate)
        {
            current   = StringUtilities.TrimNullPadding(current);
            candidate = StringUtilities.TrimNullPadding(candidate);

            return candidate.Length > current.Length
                 ? candidate
                 : current;
        }

        /// <summary>
        /// Publishes the current GPU readings.
        /// </summary>
        /// <param name="snapshot">The sample that indicates whether a temperature read was skipped.</param>
        private void SynchronizeSensors(GPULiveSensorSnapshot snapshot)
        {
            // Build the list in display order. SensorCollection drops entries without values but retains this order
            // when optional vendor channels appear later.
            var candidates = _sensorCandidates;

            candidates.Clear();
            candidates.Add(_coreTemperature);
            candidates.Add(_hotSpotTemperature);

            AddHotSpotTemperatureSensors(candidates);

            AddMemoryTemperatureSensors(candidates);

            candidates.Add(_memoryTemperature);
            candidates.Add(_memoryJunctionTemperature);
            candidates.Add(_socTemperature);
            candidates.Add(_boardTemperature);
            candidates.Add(_voltageRegulatorTemperature);
            candidates.Add(_memoryVoltageRegulatorTemperature);
            candidates.Add(_socVoltageRegulatorTemperature);
            candidates.Add(_liquidTemperature);
            candidates.Add(_plxTemperature);
            candidates.Add(_dispIOTemperature);
            candidates.Add(_thermalDiodeTemperature);
            candidates.Add(_thermalLimit);
            candidates.Add(_fanRpm);
            candidates.Add(_fanDuty);

            AddAdditionalFanSensors(candidates);

            // Fixed cross-vendor sensors follow the dynamic temperature and fan channels. Keeping this block
            // deterministic prevents the UI from jumping when a provider exposes only a subset of the values.
            candidates.Add(_packagePower);
            candidates.Add(_boardPower);
            candidates.Add(_corePower);
            candidates.Add(_socPower);
            candidates.Add(_powerLimit);
            candidates.Add(_defaultPowerLimit);
            candidates.Add(_maximumPowerLimit);

            _powerRailSensors.AddTo(candidates);

            foreach (var pair in _powerPolicySensors)
            {
                candidates.Add(pair.Value);
            }

            candidates.Add(_coreClock);
            candidates.Add(_memoryClock);
            candidates.Add(_measuredCoreClock);
            candidates.Add(_measuredMemoryClock);
            candidates.Add(_measuredCrossbarClock);
            candidates.Add(_shaderClock);
            candidates.Add(_videoClock);
            candidates.Add(_socClock);
            candidates.Add(_coreVID);
            candidates.Add(_coreVoltage);
            candidates.Add(_memoryVoltage);
            candidates.Add(_socVoltage);
            candidates.Add(_coreLoad);
            candidates.Add(_memoryLoad);
            candidates.Add(_threeDLoad);
            candidates.Add(_computeLoad);
            candidates.Add(_copyLoad);
            candidates.Add(_videoDecodeLoad);
            candidates.Add(_videoEncodeLoad);
            candidates.Add(_gtLoad);
            candidates.Add(_mediaLoad);
            candidates.Add(_dedicatedMemoryUsed);
            candidates.Add(_sharedMemoryUsed);
            candidates.Add(_memoryReadBandwidth);
            candidates.Add(_memoryWriteBandwidth);
            candidates.Add(_memoryBandwidth);
            candidates.Add(_pciRxThroughput);
            candidates.Add(_pciTxThroughput);
            candidates.Add(_pciLinkBandwidth);
            candidates.Add(_pciLinkWidth);
            candidates.Add(_pciLinkStatus);
            candidates.Add(_powerSupplyTemperature);
            candidates.Add(_powerSupplyCurrent);
            candidates.Add(_powerSupplyFanFault);
            candidates.Add(_powerSupplyVoltageStatus);
            candidates.Add(_powerConnectorTotalPower);
            candidates.Add(_deviceResetReasons);
            candidates.Add(_deviceRepairStatus);

            AddPowerConnectorPinSensors(candidates);

            // A skipped driver read preserves the lifecycle state of any empty channels in that family.
            var skippedSensorIDs = GetSkippedTemperatureSensorIDs(snapshot);
            _sensors.Synchronize(candidates, null, skippedSensorIDs);
        }

        /// <summary>
        /// Identifies temperature sensors whose driver read was skipped.
        /// </summary>
        /// <param name="snapshot">The sample that records skipped temperature reads.</param>
        /// <returns>The affected sensor IDs, or <see langword="null"/> when both reads completed normally.</returns>
        private ISet<string> GetSkippedTemperatureSensorIDs(GPULiveSensorSnapshot snapshot)
        {
            if (!snapshot.HotSpotTemperatureSampleSkipped && !snapshot.MemoryTemperatureSampleSkipped)
            {
                return null;
            }

            var skippedSensorIDs = new HashSet<string>(StringComparer.Ordinal);

            if (snapshot.HotSpotTemperatureSampleSkipped)
            {
                skippedSensorIDs.UnionWith(_hotSpotTemperatureSensors.Values.Select(sensor => sensor.ID));
                if (_hotSpotTemperatureSensors.Count > 0)
                {
                    skippedSensorIDs.Add(_hotSpotTemperature.ID);
                }
            }

            if (snapshot.MemoryTemperatureSampleSkipped)
            {
                skippedSensorIDs.UnionWith(_memoryTemperatureSensors.Values.Select(sensor => sensor.ID));
                if (_memoryTemperatureSensors.Count > 0)
                {
                    skippedSensorIDs.Add(_memoryTemperature.ID);
                }
            }

            return skippedSensorIDs;
        }

        /// <summary>
        /// Adds additional fan sensors.
        /// </summary>
        /// <param name="sensors">The sensors used by the operation.</param>
        private void AddAdditionalFanSensors(ICollection<ISensor> sensors)
        {
            // Dictionary order is not part of the sensor contract; sort explicitly for stable fan numbering.
            foreach (var pair in _additionalFanRpmSensors)
            {
                sensors.Add(pair.Value);
            }

            foreach (var pair in _additionalFanDutySensors)
            {
                sensors.Add(pair.Value);
            }
        }

        /// <summary>
        /// Adds hot spot temperature sensors.
        /// </summary>
        /// <param name="sensors">The sensors used by the operation.</param>
        private void AddHotSpotTemperatureSensors(ICollection<ISensor> sensors)
        {
            foreach (var pair in _hotSpotTemperatureSensors)
            {
                sensors.Add(pair.Value);
            }
        }

        /// <summary>
        /// Adds memory temperature sensors.
        /// </summary>
        /// <param name="sensors">The sensors used by the operation.</param>
        private void AddMemoryTemperatureSensors(ICollection<ISensor> sensors)
        {
            foreach (var pair in _memoryTemperatureSensors)
            {
                sensors.Add(pair.Value);
            }
        }

        /// <summary>
        /// Adds power connector pin sensors.
        /// </summary>
        /// <param name="sensors">The sensors used by the operation.</param>
        private void AddPowerConnectorPinSensors(ICollection<ISensor> sensors)
        {
            foreach (var pair in _powerConnectorPinVoltageSensors)
            {
                sensors.Add(pair.Value);
            }

            foreach (var pair in _powerConnectorPinCurrentSensors)
            {
                sensors.Add(pair.Value);
            }

            foreach (var pair in _powerConnectorPinPowerSensors)
            {
                sensors.Add(pair.Value);
            }
        }

        /// <summary>
        /// Applies power connector pin sensors.
        /// </summary>
        /// <param name="snapshot">The snapshot used by the operation.</param>
        private void ApplyPowerConnectorPinSensors(GPULiveSensorSnapshot snapshot)
        {
            // Voltage, current and power arrays need not have equal lengths. Iterate over their union and guard
            // each source independently so partial 12VHPWR telemetry is still useful.
            var pinCount = Math.Max(
                snapshot.PowerConnectorPinVoltages.Count,
                Math.Max(snapshot.PowerConnectorPinCurrents.Count, snapshot.PowerConnectorPinPowers.Count));

            // Publish every available per-pin voltage, current and power value from the live snapshot.
            for (int i = 0; i < pinCount; ++i)
            {
                if (i < snapshot.PowerConnectorPinVoltages.Count
                 && snapshot.PowerConnectorPinVoltages[i].HasValue)
                {
                    GetPowerConnectorPinVoltageSensor(i).Value = snapshot.PowerConnectorPinVoltages[i];
                }

                if (i < snapshot.PowerConnectorPinCurrents.Count
                 && snapshot.PowerConnectorPinCurrents[i].HasValue)
                {
                    GetPowerConnectorPinCurrentSensor(i).Value = snapshot.PowerConnectorPinCurrents[i];
                }

                if (i < snapshot.PowerConnectorPinPowers.Count
                 && snapshot.PowerConnectorPinPowers[i].HasValue)
                {
                    GetPowerConnectorPinPowerSensor(i).Value = snapshot.PowerConnectorPinPowers[i];
                }
            }
        }

        /// <summary>
        /// Applies power policy sensors.
        /// </summary>
        /// <param name="snapshot">The current GPU snapshot.</param>
        private void ApplyPowerPolicySensors(GPULiveSensorSnapshot snapshot)
        {
            foreach (var sensor in _powerPolicySensors.Values)
            {
                sensor.Value = null;
            }

            foreach (var measurement in snapshot.PowerPolicySensors)
            {
                if (measurement == null
                 || measurement.Domain == NvidiaGpuPowerPolicyDomain.BoardPower
                 || measurement.Domain < 0
                 || measurement.Domain >= NvidiaGpuPowerPolicyLayout.DomainCount
                 || (measurement.Type != SensorType.Power && measurement.Type != SensorType.Current))
                {
                    continue;
                }

                GetPowerPolicySensor(measurement).Value = measurement.Value;
            }
        }

        /// <inheritdoc/>
        bool IFanControlController.TrySetAutomaticFanControl(IFanControl control)
        {
            return control is GPUFanControlChannel fanControl
                && IsKnownFanControl(fanControl)
                && _fanControlStateRestorer.TryCapture(fanControl)
                && _sensorReader is IGPUFanControlSource fanControlSource
                && fanControlSource.TrySetAutomaticFanControl(fanControl);
        }

        /// <inheritdoc/>
        bool IFanControlController.TrySetFanControlMode(IFanControl control, FanControlMode mode)
        {
            switch (mode)
            {
                case FanControlMode.Automatic:
                    return ((IFanControlController)this).TrySetAutomaticFanControl(control);
                case FanControlMode.ManualDuty:
                {
                    if (control is GPUFanControlChannel fanControl
                     && fanControl.CurrentDutyPercent.HasValue)
                    {
                        return ((IFanControlController)this).TrySetManualFanDutyPercent(
                            fanControl,
                            (int)Math.Round(fanControl.CurrentDutyPercent.Value));
                    }

                    return false;
                }
                default:
                    return false;
            }
        }

        /// <inheritdoc/>
        bool IFanControlController.TrySetManualFanDutyPercent(IFanControl control, int dutyPercent)
        {
            // Clamp at this boundary as vendor backends assume they receive a protocol-safe percentage.
            dutyPercent = MathEx.Clamp(dutyPercent, 0, 100);

            return control is GPUFanControlChannel fanControl
                && IsKnownFanControl(fanControl)
                && _fanControlStateRestorer.TryCapture(fanControl)
                && _sensorReader is IGPUFanControlSource fanControlSource
                && fanControlSource.TrySetManualFanDutyPercent(fanControl, dutyPercent);
        }

        /// <summary>
        /// Determines whether known fan control.
        /// </summary>
        /// <param name="control">The control used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private bool IsKnownFanControl(GPUFanControlChannel control)
        {
            if (control == null)
            {
                return false;
            }

            // Accept only controls from the most recent enumeration. This prevents stale UI objects from writing
            // to a channel that disappeared after a driver or topology change.
            return _fanControls.Any(current => StringComparer.OrdinalIgnoreCase.Equals(current.ID, control.ID));
        }

        #endregion
    }
}
