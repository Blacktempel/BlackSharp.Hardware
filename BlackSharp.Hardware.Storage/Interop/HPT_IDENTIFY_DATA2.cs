// SPDX-License-Identifier: MPL-2.0

using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.Storage.Interop
{
    /// <summary>
    /// Represents <c>HPT_IDENTIFY_DATA2</c> data exchanged with the underlying platform.
    /// </summary>
    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    internal struct HPT_IDENTIFY_DATA2
    {
        #region Fields

        /// <summary>
        /// Carries the general configuration value exchanged with the native API.
        /// </summary>
        public ushort GeneralConfiguration;

        /// <summary>
        /// Carries the number of cylinders value exchanged with the native API.
        /// </summary>
        public ushort NumberOfCylinders;

        /// <summary>
        /// Carries the reserved 1 value exchanged with the native API.
        /// </summary>
        public ushort Reserved1;

        /// <summary>
        /// Carries the number of heads value exchanged with the native API.
        /// </summary>
        public ushort NumberOfHeads;

        /// <summary>
        /// Carries the unformatted bytes per track value exchanged with the native API.
        /// </summary>
        public ushort UnformattedBytesPerTrack;

        /// <summary>
        /// Carries the unformatted bytes per sector value exchanged with the native API.
        /// </summary>
        public ushort   UnformattedBytesPerSector;

        /// <summary>
        /// Stores the known SAS address entries used by this component.
        /// </summary>
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 8)]
        public byte[]   SasAddress;

        /// <summary>
        /// Stores the known serial number entries used by this component.
        /// </summary>
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 10)]
        public ushort[] SerialNumber;

        /// <summary>
        /// Carries the buffer type value exchanged with the native API.
        /// </summary>
        public ushort BufferType;

        /// <summary>
        /// Defines the expected size of buffer sector size.
        /// </summary>
        public ushort BufferSectorSize;

        /// <summary>
        /// Carries the number of ecc bytes value exchanged with the native API.
        /// </summary>
        public ushort   NumberOfEccBytes;

        /// <summary>
        /// Stores the known firmware revision entries used by this component.
        /// </summary>
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 4)]
        public ushort[] FirmwareRevision;

        /// <summary>
        /// Stores the known model number entries used by this component.
        /// </summary>
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 20)]
        public ushort[] ModelNumber;

        /// <summary>
        /// Carries the maximum block transfer value exchanged with the native API.
        /// </summary>
        public byte MaximumBlockTransfer;

        /// <summary>
        /// Carries the vendor unique 2 value exchanged with the native API.
        /// </summary>
        public byte VendorUnique2;

        /// <summary>
        /// Carries the double word I/O value exchanged with the native API.
        /// </summary>
        public ushort DoubleWordIo;

        /// <summary>
        /// Carries the capabilities value exchanged with the native API.
        /// </summary>
        public ushort Capabilities;

        /// <summary>
        /// Carries the reserved 2 value exchanged with the native API.
        /// </summary>
        public ushort Reserved2;

        /// <summary>
        /// Carries the vendor unique 3 value exchanged with the native API.
        /// </summary>
        public byte VendorUnique3;

        /// <summary>
        /// Carries the pio cycle timing mode value exchanged with the native API.
        /// </summary>
        public byte PioCycleTimingMode;

        /// <summary>
        /// Carries the vendor unique 4 value exchanged with the native API.
        /// </summary>
        public byte VendorUnique4;

        /// <summary>
        /// Carries the dma cycle timing mode value exchanged with the native API.
        /// </summary>
        public byte DmaCycleTimingMode;

        /// <summary>
        /// Carries the translation fields valid value exchanged with the native API.
        /// </summary>
        public ushort TranslationFieldsValid;

        /// <summary>
        /// Carries the number of current cylinders value exchanged with the native API.
        /// </summary>
        public ushort NumberOfCurrentCylinders;

        /// <summary>
        /// Carries the number of current heads value exchanged with the native API.
        /// </summary>
        public ushort NumberOfCurrentHeads;

        /// <summary>
        /// Carries the current sectors per track value exchanged with the native API.
        /// </summary>
        public ushort CurrentSectorsPerTrack;

        /// <summary>
        /// Carries the current sector capacity value exchanged with the native API.
        /// </summary>
        public uint CurrentSectorCapacity;

        /// <summary>
        /// Carries the current multi sector setting value exchanged with the native API.
        /// </summary>
        public ushort CurrentMultiSectorSetting;

        /// <summary>
        /// Carries the user addressable sectors value exchanged with the native API.
        /// </summary>
        public uint UserAddressableSectors;

        /// <summary>
        /// Carries the single word dma support value exchanged with the native API.
        /// </summary>
        public byte SingleWordDmaSupport;

        /// <summary>
        /// Carries the single word dma active value exchanged with the native API.
        /// </summary>
        public byte SingleWordDmaActive;

        /// <summary>
        /// Carries the multi word dma support value exchanged with the native API.
        /// </summary>
        public byte MultiWordDmaSupport;

        /// <summary>
        /// Carries the multi word dma active value exchanged with the native API.
        /// </summary>
        public byte MultiWordDmaActive;

        /// <summary>
        /// Carries the advanced pio modes value exchanged with the native API.
        /// </summary>
        public byte AdvancedPioModes;

        /// <summary>
        /// Carries the reserved 4 value exchanged with the native API.
        /// </summary>
        public byte Reserved4;

        /// <summary>
        /// Carries the minimum mwxfer cycle time value exchanged with the native API.
        /// </summary>
        public ushort MinimumMwxferCycleTime;

        /// <summary>
        /// Carries the recommended mwxfer cycle time value exchanged with the native API.
        /// </summary>
        public ushort RecommendedMwxferCycleTime;

        /// <summary>
        /// Carries the minimum pio cycle time value exchanged with the native API.
        /// </summary>
        public ushort MinimumPioCycleTime;

        /// <summary>
        /// Carries the minimum pio cycle time iordy value exchanged with the native API.
        /// </summary>
        public ushort   MinimumPioCycleTimeIordy;

        /// <summary>
        /// Stores the known reserved 5 entries used by this component.
        /// </summary>
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 2)]
        public ushort[] Reserved5;

        /// <summary>
        /// Carries the release time overlapped value exchanged with the native API.
        /// </summary>
        public ushort ReleaseTimeOverlapped;

        /// <summary>
        /// Carries the release time service command value exchanged with the native API.
        /// </summary>
        public ushort ReleaseTimeServiceCommand;

        /// <summary>
        /// Carries the major revision value exchanged with the native API.
        /// </summary>
        public ushort MajorRevision;

        /// <summary>
        /// Carries the minor revision value exchanged with the native API.
        /// </summary>
        public ushort MinorRevision;

        #endregion
    }
}
