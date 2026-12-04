// SPDX-License-Identifier: MPL-2.0

using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.GPU.Interop.Nvidia.Structures
{
    /// <summary>
    /// Represents NVIDIA GPU clock frequencies data exchanged with the underlying platform.
    /// </summary>
    [StructLayout(LayoutKind.Sequential, Pack = 8)]
    internal struct NvidiaGpuClockFrequencies
    {
        #region Fields

        /// <summary>
        /// Carries the version value exchanged with the native API.
        /// </summary>
        public uint           Version;

        /// <summary>
        /// Carries the reserved value exchanged with the native API.
        /// </summary>
        private readonly uint _reserved;

        /// <summary>
        /// Stores the known clocks entries used by this component.
        /// </summary>
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = NvidiaGpuNativeMethods.MaxGpuClockDomains)]
        public NvidiaGpuClockFrequenciesDomain[] Clocks;

        #endregion
    }
}
