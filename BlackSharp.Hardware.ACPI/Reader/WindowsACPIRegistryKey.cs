// SPDX-License-Identifier: MPL-2.0

using Microsoft.Win32;

#pragma warning disable CA1416 // This call site is reachable on all platforms.

namespace BlackSharp.Hardware.ACPI.Reader
{
    /// <summary>
    /// Provides read-only ACPI table access through a Windows registry key.
    /// </summary>
    internal sealed class WindowsACPIRegistryKey : IWindowsACPIRegistryKey
    {
        #region Constructor

        /// <summary>
        /// Wraps an open registry key.
        /// </summary>
        /// <param name="key">The registry key.</param>
        internal WindowsACPIRegistryKey(RegistryKey key)
        {
            _key = key;
        }

        #endregion

        #region Fields

        /// <summary>
        /// The underlying registry key.
        /// </summary>
        private readonly RegistryKey _key;

        #endregion

        #region Public

        /// <inheritdoc/>
        public IWindowsACPIRegistryKey OpenSubKey(string path)
        {
            var key = _key.OpenSubKey(path, false);

            return key == null ? null : new WindowsACPIRegistryKey(key);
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
        public bool TryReadBinaryValue(string name, out byte[] data)
        {
            data = null;

            if (_key.GetValueKind(name) != RegistryValueKind.Binary)
            {
                return false;
            }

            data = _key.GetValue(name) as byte[];

            return true;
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
