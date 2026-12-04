// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Extensions;
using BlackSharp.Hardware.Storage.Core;
using BlackSharp.Hardware.Storage.Devices;
using BlackSharp.Hardware.Storage.Interop;
using Microsoft.Win32.SafeHandles;
using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.Storage.Probes
{
    /// <summary>
    /// Discovers SCSI capacity entries exposed by the system.
    /// </summary>
    public static class ScsiCapacityProbe
    {
        #region Fields

        /// <summary>
        /// Defines the expected size of read capacity 10 length.
        /// </summary>
        private const int ReadCapacity10Length = 8;

        /// <summary>
        /// Defines the expected size of read capacity 16 length.
        /// </summary>
        private const int ReadCapacity16Length = 32;

        #endregion

        #region Public

        /// <summary>
        /// Attempts to populate data.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="ioControl">The I/O control used by the operation.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        public static bool TryPopulateData(StorageDevice device, IStorageIoControl ioControl)
        {
            return StorageProbeDeviceAccess.TryPopulateDevice(device, ioControl, TryPopulateDataFromHandle);
        }

        /// <summary>
        /// Attempts to populate data from handle.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="ioControl">The I/O control used by the operation.</param>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        public static bool TryPopulateDataFromHandle(StorageDevice device, IStorageIoControl ioControl, SafeFileHandle handle)
        {
            // READ CAPACITY(16) supports large media and is preferred. Older devices may reject it, in which case the
            // ten-byte command still provides a usable 32-bit last-LBA value.
            if (TryReadCapacity16(ioControl, handle, out var lastLba, out var blockLength)
             || TryReadCapacity10(ioControl, handle, out lastLba, out blockLength))
            {
                device.Scsi.LastLogicalBlockAddress = lastLba;
                device.Scsi.LogicalBlockLength      = blockLength;

                if (!device.DiskSizeBytes.HasValue && blockLength != 0)
                {
                    // Capacity uses the last address, not a block count. Guard the +1 and multiplication because broken
                    // bridge firmware can return all-one LBA values.
                    try
                    {
                        checked
                        {
                            device.DiskSizeBytes = (lastLba + 1UL) * blockLength;
                        }
                    }
                    catch (OverflowException)
                    {
                    }
                }

                if (string.IsNullOrWhiteSpace(device.CapacitySource))
                {
                    device.CapacitySource = "SCSI Read Capacity";
                }

                return true;
            }

            return false;
        }

        #endregion

        #region Private

        /// <summary>
        /// Attempts to read capacity 10.
        /// </summary>
        /// <param name="ioControl">The I/O control used by the operation.</param>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="lastLba">When this method returns, contains the last lba result.</param>
        /// <param name="blockLength">When this method returns, contains the block length result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryReadCapacity10(IStorageIoControl ioControl, SafeFileHandle handle, out ulong lastLba, out uint blockLength)
        {
            lastLba     = 0;
            blockLength = 0;

            var request = SCSI_PASS_THROUGH_WITH_BUFFERS.CreateDefault();

            // READ CAPACITY(10) returns two big-endian fields: the last logical block and the size of each block.
            request.Spt.Length             = (ushort)Marshal.SizeOf<SCSI_PASS_THROUGH>();
            request.Spt.CdbLength          = 10;
            request.Spt.SenseInfoLength    = (byte)request.SenseBuf.Length;
            request.Spt.DataIn             = 1;
            request.Spt.DataTransferLength = ReadCapacity10Length;
            request.Spt.TimeOutValue       = 2;
            request.Spt.DataBufferOffset   = (uint)Marshal.OffsetOf<SCSI_PASS_THROUGH_WITH_BUFFERS>(nameof(SCSI_PASS_THROUGH_WITH_BUFFERS.DataBuf)).ToInt32();
            request.Spt.SenseInfoOffset    = (uint)Marshal.OffsetOf<SCSI_PASS_THROUGH_WITH_BUFFERS>(nameof(SCSI_PASS_THROUGH_WITH_BUFFERS.SenseBuf)).ToInt32();
            request.Spt.Cdb[0]             = 0x25;

            var buffer = MarshalExtensions.GetBytes(request);

            if (!ioControl.TryScsiPassThrough(handle, buffer, buffer, out var bytesReturned))
            {
                return false;
            }

            var response = MarshalExtensions.FromBytes<SCSI_PASS_THROUGH_WITH_BUFFERS>(buffer);

            if (response.DataBuf == null || response.DataBuf.Length < ReadCapacity10Length)
            {
                return false;
            }

            lastLba     = response.DataBuf.ToUInt32BigEndian(0);
            blockLength = response.DataBuf.ToUInt32BigEndian(4);

            return blockLength != 0;
        }

        /// <summary>
        /// Attempts to read capacity 16.
        /// </summary>
        /// <param name="ioControl">The I/O control used by the operation.</param>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="lastLba">When this method returns, contains the last lba result.</param>
        /// <param name="blockLength">When this method returns, contains the block length result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryReadCapacity16(IStorageIoControl ioControl, SafeFileHandle handle, out ulong lastLba, out uint blockLength)
        {
            // READ CAPACITY (16) is big-endian; accept it only when the fixed response header is complete.
            lastLba     = 0;
            blockLength = 0;

            var request = SCSI_PASS_THROUGH_WITH_BUFFERS_EX.CreateDefault();

            request.Spt.Length             = (ushort)Marshal.SizeOf<SCSI_PASS_THROUGH>();
            request.Spt.CdbLength          = 16;
            request.Spt.SenseInfoLength    = (byte)request.SenseBuf.Length;
            request.Spt.DataIn             = 1;
            request.Spt.DataTransferLength = ReadCapacity16Length;
            request.Spt.TimeOutValue       = 2;
            request.Spt.DataBufferOffset   = (uint)Marshal.OffsetOf<SCSI_PASS_THROUGH_WITH_BUFFERS_EX>(nameof(SCSI_PASS_THROUGH_WITH_BUFFERS_EX.DataBuf)).ToInt32();
            request.Spt.SenseInfoOffset    = (uint)Marshal.OffsetOf<SCSI_PASS_THROUGH_WITH_BUFFERS_EX>(nameof(SCSI_PASS_THROUGH_WITH_BUFFERS_EX.SenseBuf)).ToInt32();
            request.Spt.Cdb[0]             = 0x9E;
            request.Spt.Cdb[1]             = 0x10;
            request.Spt.Cdb[13]            = ReadCapacity16Length;

            var buffer = MarshalExtensions.GetBytes(request);

            if (!ioControl.TryScsiPassThrough(handle, buffer, buffer, out var bytesReturned))
            {
                return false;
            }

            var response = MarshalExtensions.FromBytes<SCSI_PASS_THROUGH_WITH_BUFFERS_EX>(buffer);

            if (response.DataBuf == null || response.DataBuf.Length < ReadCapacity16Length)
            {
                return false;
            }

            lastLba     = response.DataBuf.ToUInt64BigEndian(0);
            blockLength = response.DataBuf.ToUInt32BigEndian(8);

            return blockLength != 0;
        }

        #endregion
    }
}
