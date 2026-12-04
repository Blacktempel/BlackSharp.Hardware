// SPDX-License-Identifier: MPL-2.0

using System.Globalization;
using System.Reflection;

namespace BlackSharp.Hardware.GPU.Detection
{
    /// <summary>
    /// Provides the GPU device database implementation used by the hardware monitoring system.
    /// </summary>
    public static class GPUDeviceDatabase
    {
        #region Fields

        /// <summary>
        /// Defines the fixed resource suffix value used by this component.
        /// </summary>
        private const string ResourceSuffix = ".Resources.GPUDeviceDatabase.csv";

        /// <summary>
        /// Stores the shared snapshot state used across component instances.
        /// </summary>
        private static readonly Lazy<DatabaseSnapshot> s_snapshot = new(LoadSnapshot);

        #endregion

        #region Properties

        /// <summary>
        /// Gets the entries associated with this instance.
        /// </summary>
        public static IReadOnlyList<GPUDeviceDatabaseEntry> Entries => s_snapshot.Value.Entries;

        #endregion

        #region Public

        /// <summary>
        /// Processes find for the GPU device database component.
        /// </summary>
        /// <param name="vendorID">The vendor identifier.</param>
        /// <param name="deviceID">The device identifier.</param>
        /// <returns>The value produced by find.</returns>
        public static GPUDeviceDatabaseMatch Find(ushort vendorID, ushort deviceID)
        {
            var snapshot = s_snapshot.Value;

            if (snapshot.ExactMatches.TryGetValue(CreateKey(vendorID, deviceID), out var exact))
            {
                return new GPUDeviceDatabaseMatch(exact, GPUDeviceDatabaseMatchKind.ExactDevice);
            }

            if (snapshot.VendorWildcardMatches.TryGetValue(vendorID, out var wildcard))
            {
                return new GPUDeviceDatabaseMatch(wildcard, GPUDeviceDatabaseMatchKind.VendorWildcard);
            }

            return new GPUDeviceDatabaseMatch(null, GPUDeviceDatabaseMatchKind.None);
        }

        #endregion

        #region Private

        /// <summary>
        /// Creates key.
        /// </summary>
        /// <param name="vendorID">The vendor identifier.</param>
        /// <param name="deviceID">The device identifier.</param>
        /// <returns>A new key instance.</returns>
        private static ulong CreateKey(ushort vendorID, ushort deviceID)
        {
            return ((ulong)vendorID << 16) | deviceID;
        }

        /// <summary>
        /// Loads snapshot.
        /// </summary>
        /// <returns>The value produced by load snapshot.</returns>
        private static DatabaseSnapshot LoadSnapshot()
        {
            // Build the complete lookup in temporary state before publishing it to concurrent readers.
            var assembly = typeof(GPUDeviceDatabase).GetTypeInfo().Assembly;
            var resourceName = assembly
                .GetManifestResourceNames()
                .FirstOrDefault(name => name.EndsWith(ResourceSuffix, StringComparison.Ordinal));

            if (resourceName == null)
            {
                return DatabaseSnapshot.Empty;
            }

            var entries = new List<GPUDeviceDatabaseEntry>();

            using (var stream = assembly.GetManifestResourceStream(resourceName))
            {
                if (stream == null)
                {
                    return DatabaseSnapshot.Empty;
                }

                using (var reader = new StreamReader(stream))
                {
                    // Parse every non-header database row while ignoring comments and blank lines.
                    while (!reader.EndOfStream)
                    {
                        var line = reader.ReadLine();

                        if (string.IsNullOrWhiteSpace(line)
                         || line[0] == '#'
                         || line.StartsWith("VendorID,", StringComparison.Ordinal))
                        {
                            continue;
                        }

                        var entry = ParseEntry(line);

                        if (entry != null)
                        {
                            entries.Add(entry);
                        }
                    }
                }
            }

            var exactMatches    = new Dictionary<ulong, GPUDeviceDatabaseEntry>();
            var wildcardMatches = new Dictionary<ushort, GPUDeviceDatabaseEntry>();

            // Index exact device records separately from vendor-wide wildcard fallbacks.
            foreach (var entry in entries)
            {
                if (entry.DeviceID == ushort.MaxValue)
                {
                    if (!wildcardMatches.ContainsKey(entry.VendorID))
                    {
                        wildcardMatches.Add(entry.VendorID, entry);
                    }

                    continue;
                }

                var key = CreateKey(entry.VendorID, entry.DeviceID);

                if (!exactMatches.ContainsKey(key))
                {
                    exactMatches.Add(key, entry);
                }
            }

            return new DatabaseSnapshot(entries.ToArray(), exactMatches, wildcardMatches);
        }

        /// <summary>
        /// Parses entry.
        /// </summary>
        /// <param name="line">The line used by the operation.</param>
        /// <returns>The parsed entry value.</returns>
        private static GPUDeviceDatabaseEntry ParseEntry(string line)
        {
            var parts = line.Split(',');

            if (parts.Length != 7)
            {
                return null;
            }

            return new GPUDeviceDatabaseEntry(
                ParseUInt16(parts[0]),
                ParseUInt16(parts[1]),
                ParseUInt32(parts[2]),
                ParseUInt32(parts[3]),
                ParseUInt32(parts[4]),
                ParseUInt32(parts[5]),
                ParseUInt32(parts[6]));
        }

        /// <summary>
        /// Parses UInt16.
        /// </summary>
        /// <param name="value">The value to use for parse UInt16.</param>
        /// <returns>The parsed UInt16 value.</returns>
        private static ushort ParseUInt16(string value)
        {
            return checked((ushort)ParseUInt32(value));
        }

        /// <summary>
        /// Parses UInt32.
        /// </summary>
        /// <param name="value">The value to use for parse UInt32.</param>
        /// <returns>The parsed UInt32 value.</returns>
        private static uint ParseUInt32(string value)
        {
            var text = (value ?? string.Empty).Trim();

            if (text.StartsWith("0x", StringComparison.OrdinalIgnoreCase))
            {
                return uint.Parse(text.Substring(2), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
            }

            return uint.Parse(text, NumberStyles.Integer, CultureInfo.InvariantCulture);
        }

        #endregion

        #region Nested Types

        /// <summary>
        /// Provides the database snapshot implementation used by the hardware monitoring system.
        /// </summary>
        sealed class DatabaseSnapshot
        {
            #region Constructor

            /// <summary>
            /// Initializes a new instance of the <see cref="DatabaseSnapshot"/> class.
            /// </summary>
            /// <param name="entries">The entries used by the operation.</param>
            /// <param name="exactMatches">The exact matches used by the operation.</param>
            /// <param name="vendorWildcardMatches">The vendor wildcard matches used by the operation.</param>
            public DatabaseSnapshot(
                IReadOnlyList<GPUDeviceDatabaseEntry> entries,
                IReadOnlyDictionary<ulong, GPUDeviceDatabaseEntry> exactMatches,
                IReadOnlyDictionary<ushort, GPUDeviceDatabaseEntry> vendorWildcardMatches)
            {
                Entries               = entries;
                ExactMatches          = exactMatches;
                VendorWildcardMatches = vendorWildcardMatches;
            }

            #endregion

            #region Fields

            /// <summary>
            /// Stores the shared empty state used across component instances.
            /// </summary>
            public static readonly DatabaseSnapshot Empty = new(
                Array.Empty<GPUDeviceDatabaseEntry>(),
                new Dictionary<ulong, GPUDeviceDatabaseEntry>(),
                new Dictionary<ushort, GPUDeviceDatabaseEntry>());

            #endregion

            #region Properties

            /// <summary>
            /// Gets the entries associated with this instance.
            /// </summary>
            public IReadOnlyList<GPUDeviceDatabaseEntry> Entries { get; }

            /// <summary>
            /// Gets the exact matches associated with this instance.
            /// </summary>
            public IReadOnlyDictionary<ulong, GPUDeviceDatabaseEntry> ExactMatches { get; }

            /// <summary>
            /// Gets the vendor wildcard matches associated with this instance.
            /// </summary>
            public IReadOnlyDictionary<ushort, GPUDeviceDatabaseEntry> VendorWildcardMatches { get; }

            #endregion
        }

        #endregion
    }
}
