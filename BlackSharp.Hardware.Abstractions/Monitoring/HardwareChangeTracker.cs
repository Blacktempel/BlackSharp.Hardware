// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Extensions;
using BlackSharp.Hardware.Abstractions.Events;
using BlackSharp.Hardware.Abstractions.Interfaces;

namespace BlackSharp.Hardware.Abstractions.Monitoring
{
    /// <summary>
    /// Provides the hardware change tracker implementation used by the hardware monitoring system.
    /// </summary>
    /// <typeparam name="THardware">The hardware type.</typeparam>
    public sealed class HardwareChangeTracker<THardware>
        where THardware : class, IHardware
    {
        #region Fields

        /// <summary>
        /// Synchronizes access to state shared by concurrent operations.
        /// </summary>
        private readonly object _syncRoot = new();

        /// <summary>
        /// Stores the known hardware entries used by this component.
        /// </summary>
        private IReadOnlyList<THardware> _hardware = Array.Empty<THardware>();

        /// <summary>
        /// Stores the initialized state associated with this instance.
        /// </summary>
        private bool                     _initialized;

        #endregion

        #region Properties

        /// <summary>
        /// Gets the hardware associated with this instance.
        /// </summary>
        public IReadOnlyList<THardware> Hardware
        {
            get
            {
                lock (_syncRoot)
                {
                    return _hardware.ToArray();
                }
            }
        }

        #endregion

        #region Public

        /// <summary>
        /// Processes raise changes for the hardware change tracker component.
        /// </summary>
        /// <param name="sender">The object that raised the event.</param>
        /// <param name="handlers">The handlers used by the operation.</param>
        /// <param name="changes">The changes used by the operation.</param>
        public static void RaiseChanges(
            object sender,
            EventHandler<HardwareChangedEventArgs<THardware>> handlers,
            IReadOnlyList<HardwareChangedEventArgs<THardware>> changes)
        {
            if (handlers == null || changes == null)
            {
                return;
            }

            // Invoke each change separately so one subscriber exception is isolated by InvokeAllSafely and cannot
            // prevent later additions or removals from reaching the remaining subscribers.
            foreach (var change in changes)
            {
                handlers.InvokeAllSafely(sender, change);
            }
        }

        /// <summary>
        /// Processes update for the hardware change tracker component.
        /// </summary>
        /// <param name="hardware">The hardware used by the operation.</param>
        /// <returns>The update entries.</returns>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="hardware"/> is <see langword="null"/>.
        /// </exception>
        public IReadOnlyList<HardwareChangedEventArgs<THardware>> Update(IEnumerable<THardware> hardware)
        {
            if (hardware == null)
            {
                throw new ArgumentNullException(nameof(hardware));
            }

            lock (_syncRoot)
            {
                var currentHardware = new List<THardware>();

                var currentByID = new Dictionary<string, THardware>(StringComparer.OrdinalIgnoreCase);

                // Materialize and de-duplicate under the same lock. Providers may yield lazily, and evaluating that
                // sequence after publication could mix devices from two discovery passes.
                foreach (var item in hardware)
                {
                    if (item == null
                     || string.IsNullOrWhiteSpace(item.ID)
                     || currentByID.ContainsKey(item.ID))
                    {
                        continue;
                    }

                    currentHardware.Add(item);
                    currentByID.Add(item.ID, item);
                }

                if (!_initialized)
                {
                    // The first scan establishes the baseline. Treating every device as newly added during startup
                    // would create noisy notifications before consumers have received the initial hardware tree.
                    _hardware    = currentHardware.ToArray();
                    _initialized = true;

                    return Array.Empty<HardwareChangedEventArgs<THardware>>();
                }

                var previousByID = _hardware.ToDictionary(item => item.ID, StringComparer.OrdinalIgnoreCase);
                var changes = new List<HardwareChangedEventArgs<THardware>>();

                // Detect removals against the de-duplicated current set while retaining the previous object in the
                // event so subscribers can release resources associated with that exact instance.
                foreach (var previous in _hardware)
                {
                    if (!currentByID.ContainsKey(previous.ID))
                    {
                        changes.Add(new HardwareChangedEventArgs<THardware>(previous, HardwareChangeType.Removed));
                    }
                }

                var nextHardware = new List<THardware>();

                // Reconcile the current discovery result with established instances and record newly added hardware.
                foreach (var current in currentHardware)
                {
                    if (!previousByID.TryGetValue(current.ID, out var previous))
                    {
                        // New IDs publish both a new object in the snapshot and an Added notification.
                        nextHardware.Add(current);

                        changes.Add(new HardwareChangedEventArgs<THardware>(current, HardwareChangeType.Added));
                        continue;
                    }

                    // Prefer the established object while it remains usable. This keeps sensor references stable
                    // even when a provider constructs equivalent candidates on every rediscovery.
                    nextHardware.Add(HardwareRefreshStatusUtilities.ShouldReplace(previous) ? current : previous);
                }

                // Replace the immutable snapshot only after all comparisons are complete.
                _hardware = nextHardware.ToArray();

                return changes;
            }
        }

        #endregion
    }
}
