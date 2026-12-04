// SPDX-License-Identifier: MPL-2.0

#if !NETSTANDARD2_0

using Microsoft.Win32;

#pragma warning disable CA1416 // This call site is reachable on all platforms.

namespace BlackSharp.Hardware.Network.Platform
{
    /// <summary>
    /// Provides read-only network adapter metadata access through a Windows registry key.
    /// </summary>
    internal sealed class WindowsNetworkRegistryKey : IWindowsNetworkRegistryKey
    {
        #region Constructor

        /// <summary>
        /// Wraps an open registry key.
        /// </summary>
        /// <param name="key">The registry key.</param>
        internal WindowsNetworkRegistryKey(RegistryKey key)
        {
            _key = key;
        }

        #region Fields

        /// <summary>
        /// The underlying registry key.
        /// </summary>
        private readonly RegistryKey _key;

        #endregion

        #endregion

        #region Public

        /// <inheritdoc/>
        public IWindowsNetworkRegistryKey OpenSubKey(string path)
        {
            var key = _key.OpenSubKey(path, false);

            return key == null ? null : new WindowsNetworkRegistryKey(key);
        }

        /// <inheritdoc/>
        public string[] GetSubKeyNames()
        {
            return _key.GetSubKeyNames();
        }

        /// <inheritdoc/>
        public string[] GetValueNames()
        {
            return _key.GetValueNames();
        }

        /// <inheritdoc/>
        public object GetValue(string name)
        {
            return _key.GetValue(name);
        }

        /// <inheritdoc/>
        public void Dispose()
        {
            _key.Dispose();
        }

        #endregion
    }
}

#pragma warning restore CA1416

#endif
