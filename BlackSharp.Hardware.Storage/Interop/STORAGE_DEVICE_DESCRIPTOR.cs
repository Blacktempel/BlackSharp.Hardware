// SPDX-License-Identifier: MPL-2.0

using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.Storage.Interop
{
    /// <summary>
    /// Represents STORAGE DEVICE DESCRIPTOR data exchanged with the underlying platform.
    /// </summary>
    [StructLayout(LayoutKind.Sequential, Pack = 4)]
    public struct STORAGE_DEVICE_DESCRIPTOR
    {
        #region Fields

        /// <summary>
        /// Carries the version value exchanged with the native API.
        /// </summary>
        public uint Version;

        /// <summary>
        /// Defines the expected size of size.
        /// </summary>
        public uint Size;

        /// <summary>
        /// Carries the device type value exchanged with the native API.
        /// </summary>
        public byte DeviceType;

        /// <summary>
        /// Carries the device type modifier value exchanged with the native API.
        /// </summary>
        public byte DeviceTypeModifier;

        /// <summary>
        /// Carries the removable media value exchanged with the native API.
        /// </summary>
        [MarshalAs(UnmanagedType.I1)]
        public byte RemovableMedia;

        /// <summary>
        /// Carries the command queueing value exchanged with the native API.
        /// </summary>
        [MarshalAs(UnmanagedType.I1)]
        public byte CommandQueueing;

        /// <summary>
        /// Defines the byte offset used to locate vendor ID offset in the native payload.
        /// </summary>
        public uint VendorIDOffset;

        /// <summary>
        /// Defines the byte offset used to locate product ID offset in the native payload.
        /// </summary>
        public uint ProductIDOffset;

        /// <summary>
        /// Defines the byte offset used to locate product revision offset in the native payload.
        /// </summary>
        public uint ProductRevisionOffset;

        /// <summary>
        /// Defines the byte offset used to locate serial number offset in the native payload.
        /// </summary>
        public uint SerialNumberOffset;

        /// <summary>
        /// Carries the bus type value exchanged with the native API.
        /// </summary>
        public uint BusType;

        /// <summary>
        /// Defines the expected size of raw properties length.
        /// </summary>
        public uint   RawPropertiesLength;

        /// <summary>
        /// Stores the known raw device properties entries used by this component.
        /// </summary>
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 1)]
        public byte[] RawDeviceProperties;

        #endregion
    }
}
