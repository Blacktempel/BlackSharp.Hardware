// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Storage.Pnp;
using System.Text;
using Kernel32 = BlackSharp.Core.Interop.Windows.Native.Kernel32;

namespace BlackSharp.Hardware.Storage.Core
{
    /// <summary>
    /// Queries Windows for the current volume catalog and PnP disk inventory.
    /// </summary>
    internal sealed class WindowsStorageVolumeCatalog : IWindowsStorageVolumeCatalog
    {
        #region Public

        /// <inheritdoc/>
        public IReadOnlyList<PnpDiskNode> EnumerateDiskInterfaces() => PnpDiskEnumerator.EnumerateDiskInterfaces(false);

        /// <inheritdoc/>
        public IntPtr FindFirstVolume(StringBuilder name) => Kernel32.FindFirstVolume(name, name.Capacity);

        /// <inheritdoc/>
        public bool FindNextVolume(IntPtr search, StringBuilder name) => Kernel32.FindNextVolume(search, name, name.Capacity);

        /// <inheritdoc/>
        public void CloseVolumeSearch(IntPtr search) => Kernel32.FindVolumeClose(search);

        /// <inheritdoc/>
        public uint QueryDosVolume(string name, char[] target) => Kernel32.QueryDosDevice(name, target, target.Length);

        /// <inheritdoc/>
        public bool TryReadCapacity(string path, out ulong totalBytes, out ulong freeBytes)
        {
            return Kernel32.GetDiskFreeSpaceEx(path, out _, out totalBytes, out freeBytes);
        }

        #endregion
    }
}
