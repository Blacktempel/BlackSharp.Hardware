// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Driver.Devices;
using BlackSharp.Hardware.Abstractions;
using BlackSharp.Hardware.Abstractions.Events;
using BlackSharp.Hardware.Abstractions.Interfaces;
using BlackSharp.Hardware.Abstractions.Monitoring;
using BlackSharp.Hardware.Memory.Access;
using BlackSharp.Hardware.Memory.Hardware;
using BlackSharp.Hardware.Memory.Reading;
using HardwareLog = BlackSharp.Hardware.Abstractions.Logging.HardwareAssemblyLog<BlackSharp.Hardware.Memory.Provider.MemoryHardwareProvider>;

namespace BlackSharp.Hardware.Memory.Provider
{
    /// <summary>
    /// Provides memory hardware services to the hardware monitoring pipeline.
    /// </summary>
    public sealed class MemoryHardwareProvider :
        HardwarePerformanceDiagnosticProviderBase,
        IHardwareProvider,
        IHardwareChangeNotifier<MemoryHardware>,
        IPeriodicHardwareRediscoveryProvider
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MemoryHardwareProvider"/> class.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        public MemoryHardwareProvider(DriverDevice device)
            : this(new DriverSMBusAccess(device), new MemoryHardwareProviderOptions())
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="MemoryHardwareProvider"/> class.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="options">The options that control the operation.</param>
        public MemoryHardwareProvider(DriverDevice device, MemoryHardwareProviderOptions options)
            : this(new DriverSMBusAccess(device), options)
        {
        }

        /// <summary>
        /// Initializes a provider over a caller-owned raw SMBus transport.
        /// </summary>
        /// <param name="transport">The caller-owned raw SMBus transport.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="transport"/> is <see langword="null"/>.
        /// </exception>
        public MemoryHardwareProvider(IMemorySMBusTransport transport)
            : this(new MemorySMBusAccess(transport), new MemoryHardwareProviderOptions())
        {
        }

        /// <summary>
        /// Initializes a provider over a caller-owned raw SMBus transport.
        /// </summary>
        /// <param name="transport">The caller-owned raw SMBus transport.</param>
        /// <param name="options">The options that control the operation.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="transport"/> is <see langword="null"/>.
        /// </exception>
        public MemoryHardwareProvider(IMemorySMBusTransport transport, MemoryHardwareProviderOptions options)
            : this(new MemorySMBusAccess(transport), options)
        {
        }

        /// <summary>
        /// Initializes a provider from an aggregate memory capability source.
        /// </summary>
        /// <param name="hardwareAccess">The aggregate memory capability source.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="hardwareAccess"/> is <see langword="null"/>.
        /// </exception>
        public MemoryHardwareProvider(IMemoryHardwareAccess hardwareAccess)
            : this(hardwareAccess, new MemoryHardwareProviderOptions())
        {
        }

        /// <summary>
        /// Initializes a provider from an aggregate memory capability source.
        /// </summary>
        /// <param name="hardwareAccess">The aggregate memory capability source.</param>
        /// <param name="options">The options that control the operation.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="hardwareAccess"/> is <see langword="null"/>.
        /// </exception>
        public MemoryHardwareProvider(IMemoryHardwareAccess hardwareAccess, MemoryHardwareProviderOptions options)
        {
            if (hardwareAccess == null)
            {
                throw new ArgumentNullException(nameof(hardwareAccess));
            }

            _access  = hardwareAccess.SMBus == null ? null : new MemorySMBusAccess(hardwareAccess.SMBus);
            _options = (options ?? new MemoryHardwareProviderOptions()).Clone();

            HardwareLog.ConfigureFilePath(_options.LogFilePath);
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="MemoryHardwareProvider"/> class.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        public MemoryHardwareProvider(IMemorySMBusAccess access)
            : this(access, new MemoryHardwareProviderOptions())
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="MemoryHardwareProvider"/> class.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="options">The options that control the operation.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="access"/> is <see langword="null"/>.
        /// </exception>
        public MemoryHardwareProvider(IMemorySMBusAccess access, MemoryHardwareProviderOptions options)
        {
            _access = access ?? throw new ArgumentNullException(nameof(access));

            _options = (options ?? new MemoryHardwareProviderOptions()).Clone();

            HardwareLog.ConfigureFilePath(_options.LogFilePath);
        }

        #endregion

        #region Fields

        /// <summary>
        /// Stores the access state associated with this instance.
        /// </summary>
        private readonly IMemorySMBusAccess                    _access;

        /// <summary>
        /// Stores the options state associated with this instance.
        /// </summary>
        private readonly MemoryHardwareProviderOptions         _options;

        /// <summary>
        /// Stores the hardware change tracker state associated with this instance.
        /// </summary>
        private readonly HardwareChangeTracker<MemoryHardware> _hardwareChangeTracker = new();

        #endregion

        #region Properties

        /// <inheritdoc/>
        public IReadOnlyList<MemoryHardware> Hardware => _hardwareChangeTracker.Hardware;

        #endregion

        #region Public

        /// <inheritdoc/>
        public IReadOnlyList<IHardware> DiscoverHardware()
        {
            return DiscoverMemoryHardware();
        }

        /// <inheritdoc/>
        public IReadOnlyList<IHardware> RediscoverHardware()
        {
            return DiscoverHardware();
        }

        /// <summary>
        /// Discovers memory hardware.
        /// </summary>
        /// <returns>The discover memory hardware entries.</returns>
        public IReadOnlyList<MemoryHardware> DiscoverMemoryHardware()
        {
            // Diagnostics belong to one discovery pass. Retaining earlier timings would make a slow current pass
            // indistinguishable from accumulated historical work.
            ClearPerformanceMeasurements();

            var result = new List<MemoryHardware>();

            if (_options.IncludeMemoryModules && _access != null)
            {
                // Discover the SMBus topology once and reuse the same reader for every slot so controller probing,
                // caching and performance measurements remain scoped to this pass.
                var reader    = new MemoryReader(_access, _options.ReaderOptions, _options.ProbeUnknownSMBusControllers);
                var discovery = MeasurePerformance(nameof(reader.DiscoverModuleLocations), reader.DiscoverModuleLocations);

                HardwareLog.Debug($"Memory module discovery: slots={discovery.Locations.Count}, type={discovery.MemoryType}, complete={discovery.IsComplete}, unknownSMBusProbe={_options.ProbeUnknownSMBusControllers}.");

                var existingByID = _hardwareChangeTracker.Hardware.ToDictionary(
                    item => item.ID,
                    StringComparer.OrdinalIgnoreCase);

                var discoveredIDs = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

                // Reuse healthy hardware objects to preserve their sensor histories and UI bindings. Only replace
                // an object after its refresh state says that a new snapshot is required.
                foreach (var location in discovery.Locations)
                {
                    var hardwareID = MemoryHardware.CreateHardwareID(location);

                    discoveredIDs.Add(hardwareID);

                    if (existingByID.TryGetValue(hardwareID, out var existing)
                     && !HardwareRefreshStatusUtilities.ShouldReplace(existing))
                    {
                        result.Add(existing);

                        continue;
                    }

                    var snapshot = reader.ReadModule(location, discovery.MemoryType);

                    if (snapshot != null)
                    {
                        // A newly read SPD snapshot owns a fresh sensor lifecycle; the tracker will publish it as an
                        // addition only when no previous object with this stable slot ID exists.
                        result.Add(new MemoryHardware(snapshot, reader, _options.SensorLifecycleOptions));
                    }
                    else if (existing != null)
                    {
                        // A transient SMBus read failure must not look like module removal. Keep the last known
                        // object and let its refresh status expose the stale read to consumers.
                        result.Add(existing);

                        HardwareLog.Warn($"SPD could not be reread for slot '{hardwareID}'; retaining its previous snapshot.");
                    }
                    else
                    {
                        HardwareLog.Warn($"SPD read returned no module snapshot for discovered slot '{hardwareID}'.");
                    }
                }

                // Reconcile slots that existed in the previous pass but were not found in the current topology.
                foreach (var existing in existingByID.Values)
                {
                    if (discoveredIDs.Contains(existing.ID))
                    {
                        continue;
                    }

                    if (discovery.IsComplete)
                    {
                        // Only a complete controller scan is authoritative enough to mark a module absent. Partial
                        // scans commonly occur while firmware temporarily owns the SMBus.
                        existing.MarkNotPresent();

                        HardwareLog.Info($"Memory slot '{existing.ID}' was absent from a complete SMBus scan.");
                    }
                    else
                    {
                        result.Add(existing);

                        HardwareLog.Debug($"Memory slot '{existing.ID}' was retained because the SMBus scan was incomplete.");
                    }
                }

                // Publish the reader's nested timings alongside the provider-level location discovery measurement.
                AddPerformanceMeasurements(reader.GetPerformanceMeasurements());
            }
            else if (_options.IncludeMemoryModules && _access == null)
            {
                HardwareLog.Warn("Memory modules were enabled, but no SMBus access is available.");
            }

            // Update the tracker before raising events so handlers can immediately query the new Hardware snapshot.
            var changes = _hardwareChangeTracker.Update(result);

            HardwareChangeTracker<MemoryHardware>.RaiseChanges(this, HardwareChanged, changes);

            return result;
        }

        #endregion

        #region Events

        /// <inheritdoc/>
        public event EventHandler<HardwareChangedEventArgs<MemoryHardware>> HardwareChanged;

        #endregion
    }
}
