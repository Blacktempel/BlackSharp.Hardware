// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Storage.Core;
using BlackSharp.Hardware.Storage.Pnp;
using System.ComponentModel;
using System.Text;

namespace BlackSharp.Hardware.Storage.Tests.Core
{
    /// <summary>
    /// Supplies in-memory disk interfaces, volume aliases and capacity data for Windows discovery tests.
    /// </summary>
    internal sealed class FixtureWindowsStorageVolumeCatalog : IWindowsStorageVolumeCatalog
    {
        #region Fields

        /// <summary>
        /// Stores the synthetic handle assigned to an open volume search.
        /// </summary>
        private static readonly IntPtr s_search = new IntPtr(10);

        /// <summary>
        /// Stores the next volume path's index for the open search.
        /// </summary>
        private int _nextVolume;

        #endregion

        #region Properties

        /// <summary>
        /// Gets the synthetic SetupAPI disk interfaces in discovery order.
        /// </summary>
        internal List<PnpDiskNode> Disks { get; } = new();

        /// <summary>
        /// Gets the synthetic volume paths in enumeration order.
        /// </summary>
        internal List<string> Volumes { get; } = new();

        /// <summary>
        /// Gets the NT device name assigned to each volume alias.
        /// </summary>
        internal Dictionary<string, string> DeviceNames { get; } = new(StringComparer.OrdinalIgnoreCase);

        /// <summary>
        /// Gets the recorded capacity data for each readable volume.
        /// </summary>
        internal Dictionary<string, VolumeCapacity> Capacities { get; } = new(StringComparer.OrdinalIgnoreCase);

        /// <summary>
        /// Gets the paths for which capacity was requested.
        /// </summary>
        internal List<string> CapacityQueries { get; } = new();

        /// <summary>
        /// Gets or sets whether the disk snapshot should fail with a Windows enumeration error.
        /// </summary>
        internal bool FailDiskEnumeration { get; set; }

        /// <summary>
        /// Gets the number of volume searches started through the fixture.
        /// </summary>
        internal int SearchCount { get; private set; }

        /// <summary>
        /// Gets the number of opened searches that were closed.
        /// </summary>
        internal int CloseCount { get; private set; }

        #endregion

        #region Public

        /// <inheritdoc/>
        public IReadOnlyList<PnpDiskNode> EnumerateDiskInterfaces()
        {
            return FailDiskEnumeration ? throw new Win32Exception("Simulated disk enumeration failure.") : Disks;
        }

        /// <inheritdoc/>
        public IntPtr FindFirstVolume(StringBuilder name)
        {
            ++SearchCount;
            _nextVolume = 0;

            return FindNextVolume(s_search, name) ? s_search : IntPtr.Zero;
        }

        /// <inheritdoc/>
        public bool FindNextVolume(IntPtr search, StringBuilder name)
        {
            Assert.AreEqual(s_search, search);
            Assert.AreEqual(0, name.Length);

            if (_nextVolume >= Volumes.Count)
            {
                return false;
            }

            name.Append(Volumes[_nextVolume++]);

            return true;
        }

        /// <inheritdoc/>
        public void CloseVolumeSearch(IntPtr search)
        {
            Assert.AreEqual(s_search, search);
            ++CloseCount;
        }

        /// <inheritdoc/>
        public uint QueryDosVolume(string name, char[] target)
        {
            if (!DeviceNames.TryGetValue(name, out var path))
            {
                return 0;
            }

            path.CopyTo(0, target, 0, path.Length);
            target[path.Length] = '\0';

            return (uint)(path.Length + 1);
        }

        /// <inheritdoc/>
        public bool TryReadCapacity(string path, out ulong totalBytes, out ulong freeBytes)
        {
            CapacityQueries.Add(path);
            var found = Capacities.TryGetValue(path, out var capacity);
            totalBytes = capacity.Total;
            freeBytes  = capacity.Free;

            return found;
        }

        #endregion

        #region Nested Types

        /// <summary>
        /// Stores the fixture capacity of a volume.
        /// </summary>
        internal readonly struct VolumeCapacity
        {
            #region Constructor

            /// <summary>
            /// Initializes a value that stores the fixture capacity of a volume.
            /// </summary>
            /// <param name="total">The total capacity in bytes.</param>
            /// <param name="free">The free capacity in bytes.</param>
            public VolumeCapacity(ulong total, ulong free)
            {
                Total = total;
                Free  = free;
            }

            #endregion

            #region Properties

            /// <summary>
            /// Gets the total capacity in bytes.
            /// </summary>
            public ulong Total { get; }

            /// <summary>
            /// Gets the free capacity in bytes.
            /// </summary>
            public ulong Free { get; }

            #endregion
        }

        #endregion
    }
}
