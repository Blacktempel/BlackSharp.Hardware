// SPDX-License-Identifier: MPL-2.0

using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.GPU.Interop.Nvidia.Structures
{
    /// <summary>
    /// Represents NVIDIA memory info ex data exchanged with the underlying platform.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    internal struct NvidiaMemoryInfoEx
    {
        #region Fields

        /// <summary>
        /// Carries the version value exchanged with the native API.
        /// </summary>
        public uint  Version;

        /// <summary>
        /// Carries the dedicated video memory value exchanged with the native API.
        /// </summary>
        public ulong DedicatedVideoMemory;

        /// <summary>
        /// Carries the available dedicated video memory value exchanged with the native API.
        /// </summary>
        public ulong AvailableDedicatedVideoMemory;

        /// <summary>
        /// Carries the system video memory value exchanged with the native API.
        /// </summary>
        public ulong SystemVideoMemory;

        /// <summary>
        /// Carries the shared system memory value exchanged with the native API.
        /// </summary>
        public ulong SharedSystemMemory;

        /// <summary>
        /// Carries the current available dedicated video memory value exchanged with the native API.
        /// </summary>
        public ulong CurrentAvailableDedicatedVideoMemory;

        /// <summary>
        /// Defines the expected size of dedicated video memory evictions size.
        /// </summary>
        public ulong DedicatedVideoMemoryEvictionsSize;

        /// <summary>
        /// Defines the expected size of dedicated video memory eviction count.
        /// </summary>
        public ulong DedicatedVideoMemoryEvictionCount;

        /// <summary>
        /// Defines the expected size of dedicated video memory promotions size.
        /// </summary>
        public ulong DedicatedVideoMemoryPromotionsSize;

        /// <summary>
        /// Defines the expected size of dedicated video memory promotion count.
        /// </summary>
        public ulong DedicatedVideoMemoryPromotionCount;

        #endregion
    }
}
