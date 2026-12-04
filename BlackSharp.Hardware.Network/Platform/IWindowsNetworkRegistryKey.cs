// SPDX-License-Identifier: MPL-2.0

#if !NETSTANDARD2_0

namespace BlackSharp.Hardware.Network.Platform
{
    /// <summary>
    /// Provides read-only access to network adapter metadata registry keys.
    /// </summary>
    internal interface IWindowsNetworkRegistryKey : IDisposable
    {
        #region Public

        /// <summary>
        /// Opens a read-only subkey.
        /// </summary>
        /// <param name="path">The subkey path relative to this key.</param>
        /// <returns>The open subkey, or <see langword="null"/> if it is absent.</returns>
        IWindowsNetworkRegistryKey OpenSubKey(string path);

        /// <summary>
        /// Gets the names of the immediate subkeys.
        /// </summary>
        /// <returns>The subkey names.</returns>
        string[] GetSubKeyNames();

        /// <summary>
        /// Gets the names of the values in this key.
        /// </summary>
        /// <returns>The value names.</returns>
        string[] GetValueNames();

        /// <summary>
        /// Reads a registry value.
        /// </summary>
        /// <param name="name">The value name.</param>
        /// <returns>The value, or <see langword="null"/> if it is absent.</returns>
        object GetValue(string name);

        #endregion
    }
}

#endif
