// SPDX-License-Identifier: MPL-2.0

using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.GPU.Interop.Nvidia.Structures
{
    /// <summary>
    /// Represents NVIDIA thermal sensors data exchanged with the underlying platform.
    /// </summary>
    [StructLayout(LayoutKind.Sequential, Pack = 8)]
    internal struct NvidiaThermalSensors
    {
        #region Fields

        /// <summary>
        /// Carries the version value exchanged with the native API.
        /// </summary>
        public uint Version;

        /// <summary>
        /// Defines the bit mask used to extract mask.
        /// </summary>
        public uint Mask;

        /// <summary>
        /// Stores the known reserved entries used by this component.
        /// </summary>
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = NvidiaGpuNativeMethods.ThermalSensorReservedCount)]
        public int[] Reserved;

        /// <summary>
        /// Stores the known temperatures entries used by this component.
        /// </summary>
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = NvidiaGpuNativeMethods.ThermalSensorTemperatureCount)]
        public int[] Temperatures;

        #endregion
    }
}
