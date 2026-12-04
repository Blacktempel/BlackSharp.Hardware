// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.GPU.Interop.Intel.Enums;
using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.GPU.Interop.Intel.Structures
{
    /// <summary>
    /// Represents Intel control device adapter properties data exchanged with the underlying platform.
    /// </summary>
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Ansi)]
    internal struct IntelControlDeviceAdapterProperties
    {
        #region Fields

        /// <summary>
        /// Defines the expected size of size.
        /// </summary>
        public uint                        Size;

        /// <summary>
        /// Carries the version value exchanged with the native API.
        /// </summary>
        public byte                        Version;

        /// <summary>
        /// Carries the device ID value exchanged with the native API.
        /// </summary>
        public IntPtr                      DeviceID;

        /// <summary>
        /// Defines the expected size of device ID size.
        /// </summary>
        public uint                        DeviceIDSize;

        /// <summary>
        /// Carries the device type value exchanged with the native API.
        /// </summary>
        public IntelControlDeviceType      DeviceType;

        /// <summary>
        /// Carries the supported subfunction flags value exchanged with the native API.
        /// </summary>
        public uint                        SupportedSubfunctionFlags;

        /// <summary>
        /// Carries the driver version value exchanged with the native API.
        /// </summary>
        public ulong                       DriverVersion;

        /// <summary>
        /// Carries the firmware version value exchanged with the native API.
        /// </summary>
        public IntelControlFirmwareVersion FirmwareVersion;

        /// <summary>
        /// Carries the PCI vendor ID value exchanged with the native API.
        /// </summary>
        public uint                        PciVendorID;

        /// <summary>
        /// Carries the PCI device ID value exchanged with the native API.
        /// </summary>
        public uint                        PciDeviceID;

        /// <summary>
        /// Carries the revision ID value exchanged with the native API.
        /// </summary>
        public uint                        RevisionID;

        /// <summary>
        /// Carries the E us per sub slice value exchanged with the native API.
        /// </summary>
        public uint                        EUsPerSubSlice;

        /// <summary>
        /// Carries the sub slices per slice value exchanged with the native API.
        /// </summary>
        public uint                        SubSlicesPerSlice;

        /// <summary>
        /// Carries the slices value exchanged with the native API.
        /// </summary>
        public uint                        Slices;

        /// <summary>
        /// Carries the name value exchanged with the native API.
        /// </summary>
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = IntelGpuControlNativeMethods.MaxDeviceNameLength)]
        public string Name;

        /// <summary>
        /// Carries the adapter properties value exchanged with the native API.
        /// </summary>
        public uint                   AdapterProperties;

        /// <summary>
        /// Carries the frequency value exchanged with the native API.
        /// </summary>
        public uint                   Frequency;

        /// <summary>
        /// Carries the PCI subsystem ID value exchanged with the native API.
        /// </summary>
        public ushort                 PciSubsystemID;

        /// <summary>
        /// Carries the PCI subsystem vendor ID value exchanged with the native API.
        /// </summary>
        public ushort                 PciSubsystemVendorID;

        /// <summary>
        /// Carries the adapter bdf value exchanged with the native API.
        /// </summary>
        public IntelControlAdapterBdf AdapterBdf;

        /// <summary>
        /// Defines the expected size of xe core count.
        /// </summary>
        public uint                   XeCoreCount;

        /// <summary>
        /// Stores the known reserved entries used by this component.
        /// </summary>
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = IntelGpuControlNativeMethods.MaxReservedSize)]
        public byte[] Reserved;

        #endregion
    }
}
