// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.GPU.Interop.Nvidia.Enums;
using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.GPU.Interop.Nvidia.Structures
{
    /// <summary>
    /// Represents NVIDIA fan cooler control item data exchanged with the underlying platform.
    /// </summary>
    [StructLayout(LayoutKind.Sequential, Pack = 8)]
    internal struct NvidiaFanCoolerControlItem
    {
        #region Fields

        /// <summary>
        /// Carries the cooler ID value exchanged with the native API.
        /// </summary>
        public uint                 CoolerID;

        /// <summary>
        /// Carries the level value exchanged with the native API.
        /// </summary>
        public uint                 Level;

        /// <summary>
        /// Carries the control mode value exchanged with the native API.
        /// </summary>
        public NvidiaFanControlMode ControlMode;

        /// <summary>
        /// Stores the known reserved entries used by this component.
        /// </summary>
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 8, ArraySubType = UnmanagedType.U4)]
        public uint[] Reserved;

        #endregion
    }
}
