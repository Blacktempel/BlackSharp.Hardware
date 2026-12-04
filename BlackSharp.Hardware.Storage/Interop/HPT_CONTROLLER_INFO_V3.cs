// SPDX-License-Identifier: MPL-2.0

using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.Storage.Interop
{
    /// <summary>
    /// Represents HPT CONTROLLER INFO V 3 data exchanged with the underlying platform.
    /// </summary>
    internal struct HPT_CONTROLLER_INFO_V3
    {
        #region Fields

        /// <summary>
        /// Carries the chip type value exchanged with the native API.
        /// </summary>
        public byte ChipType;

        /// <summary>
        /// Carries the interrupt level value exchanged with the native API.
        /// </summary>
        public byte InterruptLevel;

        /// <summary>
        /// Carries the num buses value exchanged with the native API.
        /// </summary>
        public byte NumBuses;

        /// <summary>
        /// Carries the chip flags value exchanged with the native API.
        /// </summary>
        public byte   ChipFlags;

        /// <summary>
        /// Stores the known product ID entries used by this component.
        /// </summary>
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 36)]
        public byte[] ProductID;

        /// <summary>
        /// Stores the known vendor ID entries used by this component.
        /// </summary>
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 36)]
        public byte[] VendorID;

        /// <summary>
        /// Carries the group ID value exchanged with the native API.
        /// </summary>
        public uint GroupID;

        /// <summary>
        /// Carries the PCI tree value exchanged with the native API.
        /// </summary>
        public byte PciTree;

        /// <summary>
        /// Carries the PCI bus value exchanged with the native API.
        /// </summary>
        public byte PciBus;

        /// <summary>
        /// Carries the PCI device value exchanged with the native API.
        /// </summary>
        public byte PciDevice;

        /// <summary>
        /// Carries the PCI function value exchanged with the native API.
        /// </summary>
        public byte PciFunction;

        /// <summary>
        /// Carries the ex flags value exchanged with the native API.
        /// </summary>
        public uint   ExFlags;

        /// <summary>
        /// Stores the known iop model entries used by this component.
        /// </summary>
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 32)]
        public byte[] IopModel;

        /// <summary>
        /// Defines the expected size of sdram size.
        /// </summary>
        public uint SdramSize;

        /// <summary>
        /// Carries the battery installed value exchanged with the native API.
        /// </summary>
        public byte BatteryInstalled;

        /// <summary>
        /// Carries the battery status value exchanged with the native API.
        /// </summary>
        public byte BatteryStatus;

        /// <summary>
        /// Carries the battery voltage value exchanged with the native API.
        /// </summary>
        public ushort BatteryVoltage;

        /// <summary>
        /// Carries the battery backup time value exchanged with the native API.
        /// </summary>
        public uint BatteryBackupTime;

        /// <summary>
        /// Carries the firmware version value exchanged with the native API.
        /// </summary>
        public uint   FirmwareVersion;

        /// <summary>
        /// Stores the known serial number entries used by this component.
        /// </summary>
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 32)]
        public byte[] SerialNumber;

        /// <summary>
        /// Carries the battery mb installed value exchanged with the native API.
        /// </summary>
        public byte BatteryMbInstalled;

        /// <summary>
        /// Carries the battery temperature value exchanged with the native API.
        /// </summary>
        public byte BatteryTemperature;

        /// <summary>
        /// Carries the CPU temperature value exchanged with the native API.
        /// </summary>
        public sbyte CpuTemperature;

        /// <summary>
        /// Carries the board temperature value exchanged with the native API.
        /// </summary>
        public sbyte BoardTemperature;

        /// <summary>
        /// Carries the fan speed value exchanged with the native API.
        /// </summary>
        public ushort FanSpeed;

        /// <summary>
        /// Carries the power 1 value exchanged with the native API.
        /// </summary>
        public ushort Power12v;

        /// <summary>
        /// Carries the power 5v value exchanged with the native API.
        /// </summary>
        public ushort Power5v;

        /// <summary>
        /// Carries the power 3p 3v value exchanged with the native API.
        /// </summary>
        public ushort Power3p3v;

        /// <summary>
        /// Carries the power 2p 5v value exchanged with the native API.
        /// </summary>
        public ushort Power2p5v;

        /// <summary>
        /// Carries the power 1p 8v value exchanged with the native API.
        /// </summary>
        public ushort Power1p8v;

        /// <summary>
        /// Carries the core 1p 8v value exchanged with the native API.
        /// </summary>
        public ushort Core1p8v;

        /// <summary>
        /// Carries the core 1p 2v value exchanged with the native API.
        /// </summary>
        public ushort Core1p2v;

        /// <summary>
        /// Carries the DDR 1p 8v value exchanged with the native API.
        /// </summary>
        public ushort Ddr1p8v;

        /// <summary>
        /// Carries the DDR 1p 8v ref value exchanged with the native API.
        /// </summary>
        public ushort Ddr1p8vRef;

        /// <summary>
        /// Carries the core 1p 0v value exchanged with the native API.
        /// </summary>
        public ushort Core1p0v;

        /// <summary>
        /// Carries the fan 2 speed value exchanged with the native API.
        /// </summary>
        public ushort Fan2Speed;

        /// <summary>
        /// Carries the power 1p 0v value exchanged with the native API.
        /// </summary>
        public ushort Power1p0v;

        /// <summary>
        /// Carries the power 1p 5v value exchanged with the native API.
        /// </summary>
        public ushort Power1p5v;

        /// <summary>
        /// Stores the known SAS address entries used by this component.
        /// </summary>
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 8)]
        public byte[] SasAddress;

        /// <summary>
        /// Stores the known reserve entries used by this component.
        /// </summary>
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 48)]
        public byte[] Reserve;

        #endregion
    }
}
