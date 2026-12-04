// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Extensions;
using System.Net.NetworkInformation;

namespace BlackSharp.Hardware.Network.Monitoring
{
    /// <summary>
    /// Monitors system network change state and reports relevant changes.
    /// </summary>
    public sealed class SystemNetworkChangeMonitor : INetworkChangeMonitor
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="SystemNetworkChangeMonitor"/> class.
        /// </summary>
        public SystemNetworkChangeMonitor()
            : this(true)
        {
        }

        /// <summary>
        /// Creates a monitor with an optional subscription to platform network events.
        /// </summary>
        /// <param name="subscribeToSystemEvents">Whether to receive notifications from <see cref="NetworkChange"/>.</param>
        internal SystemNetworkChangeMonitor(bool subscribeToSystemEvents)
        {
            _subscribedToSystemEvents = subscribeToSystemEvents;

            if (_subscribedToSystemEvents)
            {
                NetworkChange.NetworkAddressChanged      += OnNetworkAddressChanged;
                NetworkChange.NetworkAvailabilityChanged += OnNetworkAvailabilityChanged;
            }
        }

        #endregion

        #region Fields

        /// <summary>
        /// Stores the disposed state associated with this instance.
        /// </summary>
        private bool _disposed;

        /// <summary>
        /// Records whether this monitor registered handlers with the platform event source.
        /// </summary>
        private readonly bool _subscribedToSystemEvents;

        #endregion

        #region Public

        /// <inheritdoc/>
        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;

            if (_subscribedToSystemEvents)
            {
                NetworkChange.NetworkAddressChanged      -= OnNetworkAddressChanged;
                NetworkChange.NetworkAvailabilityChanged -= OnNetworkAvailabilityChanged;
            }
        }

        #endregion

        #region Internal

        /// <summary>
        /// Handles network address changed notifications and updates the associated state.
        /// </summary>
        /// <param name="sender">The object that raised the event.</param>
        /// <param name="e">The data associated with the event.</param>
        internal void OnNetworkAddressChanged(object sender, EventArgs e)
        {
            RaiseNetworkChanged();
        }

        /// <summary>
        /// Handles network availability changed notifications and updates the associated state.
        /// </summary>
        /// <param name="sender">The object that raised the event.</param>
        /// <param name="e">The data associated with the event.</param>
        internal void OnNetworkAvailabilityChanged(object sender, NetworkAvailabilityEventArgs e)
        {
            RaiseNetworkChanged();
        }

        /// <summary>
        /// Processes raise network changed for the system network change component.
        /// </summary>
        internal void RaiseNetworkChanged()
        {
            NetworkChanged.InvokeAllSafely(this, EventArgs.Empty);
        }

        #endregion

        #region Events

        /// <inheritdoc/>
        public event EventHandler NetworkChanged;

        #endregion
    }
}
