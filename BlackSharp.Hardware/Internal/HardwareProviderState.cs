// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions.Interfaces;

namespace BlackSharp.Hardware.Internal
{
    /// <summary>
    /// Provides the hardware provider state implementation used by the hardware monitoring system.
    /// </summary>
    internal sealed class HardwareProviderState : IDisposable
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="HardwareProviderState"/> class.
        /// </summary>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <param name="provider">The provider used by the operation.</param>
        /// <param name="diagnostic">The diagnostic used by the operation.</param>
        /// <exception cref="ArgumentException">Thrown when <paramref name="name"/> is invalid.</exception>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="provider"/> is <see langword="null"/>.
        /// </exception>
        public HardwareProviderState(string name, IHardwareProvider provider, HardwareProviderDiagnostic diagnostic)
        {
            Name = string.IsNullOrWhiteSpace(name)
                ? throw new ArgumentException("The provider name must not be empty.", nameof(name))
                : name;

            Provider   = provider   ?? throw new ArgumentNullException(nameof(provider  ));
            Diagnostic = diagnostic ?? throw new ArgumentNullException(nameof(diagnostic));

            if (Provider is IHardwareRediscoveryNotifier notifier)
            {
                notifier.RediscoveryRequested += OnRediscoveryRequested;
            }
        }

        #endregion

        #region Fields

        /// <summary>
        /// Stores the discovery requested state associated with this instance.
        /// </summary>
        private int _discoveryRequested = 1;

        /// <summary>
        /// Stores the start timestamp of the latest discovery pass that selected this provider.
        /// </summary>
        private long _lastDiscoveryStartTimestamp;

        #endregion

        #region Properties

        /// <summary>
        /// Gets the hardware associated with this instance.
        /// </summary>
        public List<IHardware> Hardware { get; } = new List<IHardware>();

        /// <summary>
        /// Gets the diagnostic.
        /// </summary>
        public HardwareProviderDiagnostic Diagnostic { get; }

        /// <summary>
        /// Gets a value indicating whether the discovery requested condition is present.
        /// </summary>
        public bool IsDiscoveryRequested => Volatile.Read(ref _discoveryRequested) != 0;

        /// <summary>
        /// Gets the start timestamp of the latest discovery pass that selected this provider.
        /// </summary>
        public long LastDiscoveryStartTimestamp => Interlocked.Read(ref _lastDiscoveryStartTimestamp);

        /// <summary>
        /// Gets the name.
        /// </summary>
        public string Name { get; }

        /// <summary>
        /// Gets the provider.
        /// </summary>
        public IHardwareProvider Provider { get; }

        #endregion

        #region Public

        /// <inheritdoc/>
        public void Dispose()
        {
            if (Provider is IHardwareRediscoveryNotifier notifier)
            {
                notifier.RediscoveryRequested -= OnRediscoveryRequested;
            }

            if (Provider is IDisposable disposable)
            {
                disposable.Dispose();
            }
        }

        /// <summary>
        /// Processes should discover for the hardware provider state component.
        /// </summary>
        /// <param name="force">The force used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        public bool ShouldDiscover(bool force)
        {
            if (force)
            {
                Interlocked.Exchange(ref _discoveryRequested, 0);

                return true;
            }

            return Interlocked.Exchange(ref _discoveryRequested, 0) != 0;
        }

        /// <summary>
        /// Processes request discovery for the hardware provider state component.
        /// </summary>
        public void RequestDiscovery()
        {
            Interlocked.Exchange(ref _discoveryRequested, 1);
        }

        /// <summary>
        /// Records the scheduling baseline of the current discovery pass.
        /// </summary>
        /// <param name="timestamp">The timestamp in stopwatch ticks.</param>
        public void RecordDiscoveryStart(long timestamp)
        {
            Interlocked.Exchange(ref _lastDiscoveryStartTimestamp, timestamp);
        }

        #endregion

        #region Private

        /// <summary>
        /// Handles rediscovery requested notifications and updates the associated state.
        /// </summary>
        /// <param name="sender">The object that raised the event.</param>
        /// <param name="e">The data associated with the event.</param>
        private void OnRediscoveryRequested(object sender, EventArgs e)
        {
            RequestDiscovery();

            RediscoveryRequested?.Invoke(this, EventArgs.Empty);
        }

        #endregion

        #region Events

        /// <summary>
        /// Occurs when rediscovery requested.
        /// </summary>
        public event EventHandler RediscoveryRequested;

        #endregion
    }
}
