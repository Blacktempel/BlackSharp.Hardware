// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Storage.Pnp;
using System.Text;

namespace BlackSharp.Hardware.Storage.Core
{
    /// <summary>
    /// Supplies Windows disk interfaces, volume enumeration and capacity queries.
    /// </summary>
    internal interface IWindowsStorageVolumeCatalog
    {
        #region Public

        /// <summary>
        /// Enumerates the current PnP disk interfaces.
        /// </summary>
        /// <returns>A snapshot of disk interface paths and instance identifiers.</returns>
        IReadOnlyList<PnpDiskNode> EnumerateDiskInterfaces();

        /// <summary>
        /// Starts enumerating current volume GUID paths.
        /// </summary>
        /// <param name="name">Receives the first volume path.</param>
        /// <returns>The search handle, or an invalid handle when enumeration cannot start.</returns>
        IntPtr FindFirstVolume(StringBuilder name);

        /// <summary>
        /// Retrieves another volume GUID path from the open search.
        /// </summary>
        /// <param name="search">The open search handle.</param>
        /// <param name="name">Receives the next volume path.</param>
        /// <returns>Whether another volume path was returned.</returns>
        bool FindNextVolume(IntPtr search, StringBuilder name);

        /// <summary>
        /// Closes the volume search handle.
        /// </summary>
        /// <param name="search">The open search handle.</param>
        void CloseVolumeSearch(IntPtr search);

        /// <summary>
        /// Resolves a DOS volume name to the underlying NT device names.
        /// </summary>
        /// <param name="name">The unprefixed DOS name.</param>
        /// <param name="target">Receives the null-terminated device names.</param>
        /// <returns>The number of characters returned, or zero on failure.</returns>
        uint QueryDosVolume(string name, char[] target);

        /// <summary>
        /// Reads total capacity and free capacity from a volume.
        /// </summary>
        /// <param name="path">The volume GUID path with a trailing separator.</param>
        /// <param name="totalBytes">Receives the volume capacity in bytes.</param>
        /// <param name="freeBytes">Receives the free capacity in bytes.</param>
        /// <returns>Whether both values were retrieved.</returns>
        bool TryReadCapacity(string path, out ulong totalBytes, out ulong freeBytes);

        #endregion
    }
}
