// SPDX-License-Identifier: MPL-2.0

using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.Storage.Interop
{
    /// <summary>
    /// Represents MEGARAID PHYSICAL DRIVE ADDRESS data exchanged with the underlying platform.
    /// </summary>
    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    internal struct MEGARAID_PHYSICAL_DRIVE_ADDRESS
    {
        #region Fields

        /// <summary>
        /// Carries the device ID value exchanged with the native API.
        /// </summary>
        public ushort DeviceID;

        /// <summary>
        /// Carries the encl device ID value exchanged with the native API.
        /// </summary>
        public ushort EnclDeviceID;

        /// <summary>
        /// Carries the encl index value exchanged with the native API.
        /// </summary>
        public byte EnclIndex;

        /// <summary>
        /// Carries the slot number value exchanged with the native API.
        /// </summary>
        public byte SlotNumber;

        /// <summary>
        /// Carries the SCSI dev type value exchanged with the native API.
        /// </summary>
        public byte ScsiDevType;

        /// <summary>
        /// Carries the connect port bitmap value exchanged with the native API.
        /// </summary>
        public byte    ConnectPortBitmap;

        /// <summary>
        /// Stores the known SAS addr entries used by this component.
        /// </summary>
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 2)]
        public ulong[] SasAddr;

        #endregion
    }
}
