// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Network.Platform;

namespace BlackSharp.Hardware.Network.Tests.Platform
{
    /// <summary>
    /// Stores registry fixture keys and values in memory.
    /// </summary>
    internal sealed class FixtureNetworkRegistryKey : IWindowsNetworkRegistryKey
    {
        #region Properties

        /// <summary>
        /// Gets the fixture keys by the relative paths used by the reader.
        /// </summary>
        public Dictionary<string, FixtureNetworkRegistryKey> SubKeys { get; } = new(StringComparer.OrdinalIgnoreCase);

        /// <summary>
        /// Gets the fixture values by name.
        /// </summary>
        public Dictionary<string, object> Values { get; } = new(StringComparer.OrdinalIgnoreCase);

        #endregion

        #region Public

        /// <inheritdoc/>
        public IWindowsNetworkRegistryKey OpenSubKey(string path)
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
        public object GetValue(string name)
        {
            return Values.TryGetValue(name, out var value) ? value : null;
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
