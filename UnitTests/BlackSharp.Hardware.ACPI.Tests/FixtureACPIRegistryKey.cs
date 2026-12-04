// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.ACPI.Reader;

namespace BlackSharp.Hardware.ACPI.Tests
{
    /// <summary>
    /// Stores registry fixture keys and values in memory.
    /// </summary>
    internal sealed class FixtureACPIRegistryKey : IWindowsACPIRegistryKey
    {
        #region Properties

        /// <summary>
        /// Gets the fixture keys by the relative paths used by the reader.
        /// </summary>
        public Dictionary<string, FixtureACPIRegistryKey> SubKeys { get; } = new(StringComparer.OrdinalIgnoreCase);

        /// <summary>
        /// Gets the fixture values by name.
        /// </summary>
        public Dictionary<string, object> Values { get; } = new(StringComparer.OrdinalIgnoreCase);

        #endregion

        #region Public

        /// <inheritdoc/>
        public IWindowsACPIRegistryKey OpenSubKey(string path)
        {
            return SubKeys.TryGetValue(path, out var key) ? key : null;
        }

        /// <inheritdoc/>
        public string[] GetSubKeyNames()
        {
            return SubKeys.Keys.Where(path => path.IndexOf('\\') < 0).ToArray();
        }

        /// <inheritdoc/>
        public string[] GetValueNames()
        {
            return Values.Keys.ToArray();
        }

        /// <inheritdoc/>
        public bool TryReadBinaryValue(string name, out byte[] data)
        {
            data = Values.TryGetValue(name, out var value) ? value as byte[] : null;

            return data != null;
        }

        /// <summary>
        /// Leaves the in-memory fixture unchanged.
        /// </summary>
        public void Dispose()
        {
        }

        #endregion
    }
}
