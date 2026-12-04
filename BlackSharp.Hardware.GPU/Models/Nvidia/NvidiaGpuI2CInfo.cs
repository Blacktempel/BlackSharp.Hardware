// SPDX-License-Identifier: MPL-2.0

using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.GPU.Models.Nvidia
{
    /// <summary>
    /// Represents NVIDIA GPU I2C info data.
    /// </summary>
    [StructLayout(LayoutKind.Sequential, Pack = 8)]
    internal struct NvidiaGpuI2CInfo
    {
        #region Fields

        /// <summary>
        /// Carries the version value exchanged with the native API.
        /// </summary>
        public uint   Version;

        /// <summary>
        /// Defines the bit mask used to extract display mask.
        /// </summary>
        public uint   DisplayMask;

        /// <summary>
        /// Carries the is ddc port value exchanged with the native API.
        /// </summary>
        public byte   IsDdcPort;

        /// <summary>
        /// Carries the device address value exchanged with the native API.
        /// </summary>
        public byte   DeviceAddress;

        /// <summary>
        /// Identifies the hardware register used for register address.
        /// </summary>
        public IntPtr RegisterAddress;

        /// <summary>
        /// Defines the expected size of register address size.
        /// </summary>
        public uint   RegisterAddressSize;

        /// <summary>
        /// Carries the data value exchanged with the native API.
        /// </summary>
        public IntPtr Data;

        /// <summary>
        /// Defines the expected size of size.
        /// </summary>
        public uint   Size;

        /// <summary>
        /// Carries the speed value exchanged with the native API.
        /// </summary>
        public uint   Speed;

        /// <summary>
        /// Carries the speed K hz value exchanged with the native API.
        /// </summary>
        public uint   SpeedKHz;

        /// <summary>
        /// Carries the port ID value exchanged with the native API.
        /// </summary>
        public byte   PortID;

        /// <summary>
        /// Carries the is port ID set value exchanged with the native API.
        /// </summary>
        public uint   IsPortIDSet;

        #endregion
    }
}
