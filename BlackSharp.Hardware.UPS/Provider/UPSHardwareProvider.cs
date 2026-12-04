// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Network;
using BlackSharp.Hardware.Abstractions.Events;
using BlackSharp.Hardware.Abstractions.Interfaces;
using BlackSharp.Hardware.Abstractions.Logging;
using BlackSharp.Hardware.Abstractions.Monitoring;
using BlackSharp.Hardware.UPS.Hardware;
using BlackSharp.Hardware.UPS.Protocol;
using System.Diagnostics;
using System.Globalization;

namespace BlackSharp.Hardware.UPS.Provider
{
    /// <summary>
    /// Discovers locally or explicitly configured NUT UPS devices.
    /// </summary>
    public sealed class UPSHardwareProvider :
        IHardwareProvider,
        IHardwareBatchRefreshProvider,
        IHardwareChangeNotifier<UPSHardware>,
        IPeriodicHardwareRediscoveryProvider
    {
        #region Constructor

        /// <summary>
        /// Initializes a provider that queries the local NUT server.
        /// </summary>
        public UPSHardwareProvider()
            : this(new UPSHardwareProviderOptions())
        {
        }

        /// <summary>
        /// Initializes a provider with a configured NUT server.
        /// </summary>
        /// <param name="options">The NUT server options.</param>
        public UPSHardwareProvider(UPSHardwareProviderOptions options)
            : this(options, null)
        {
        }

        /// <summary>
        /// Initializes a provider using the supplied connection factory.
        /// </summary>
        /// <param name="options">The NUT server options.</param>
        /// <param name="connectionFactory">The connection factory, or <see langword="null"/> to use TCP.</param>
        internal UPSHardwareProvider(UPSHardwareProviderOptions options, INUTConnectionFactory connectionFactory)
        {
            _options = (options ?? throw new ArgumentNullException(nameof(options))).Clone();

            HardwareAssemblyLog<UPSHardwareProvider>.ConfigureFilePath(_options.LogFilePath);

            if (string.IsNullOrWhiteSpace(_options.Host)
             || !PortValidation.IsValid(_options.Port)
             || _options.TimeoutMilliseconds < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(options), "The NUT server endpoint or timeout is invalid.");
            }

            _client = new NUTClient(_options, connectionFactory);
        }

        #endregion

        #region Fields

        /// <summary>
        /// Stores a private copy of the configured endpoint.
        /// </summary>
        private readonly UPSHardwareProviderOptions _options;

        /// <summary>
        /// Stores the client used for read-only NUT queries.
        /// </summary>
        private readonly NUTClient _client;

        /// <summary>
        /// Keeps hardware identities stable during rediscovery.
        /// </summary>
        private readonly HardwareChangeTracker<UPSHardware> _hardwareChangeTracker = new();

        /// <summary>
        /// Stores the first device index for the next shared polling pass.
        /// </summary>
        private int _nextRefreshIndex;

        #endregion

        #region Properties

        /// <summary>
        /// Gets the last discovered UPS devices.
        /// </summary>
        public IReadOnlyList<UPSHardware> Hardware => _hardwareChangeTracker.Hardware;

        #endregion

        #region Public

        /// <inheritdoc/>
        public IReadOnlyList<IHardware> DiscoverHardware()
        {
            var deadline = Stopwatch.StartNew();

            if (!_client.TryListUPS(out var discovered, deadline))
            {
                // A failed query is not evidence that all previously discovered UPS devices were removed.
                return Hardware.Cast<IHardware>().ToArray();
            }

            var existing = Hardware.ToDictionary(item => item.ID, StringComparer.OrdinalIgnoreCase);
            var result   = new List<UPSHardware>();

            // Reuse known devices and initialize new devices within the remaining discovery budget.
            foreach (var pair in discovered)
            {
                var id = "nut:" + _options.Host + ":" + _options.Port.ToString(CultureInfo.InvariantCulture) + ":" + pair.Key;

                if (existing.TryGetValue(id, out var hardware)
                 && !HardwareRefreshStatusUtilities.ShouldReplace(hardware))
                {
                    result.Add(hardware);
                    continue;
                }

                hardware = new UPSHardware(_client, _options.Host, _options.Port, pair.Key, pair.Value);

                if (deadline.ElapsedMilliseconds < _options.TimeoutMilliseconds)
                {
                    hardware.Refresh(deadline);
                }

                result.Add(hardware);
            }

            var changes = _hardwareChangeTracker.Update(result);

            HardwareChangeTracker<UPSHardware>.RaiseChanges(this, HardwareChanged, changes);

            return result.Cast<IHardware>().ToArray();
        }

        /// <inheritdoc/>
        public IReadOnlyList<IHardware> RediscoverHardware()
        {
            return DiscoverHardware();
        }

        /// <summary>
        /// Refreshes NUT devices using a single timeout for the entire pass.
        /// </summary>
        /// <param name="hardware">The devices scheduled for refresh.</param>
        public void RefreshHardware(IReadOnlyList<IHardware> hardware)
        {
            if (hardware.Count == 0)
            {
                return;
            }

            var deadline = Stopwatch.StartNew();
            var index = _nextRefreshIndex % hardware.Count;

            // Poll from the saved index and resume at the first unvisited device on the next pass.
            for (int visited = 0; visited < hardware.Count && deadline.ElapsedMilliseconds < _options.TimeoutMilliseconds; ++visited)
            {
                if (hardware[index] is UPSHardware ups)
                {
                    ups.Refresh(deadline);
                }

                index = (index + 1) % hardware.Count;
            }

            _nextRefreshIndex = index;
        }

        #endregion

        #region Events

        /// <inheritdoc/>
        public event EventHandler<HardwareChangedEventArgs<UPSHardware>> HardwareChanged;

        #endregion
    }
}
