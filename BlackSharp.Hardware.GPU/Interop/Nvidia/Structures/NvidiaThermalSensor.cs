// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.GPU.Interop.Nvidia.Enums;
using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.GPU.Interop.Nvidia.Structures
{
    /// <summary>
    /// Represents NVIDIA thermal sensor data exchanged with the underlying platform.
    /// </summary>
    [StructLayout(LayoutKind.Sequential, Pack = 8)]
    internal struct NvidiaThermalSensor
    {
        #region Fields

        /// <summary>
        /// Carries the controller value exchanged with the native API.
        /// </summary>
        public int                 Controller;

        /// <summary>
        /// Defines the default min temp used when no explicit value is supplied.
        /// </summary>
        public uint                DefaultMinTemp;

        /// <summary>
        /// Defines the default max temp used when no explicit value is supplied.
        /// </summary>
        public uint                DefaultMaxTemp;

        /// <summary>
        /// Carries the current temp value exchanged with the native API.
        /// </summary>
        public uint                CurrentTemp;

        /// <summary>
        /// Carries the target value exchanged with the native API.
        /// </summary>
        public NvidiaThermalTarget Target;

        #endregion
    }
}
