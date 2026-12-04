// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Logging;
using BlackSharp.Driver.Devices;
using BlackSharp.Driver.Interop.Structures;
using BlackSharp.Hardware.Abstractions;
using BlackSharp.Hardware.Abstractions.Events;
using BlackSharp.Hardware.Abstractions.Interfaces;
using BlackSharp.Hardware.Abstractions.Monitoring;
using BlackSharp.Hardware.CPU.Access;
using BlackSharp.Hardware.CPU.Detection;
using BlackSharp.Hardware.CPU.Models;
using BlackSharp.Hardware.CPU.Monitoring;
using HardwareLog = BlackSharp.Hardware.Abstractions.Logging.HardwareAssemblyLog<BlackSharp.Hardware.CPU.Provider.CPUHardwareProvider>;
using PlatformOperatingSystem = BlackSharp.Core.Platform.OperatingSystem;

namespace BlackSharp.Hardware.CPU.Provider
{
    /// <summary>
    /// Provides CPU hardware services to the hardware monitoring pipeline.
    /// </summary>
    public sealed class CPUHardwareProvider :
        HardwarePerformanceDiagnosticProviderBase,
        IHardwareProvider,
        IHardwareChangeNotifier<CPUHardware>
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="CPUHardwareProvider"/> class.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        public CPUHardwareProvider(DriverDevice device)
            : this(new DriverCPUAccess(device), new CPUHardwareProviderOptions())
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="CPUHardwareProvider"/> class.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="options">The options that control the operation.</param>
        public CPUHardwareProvider(DriverDevice device, CPUHardwareProviderOptions options)
            : this(new DriverCPUAccess(device), options)
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="CPUHardwareProvider"/> class.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        public CPUHardwareProvider(ICPUAccess access)
            : this(access, new CPUHardwareProviderOptions())
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="CPUHardwareProvider"/> class.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="options">The options that control the operation.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="access"/> is <see langword="null"/>.
        /// </exception>
        /// <exception cref="ArgumentOutOfRangeException">
        /// Thrown when <paramref name="options"/> is outside the supported range.
        /// </exception>
        public CPUHardwareProvider(ICPUAccess access, CPUHardwareProviderOptions options)
            : this(access, options, null, CPUPerformanceReader.Instance)
        {
        }

        /// <summary>
        /// Configures processor detection plus the source of processor time counters.
        /// </summary>
        /// <param name="access">The source of CPU register and clock readings.</param>
        /// <param name="options">The CPU discovery and sensor options.</param>
        /// <param name="targets">The logical processor targets, or <see langword="null"/> to enumerate them.</param>
        /// <param name="performanceReader">The source of CPU time samples.</param>
        internal CPUHardwareProvider(
            ICPUAccess access,
            CPUHardwareProviderOptions options,
            IReadOnlyList<CPULogicalProcessorTarget> targets,
            ICPUPerformanceReader performanceReader)
        {
            _access            = access ?? throw new ArgumentNullException(nameof(access));
            _options           = (options ?? throw new ArgumentNullException(nameof(options))).Clone();
            _targets           = targets;
            _performanceReader = performanceReader ?? throw new ArgumentNullException(nameof(performanceReader));

            HardwareLog.ConfigureFilePath(_options.LogFilePath);

            if (_options.ClockMeasurementDurationMicroseconds < 1000 || _options.ClockMeasurementDurationMicroseconds > 100_000)
            {
                throw new ArgumentOutOfRangeException(nameof(options), "The clock measurement duration must be between 1000 and 100000 microseconds.");
            }

            if (_options.MaximumAmdCCDSensors < 0 || _options.MaximumAmdCCDSensors > 32)
            {
                throw new ArgumentOutOfRangeException(nameof(options), "The maximum number of CCD sensors must be between 0 and 32.");
            }
        }

        #endregion

        #region Fields

        /// <summary>
        /// Stores the access state associated with this instance.
        /// </summary>
        private readonly ICPUAccess                               _access;

        /// <summary>
        /// Stores the hardware change tracker state associated with this instance.
        /// </summary>
        private readonly HardwareChangeTracker<CPUHardware>       _hardwareChangeTracker = new();

        /// <summary>
        /// Stores the options state associated with this instance.
        /// </summary>
        private readonly CPUHardwareProviderOptions               _options;

        /// <summary>
        /// Stores explicit logical processor targets when supplied.
        /// </summary>
        private readonly IReadOnlyList<CPULogicalProcessorTarget> _targets;

        /// <summary>
        /// Supplies processor time samples to each package monitor.
        /// </summary>
        private readonly ICPUPerformanceReader                    _performanceReader;

        #endregion

        #region Properties

        /// <inheritdoc/>
        public IReadOnlyList<CPUHardware> Hardware => _hardwareChangeTracker.Hardware;

        #endregion

        #region Public

        /// <inheritdoc/>
        public IReadOnlyList<IHardware> DiscoverHardware()
        {
            return DiscoverCPUHardware().Cast<IHardware>().ToArray();
        }

        /// <summary>
        /// Discovers CPU hardware.
        /// </summary>
        /// <returns>The discover CPU hardware entries.</returns>
        public IReadOnlyList<CPUHardware> DiscoverCPUHardware()
        {
            var hardware = DiscoverCPUHardwareCore();

            var changes = _hardwareChangeTracker.Update(hardware);

            HardwareChangeTracker<CPUHardware>.RaiseChanges(this, HardwareChanged, changes);

            return hardware;
        }

        #endregion

        #region Private

        /// <summary>
        /// Discovers CPU hardware core.
        /// </summary>
        /// <returns>The discover CPU hardware core entries.</returns>
        private IReadOnlyList<CPUHardware> DiscoverCPUHardwareCore()
        {
            ClearPerformanceMeasurements();

            if (!PlatformOperatingSystem.IsWindows()
             && !PlatformOperatingSystem.IsLinux())
            {
                HardwareLog.Debug("CPU discovery skipped on an unsupported operating system.");

                return Array.Empty<CPUHardware>();
            }

            var result = new List<CPUHardware>();
            IReadOnlyList<CPUIdentity> identities;

            try
            {
                identities = MeasurePerformance(nameof(CPUDetector.Detect), () => _targets == null
                    ? CPUDetector.Detect(_access)
                    : CPUDetector.Detect(_access, _targets, _options.LinuxSysfsRoot));
            }
            catch (Exception ex)
            {
                // CPU discovery is best-effort because unsupported processors must not stop other providers.
                HardwareLog.Log(LogLevel.Warn, "CPU identity detection failed.", ex);

                return result;
            }

            HardwareLog.Debug($"Detected {identities.Count} physical CPU package(s).");

            // Create and prime one hardware instance for each discovered physical CPU package.
            foreach (var identity in identities)
            {
                try
                {
                    var prefix = "Package " + identity.PackageID + " ";

                    var monitor = MeasurePerformance(
                        prefix + "CreateMonitor",
                        () => new CPUMonitor(identity, _access, _options, _performanceReader, PlatformOperatingSystem.IsWindows()));

                    var hardware = new CPUHardware(identity, monitor);

                    MeasurePerformance(prefix + "InitialRefresh", () => hardware.Refresh());

                    result.Add(hardware);
                }
                catch (Exception ex)
                {
                    // Skip only the processor that could not be initialized and continue with the remaining CPUs.
                    HardwareLog.Log(LogLevel.Warn,
                        $"CPU package {identity.PackageID} ({identity.Brand}) could not be initialized.", ex);
                }
            }

            return result;
        }

        #endregion

        #region Events

        /// <inheritdoc/>
        public event EventHandler<HardwareChangedEventArgs<CPUHardware>> HardwareChanged;

        #endregion
    }
}
