// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.ACPI.Reader
{
    /// <summary>
    /// Provides read-only access to ACPI table registry keys.
    /// </summary>
    internal interface IWindowsACPIRegistryKey : IDisposable
    {
        #region Public

        /// <summary>
        /// Opens a read-only subkey.
        /// </summary>
        /// <param name="path">The subkey path relative to this key.</param>
        /// <returns>The open subkey, or <see langword="null"/> if it is absent.</returns>
        IWindowsACPIRegistryKey OpenSubKey(string path);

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
        /// Reads a value if its registry type is binary.
        /// </summary>
        /// <param name="name">The value name.</param>
        /// <param name="data">Receives the bytes, or <see langword="null"/> if no bytes are available.</param>
        /// <returns><see langword="true"/> if the value is binary.</returns>
        bool TryReadBinaryValue(string name, out byte[] data);

        #endregion
    }
}
