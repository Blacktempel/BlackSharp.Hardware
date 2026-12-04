// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Logging;
using BlackSharp.Core.Numerics;
using BlackSharp.Driver.Interop.Enums;
using BlackSharp.Driver.Interop.Structures;
using BlackSharp.Hardware.Abstractions;
using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Abstractions.Interfaces;
using BlackSharp.Hardware.Abstractions.Logging;
using BlackSharp.Hardware.Abstractions.Models;
using BlackSharp.Hardware.Abstractions.Units;
using BlackSharp.Hardware.Chipset.Detection;
using BlackSharp.Hardware.CPU.Access;
using BlackSharp.Hardware.CPU.Detection;
using BlackSharp.Hardware.CPU.Models;
using BlackSharp.Hardware.CPU.Provider;
using BlackSharp.Hardware.Localization;
using System.Diagnostics;
using System.Globalization;
using PlatformOperatingSystem = BlackSharp.Core.Platform.OperatingSystem;

namespace BlackSharp.Hardware.CPU.Monitoring
{
    /// <summary>
    /// Monitors CPU state and reports relevant changes.
    /// </summary>
    sealed class CPUMonitor
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="CPUMonitor"/> class.
        /// </summary>
        /// <param name="identity">The identity used by the operation.</param>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="options">The options that control the operation.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="identity"/> is <see langword="null"/>.
        /// </exception>
        public CPUMonitor(CPUIdentity identity, ICPUAccess access, CPUHardwareProviderOptions options)
            : this(identity, access, options, CPUPerformanceReader.Instance, PlatformOperatingSystem.IsWindows())
        {
        }

        /// <summary>
        /// Initializes a monitor with an explicit operating-system performance-counter boundary.
        /// </summary>
        /// <param name="identity">The physical package and its logical processors.</param>
        /// <param name="access">The source of CPU register and clock readings.</param>
        /// <param name="options">The sensor groups to monitor.</param>
        /// <param name="performanceReader">The source of cumulative processor time counters.</param>
        /// <param name="useAmdFamily10EffectiveClockMeasurement">Selects the driver cycle measurement for Family 10h effective clocks.</param>
        internal CPUMonitor(
            CPUIdentity identity,
            ICPUAccess access,
            CPUHardwareProviderOptions options,
            ICPUPerformanceReader performanceReader,
            bool useAmdFamily10EffectiveClockMeasurement = false)
        {
            _identity = identity ?? throw new ArgumentNullException(nameof(identity));
            _access   = access   ?? throw new ArgumentNullException(nameof(access  ));
            _options  = options  ?? throw new ArgumentNullException(nameof(options ));

            _performanceReader = performanceReader ?? throw new ArgumentNullException(nameof(performanceReader));

            _availableSensors = new SensorLifecycleCollection(_options.SensorLifecycleOptions);

            // Group sibling threads once so later refreshes can address one physical core without rebuilding the
            // topology on every monitoring interval.
            _coreGroups = identity.LogicalProcessors
                .GroupBy(processor => processor.CoreID)
                .OrderBy(group => group.Key)
                .ToDictionary(group => group.Key, group => group.OrderBy(processor => processor.ThreadID).ToArray());

            _totalProcessorCount = identity.LogicalProcessors.Max(processor => processor.GlobalIndex) + 1;

            _useAmdLegacyClock = identity.Vendor == CPUVendor.Amd && options.IncludeClockSensors
                              && AmdLegacyClockDecoder.IsSupportedFamily(identity.Family);

            _useAmdFamily10EffectiveClockMeasurement = useAmdFamily10EffectiveClockMeasurement
                                                    && _useAmdLegacyClock
                                                    && identity.Family == AmdFamily10;

            InitializeFrequencyInformation();

            InitializeVendorInformation();

            CreateSensors();

            if (identity.Vendor == CPUVendor.Amd && options.IncludeAmdPmtSensors)
            {
                TryInitializeAmdPmt();
            }
        }

        #endregion

        #region Fields

        /// <summary>
        /// Reads platform performance counters independently from the CPU decoding logic.
        /// </summary>
        private readonly ICPUPerformanceReader _performanceReader;

        /// <summary>
        /// Identifies AMD Family 10h in CPUID.
        /// </summary>
        private const int AmdFamily10 = 0x10;

        /// <summary>
        /// Sets the minimum elapsed time between counter trace entries for a core.
        /// </summary>
        private const int AmdFamily10CounterTraceIntervalSeconds = 5;

        /// <summary>
        /// Holds the timestamp of the most recent Family 10h counter trace for each core.
        /// </summary>
        private Dictionary<int, long> _lastAmdFamily10CounterTrace;

        /// <summary>
        /// Minimum elapsed seconds between aggregate cache-miss sampling attempts.
        /// </summary>
        private const int   CacheMissSampleIntervalSeconds               = 5;

        /// <summary>
        /// Requested sampling duration, in microseconds, for each logical processor.
        /// </summary>
        private const uint   CacheMissSampleDurationMicroseconds         = 1000;

        /// <summary>
        /// Holds the timestamp, Intel performance status, two clock counters and three residency counters.
        /// </summary>
        private const int    CoreMSRBatchCapacity                        = 7;

        /// <summary>
        /// Addresses the invariant timestamp counter.
        /// </summary>
        private const uint   MsrTimestampCounter                         = 0x00000010;

        /// <summary>
        /// Addresses the Family 10h hardware configuration register that selects the TSC reference.
        /// </summary>
        private const uint   MsrAmdHardwareConfiguration                 = 0xC0010015;

        /// <summary>
        /// Indicates that the Family 10h TSC uses the core P0 reference required by APERF and MPERF.
        /// </summary>
        private const ulong  AmdCoreTimestampReferenceMask               = 1UL << 24;

        /// <summary>
        /// Defines the fixed MSR ia 32 APERF value used by this component.
        /// </summary>
        private const uint   MsrIa32Aperf                                = 0x000000E8;

        /// <summary>
        /// Defines the fixed MSR ia 32 MPERF value used by this component.
        /// </summary>
        private const uint   MsrIa32Mperf                                = 0x000000E7;

        /// <summary>
        /// Defines the fixed MSR ia 32 perf status value used by this component.
        /// </summary>
        private const uint   MsrIa32PerfStatus                           = 0x00000198;

        /// <summary>
        /// Defines the fixed MSR ia 32 therm status value used by this component.
        /// </summary>
        private const uint   MsrIa32ThermStatus                          = 0x0000019C;

        /// <summary>
        /// Defines the fixed MSR ia 32 temperature target value used by this component.
        /// </summary>
        private const uint   MsrIa32TemperatureTarget                    = 0x000001A2;

        /// <summary>
        /// Defines the fixed MSR ia 32 package therm status value used by this component.
        /// </summary>
        private const uint   MsrIa32PackageThermStatus                   = 0x000001B1;

        /// <summary>
        /// Defines the fixed MSR platform info value used by this component.
        /// </summary>
        private const uint   MsrPlatformInfo                             = 0x000000CE;

        /// <summary>
        /// Defines the fixed MSR rapl power unit value used by this component.
        /// </summary>
        private const uint   MsrRaplPowerUnit                            = 0x00000606;

        /// <summary>
        /// Defines the fixed MSR package power limit value used by this component.
        /// </summary>
        private const uint   MsrPackagePowerLimit                        = 0x00000610;

        /// <summary>
        /// Defines the fixed MSR package energy status value used by this component.
        /// </summary>
        private const uint   MsrPackageEnergyStatus                      = 0x00000611;

        /// <summary>
        /// Defines the fixed MSR dram energy status value used by this component.
        /// </summary>
        private const uint   MsrDramEnergyStatus                         = 0x00000619;

        /// <summary>
        /// Defines the fixed MSR core energy status value used by this component.
        /// </summary>
        private const uint   MsrCoreEnergyStatus                         = 0x00000639;

        /// <summary>
        /// Defines the fixed MSR graphics energy status value used by this component.
        /// </summary>
        private const uint   MsrGraphicsEnergyStatus                     = 0x00000641;

        /// <summary>
        /// Defines the fixed MSR platform energy status value used by this component.
        /// </summary>
        private const uint   MsrPlatformEnergyStatus                     = 0x0000064D;

        /// <summary>
        /// Defines the fixed MSR core perf limit reasons value used by this component.
        /// </summary>
        private const uint   MsrCorePerfLimitReasons                     = 0x0000064F;

        /// <summary>
        /// Defines the fixed MSR core C 3 residency value used by this component.
        /// </summary>
        private const uint   MsrCoreC3Residency                          = 0x000003FC;

        /// <summary>
        /// Defines the fixed MSR core C 6 residency value used by this component.
        /// </summary>
        private const uint   MsrCoreC6Residency                          = 0x000003FD;

        /// <summary>
        /// Defines the fixed MSR core C 7 residency value used by this component.
        /// </summary>
        private const uint   MsrCoreC7Residency                          = 0x000003FE;

        /// <summary>
        /// Defines the fixed MSR AMD power unit value used by this component.
        /// </summary>
        private const uint   MsrAmdPowerUnit                             = 0xC0010299;

        /// <summary>
        /// Defines the fixed MSR AMD core energy value used by this component.
        /// </summary>
        private const uint   MsrAmdCoreEnergy                            = 0xC001029A;

        /// <summary>
        /// Defines the fixed MSR AMD package energy value used by this component.
        /// </summary>
        private const uint   MsrAmdPackageEnergy                         = 0xC001029B;

        /// <summary>
        /// Identifies the Zen SMN reported temperature control register.
        /// </summary>
        private const uint   AmdThermalControlRegister                   = 0x00059800;

        /// <summary>
        /// Identifies the indirect reported temperature register for Family 15h models 60h–7Fh.
        /// </summary>
        private const uint   AmdFamily15IndirectThermalControlRegister   = 0xD8200CA4;

        /// <summary>
        /// Defines the fixed AMD misc control bus value used by this component.
        /// </summary>
        private const byte   AmdMiscControlBus                           = 0x00;

        /// <summary>
        /// Defines the fixed AMD misc control base device value used by this component.
        /// </summary>
        private const byte   AmdMiscControlBaseDevice                    = 0x18;

        /// <summary>
        /// Defines the fixed AMD misc control function value used by this component.
        /// </summary>
        private const byte   AmdMiscControlFunction                      = 0x03;

        /// <summary>
        /// Identifies the hardware register used for AMD misc control thermal register.
        /// </summary>
        private const ushort AmdMiscControlThermalRegister               = 0x00A4;

        /// <summary>
        /// Defines the fixed AMD north bridge function 4 value used by this component.
        /// </summary>
        private const byte   AmdNorthBridgeFunction4                     = 0x04;

        /// <summary>
        /// Defines the fixed AMD north bridge function 5 value used by this component.
        /// </summary>
        private const byte   AmdNorthBridgeFunction5                     = 0x05;

        /// <summary>
        /// Identifies the hardware register used for AMD family 15 running average power limit register.
        /// </summary>
        private const ushort AmdFamily15RunningAveragePowerLimitRegister = 0x015C;

        /// <summary>
        /// Identifies the hardware register used for AMD family 15 package power limit register.
        /// </summary>
        private const ushort AmdFamily15PackagePowerLimitRegister        = 0x01B8;

        /// <summary>
        /// Identifies the hardware register used for AMD family 15 node cac latest register.
        /// </summary>
        private const ushort AmdFamily15NodeCacLatestRegister            = 0x01C0;

        /// <summary>
        /// Identifies the AMD Family 15h TDP running-average register.
        /// </summary>
        private const ushort AmdFamily15TdpRunningAverageRegister        = 0x00E8;

        /// <summary>
        /// Identifies the AMD Family 15h TDP running-average accumulator register.
        /// </summary>
        private const ushort AmdFamily15TdpRunAverageAccumulatorRegister = 0x00E0;

        /// <summary>
        /// Stores the identity state associated with this instance.
        /// </summary>
        private readonly CPUIdentity                            _identity;

        /// <summary>
        /// Stores the access state associated with this instance.
        /// </summary>
        private readonly ICPUAccess                             _access;

        /// <summary>
        /// Stores the options state associated with this instance.
        /// </summary>
        private readonly CPUHardwareProviderOptions             _options;

        /// <summary>
        /// Stores the known core groups entries used by this component.
        /// </summary>
        private readonly Dictionary<int, CPULogicalProcessor[]> _coreGroups;

        /// <summary>
        /// Stores the total operating-system processor count required by the performance reader.
        /// </summary>
        private readonly int                                     _totalProcessorCount;

        /// <summary>
        /// Stores the available sensors state associated with this instance.
        /// </summary>
        private readonly SensorLifecycleCollection              _availableSensors;

        /// <summary>
        /// Stores the sensors state associated with this instance.
        /// </summary>
        private readonly SensorRegistry<CPUSensor>              _sensors               = new();

        /// <summary>
        /// Stores the known previous performance entries used by this component.
        /// </summary>
        private readonly Dictionary<int, CPUPerformanceSample>  _previousPerformance   = new();

        /// <summary>
        /// Stores current logical-processor load measurements and is reused between refreshes.
        /// </summary>
        private readonly Dictionary<int, LoadMeasurement>       _threadLoads           = new();

        /// <summary>
        /// Stores the known previous clock counters entries used by this component.
        /// </summary>
        private readonly Dictionary<int, CounterState>          _previousClockCounters = new();

        /// <summary>
        /// Stores the known energy states entries used by this component.
        /// </summary>
        private readonly Dictionary<string, EnergyState>        _energyStates          = new(StringComparer.Ordinal);

        /// <summary>
        /// Stores the known residency states entries used by this component.
        /// </summary>
        private readonly Dictionary<string, ResidencyState>     _residencyStates       = new(StringComparer.Ordinal);

        /// <summary>
        /// Stores the nominal clock hz state associated with this instance.
        /// </summary>
        private double?                                         _nominalClockHz;

        /// <summary>
        /// Stores the timestamp clock hz state associated with this instance.
        /// </summary>
        private double?                                         _timestampClockHz;

        /// <summary>
        /// Stores the bus clock hz state associated with this instance.
        /// </summary>
        private double?                                         _busClockHz;

        /// <summary>
        /// Selects COFVID as the configured core clock source for legacy AMD processors.
        /// </summary>
        private readonly bool                                   _useAmdLegacyClock;

        /// <summary>
        /// Selects the driver cycle measurement for effective clocks on Windows Family 10h processors.
        /// </summary>
        private readonly bool                                   _useAmdFamily10EffectiveClockMeasurement;

        /// <summary>
        /// Stores the Family 14h miscellaneous-control register containing the main PLL frequency ID.
        /// </summary>
        private uint?                                           _amdLegacyClockTimingControl;

        /// <summary>
        /// Stores the tj max celsius state associated with this instance.
        /// </summary>
        private double?                                         _tjMaxCelsius;

        /// <summary>
        /// Stores the energy unit joules state associated with this instance.
        /// </summary>
        private double?                                         _energyUnitJoules;

        /// <summary>
        /// Stores the power unit watts state associated with this instance.
        /// </summary>
        private double?                                         _powerUnitWatts;

        /// <summary>
        /// Stores the AMD PMT configured state associated with this instance.
        /// </summary>
        private bool                                            _amdPmtConfigured;

        /// <summary>
        /// Stores the last timestamp of a complete cache-miss sampling attempt.
        /// </summary>
        private long                                            _lastCacheMissSampleTimestamp;

        /// <summary>
        /// Stores the last complete package-level cache-miss rate.
        /// </summary>
        private double?                                         _lastCacheMissRate;

        /// <summary>
        /// Stores the AMD PMT packet state associated with this instance.
        /// </summary>
        private CPUAmdPmtReadPacket                             _amdPmtPacket;

        /// <summary>
        /// Stores the AMD PMT layout state associated with this instance.
        /// </summary>
        private AmdPmtLayoutInfo                                _amdPmtLayout;

        #endregion

        #region Properties

        /// <summary>
        /// Gets the sensors associated with this instance.
        /// </summary>
        public IReadOnlyList<ISensor> Sensors => _availableSensors.Sensors;

        #endregion

        #region Public

        /// <summary>
        /// Processes refresh for the CPU component.
        /// </summary>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        public bool Refresh()
        {
            // Clear stale readings first; each specialized refresh path repopulates only values successfully sampled this cycle.
            foreach (var sensor in _sensors.Sensors)
            {
                sensor.Value = null;
            }

            bool succeeded = false;

            try
            {
                if (_options.IncludeLoadSensors)
                {
                    succeeded |= RefreshLoadSensors();
                }

                if (_options.IncludeClockSensors || _options.IncludeVoltageSensors || _options.IncludeResidencySensors)
                {
                    succeeded |= RefreshCoreRegisterSensors();
                }

                if (_identity.Vendor == CPUVendor.Intel)
                {
                    succeeded |= RefreshIntelSensors();

                    if (_options.IncludeIntelLastLevelCacheMisses)
                    {
                        succeeded |= RefreshIntelLastLevelCacheMisses();
                    }
                }
                else if (_identity.Vendor == CPUVendor.Amd)
                {
                    succeeded |= RefreshAmdSensors();
                }

                if (PlatformOperatingSystem.IsLinux())
                {
                    succeeded |= RefreshLinuxSysfsSensors();
                }

                return succeeded;
            }
            finally
            {
                UpdateAvailableSensors();
            }
        }

        #endregion

        #region Internal

        /// <summary>
        /// Refreshes load sensors.
        /// </summary>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        internal bool RefreshLoadSensors()
        {
            if (!_performanceReader.TryRead(_totalProcessorCount, out var samples))
            {
                return false;
            }

            _threadLoads.Clear();

            double totalLoadSum     = 0;
            double userLoadSum      = 0;
            double kernelLoadSum    = 0;
            double interruptLoadSum = 0;
            double dpcLoadSum       = 0;
            int    loadCount        = 0;

            // Map operating-system processor samples back to CPUID topology before aggregating threads into cores and packages.
            foreach (var processor in _identity.LogicalProcessors)
            {
                if (processor.GlobalIndex >= samples.Length)
                {
                    continue;
                }

                var current = samples[processor.GlobalIndex];

                if (_previousPerformance.TryGetValue(processor.GlobalIndex, out var previous))
                {
                    var idleDelta      = current.IdleTime      - previous.IdleTime;
                    var kernelDelta    = current.KernelTime    - previous.KernelTime;
                    var userDelta      = current.UserTime      - previous.UserTime;
                    var interruptDelta = current.InterruptTime - previous.InterruptTime;
                    var dpcDelta       = current.DpcTime       - previous.DpcTime;
                    var totalDelta     = kernelDelta + userDelta;

                    if (totalDelta > 0)
                    {
                        var measurement = new LoadMeasurement(
                            ToPercent(totalDelta - idleDelta, totalDelta),
                            ToPercent(userDelta, totalDelta),
                            ToPercent(Math.Max(0, kernelDelta - idleDelta), totalDelta),
                            ToPercent(interruptDelta, totalDelta),
                            ToPercent(dpcDelta, totalDelta));

                        _threadLoads[processor.GlobalIndex] = measurement;

                        totalLoadSum     += measurement.Total;
                        userLoadSum      += measurement.User;
                        kernelLoadSum    += measurement.Kernel;
                        interruptLoadSum += measurement.Interrupt;
                        dpcLoadSum       += measurement.Dpc;

                        ++loadCount;

                        SetValue(ThreadID(processor, "Load"), measurement.Total);

                        if (_options.IncludeDetailedLoadSensors)
                        {
                            SetValue(ThreadID(processor, HardwareSensorID.LoadPrefix + "User"     ), measurement.User     );
                            SetValue(ThreadID(processor, HardwareSensorID.LoadPrefix + "Kernel"   ), measurement.Kernel   );
                            SetValue(ThreadID(processor, HardwareSensorID.LoadPrefix + "Interrupt"), measurement.Interrupt);
                            SetValue(ThreadID(processor, HardwareSensorID.LoadPrefix + "DPC"      ), measurement.Dpc      );
                        }
                    }
                }

                _previousPerformance[processor.GlobalIndex] = current;
            }

            // Average the current thread loads into their corresponding physical-core sensors.
            foreach (var core in _coreGroups)
            {
                double coreLoadSum = 0;
                int    coreLoadCount = 0;

                foreach (var processor in core.Value)
                {
                    if (_threadLoads.TryGetValue(processor.GlobalIndex, out var measurement))
                    {
                        coreLoadSum += measurement.Total;

                        ++coreLoadCount;
                    }
                }

                if (coreLoadCount > 0)
                {
                    SetValue(CoreID(core.Key, "Load"), coreLoadSum / coreLoadCount);
                }
            }

            if (loadCount > 0)
            {
                SetValue(PackageID(HardwareSensorID.LoadPrefix + "Total"), totalLoadSum / loadCount);

                if (_options.IncludeDetailedLoadSensors)
                {
                    SetValue(PackageID(HardwareSensorID.LoadPrefix + "User"     ), userLoadSum      / loadCount);
                    SetValue(PackageID(HardwareSensorID.LoadPrefix + "Kernel"   ), kernelLoadSum    / loadCount);
                    SetValue(PackageID(HardwareSensorID.LoadPrefix + "Interrupt"), interruptLoadSum / loadCount);
                    SetValue(PackageID(HardwareSensorID.LoadPrefix + "DPC"      ), dpcLoadSum       / loadCount);
                }
            }

            return true;
        }

        /// <summary>
        /// Reads Linux sysfs metrics for enabled sensors without primary values.
        /// </summary>
        /// <returns>
        /// <see langword="true"/> when sysfs provides a requested reading; otherwise, <see langword="false"/>.
        /// </returns>
        internal bool RefreshLinuxSysfsSensors()
        {
            var packagePowerID  = PackageID(HardwareSensorID.PowerPrefix  + "Package");
            var packageEnergyID = PackageID(HardwareSensorID.EnergyPrefix + "Package");

            var readTemperatures = _options.IncludeTemperatureSensors && NeedsLinuxTemperatureFallback();
            var readPower        = _options.IncludePowerSensors       && NeedsFallbackValue(packagePowerID);
            var readEnergy       = _options.IncludeEnergySensors      && NeedsFallbackValue(packageEnergyID);

            var processorIndexes = GetLinuxFrequencyFallbackProcessorIndexes();

            // A complete primary sample needs no sysfs directory scan or frequency reads.
            if (!readTemperatures && !readPower && !readEnergy && processorIndexes.Count == 0)
            {
                return false;
            }

            if (!LinuxCPUSysfsReader.TryRead(
                    GetLinuxSysfsRoot(_options),
                    _identity.Vendor,
                    _identity.PackageID,
                    processorIndexes,
                    readTemperatures,
                    readPower,
                    readEnergy,
                    out var snapshot))
            {
                return false;
            }

            if (readTemperatures)
            {
                SetValueIfMissing(PackageID(HardwareSensorID.TemperaturePrefix + "Package"), snapshot.PackageTemperature);

                if (_identity.Vendor == CPUVendor.Intel)
                {
                    // Fill core temperatures that the primary register read did not supply.
                    foreach (var item in snapshot.CoreTemperatures)
                    {
                        SetValueIfMissing(CoreID(item.Key, "Temperature"), item.Value);
                    }

                    if (snapshot.CoreTemperatures.Count > 0)
                    {
                        SetValueIfMissing(
                            PackageID(HardwareSensorID.TemperaturePrefix + "MaximumCore"),
                            snapshot.CoreTemperatures.Values.Max());
                    }
                }
                else if (_identity.Vendor == CPUVendor.Amd)
                {
                    SetValueIfMissing(PackageID(HardwareSensorID.TemperaturePrefix + "Tctl"), snapshot.TctlTemperature);
                    SetValueIfMissing(PackageID(HardwareSensorID.TemperaturePrefix + "Tdie"), snapshot.TdieTemperature);

                    SetValueIfMissing(
                        PackageID(HardwareSensorID.TemperaturePrefix + "TctlTdie"),
                        snapshot.TctlTdieTemperature);

                    // Fill missing CCD temperatures from the matching hwmon channels.
                    foreach (var item in snapshot.CcdTemperatures)
                    {
                        SetValueIfMissing(
                            PackageID(
                                HardwareSensorID.Temperature(
                                    HardwareSensorID.CombineSegments(
                                        "CCD",
                                        item.Key.ToString(CultureInfo.InvariantCulture)))),
                            item.Value);
                    }
                }
            }

            if (snapshot.ProcessorClockHertz.Count > 0)
            {
                double coreClockSum   = 0;
                int    coreClockCount = 0;

                // Derive one representative clock per physical core and accumulate the package average.
                foreach (var core in _coreGroups)
                {
                    double threadClockSum   = 0;
                    int    threadClockCount = 0;

                    // Average the readable logical processors belonging to this physical core.
                    foreach (var processor in core.Value)
                    {
                        if (snapshot.ProcessorClockHertz.TryGetValue(processor.GlobalIndex, out var value))
                        {
                            threadClockSum += value;

                            ++threadClockCount;
                        }
                    }

                    var clock = threadClockCount > 0
                        ? threadClockSum / threadClockCount
                        : 0;

                    if (clock <= 0)
                    {
                        continue;
                    }

                    coreClockSum += clock;

                    ++coreClockCount;

                    SetValueIfMissing(CoreID(core.Key, "Clock"), clock);
                }

                if (coreClockCount > 0 && !_useAmdLegacyClock)
                {
                    SetValueIfMissing(PackageID(HardwareSensorID.ClockPrefix + "EffectiveAverage"), coreClockSum / coreClockCount);
                }
            }

            if (readPower)
            {
                SetValueIfMissing(packagePowerID, snapshot.PackagePowerWatts);
            }

            if (readEnergy)
            {
                SetValueIfMissing(packageEnergyID, snapshot.PackageEnergyJoules);
            }

            return true;
        }

        #endregion

        #region Private

        /// <summary>
        /// Creates sensors.
        /// </summary>
        private void CreateSensors()
        {
            // Sensor creation mirrors the update paths below: disabled families are omitted
            // entirely so consumers never see permanently unavailable placeholder sensors.
            if (_identity.Vendor == CPUVendor.Intel && _options.IncludeIntelLastLevelCacheMisses)
            {
                AddSensor(PackageID("LastLevelCacheMisses"), SensorNameKey.LastLevelCacheMisses, SensorType.Throughput, HardwareUnits.EventsPerSecond);
            }

            if (_options.IncludeLoadSensors)
            {
                AddSensor(PackageID(HardwareSensorID.LoadPrefix + "Total"), SensorNameKey.TotalCpuUsage, SensorType.Load, HardwareUnits.Percent);

                if (_options.IncludeDetailedLoadSensors)
                {
                    AddSensor(PackageID(HardwareSensorID.LoadPrefix + "User"     ), SensorNameKey.CpuUserUsage     , SensorType.Load, HardwareUnits.Percent);
                    AddSensor(PackageID(HardwareSensorID.LoadPrefix + "Kernel"   ), SensorNameKey.CpuKernelUsage   , SensorType.Load, HardwareUnits.Percent);
                    AddSensor(PackageID(HardwareSensorID.LoadPrefix + "Interrupt"), SensorNameKey.CpuInterruptUsage, SensorType.Load, HardwareUnits.Percent);
                    AddSensor(PackageID(HardwareSensorID.LoadPrefix + "DPC"      ), SensorNameKey.CpuDpcUsage      , SensorType.Load, HardwareUnits.Percent);
                }

                // Register total and optional detailed load sensors for every logical processor thread.
                foreach (var processor in _identity.LogicalProcessors)
                {
                    AddSensor(ThreadID(processor, "Load"), new LocalizedSensorName(SensorNameKey.ThreadUsageNumber, processor.GlobalIndex), SensorType.Load, HardwareUnits.Percent);

                    if (_options.IncludeDetailedLoadSensors)
                    {
                        AddSensor(ThreadID(processor, HardwareSensorID.LoadPrefix + "User"     ), new LocalizedSensorName(SensorNameKey.ThreadUserUsageNumber     , processor.GlobalIndex), SensorType.Load, HardwareUnits.Percent);
                        AddSensor(ThreadID(processor, HardwareSensorID.LoadPrefix + "Kernel"   ), new LocalizedSensorName(SensorNameKey.ThreadKernelUsageNumber   , processor.GlobalIndex), SensorType.Load, HardwareUnits.Percent);
                        AddSensor(ThreadID(processor, HardwareSensorID.LoadPrefix + "Interrupt"), new LocalizedSensorName(SensorNameKey.ThreadInterruptUsageNumber, processor.GlobalIndex), SensorType.Load, HardwareUnits.Percent);
                        AddSensor(ThreadID(processor, HardwareSensorID.LoadPrefix + "DPC"      ), new LocalizedSensorName(SensorNameKey.ThreadDpcUsageNumber      , processor.GlobalIndex), SensorType.Load, HardwareUnits.Percent);
                    }
                }

                foreach (var core in _coreGroups)
                {
                    AddSensor(CoreID(core.Key, "Load"), new LocalizedSensorName(SensorNameKey.CoreUsageNumber, core.Key), SensorType.Load, HardwareUnits.Percent);
                }
            }

            if (_options.IncludeClockSensors)
            {
                // Package aggregates use stable IDs while per-core sensors follow the topology
                // groups established during CPU detection.
                AddSensor(PackageID(HardwareSensorID.ClockPrefix + "Nominal"         ), SensorNameKey.NominalClock         , SensorType.Clock, HardwareUnits.Hertz);
                AddSensor(PackageID(HardwareSensorID.ClockPrefix + "Bus"             ), SensorNameKey.BusClock             , SensorType.Clock, HardwareUnits.Hertz);
                AddSensor(PackageID(HardwareSensorID.ClockPrefix + "EffectiveAverage"), SensorNameKey.AverageEffectiveClock, SensorType.Clock, HardwareUnits.Hertz);
                AddSensor(PackageID("ActiveCoreAverage")                              , SensorNameKey.AverageActiveCores   , SensorType.Level, HardwareUnits.None );

                // Register clock and optional ratio sensors for each physical core group.
                foreach (var core in _coreGroups)
                {
                    AddSensor(CoreID(core.Key, "Clock"         ), new LocalizedSensorName(SensorNameKey.CoreClockNumber         , core.Key), SensorType.Clock, HardwareUnits.Hertz);
                    AddSensor(CoreID(core.Key, "EffectiveClock"), new LocalizedSensorName(SensorNameKey.CoreEffectiveClockNumber, core.Key), SensorType.Clock, HardwareUnits.Hertz);

                    if (_options.IncludeRatioSensors)
                    {
                        AddSensor(CoreID(core.Key, "Ratio"), new LocalizedSensorName(SensorNameKey.CoreRatioNumber, core.Key), SensorType.Level, HardwareUnits.None);
                    }
                }
            }

            if (_options.IncludeTemperatureSensors)
            {
                // Intel exposes per-core distance-to-target values; AMD instead supplies its
                // package/CCD temperature hierarchy, so their sensor sets cannot be identical.
                AddSensor(PackageID(HardwareSensorID.TemperaturePrefix + "Package"), SensorNameKey.CpuPackage, SensorType.Temperature, HardwareUnits.Celsius);

                if (_identity.Vendor == CPUVendor.Intel)
                {
                    AddSensor(PackageID(HardwareSensorID.TemperaturePrefix + "MaximumCore"     ), SensorNameKey.CoreMax                              , SensorType.Temperature, HardwareUnits.Celsius);
                    AddSensor(PackageID(HardwareSensorID.TemperaturePrefix + "DistanceToTarget"), SensorNameKey.CpuPackageDistanceToTemperatureTarget, SensorType.Temperature, HardwareUnits.Celsius);

                    foreach (var core in _coreGroups)
                    {
                        AddSensor(CoreID(core.Key, "Temperature"                                          ), new LocalizedSensorName(SensorNameKey.CoreNumber              , core.Key) , SensorType.Temperature, HardwareUnits.Celsius);
                        AddSensor(CoreID(core.Key, HardwareSensorID.TemperaturePrefix + "DistanceToTarget"), new LocalizedSensorName(SensorNameKey.CoreDistanceToTjMaxNumber, core.Key), SensorType.Temperature, HardwareUnits.Celsius);
                    }
                }
                else if (_identity.Vendor == CPUVendor.Amd)
                {
                    AddSensor(PackageID(HardwareSensorID.TemperaturePrefix + "Tctl"    ), SensorNameKey.CpuTctl    , SensorType.Temperature, HardwareUnits.Celsius);
                    AddSensor(PackageID(HardwareSensorID.TemperaturePrefix + "Tdie"    ), SensorNameKey.CpuTdie    , SensorType.Temperature, HardwareUnits.Celsius);
                    AddSensor(PackageID(HardwareSensorID.TemperaturePrefix + "TctlTdie"), SensorNameKey.CpuTctlTdie, SensorType.Temperature, HardwareUnits.Celsius);

                    for (int i = 0; i < _options.MaximumAmdCCDSensors; ++i)
                    {
                        AddSensor(PackageID(HardwareSensorID.Temperature(HardwareSensorID.CombineSegments("CCD", i.ToString(CultureInfo.InvariantCulture)))), new LocalizedSensorName(SensorNameKey.CpuCcdTdieNumber, i + 1), SensorType.Temperature, HardwareUnits.Celsius);
                    }
                }
            }

            if (_options.IncludeVoltageSensors && _identity.Vendor == CPUVendor.Intel)
            {
                foreach (var core in _coreGroups)
                {
                    AddSensor(CoreID(core.Key, "Voltage"), new LocalizedSensorName(SensorNameKey.CoreVoltageNumber, core.Key), SensorType.Voltage, HardwareUnits.Volts);
                }
            }

            if (_options.IncludeEnergySensors)
            {
                // Energy counters are cumulative. Power sensors below are derived independently
                // and therefore retain separate IDs even when they describe the same domain.
                AddSensor(PackageID(HardwareSensorID.EnergyPrefix + "Package"), SensorNameKey.CpuPackageEnergy, SensorType.Energy, HardwareUnits.Joules);
                AddSensor(PackageID(HardwareSensorID.EnergyPrefix + "Cores"  ), SensorNameKey.CpuCoresEnergy  , SensorType.Energy, HardwareUnits.Joules);

                if (_identity.Vendor == CPUVendor.Intel)
                {
                    AddSensor(PackageID(HardwareSensorID.EnergyPrefix + "Graphics"), SensorNameKey.CpuGraphicsEnergy, SensorType.Energy, HardwareUnits.Joules);
                    AddSensor(PackageID(HardwareSensorID.EnergyPrefix + "Memory"  ), SensorNameKey.MemoryEnergy     , SensorType.Energy, HardwareUnits.Joules);
                    AddSensor(PackageID(HardwareSensorID.EnergyPrefix + "Platform"), SensorNameKey.PlatformEnergy   , SensorType.Energy, HardwareUnits.Joules);
                }
                else if (_identity.Vendor == CPUVendor.Amd)
                {
                    foreach (var core in _coreGroups)
                    {
                        AddSensor(CoreID(core.Key, "Energy"), new LocalizedSensorName(SensorNameKey.CoreEnergyNumber, core.Key), SensorType.Energy, HardwareUnits.Joules);
                    }
                }
            }

            if (_options.IncludePowerSensors)
            {
                AddSensor(PackageID(HardwareSensorID.PowerPrefix + "Package"), SensorNameKey.CpuPackagePower, SensorType.Power, HardwareUnits.Watts);

                var corePowerName = _identity.Vendor == CPUVendor.Intel
                    ? SensorNameKey.IaCoresPower
                    : SensorNameKey.CpuCoresPower;

                AddSensor(PackageID(HardwareSensorID.PowerPrefix + "Cores"), corePowerName, SensorType.Power, HardwareUnits.Watts);

                if (_identity.Vendor == CPUVendor.Intel)
                {
                    AddSensor(PackageID(HardwareSensorID.PowerPrefix + "Graphics"), SensorNameKey.GtCoresPower         , SensorType.Power, HardwareUnits.Watts);
                    AddSensor(PackageID(HardwareSensorID.PowerPrefix + "Memory"  ), SensorNameKey.TotalDramPower       , SensorType.Power, HardwareUnits.Watts);
                    AddSensor(PackageID(HardwareSensorID.PowerPrefix + "Platform"), SensorNameKey.TotalSystemPower     , SensorType.Power, HardwareUnits.Watts);
                    AddSensor(PackageID(HardwareSensorID.PowerPrefix + "Limit1"  ), SensorNameKey.CpuPackagePowerLimit1, SensorType.Power, HardwareUnits.Watts);
                    AddSensor(PackageID(HardwareSensorID.PowerPrefix + "Limit2"  ), SensorNameKey.CpuPackagePowerLimit2, SensorType.Power, HardwareUnits.Watts);
                }
                else if (_identity.Vendor == CPUVendor.Amd)
                {
                    if (IsFamily15AmdPowerFamily(_identity.Family))
                    {
                        AddSensor(PackageID(HardwareSensorID.PowerPrefix + "CPU"), SensorNameKey.CpuPower, SensorType.Power, HardwareUnits.Watts);
                    }

                    foreach (var core in _coreGroups)
                    {
                        AddSensor(CoreID(core.Key, "Power"), new LocalizedSensorName(SensorNameKey.CorePowerNumber, core.Key), SensorType.Power, HardwareUnits.Watts);
                    }
                }
            }

            if (_options.IncludeResidencySensors && _identity.Vendor == CPUVendor.Intel)
            {
                foreach (var core in _coreGroups)
                {
                    AddSensor(CoreID(core.Key, HardwareSensorID.Residency("C3")), new LocalizedSensorName(SensorNameKey.CoreC3ResidencyNumber, core.Key), SensorType.Load, HardwareUnits.Percent);
                    AddSensor(CoreID(core.Key, HardwareSensorID.Residency("C6")), new LocalizedSensorName(SensorNameKey.CoreC6ResidencyNumber, core.Key), SensorType.Load, HardwareUnits.Percent);
                    AddSensor(CoreID(core.Key, HardwareSensorID.Residency("C7")), new LocalizedSensorName(SensorNameKey.CoreC7ResidencyNumber, core.Key), SensorType.Load, HardwareUnits.Percent);
                }
            }

            if (_options.IncludeStatusSensors && _identity.Vendor == CPUVendor.Intel)
            {
                AddSensor(PackageID(HardwareSensorID.StatusPrefix + "ThermalThrottling"  ), SensorNameKey.PackageRingThermalThrottling  , SensorType.Level, HardwareUnits.None);
                AddSensor(PackageID(HardwareSensorID.StatusPrefix + "CriticalTemperature"), SensorNameKey.PackageRingCriticalTemperature, SensorType.Level, HardwareUnits.None);
                AddSensor(PackageID(HardwareSensorID.StatusPrefix + "PowerLimit"         ), SensorNameKey.PackageRingPowerLimitExceeded , SensorType.Level, HardwareUnits.None);

                foreach (var core in _coreGroups)
                {
                    AddSensor(CoreID(core.Key, HardwareSensorID.StatusPrefix + "ThermalThrottling"  ), new LocalizedSensorName(SensorNameKey.CoreThermalThrottlingNumber  , core.Key), SensorType.Level, HardwareUnits.None);
                    AddSensor(CoreID(core.Key, HardwareSensorID.StatusPrefix + "CriticalTemperature"), new LocalizedSensorName(SensorNameKey.CoreCriticalTemperatureNumber, core.Key), SensorType.Level, HardwareUnits.None);
                    AddSensor(CoreID(core.Key, HardwareSensorID.StatusPrefix + "PowerLimit"         ), new LocalizedSensorName(SensorNameKey.CorePowerLimitExceededNumber , core.Key), SensorType.Level, HardwareUnits.None);
                }
            }
        }

        /// <summary>
        /// Initializes frequency information.
        /// </summary>
        private void InitializeFrequencyInformation()
        {
            var target = _identity.LogicalProcessors[0].Target;

            if (_identity.MaximumBasicLeaf >= 0x15 && _access.TryExecuteCPUID(target, 0x15, 0, out var timing, out _)
             && timing.Eax != 0
             && timing.Ebx != 0
             && timing.Ecx != 0)
            {
                _timestampClockHz = timing.Ecx * (double)timing.Ebx / timing.Eax;
            }

            if (_identity.MaximumBasicLeaf >= 0x16 && _access.TryExecuteCPUID(target, 0x16, 0, out var frequency, out _) && frequency.Eax != 0)
            {
                _nominalClockHz = frequency.Eax * 1_000_000.0;
            }

            if (!_timestampClockHz.HasValue)
            {
                if (_access.TryMeasureClock(target, CPUClockMeasurementKind.TimestampCounter, _options.ClockMeasurementDurationMicroseconds, out var measurement, out _))
                {
                    var elapsedSeconds = measurement.ElapsedNanoseconds / 1_000_000_000.0;

                    if (elapsedSeconds > 0 && measurement.TimestampEnd >= measurement.TimestampStart)
                    {
                        _timestampClockHz = (measurement.TimestampEnd - measurement.TimestampStart) / elapsedSeconds;
                    }
                }
            }

            if (!_nominalClockHz.HasValue)
            {
                _nominalClockHz = _timestampClockHz;
            }

            if (_identity.Vendor == CPUVendor.Intel && _nominalClockHz.HasValue && _access.TryReadMSR(target, MsrPlatformInfo, out var platformInfo, out _))
            {
                var maximumNonTurboRatio = (platformInfo >> 8) & 0xFF;

                if (maximumNonTurboRatio != 0)
                {
                    _busClockHz = _nominalClockHz.Value / maximumNonTurboRatio;
                }
            }
            else if (_useAmdLegacyClock)
            {
                InitializeAmdLegacyBusClock(target);
            }
        }

        /// <summary>
        /// Reads the optional Family 14h PLL register and derives the reference clock from successful calibration samples.
        /// </summary>
        /// <param name="target">The logical processor used for the calibration samples.</param>
        private void InitializeAmdLegacyBusClock(CPULogicalProcessorTarget target)
        {
            if (_identity.Family == 0x14)
            {
                var device = AmdMiscControlBaseDevice + _identity.PackageID;

                if (device > 0x1F
                 || !_access.TryReadAmdPciConfig(AmdMiscControlBus, (byte)device, AmdMiscControlFunction,
                     AmdLegacyClockDecoder.Family14ClockTimingControlRegister, sizeof(uint), out var register, out _))
                {
                    return;
                }

                _amdLegacyClockTimingControl = register;
            }

            var samples = new double[AmdLegacyClockDecoder.CalibrationSampleCount];
            int count = 0;

            // Keep each successful reference clock sample for the median calculation.
            for (int index = 0; index < AmdLegacyClockDecoder.CalibrationAttemptCount && count < samples.Length; ++index)
            {
                if (_access.TryMeasureClock(target, CPUClockMeasurementKind.AmdLegacyBusCalibration,
                    AmdLegacyClockDecoder.CalibrationDurationMicroseconds, out var measurement, out _)
                 && AmdLegacyClockDecoder.DecodeReferenceClockHz(_identity.Family, measurement, _amdLegacyClockTimingControl) is double frequency)
                {
                    samples[count++] = frequency;
                }
            }

            _busClockHz = AmdLegacyClockDecoder.GetMedianReferenceClockHz(samples, count);
        }

        /// <summary>
        /// Initializes vendor information.
        /// </summary>
        private void InitializeVendorInformation()
        {
            var target = _identity.LogicalProcessors[0].Target;

            if (_identity.Vendor == CPUVendor.Intel)
            {
                // Intel encodes TjMax in bits 23:16; reject implausible firmware values before using it.
                if (_access.TryReadMSR(target, MsrIa32TemperatureTarget, out var targetRegister, out _))
                {
                    var value = (targetRegister >> 16) & 0xFF;

                    if (value >= 60 && value <= 125)
                    {
                        _tjMaxCelsius = value;
                    }
                }

                // RAPL counters are unitless until scaled by the vendor-specific power-unit MSR.
                if (_access.TryReadMSR(target, MsrRaplPowerUnit, out var unitRegister, out _))
                {
                    _energyUnitJoules = CPUValueDecoder.DecodeEnergyUnit(unitRegister);
                    _powerUnitWatts   = CPUValueDecoder.DecodePowerUnit(unitRegister);
                }
            }
            else if (_identity.Vendor == CPUVendor.Amd && _access.TryReadMSR(target, MsrAmdPowerUnit, out var unitRegister, out _))
            {
                _energyUnitJoules = CPUValueDecoder.DecodeEnergyUnit(unitRegister);
                _powerUnitWatts   = CPUValueDecoder.DecodePowerUnit(unitRegister);
            }
        }

        /// <summary>
        /// Selects the logical processors needed to fill missing core or package clocks.
        /// </summary>
        /// <returns>The processor indexes whose current frequency is needed.</returns>
        private IReadOnlyList<int> GetLinuxFrequencyFallbackProcessorIndexes()
        {
            if (!_options.IncludeClockSensors)
            {
                return Array.Empty<int>();
            }

            var readPackageClock = !_useAmdLegacyClock
                                && NeedsFallbackValue(PackageID(HardwareSensorID.ClockPrefix + "EffectiveAverage"));
            List<int> processorIndexes = null;

            // Keep all cores in the fallback package average, or select only cores lacking a primary clock.
            foreach (var core in _coreGroups)
            {
                if (!readPackageClock && !NeedsFallbackValue(CoreID(core.Key, "Clock")))
                {
                    continue;
                }

                processorIndexes ??= new List<int>();

                // Include each sibling thread in the representative clock for this physical core.
                foreach (var processor in core.Value)
                {
                    processorIndexes.Add(processor.GlobalIndex);
                }
            }

            return processorIndexes ?? (IReadOnlyList<int>)Array.Empty<int>();
        }

        /// <summary>
        /// Determines whether a registered sensor lacks a current primary reading.
        /// </summary>
        /// <param name="sensorID">The registered sensor identifier.</param>
        /// <returns><see langword="true"/> when the sensor exists and has no current value.</returns>
        private bool NeedsFallbackValue(string sensorID)
        {
            return _sensors.TryGet(sensorID, out var sensor) && !sensor.Value.HasValue;
        }

        /// <summary>
        /// Determines whether any temperature supported by the hwmon fallback is missing.
        /// </summary>
        /// <returns><see langword="true"/> when hwmon can supply a missing temperature channel.</returns>
        private bool NeedsLinuxTemperatureFallback()
        {
            if (_identity.Vendor == CPUVendor.Intel)
            {
                if (NeedsFallbackValue(PackageID(HardwareSensorID.TemperaturePrefix + "Package"))
                 || NeedsFallbackValue(PackageID(HardwareSensorID.TemperaturePrefix + "MaximumCore")))
                {
                    return true;
                }

                // Check per-core temperature channels separately from the package and maximum readings.
                foreach (var coreID in _coreGroups.Keys)
                {
                    if (NeedsFallbackValue(CoreID(coreID, "Temperature")))
                    {
                        return true;
                    }
                }
            }
            else if (_identity.Vendor == CPUVendor.Amd)
            {
                if (NeedsFallbackValue(PackageID(HardwareSensorID.TemperaturePrefix + "Tctl"))
                 || NeedsFallbackValue(PackageID(HardwareSensorID.TemperaturePrefix + "Tdie"))
                 || NeedsFallbackValue(PackageID(HardwareSensorID.TemperaturePrefix + "TctlTdie")))
                {
                    return true;
                }

                // Check every configured CCD channel because hwmon can supply values absent from SMN.
                for (int index = 0; index < _options.MaximumAmdCCDSensors; ++index)
                {
                    var ccd = HardwareSensorID.CombineSegments("CCD", index.ToString(CultureInfo.InvariantCulture));

                    if (NeedsFallbackValue(PackageID(HardwareSensorID.Temperature(ccd))))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        /// <summary>
        /// Retrieves Linux sysfs root.
        /// </summary>
        /// <param name="options">The options that control the operation.</param>
        /// <returns>The requested Linux sysfs root.</returns>
        private static string GetLinuxSysfsRoot(CPUHardwareProviderOptions options)
        {
            return options.LinuxSysfsRoot;
        }

        /// <summary>
        /// Refreshes core register sensors.
        /// </summary>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private bool RefreshCoreRegisterSensors()
        {
            double effectiveClockSum       = 0;
            int    effectiveClockCount     = 0;
            double activeCoreFractionTotal = 0;
            int    activeCoreFractionCount = 0;

            Span<uint> registers = stackalloc uint[CoreMSRBatchCapacity];
            Span<CPUMsrReadResult> samples = stackalloc CPUMsrReadResult[CoreMSRBatchCapacity];

            int registerCount = 0;
            var intel = _identity.Vendor == CPUVendor.Intel;

            var isAmdFamily10Clock = _useAmdLegacyClock && _identity.Family == AmdFamily10;
            var validateAmdFamily10Counters = isAmdFamily10Clock && !_useAmdFamily10EffectiveClockMeasurement;

            var counterLogger = isAmdFamily10Clock && HardwareAssemblyLog<CPUMonitor>.Logger
                is { IsEnabled: true, LogLevel: LogLevel.Trace } logger
                    ? logger
                    : null;

            var includeResidency = intel && _options.IncludeResidencySensors;
            var includeTimestamp = (_options.IncludeClockSensors && !_useAmdFamily10EffectiveClockMeasurement) || includeResidency;

            int performanceStatusIndex = -1;
            int clockIndex             = -1;
            int residencyIndex         = -1;
            int cofVidIndex            = -1;
            int hardwareConfigIndex    = -1;

            // Build one request layout for the enabled register groups and reuse it for every core.
            if (includeTimestamp)
            {
                registers[registerCount++] = MsrTimestampCounter;
            }

            if (intel && (_options.IncludeClockSensors && _busClockHz.HasValue || _options.IncludeVoltageSensors))
            {
                performanceStatusIndex = registerCount;
                registers[registerCount++] = MsrIa32PerfStatus;
            }

            if (_options.IncludeClockSensors && !_useAmdFamily10EffectiveClockMeasurement)
            {
                // The driver can sample adjacent APERF and MPERF reads together on the target core.
                clockIndex = registerCount;
                registers[registerCount++] = MsrIa32Aperf;
                registers[registerCount++] = MsrIa32Mperf;
            }

            if (_useAmdLegacyClock)
            {
                cofVidIndex = registerCount;
                registers[registerCount++] = AmdLegacyClockDecoder.CofVidStatusRegister;
            }

            if (validateAmdFamily10Counters)
            {
                hardwareConfigIndex = registerCount;
                registers[registerCount++] = MsrAmdHardwareConfiguration;
            }

            if (includeResidency)
            {
                residencyIndex = registerCount;
                registers[registerCount++] = MsrCoreC3Residency;
                registers[registerCount++] = MsrCoreC6Residency;
                registers[registerCount++] = MsrCoreC7Residency;
            }

            // Sample each core on its first logical processor and update only the sensors with usable results.
            foreach (var core in _coreGroups)
            {
                if (_useAmdFamily10EffectiveClockMeasurement
                 && ReadAmdFamily10EffectiveClock(core.Key, core.Value[0].Target, counterLogger) is double measuredClock)
                {
                    SetValue(CoreID(core.Key, "EffectiveClock"), measuredClock);
                    effectiveClockSum += measuredClock;

                    ++effectiveClockCount;
                }

                if (registerCount == 0)
                {
                    continue;
                }

                if (!_access.TryReadMSRs(core.Value[0].Target, registers.Slice(0, registerCount), samples, out var failure))
                {
                    if (validateAmdFamily10Counters)
                    {
                        _previousClockCounters.Remove(core.Key);

                        if (ShouldTraceAmdFamily10Counters(counterLogger, core.Key))
                        {
                            counterLogger.Log(LogLevel.Trace, "AMD Family 10h clocks",
                                FormattableString.Invariant($"Package {_identity.PackageID} core {core.Key} MSR batch unavailable: {failure?.ToString() ?? "(no transport details)"}"));
                        }
                    }

                    continue;
                }

                var timestamp = includeTimestamp && samples[0].Succeeded ? samples[0].Value : 0;

                bool  hasPerformanceStatus = performanceStatusIndex >= 0 && samples[performanceStatusIndex].Succeeded;
                ulong performanceStatus    = hasPerformanceStatus ? samples[performanceStatusIndex].Value : 0;

                if (clockIndex >= 0)
                {
                    var aperfSample = samples[clockIndex];
                    var mperfSample = samples[clockIndex + 1];

                    if (validateAmdFamily10Counters)
                    {
                        var config    = samples[hardwareConfigIndex];
                        var tscSample = samples[0];

                        if (config.Succeeded && (config.Value & AmdCoreTimestampReferenceMask) != 0
                         && aperfSample.Succeeded && mperfSample.Succeeded && tscSample.Succeeded)
                        {
                            var current = new CounterState(aperfSample.Value, mperfSample.Value, timestamp);

                            if (TryGetAmdFamily10EffectiveClock(core.Key, current, counterLogger, out var effectiveClock, out var activeFraction))
                            {
                                SetValue(CoreID(core.Key, "EffectiveClock"), effectiveClock);

                                effectiveClockSum       += effectiveClock;
                                activeCoreFractionTotal += activeFraction;

                                ++effectiveClockCount;
                                ++activeCoreFractionCount;
                            }
                        }
                        else
                        {
                            _previousClockCounters.Remove(core.Key);

                            if (ShouldTraceAmdFamily10Counters(counterLogger, core.Key))
                            {
                                counterLogger.Log(LogLevel.Trace, "AMD Family 10h clocks",
                                    FormattableString.Invariant($"Package {_identity.PackageID} core {core.Key} counter sample unusable: TSC={tscSample.Value} status=0x{tscSample.StatusCode:X8}; APERF={aperfSample.Value} status=0x{aperfSample.StatusCode:X8}; MPERF={mperfSample.Value} status=0x{mperfSample.StatusCode:X8}; HWCR=0x{config.Value:X16} status=0x{config.StatusCode:X8}."));
                            }
                        }
                    }
                    else if (aperfSample.Succeeded && mperfSample.Succeeded)
                    {
                        var aperf = aperfSample.Value;
                        var mperf = mperfSample.Value;

                        if (_previousClockCounters.TryGetValue(core.Key, out var previous))
                        {
                            // Unsigned subtraction intentionally handles architectural counter wraparound.
                            var timestampDelta = timestamp != 0 && previous.Timestamp != 0
                                ? unchecked(timestamp - previous.Timestamp)
                                : 0;
                            var mperfDelta     = unchecked(mperf     - previous.Mperf    );
                            var aperfDelta     = unchecked(aperf     - previous.Aperf    );

                            if (!_useAmdLegacyClock && mperfDelta != 0 && _nominalClockHz.HasValue)
                            {
                                var averageClock = _nominalClockHz.Value * aperfDelta / mperfDelta;

                                if (averageClock > 0 && averageClock < 10_000_000_000.0)
                                {
                                    SetValue(CoreID(core.Key, "Clock"), averageClock);

                                    if (_options.IncludeRatioSensors && _busClockHz.HasValue && _busClockHz.Value > 0)
                                    {
                                        SetValue(CoreID(core.Key, "Ratio"), averageClock / _busClockHz.Value);
                                    }
                                }
                            }

                            if (_timestampClockHz.HasValue)
                            {
                                var effectiveClock = CPUValueDecoder.CalculateEffectiveClock(aperfDelta, timestampDelta, _timestampClockHz.Value);

                                SetValue(CoreID(core.Key, "EffectiveClock"), effectiveClock);

                                if (effectiveClock.HasValue)
                                {
                                    effectiveClockSum += effectiveClock.Value;
                                    effectiveClockCount++;
                                }
                            }

                            if (timestampDelta != 0)
                            {
                                var activeFraction = MathEx.Clamp(mperfDelta / (double)timestampDelta, 0.0, 1.0);

                                activeCoreFractionTotal += activeFraction;
                                activeCoreFractionCount++;
                            }
                        }

                        _previousClockCounters[core.Key] = new CounterState(aperf, mperf, timestamp);
                    }

                    if (hasPerformanceStatus && _busClockHz.HasValue)
                    {
                        var ratio = (performanceStatus >> 8) & 0xFF;

                        if (ratio != 0 && !_sensors[CoreID(core.Key, "Clock")].Value.HasValue)
                        {
                            SetValue(CoreID(core.Key, "Clock"), ratio * _busClockHz.Value);

                            if (_options.IncludeRatioSensors)
                            {
                                SetValue(CoreID(core.Key, "Ratio"), ratio);
                            }
                        }
                    }
                }

                if (cofVidIndex >= 0 && samples[cofVidIndex].Succeeded)
                {
                    var cofVid = unchecked((uint)samples[cofVidIndex].Value);

                    if (AmdLegacyClockDecoder.DecodeCoreMultiplier(_identity.Family, cofVid, _amdLegacyClockTimingControl) is double ratio)
                    {
                        var referenceClock = _busClockHz ?? AmdLegacyClockDecoder.GetNominalReferenceClockHz(_identity.Family);

                        if (referenceClock.HasValue)
                        {
                            SetValue(CoreID(core.Key, "Clock"), ratio * referenceClock.Value);
                        }

                        if (_options.IncludeRatioSensors)
                        {
                            SetValue(CoreID(core.Key, "Ratio"), ratio);
                        }
                    }
                }

                if (_options.IncludeVoltageSensors && hasPerformanceStatus)
                {
                    SetValue(CoreID(core.Key, "Voltage"), CPUValueDecoder.DecodeIntelVoltage(performanceStatus));
                }

                if (residencyIndex >= 0 && timestamp != 0)
                {
                    RefreshResidency(core.Key, "C3", samples[residencyIndex], timestamp);
                    RefreshResidency(core.Key, "C6", samples[residencyIndex + 1], timestamp);
                    RefreshResidency(core.Key, "C7", samples[residencyIndex + 2], timestamp);
                }
            }

            SetValue(PackageID(HardwareSensorID.ClockPrefix + "Nominal"         ), _nominalClockHz);
            SetValue(PackageID(HardwareSensorID.ClockPrefix + "Bus"             ), _busClockHz    );

            var requiredSamples = isAmdFamily10Clock ? _coreGroups.Count : 1;

            SetValue(PackageID(HardwareSensorID.ClockPrefix + "EffectiveAverage"), effectiveClockCount     >=
                requiredSamples ? effectiveClockSum / effectiveClockCount : (double?)null);

            SetValue(PackageID("ActiveCoreAverage"                              ), activeCoreFractionCount >=
                requiredSamples ? activeCoreFractionTotal                 : (double?)null);

            return true;
        }

        /// <summary>
        /// Reads the driver's non-halted cycle interval and calculates the Family 10h effective clock.
        /// </summary>
        /// <param name="coreID">The physical core associated with the measurement.</param>
        /// <param name="target">The logical processor on which the driver reads the counter.</param>
        /// <param name="counterLogger">The trace logger, or null if counter diagnostics are disabled.</param>
        /// <returns>The elapsed-time average core frequency in hertz, or null when no valid interval was measured.</returns>
        private double? ReadAmdFamily10EffectiveClock(int coreID, CPULogicalProcessorTarget target, Logger counterLogger)
        {
            if (!_access.TryMeasureClock(target, CPUClockMeasurementKind.AmdFamily10EffectiveClock, 0, out var measurement, out var failure))
            {
                if (ShouldTraceAmdFamily10Counters(counterLogger, coreID))
                {
                    counterLogger.Log(LogLevel.Trace, "AMD Family 10h clocks",
                        FormattableString.Invariant($"Package {_identity.PackageID} core {coreID} non-halted cycle counter unavailable: {failure?.ToString() ?? "(no transport details)"}"));
                }

                return null;
            }

            var referenceClock = _busClockHz ?? AmdLegacyClockDecoder.GetNominalReferenceClockHz(_identity.Family);

            var effectiveClock = referenceClock.HasValue
                ? CPUValueDecoder.CalculateAmdFamily10NonHaltedEffectiveClock(
                    measurement.CounterStart, measurement.CounterEnd, measurement.ElapsedNanoseconds, referenceClock.Value)
                : null;

            if (ShouldTraceAmdFamily10Counters(counterLogger, coreID))
            {
                counterLogger.Log(LogLevel.Trace, "AMD Family 10h clocks",
                    FormattableString.Invariant($"Package {_identity.PackageID} core {coreID}: non-halted cycles={measurement.CounterStart}->{measurement.CounterEnd}, elapsed ns={measurement.ElapsedNanoseconds}, effective Hz={effectiveClock?.ToString(CultureInfo.InvariantCulture) ?? "(unavailable)"}."));
            }

            return effectiveClock;
        }

        /// <summary>
        /// Updates the Family 10h counter baseline and calculates a core's effective clock from a valid interval.
        /// </summary>
        /// <param name="coreID">The physical core whose counters were read.</param>
        /// <param name="current">The APERF, MPERF and TSC readings from the current refresh.</param>
        /// <param name="counterLogger">The trace logger, or null if counter diagnostics are disabled.</param>
        /// <param name="effectiveClock">Receives the elapsed-time average clock in hertz.</param>
        /// <param name="activeFraction">Receives the fraction of the interval spent active.</param>
        /// <returns>Whether both readings describe a coherent interval.</returns>
        private bool TryGetAmdFamily10EffectiveClock(int coreID, CounterState current, Logger counterLogger, out double effectiveClock, out double activeFraction)
        {
            effectiveClock = 0;
            activeFraction = 0;

            var hasPrevious = _previousClockCounters.TryGetValue(coreID, out var previous);
            _previousClockCounters[coreID] = current;

            if (!hasPrevious)
            {
                return false;
            }

            var referenceClock = _busClockHz ?? AmdLegacyClockDecoder.GetNominalReferenceClockHz(_identity.Family);
            string rejection   = null;

            if (current.Timestamp <= previous.Timestamp || current.Aperf < previous.Aperf || current.Mperf < previous.Mperf)
            {
                rejection = "Non-monotonic counters";
            }
            else if (!_timestampClockHz.HasValue || !referenceClock.HasValue)
            {
                rejection = "Missing frequency reference";
            }
            else if (!CPUValueDecoder.TryCalculateAmdFamily10EffectiveClock(
                current.Aperf - previous.Aperf,
                current.Mperf - previous.Mperf,
                current.Timestamp - previous.Timestamp,
                _timestampClockHz.Value,
                referenceClock.Value,
                out effectiveClock,
                out activeFraction))
            {
                rejection = "Incoherent interval";
            }

            if (ShouldTraceAmdFamily10Counters(counterLogger, coreID))
            {
                var tscDelta   = FormatCounterDelta(previous.Timestamp, current.Timestamp);
                var aperfDelta = FormatCounterDelta(previous.Aperf    , current.Aperf    );
                var mperfDelta = FormatCounterDelta(previous.Mperf    , current.Mperf    );

                counterLogger.Log(LogLevel.Trace, "AMD Family 10h clocks",
                    FormattableString.Invariant($"Package {_identity.PackageID} core {coreID}: {rejection ?? "Accepted"}; TSC={previous.Timestamp}->{current.Timestamp} delta={tscDelta}, APERF={previous.Aperf}->{current.Aperf} delta={aperfDelta}, MPERF={previous.Mperf}->{current.Mperf} delta={mperfDelta}; TSC Hz={_timestampClockHz}, reference Hz={referenceClock}, effective Hz={effectiveClock}, active fraction={activeFraction}."));
            }

            return rejection == null;
        }

        /// <summary>
        /// Reserves one rate-limited counter trace entry for the core.
        /// </summary>
        /// <param name="counterLogger">The trace logger, or null if counter diagnostics are disabled.</param>
        /// <param name="coreID">The physical core receiving the trace entry.</param>
        /// <returns>Whether the core can emit a new trace entry.</returns>
        private bool ShouldTraceAmdFamily10Counters(Logger counterLogger, int coreID)
        {
            if (counterLogger == null)
            {
                return false;
            }

            _lastAmdFamily10CounterTrace ??= new Dictionary<int, long>();

            var now = Stopwatch.GetTimestamp();

            if (_lastAmdFamily10CounterTrace.TryGetValue(coreID, out var previous)
             && now - previous < Stopwatch.Frequency * AmdFamily10CounterTraceIntervalSeconds)
            {
                return false;
            }

            _lastAmdFamily10CounterTrace[coreID] = now;

            return true;
        }

        /// <summary>
        /// Formats a counter difference with its sign and full unsigned magnitude.
        /// </summary>
        /// <param name="previous">The previous counter reading.</param>
        /// <param name="current">The current counter reading.</param>
        /// <returns>The invariant signed decimal difference.</returns>
        private static string FormatCounterDelta(ulong previous, ulong current)
        {
            if (current < previous)
            {
                return "-" + (previous - current).ToString(CultureInfo.InvariantCulture);
            }

            return (current - previous).ToString(CultureInfo.InvariantCulture);
        }

        /// <summary>
        /// Samples complete aggregate Intel last-level cache-miss totals per package.
        /// </summary>
        /// <returns><see langword="true"/> when every logical processor was sampled successfully.</returns>
        private bool RefreshIntelLastLevelCacheMisses()
        {
            var now = Stopwatch.GetTimestamp();

            if (_lastCacheMissSampleTimestamp != 0
             && (now - _lastCacheMissSampleTimestamp) / (double)Stopwatch.Frequency < CacheMissSampleIntervalSeconds)
            {
                SetValue(PackageID("LastLevelCacheMisses"), _lastCacheMissRate);
                return _lastCacheMissRate.HasValue;
            }

            _lastCacheMissSampleTimestamp = now;

            double aggregateRate = 0;
            int completed = 0;

            var failed = new List<CPULogicalProcessor>();

            // A package total is published only if every logical processor produced a valid sample.
            foreach (var processor in _identity.LogicalProcessors)
            {
                if (TryMeasureIntelLastLevelCacheMissRate(processor.Target, out var rate))
                {
                    aggregateRate += rate;
                    ++completed;
                }
                else
                {
                    failed.Add(processor);
                }
            }

            // A busy PMU on one logical processor must not prevent the others from being sampled. Retry transient
            // failures after the first pass, but never extrapolate a package total from an incomplete set.
            foreach (var processor in failed)
            {
                if (TryMeasureIntelLastLevelCacheMissRate(processor.Target, out var rate))
                {
                    aggregateRate += rate;
                    ++completed;
                }
            }

            _lastCacheMissRate = completed > 0 && completed == _identity.LogicalProcessors.Count ? aggregateRate : null;

            SetValue(PackageID("LastLevelCacheMisses"), _lastCacheMissRate);

            return _lastCacheMissRate.HasValue;
        }

        /// <summary>
        /// Attempts to sample one logical processor's last-level cache-miss rate.
        /// </summary>
        /// <param name="target">The processor to sample.</param>
        /// <param name="rate">Receives cache misses per second.</param>
        /// <returns><see langword="true"/> when the PMU returned a valid sample.</returns>
        private bool TryMeasureIntelLastLevelCacheMissRate(CPULogicalProcessorTarget target, out double rate)
        {
            rate = 0;

            if (!_access.TryMeasureClock(
                target,
                CPUClockMeasurementKind.IntelLastLevelCacheMisses,
                CacheMissSampleDurationMicroseconds,
                out var sample,
                out _))
            {
                return false;
            }

            if (sample.ElapsedNanoseconds == 0 || sample.CounterEnd < sample.CounterStart)
            {
                return false;
            }

            rate = (sample.CounterEnd - sample.CounterStart) * 1000000000.0 / sample.ElapsedNanoseconds;

            return !double.IsNaN(rate) && !double.IsInfinity(rate);
        }

        /// <summary>
        /// Refreshes Intel sensors.
        /// </summary>
        /// <returns><see langword="true"/> when at least one Intel sensor was read.</returns>
        private bool RefreshIntelSensors()
        {
            double? maximumCoreTemperature = null;
            bool thermalThrottling   = false;
            bool criticalTemperature = false;
            bool corePowerLimit      = false;

            // Core thermal-status registers expose both the temperature delta to TjMax and sticky limit indicators.
            if (_options.IncludeTemperatureSensors || _options.IncludeStatusSensors)
            {
                // Read and decode the thermal status register of every physical core that responds.
                foreach (var core in _coreGroups)
                {
                    if (!_access.TryReadMSR(core.Value[0].Target, MsrIa32ThermStatus, out var status, out _))
                    {
                        continue;
                    }

                    var temperature = _tjMaxCelsius.HasValue ? CPUValueDecoder.DecodeIntelTemperature(status, _tjMaxCelsius.Value) : null;

                    SetValue(CoreID(core.Key, "Temperature"                                          ), temperature                                                   );
                    SetValue(CoreID(core.Key, HardwareSensorID.TemperaturePrefix + "DistanceToTarget"), CPUValueDecoder.DecodeIntelDistanceToTemperatureTarget(status));

                    if (temperature.HasValue)
                    {
                        if (!maximumCoreTemperature.HasValue
                         || double.IsNaN(maximumCoreTemperature.Value)
                         || temperature.Value > maximumCoreTemperature.Value)
                        {
                            // Match Enumerable.Max semantics: retain NaN only when no numeric sample is available.
                            maximumCoreTemperature = temperature.Value;
                        }
                    }

                    var currentThermal    = (status & 1UL) != 0;
                    var currentCritical   = (status & (1UL << 4)) != 0;
                    var currentPowerLimit = (status & (1UL << 10)) != 0;

                    thermalThrottling   |= currentThermal;
                    criticalTemperature |= currentCritical;
                    corePowerLimit      |= currentPowerLimit;

                    SetValue(CoreID(core.Key, HardwareSensorID.StatusPrefix + "ThermalThrottling"  ), currentThermal    ? 1 : 0);
                    SetValue(CoreID(core.Key, HardwareSensorID.StatusPrefix + "CriticalTemperature"), currentCritical   ? 1 : 0);
                    SetValue(CoreID(core.Key, HardwareSensorID.StatusPrefix + "PowerLimit"         ), currentPowerLimit ? 1 : 0);
                }

                if (_access.TryReadMSR(_identity.LogicalProcessors[0].Target, MsrIa32PackageThermStatus, out var packageStatus, out _))
                {
                    var packageTemperature = _tjMaxCelsius.HasValue ? CPUValueDecoder.DecodeIntelTemperature(packageStatus, _tjMaxCelsius.Value) : null;

                    SetValue(PackageID(HardwareSensorID.TemperaturePrefix + "Package"), packageTemperature);

                    thermalThrottling   |= (packageStatus & 1UL)         != 0;
                    criticalTemperature |= (packageStatus & (1UL << 4))  != 0;
                    corePowerLimit      |= (packageStatus & (1UL << 10)) != 0;
                }

                SetValue(PackageID(HardwareSensorID.TemperaturePrefix + "MaximumCore"), maximumCoreTemperature);
            }

            if (_options.IncludeStatusSensors)
            {
                if (_access.TryReadMSR(_identity.LogicalProcessors[0].Target, MsrCorePerfLimitReasons, out var limitReasons, out _))
                {
                    corePowerLimit    |= (limitReasons & 0x0000000000003D00UL) != 0;
                    thermalThrottling |= (limitReasons & 0x3UL               ) != 0;
                }

                SetValue(PackageID(HardwareSensorID.StatusPrefix + "ThermalThrottling"  ), thermalThrottling   ? 1 : 0);
                SetValue(PackageID(HardwareSensorID.StatusPrefix + "CriticalTemperature"), criticalTemperature ? 1 : 0);
                SetValue(PackageID(HardwareSensorID.StatusPrefix + "PowerLimit"         ), corePowerLimit      ? 1 : 0);
            }

            if (_options.IncludePowerSensors && _powerUnitWatts.HasValue && _access.TryReadMSR(_identity.LogicalProcessors[0].Target, MsrPackagePowerLimit, out var powerLimit, out _))
            {
                SetValue(PackageID(HardwareSensorID.PowerPrefix + "Limit1"), CPUValueDecoder.DecodeIntelPowerLimit(powerLimit, false, _powerUnitWatts.Value));
                SetValue(PackageID(HardwareSensorID.PowerPrefix + "Limit2"), CPUValueDecoder.DecodeIntelPowerLimit(powerLimit, true , _powerUnitWatts.Value));
            }

            // RAPL energy domains are cumulative counters; RefreshEnergyDomain converts counter deltas into power.
            if (_energyUnitJoules.HasValue)
            {
                RefreshEnergyDomain("Package" , MsrPackageEnergyStatus , _identity.LogicalProcessors[0].Target);
                RefreshEnergyDomain("Cores"   , MsrCoreEnergyStatus    , _identity.LogicalProcessors[0].Target);
                RefreshEnergyDomain("Graphics", MsrGraphicsEnergyStatus, _identity.LogicalProcessors[0].Target);
                RefreshEnergyDomain("Memory"  , MsrDramEnergyStatus    , _identity.LogicalProcessors[0].Target);
                RefreshEnergyDomain("Platform", MsrPlatformEnergyStatus, _identity.LogicalProcessors[0].Target);
            }

            return true;
        }

        /// <summary>
        /// Refreshes AMD sensors.
        /// </summary>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private bool RefreshAmdSensors()
        {
            // PMT telemetry is independent of the legacy SMN/MSR path and can supply newer family-specific readings.
            if (_options.IncludeAmdPmtSensors)
            {
                RefreshAmdPmtSensors();
            }

            if (_options.IncludeTemperatureSensors && ReadAmdThermalControl() is double packageTemperature)
            {
                SetValue(PackageID(HardwareSensorID.TemperaturePrefix + "TctlTdie"), packageTemperature);
            }

            // CCD sensors occupy a family-specific SMN register window rather than the package thermal-control register.
            if (_options.IncludeTemperatureSensors
             && AmdTemperatureConfigurationResolver.TryGetCcdTemperatureLayout(
                    _identity.Family,
                    _identity.Model,
                    out var ccdLayout))
            {
                var sensorCount = AmdTemperatureConfigurationResolver.GetCcdTemperatureSensorCount(
                    ccdLayout,
                    _amdPmtLayout,
                    _options.MaximumAmdCCDSensors);

                // Read each available CCD temperature register using the resolved family-specific layout.
                for (int i = 0; i < sensorCount; ++i)
                {
                    if (!_access.TryReadAmdSMN(
                        _options.AmdHostBridgeIndex,
                        AmdThermalControlRegister + ccdLayout.RegisterOffset + (uint)(i * ccdLayout.RegisterStride),
                        out var value, out _))
                    {
                        continue;
                    }

                    var temperature = CPUValueDecoder.DecodeAmdCCDTemperature(value);

                    SetValue(
                        PackageID(
                            HardwareSensorID.Temperature(
                                HardwareIDUtilities.CombineSegments("CCD", i.ToString(CultureInfo.InvariantCulture)))),
                        temperature);
                }
            }

            if (_options.IncludePowerSensors && TryReadAmdFamily15CpuPower(out var family15Power))
            {
                SetValue(PackageID(HardwareSensorID.PowerPrefix + "CPU"), family15Power);
            }

            if (_energyUnitJoules.HasValue)
            {
                RefreshEnergyDomain("Package", MsrAmdPackageEnergy, _identity.LogicalProcessors[0].Target);

                var    now            = Stopwatch.GetTimestamp();
                double combinedEnergy = 0.0;
                double combinedPower  = 0.0;
                int    energyCount    = 0;
                int    powerCount     = 0;

                // Update per-core energy counters and combine valid samples for package-level telemetry.
                foreach (var core in _coreGroups)
                {
                    if (!_access.TryReadMSR(core.Value[0].Target, MsrAmdCoreEnergy, out var value, out _))
                    {
                        continue;
                    }

                    var measurement = UpdateEnergy(
                        HardwareIDUtilities.CombineSegments("Core", core.Key.ToString(CultureInfo.InvariantCulture)),
                        CoreID(core.Key, "Energy"),
                        CoreID(core.Key, "Power"),
                        (uint)value,
                        now);

                    if (measurement.EnergyJoules.HasValue)
                    {
                        combinedEnergy += measurement.EnergyJoules.Value;
                        ++energyCount;
                    }

                    if (measurement.PowerWatts.HasValue)
                    {
                        combinedPower += measurement.PowerWatts.Value;
                        ++powerCount;
                    }
                }

                SetValue(PackageID(HardwareSensorID.EnergyPrefix + "Cores"), energyCount > 0 ? combinedEnergy : (double?)null);
                SetValue(PackageID(HardwareSensorID.PowerPrefix  + "Cores") , powerCount > 0 ? combinedPower  : (double?)null);
            }

            return true;
        }

        /// <summary>
        /// Attempts to read AMD family 15 CPU power.
        /// </summary>
        /// <param name="powerWatts">When this method returns, contains the power watts result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private bool TryReadAmdFamily15CpuPower(out double powerWatts)
        {
            // Family 15h power is derived from paired northbridge counters; unavailable PCI reads leave the sensor unset.
            powerWatts = 0;

            if (!IsFamily15AmdPowerFamily(_identity.Family))
            {
                return false;
            }

            var device = AmdMiscControlBaseDevice + _identity.PackageID;

            if (device > 0x1F
             || !_access.TryReadAmdPciConfig(
                    AmdMiscControlBus,
                    (byte)device,
                    AmdNorthBridgeFunction5,
                    AmdFamily15TdpRunningAverageRegister,
                    sizeof(uint),
                    out var processorTdpRunningAverage, out _)
             || !_access.TryReadAmdPciConfig(
                    AmdMiscControlBus,
                    (byte)device,
                    AmdNorthBridgeFunction4,
                    AmdFamily15PackagePowerLimitRegister,
                    sizeof(uint),
                    out var packagePowerLimit, out _)
             || !_access.TryReadAmdPciConfig(
                    AmdMiscControlBus,
                    (byte)device,
                    AmdNorthBridgeFunction4,
                    AmdFamily15RunningAveragePowerLimitRegister,
                    sizeof(uint),
                    out var runningAveragePowerLimit, out _)
               )
            {
                return false;
            }

            var captureFunction = (runningAveragePowerLimit & 0x80u) != 0
                ? AmdNorthBridgeFunction4
                : AmdNorthBridgeFunction5;

            var captureRegister = (runningAveragePowerLimit & 0x80u) != 0
                ? AmdFamily15NodeCacLatestRegister
                : AmdFamily15TdpRunAverageAccumulatorRegister;

            if (!_access.TryReadAmdPciConfig(
                AmdMiscControlBus,
                (byte)device,
                captureFunction,
                captureRegister,
                sizeof(uint),
                out var runningAverageCapture, out _))
            {
                return false;
            }

            var power = CPUValueDecoder.DecodeAmdFamily15CpuPower(
                processorTdpRunningAverage,
                packagePowerLimit,
                runningAveragePowerLimit,
                runningAverageCapture);

            if (!power.HasValue)
            {
                return false;
            }

            powerWatts = power.Value;

            return true;
        }

        /// <summary>
        /// Reads the package control temperature through the interface documented for the detected AMD family.
        /// </summary>
        /// <returns>The temperature in degrees Celsius, or <see langword="null"/> if unavailable.</returns>
        private double? ReadAmdThermalControl()
        {
            if (_identity.Family is 0x10 or 0x11 or 0x12 or 0x14 or 0x15 or 0x16)
            {
                return TryReadAmdLegacyThermalControl(out var value)
                     ? CPUValueDecoder.DecodeAmdLegacyThermalControl(value, _identity.Family, _identity.Model)
                     : null;
            }

            if (_identity.Family is 0x17 or 0x18 or 0x19 or 0x1A)
            {
                return _access.TryReadAmdSMN(_options.AmdHostBridgeIndex, AmdThermalControlRegister, out var value, out _)
                     ? CPUValueDecoder.DecodeAmdTctl(value)
                     : null;
            }

            return null;
        }

        /// <summary>
        /// Reads the legacy reported temperature register selected by the AMD family and model.
        /// </summary>
        /// <param name="value">Receives the raw reported temperature register.</param>
        /// <returns><see langword="true"/> when the register was read; otherwise, <see langword="false"/>.</returns>
        private bool TryReadAmdLegacyThermalControl(out uint value)
        {
            // These Family 15h models expose reported temperature through the indexed PCI interface on the root device.
            if (CPUValueDecoder.IsAmdFamily15IndirectTemperatureModel(_identity.Family, _identity.Model))
            {
                return _access.TryReadAmdSMN(0, AmdFamily15IndirectThermalControlRegister, out value, out _);
            }

            value = 0;

            var device = AmdMiscControlBaseDevice + _identity.PackageID;

            if (device > 0x1F)
            {
                return false;
            }

            return _access.TryReadAmdPciConfig(
                AmdMiscControlBus,
                (byte)device,
                AmdMiscControlFunction,
                AmdMiscControlThermalRegister,
                sizeof(uint),
                out value, out _);
        }

        /// <summary>
        /// Determines whether family 15 AMD power family.
        /// </summary>
        /// <param name="family">The family used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool IsFamily15AmdPowerFamily(int family)
        {
            return family == 0x15;
        }

        /// <summary>
        /// Attempts to initialize AMD PMT.
        /// </summary>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private bool TryInitializeAmdPmt()
        {
            if (_amdPmtConfigured)
            {
                return true;
            }

            if (!AmdPmtConfigurationResolver.TryGetMessageProfile(_identity.Family, _identity.Model, out var profile)
             || !_access.TryGetAmdPMTConfiguration(_options.AmdHostBridgeIndex, out var configuration, out _))
            {
                return false;
            }

            // PMT uses an SMU message sequence whose command IDs vary by family. Combine the detected PCI mailbox
            // location with that family profile into the fixed packet understood by the native driver.
            var packet = CPUAmdPmtReadPacket.Create(
                configuration.Bus,
                configuration.Device,
                configuration.Function,
                configuration.MessageRegister,
                configuration.ResponseRegister,
                configuration.ArgumentRegisters,
                profile.EnableMessage,
                profile.VersionMessage,
                profile.TransferMessage,
                profile.TransferArgument,
                profile.SetMessage,
                profile.SetArgument,
                profile.AddressMessage,
                profile.AddressArgument);

            if (!_access.TryReadAmdPMT(ref packet, out var table, out _)
             || !AmdPmtDecoder.TryDecode(packet.TableVersion, table, out var snapshot))
            {
                return false;
            }

            // Publish PMT state only after both transfer and layout decoding succeed; a partial setup would create
            // sensors whose offsets cannot safely be refreshed later.
            _amdPmtConfigured = true;
            _amdPmtPacket     = packet;
            _amdPmtLayout     = snapshot.Layout;

            CreateAmdPmtSensors(_amdPmtLayout);

            ApplyAmdPmtSnapshot(snapshot);

            return true;
        }

        /// <summary>
        /// Refreshes AMD PMT sensors.
        /// </summary>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private bool RefreshAmdPmtSensors()
        {
            // PMT discovery is lazy because the table is optional and requires privileged driver access.
            if (!_amdPmtConfigured && !TryInitializeAmdPmt())
            {
                return false;
            }

            var packet = _amdPmtPacket;

            if (!_access.TryReadAmdPMT(ref packet, out var table, out _)
             || !AmdPmtDecoder.TryDecode(packet.TableVersion, table, out var snapshot))
            {
                return false;
            }

            // The driver can update packet metadata while resolving the current firmware table.
            _amdPmtPacket = packet;

            // Rebuild sensors when firmware exposes a different layout version after resume or platform update.
            if (_amdPmtLayout == null || _amdPmtLayout.Version != snapshot.Layout.Version)
            {
                _amdPmtLayout = snapshot.Layout;

                CreateAmdPmtSensors(_amdPmtLayout);
            }

            ApplyAmdPmtSnapshot(snapshot);

            return true;
        }

        /// <summary>
        /// Creates AMD PMT sensors.
        /// </summary>
        /// <param name="layout">The layout used by the operation.</param>
        private void CreateAmdPmtSensors(AmdPmtLayoutInfo layout)
        {
            if (layout == null)
            {
                return;
            }

            if (_options.IncludeTemperatureSensors)
            {
                // Materialize enabled sensor families from the offsets and counts declared by this PMT layout.
                // Version 0x00540004 identifies the value at this offset as package temperature, not SoC temperature.
                if (layout.Version != 0x00540004)
                {
                    AddAmdPmtSensors("SoC" , "Temperature", layout.SocTemperatureOffset , layout.SocTemperatureCount, SensorType.Temperature, HardwareUnits.Celsius);
                }

                AddAmdPmtSensors("CCD" , "Temperature", layout.CcdTemperatureOffset , layout.CcdTemperatureCount, SensorType.Temperature, HardwareUnits.Celsius);
                AddAmdPmtSensors("L3"  , "Temperature", layout.L3TemperatureOffset  , layout.L3Count            , SensorType.Temperature, HardwareUnits.Celsius);
                AddAmdPmtSensors("Core", "Temperature", layout.CoreTemperatureOffset, layout.CoreCount          , SensorType.Temperature, HardwareUnits.Celsius);
            }

            if (_options.IncludePowerSensors)
            {
                AddAmdPmtSensors("L3"  , "Power", layout.L3PowerOffset  , layout.L3Count  , SensorType.Power, HardwareUnits.Watts);
                AddAmdPmtSensors("Core", "Power", layout.CorePowerOffset, layout.CoreCount, SensorType.Power, HardwareUnits.Watts);
            }

            if (_options.IncludeClockSensors)
            {
                AddAmdPmtSensors("L3"  , "Clock", layout.L3ClockOffset  , layout.L3Count  , SensorType.Clock, HardwareUnits.Hertz);
                AddAmdPmtSensors("Core", "Clock", layout.CoreClockOffset, layout.CoreCount, SensorType.Clock, HardwareUnits.Hertz);
            }

            if (_options.IncludeVoltageSensors)
            {
                AddAmdPmtSensors("Core", "Voltage", layout.CoreVoltageOffset, layout.CoreCount, SensorType.Voltage, HardwareUnits.Volts);
            }

            // The common layout covers arrays; these additional channels have firmware-version-specific indices.
            foreach (var sensor in AmdPmtScalarSensorDatabase.GetSensors(layout.Version))
            {
                if (ShouldIncludeAmdPmtScalarSensor(sensor.SensorType))
                {
                    AddSensor(GetAmdPmtScalarSensorID(sensor), sensor.Name, sensor.SensorType, sensor.Unit);
                }
            }
        }

        /// <summary>
        /// Determines whether a scalar PMT sensor belongs to an enabled measurement family.
        /// </summary>
        /// <param name="sensorType">The scalar sensor type.</param>
        /// <returns><see langword="true"/> when the sensor can be published.</returns>
        private bool ShouldIncludeAmdPmtScalarSensor(SensorType sensorType)
        {
            return sensorType switch
            {
                SensorType.Clock       => _options.IncludeClockSensors,
                SensorType.Load        => _options.IncludeLoadSensors,
                SensorType.Power       => _options.IncludePowerSensors,
                SensorType.Temperature => _options.IncludeTemperatureSensors,
                SensorType.Voltage     => _options.IncludeVoltageSensors,
                _                      => true,
            };
        }

        /// <summary>
        /// Constructs a stable ID for one individually mapped AMD PMT sensor.
        /// </summary>
        /// <param name="sensor">The PMT sensor descriptor.</param>
        /// <returns>The package-scoped sensor ID.</returns>
        private string GetAmdPmtScalarSensorID(AmdPmtScalarSensorInfo sensor)
        {
            return PackageID(HardwareSensorID.PMT(HardwareSensorID.CombineSegments("SMU", sensor.ID)));
        }

        /// <summary>
        /// Adds AMD PMT sensors.
        /// </summary>
        /// <param name="group">The processor group containing the target processor.</param>
        /// <param name="valueName">The value name used by the operation.</param>
        /// <param name="offset">The zero-based byte offset at which processing begins.</param>
        /// <param name="count">The number of entries to process.</param>
        /// <param name="sensorType">The sensor type used by the operation.</param>
        /// <param name="unit">The unit used by the operation.</param>
        private void AddAmdPmtSensors(string group, string valueName, int offset, int count, SensorType sensorType, string unit)
        {
            if (offset == 0)
            {
                return;
            }

            for (int index = 0; index < count; ++index)
            {
                AddSensor(PackageID(HardwareSensorID.PMT(HardwareSensorID.CombineSegments(group, index.ToString(CultureInfo.InvariantCulture), valueName))), GetAmdPmtSensorName(group, valueName, index, count), sensorType, unit);
            }
        }

        /// <summary>
        /// Retrieves AMD PMT sensor name.
        /// </summary>
        /// <param name="group">The processor group containing the target processor.</param>
        /// <param name="valueName">The value name used by the operation.</param>
        /// <param name="index">The zero-based index of the target entry.</param>
        /// <param name="count">The number of entries to process.</param>
        /// <returns>The requested AMD PMT sensor name.</returns>
        private static LocalizedSensorName GetAmdPmtSensorName(string group, string valueName, int index, int count)
        {
            // Identify PMT readings separately from other per-core measurements.
            if (group == "Core" && valueName is "Clock" or "Power" or "Voltage")
            {
                var nameKey = valueName switch
                {
                    "Clock"   => SensorNameKey.CoreClockNumber,
                    "Power"   => SensorNameKey.CorePowerNumber,
                    _         => SensorNameKey.CoreVoltageNumber,
                };

                return new LocalizedSensorName(
                    SensorNameKey.CombinedName,
                    new LocalizedSensorName(nameKey, index),
                    "(AMD PMT)");
            }

            string baseName;

            // Preserve the established user-facing conventions for each PMT group. In particular, temperature core
            // names intentionally omit the space used by clock and power sensors.
            switch (group)
            {
                case "SoC":
                {
                    baseName = count == 1 ? "CPU SoC" : $"CPU SoC {index + 1}";
                } break;
                case "CCD":
                {
                    baseName = $"CPU CCD{index + 1} (Tdie)";
                } break;
                case "L3":
                {
                    baseName = count == 1 ? "L3 Cache" : $"L3 Cache {index + 1}";
                } break;
                case "Core":
                {
                    baseName = valueName == "Temperature" ? $"Core{index}" : $"Core {index}";
                } break;
                default:
                {
                    baseName = $"{group} {index + 1}";
                } break;
            }

            return valueName == "Temperature" ? baseName : $"{baseName} {valueName}";
        }

        /// <summary>
        /// Applies AMD PMT snapshot.
        /// </summary>
        /// <param name="snapshot">The snapshot used by the operation.</param>
        private void ApplyAmdPmtSnapshot(AmdPmtSnapshot snapshot)
        {
            SetAmdPmtValues("SoC" , "Temperature", snapshot.SocTemperatures ,             1.0);
            SetAmdPmtValues("CCD" , "Temperature", snapshot.CcdTemperatures ,             1.0);
            SetAmdPmtValues("L3"  , "Power"      , snapshot.L3Powers        ,             1.0);
            SetAmdPmtValues("L3"  , "Temperature", snapshot.L3Temperatures  ,             1.0);
            SetAmdPmtValues("L3"  , "Clock"      , snapshot.L3Clocks        , 1_000_000_000.0);
            SetAmdPmtValues("Core", "Power"      , snapshot.CorePowers      ,             1.0);
            SetAmdPmtValues("Core", "Temperature", snapshot.CoreTemperatures,             1.0);
            SetAmdPmtValues("Core", "Clock"      , snapshot.CoreClocks      , 1_000_000_000.0);
            SetAmdPmtValues("Core", "Voltage"    , snapshot.CoreVoltages    ,             1.0);

            var scalarSensors = AmdPmtScalarSensorDatabase.GetSensors(snapshot.Layout.Version);

            for (int index = 0; index < scalarSensors.Count; ++index)
            {
                var value = snapshot.ScalarValues[index];

                SetValue(
                    GetAmdPmtScalarSensorID(scalarSensors[index]),
                    value.HasValue ? value.Value * scalarSensors[index].Multiplier : (double?)null);
            }
        }

        /// <summary>
        /// Updates AMD PMT values.
        /// </summary>
        /// <param name="group">The processor group containing the target processor.</param>
        /// <param name="valueName">The value name used by the operation.</param>
        /// <param name="values">The values used by the operation.</param>
        /// <param name="multiplier">The multiplier used by the operation.</param>
        private void SetAmdPmtValues(string group, string valueName, IReadOnlyList<double?> values, double multiplier)
        {
            // Publish every PMT channel under its stable group and index while applying the requested unit scale.
            for (int index = 0; index < values.Count; ++index)
            {
                SetValue(
                    PackageID(
                        HardwareSensorID.PMT(
                            HardwareIDUtilities.CombineSegments(
                                group,
                                index.ToString(CultureInfo.InvariantCulture),
                                valueName))),
                    values[index].HasValue ? values[index].Value * multiplier : (double?)null);
            }
        }

        /// <summary>
        /// Processes to percent for the CPU component.
        /// </summary>
        /// <param name="value">The value to use for to percent.</param>
        /// <param name="total">The total used by the operation.</param>
        /// <returns>The value produced by to percent.</returns>
        private static double ToPercent(long value, long total)
        {
            if (total <= 0)
            {
                return 0;
            }

            return MathEx.Clamp(value * 100.0 / total, 0.0, 100.0);
        }

        /// <summary>
        /// Updates the residency sensor and counter baseline from a successful register read.
        /// </summary>
        /// <param name="coreID">The core identifier.</param>
        /// <param name="stateName">The processor's idle state.</param>
        /// <param name="sample">The corresponding residency register result.</param>
        /// <param name="timestamp">The timestamp counter from the same sample.</param>
        private void RefreshResidency(int coreID, string stateName, CPUMsrReadResult sample, ulong timestamp)
        {
            if (!sample.Succeeded)
            {
                return;
            }

            var value = sample.Value;
            var key = HardwareIDUtilities.CombineSegments(coreID.ToString(CultureInfo.InvariantCulture), stateName);

            // Residency counters are cumulative. The first observation establishes a baseline; subsequent samples
            // divide the state-counter delta by the invariant timestamp delta.
            if (_residencyStates.TryGetValue(key, out var previous))
            {
                SetValue(CoreID(coreID, HardwareSensorID.Residency(stateName)), CPUValueDecoder.CalculateResidency(value, previous.Value, timestamp, previous.Timestamp));
            }

            _residencyStates[key] = new ResidencyState(value, timestamp);
        }

        /// <summary>
        /// Refreshes energy domain.
        /// </summary>
        /// <param name="domain">The domain used by the operation.</param>
        /// <param name="register">The hardware register addressed by the operation.</param>
        /// <param name="target">The logical processor targeted by the operation.</param>
        private void RefreshEnergyDomain(string domain, uint register, CPULogicalProcessorTarget target)
        {
            if (_access.TryReadMSR(target, register, out var value, out _))
            {
                UpdateEnergy(domain, (uint)value);
            }
        }

        /// <summary>
        /// Updates energy.
        /// </summary>
        /// <param name="domain">The domain used by the operation.</param>
        /// <param name="currentRaw">The current raw used by the operation.</param>
        private void UpdateEnergy(string domain, uint currentRaw)
        {
            UpdateEnergy(
                domain,
                PackageID(HardwareSensorID.EnergyPrefix + $"{domain}"),
                PackageID(HardwareSensorID.PowerPrefix  + $"{domain}"),
                currentRaw,
                Stopwatch.GetTimestamp());
        }

        /// <summary>
        /// Updates available sensors.
        /// </summary>
        private void UpdateAvailableSensors()
        {
            _availableSensors.Synchronize(_sensors.Sensors);
        }

        /// <summary>
        /// Updates energy.
        /// </summary>
        /// <param name="stateKey">The state key used by the operation.</param>
        /// <param name="energySensorID">The energy sensor identifier.</param>
        /// <param name="powerSensorID">The power sensor identifier.</param>
        /// <param name="currentRaw">The current raw used by the operation.</param>
        /// <param name="now">The now used by the operation.</param>
        /// <returns>The value produced by update energy.</returns>
        private EnergyMeasurement UpdateEnergy(string stateKey, string energySensorID, string powerSensorID, uint currentRaw, long now)
        {
            if (!_energyUnitJoules.HasValue)
            {
                return default;
            }

            if (!_energyStates.TryGetValue(stateKey, out var state))
            {
                _energyStates[stateKey] = new EnergyState(currentRaw, now, 0);

                SetValue(energySensorID, 0);

                return new EnergyMeasurement(0, null);
            }

            var accumulated = CPUValueDecoder.CalculateAccumulatedEnergy(
                state.AccumulatedJoules,
                currentRaw,
                state.RawValue,
                _energyUnitJoules.Value);

            var elapsedSeconds = (now - state.Timestamp) / (double)Stopwatch.Frequency;
            var power          = CPUValueDecoder.CalculatePower(currentRaw, state.RawValue, _energyUnitJoules.Value, elapsedSeconds);

            _energyStates[stateKey] = new EnergyState(currentRaw, now, accumulated);

            SetValue(energySensorID, accumulated);
            SetValue(powerSensorID , power      );

            return new EnergyMeasurement(accumulated, power);
        }

        /// <summary>
        /// Adds sensor.
        /// </summary>
        /// <param name="id">The stable identifier associated with the target object.</param>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <param name="sensorType">The sensor type used by the operation.</param>
        /// <param name="unit">The unit used by the operation.</param>
        private void AddSensor(string id, LocalizedSensorName name, SensorType sensorType, string unit)
        {
            if (_sensors.Contains(id))
            {
                return;
            }

            var sensor = new CPUSensor(id, name, sensorType, unit);

            _sensors.Add(id, sensor);
        }

        /// <summary>
        /// Updates value.
        /// </summary>
        /// <param name="id">The stable identifier associated with the target object.</param>
        /// <param name="value">The value to use for set value.</param>
        private void SetValue(string id, double? value)
        {
            if (_sensors.TryGet(id, out var sensor))
            {
                sensor.Value = value;
            }
        }

        /// <summary>
        /// Updates value if missing.
        /// </summary>
        /// <param name="id">The stable identifier associated with the target object.</param>
        /// <param name="value">The value to use for set value if missing.</param>
        private void SetValueIfMissing(string id, double? value)
        {
            if (value.HasValue
             && _sensors.TryGet(id, out var sensor)
             && !sensor.Value.HasValue)
            {
                sensor.Value = value;
            }
        }

        /// <summary>
        /// Processes package ID for the CPU component.
        /// </summary>
        /// <param name="suffix">The suffix used by the operation.</param>
        /// <returns>The value produced by package ID.</returns>
        private string PackageID(string suffix)
        {
            return HardwareIDUtilities.CombineSegments(
                HardwareIDSegments.CPU,
                _identity.PackageID.ToString(CultureInfo.InvariantCulture),
                suffix);
        }

        /// <summary>
        /// Processes core ID for the CPU component.
        /// </summary>
        /// <param name="coreID">The core identifier.</param>
        /// <param name="suffix">The suffix used by the operation.</param>
        /// <returns>The value produced by core ID.</returns>
        private string CoreID(int coreID, string suffix)
        {
            return HardwareIDUtilities.CombineSegments(
                HardwareIDSegments.CPU,
                _identity.PackageID.ToString(CultureInfo.InvariantCulture),
                "Core",
                coreID.ToString(CultureInfo.InvariantCulture),
                suffix);
        }

        /// <summary>
        /// Processes thread ID for the CPU component.
        /// </summary>
        /// <param name="processor">The processor used by the operation.</param>
        /// <param name="suffix">The suffix used by the operation.</param>
        /// <returns>The value produced by thread ID.</returns>
        private string ThreadID(CPULogicalProcessor processor, string suffix)
        {
            return HardwareIDUtilities.CombineSegments(
                HardwareIDSegments.CPU,
                _identity.PackageID.ToString(CultureInfo.InvariantCulture),
                "Thread",
                processor.GlobalIndex.ToString(CultureInfo.InvariantCulture),
                suffix);
        }

        #endregion

        #region Nested Types

        /// <summary>
        /// Represents load measurement data.
        /// </summary>
        readonly struct LoadMeasurement
        {
            #region Constructor

            /// <summary>
            /// Initializes a new instance of the <see cref="LoadMeasurement"/> class.
            /// </summary>
            /// <param name="total">The total used by the operation.</param>
            /// <param name="user">The user used by the operation.</param>
            /// <param name="kernel">The kernel used by the operation.</param>
            /// <param name="interrupt">The interrupt used by the operation.</param>
            /// <param name="dpc">The dpc used by the operation.</param>
            public LoadMeasurement(double total, double user, double kernel, double interrupt, double dpc)
            {
                Total     = total;
                User      = user;
                Kernel    = kernel;
                Interrupt = interrupt;
                Dpc       = dpc;
            }

            #endregion

            #region Properties

            /// <summary>
            /// Gets the total.
            /// </summary>
            public double Total { get; }

            /// <summary>
            /// Gets a value indicating whether r is enabled.
            /// </summary>
            public double User { get; }

            /// <summary>
            /// Gets the kernel.
            /// </summary>
            public double Kernel { get; }

            /// <summary>
            /// Gets the interrupt.
            /// </summary>
            public double Interrupt { get; }

            /// <summary>
            /// Gets the dpc.
            /// </summary>
            public double Dpc { get; }

            #endregion
        }

        /// <summary>
        /// Represents counter state data.
        /// </summary>
        readonly struct CounterState
        {
            #region Constructor

            /// <summary>
            /// Initializes a new instance of the <see cref="CounterState"/> class.
            /// </summary>
            /// <param name="aperf">The APERF used by the operation.</param>
            /// <param name="mperf">The MPERF used by the operation.</param>
            /// <param name="timestamp">The timestamp used by the operation.</param>
            public CounterState(ulong aperf, ulong mperf, ulong timestamp)
            {
                Aperf     = aperf;
                Mperf     = mperf;
                Timestamp = timestamp;
            }

            #endregion

            #region Properties

            /// <summary>
            /// Gets the APERF.
            /// </summary>
            public ulong Aperf { get; }

            /// <summary>
            /// Gets the MPERF.
            /// </summary>
            public ulong Mperf { get; }

            /// <summary>
            /// Gets the timestamp.
            /// </summary>
            public ulong Timestamp { get; }

            #endregion
        }

        /// <summary>
        /// Represents energy measurement data.
        /// </summary>
        readonly struct EnergyMeasurement
        {
            #region Constructor

            /// <summary>
            /// Initializes a new instance of the <see cref="EnergyMeasurement"/> class.
            /// </summary>
            /// <param name="energyJoules">The energy joules used by the operation.</param>
            /// <param name="powerWatts">The power watts used by the operation.</param>
            public EnergyMeasurement(double? energyJoules, double? powerWatts)
            {
                EnergyJoules = energyJoules;
                PowerWatts   = powerWatts;
            }

            #endregion

            #region Properties

            /// <summary>
            /// Gets the energy joules.
            /// </summary>
            public double? EnergyJoules { get; }

            /// <summary>
            /// Gets the power watts.
            /// </summary>
            public double? PowerWatts { get; }

            #endregion
        }

        /// <summary>
        /// Represents energy state data.
        /// </summary>
        readonly struct EnergyState
        {
            #region Constructor

            /// <summary>
            /// Initializes a new instance of the <see cref="EnergyState"/> class.
            /// </summary>
            /// <param name="rawValue">The raw value used by the operation.</param>
            /// <param name="timestamp">The timestamp used by the operation.</param>
            /// <param name="accumulatedJoules">The accumulated joules used by the operation.</param>
            public EnergyState(uint rawValue, long timestamp, double accumulatedJoules)
            {
                RawValue          = rawValue;
                Timestamp         = timestamp;
                AccumulatedJoules = accumulatedJoules;
            }

            #endregion

            #region Properties

            /// <summary>
            /// Gets the raw value.
            /// </summary>
            public uint RawValue { get; }

            /// <summary>
            /// Gets the timestamp.
            /// </summary>
            public long Timestamp { get; }

            /// <summary>
            /// Gets the accumulated joules.
            /// </summary>
            public double AccumulatedJoules { get; }

            #endregion
        }

        /// <summary>
        /// Represents residency state data.
        /// </summary>
        readonly struct ResidencyState
        {
            #region Constructor

            /// <summary>
            /// Initializes a new instance of the <see cref="ResidencyState"/> class.
            /// </summary>
            /// <param name="value">The value to use for residency state.</param>
            /// <param name="timestamp">The timestamp used by the operation.</param>
            public ResidencyState(ulong value, ulong timestamp)
            {
                Value     = value;
                Timestamp = timestamp;
            }

            #endregion

            #region Properties

            /// <summary>
            /// Gets the value.
            /// </summary>
            public ulong Value { get; }

            /// <summary>
            /// Gets the timestamp.
            /// </summary>
            public ulong Timestamp { get; }

            #endregion
        }

        #endregion
    }
}
