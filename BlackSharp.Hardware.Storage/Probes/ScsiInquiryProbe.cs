// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Extensions;
using BlackSharp.Core.Utilities;
using BlackSharp.Hardware.Storage.Constants;
using BlackSharp.Hardware.Storage.Core;
using BlackSharp.Hardware.Storage.Devices;
using BlackSharp.Hardware.Storage.Interop;
using Microsoft.Win32.SafeHandles;
using System.Runtime.InteropServices;
using System.Text;

namespace BlackSharp.Hardware.Storage.Probes
{
    /// <summary>
    /// Discovers SCSI inquiry entries exposed by the system.
    /// </summary>
    public static class ScsiInquiryProbe
    {
        #region Fields

        /// <summary>
        /// The allocation length for standard INQUIRY.
        /// </summary>
        internal const byte InquiryAllocationLength = 96;

        /// <summary>
        /// The allocation length for the supported VPD pages.
        /// </summary>
        internal const byte VpdSerialAllocationLength = 252;

        /// <summary>
        /// The VPD page code for the unit serial number.
        /// </summary>
        internal const byte UnitSerialPageCode = 0x80;

        /// <summary>
        /// The offset of the product revision in the standard INQUIRY response.
        /// </summary>
        private const int ProductRevisionOffset = 32;

        /// <summary>
        /// The width of the product revision field.
        /// </summary>
        private const int ProductRevisionLength = 4;

        /// <summary>
        /// The number of response bytes preceding the additional data counted by INQUIRY.
        /// </summary>
        private const int InquiryHeaderLength = 5;

        /// <summary>
        /// The number of bytes preceding a VPD payload.
        /// </summary>
        private const int VpdHeaderLength = 4;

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
            // Standard inquiry establishes the basic SCSI identity and is required. VPD pages are optional enrichments
            // because many bridges reject them even though ordinary inquiry succeeds.
            if (!TryReadStandardInquiry(ioControl, handle, out var inquiryData))
            {
                return false;
            }

            ApplyInquiryStrings(device, inquiryData);

            UsbBridgeClassifier.ApplyInquiryHeuristics(device);

            if (TryReadUnitSerialPage(ioControl, handle, out var serialPage))
            {
                ApplyUnitSerial(device, serialPage);
            }

            if (TryReadDeviceIDPage(ioControl, handle, out var deviceIDPage))
            {
                ApplyDeviceIdentifier(device, deviceIDPage);
            }

            return true;
        }

        /// <summary>
        /// Applies inquiry strings.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="inquiryData">The inquiry data used by the operation.</param>
        public static void ApplyInquiryStrings(StorageDevice device, byte[] inquiryData)
        {
            if (inquiryData == null || inquiryData.Length < ProductRevisionOffset + ProductRevisionLength)
            {
                return;
            }

            device.Scsi.PeripheralDeviceType = (byte)(inquiryData[0] & 0x1F);
            device.Scsi.RemovableMedia       = (inquiryData[1] & 0x80) != 0;

            // Standard inquiry strings are fixed-width ASCII padded with spaces or NUL bytes.
            var vendor   = ReadAscii(inquiryData, 8 , 8 );
            var product  = ReadAscii(inquiryData, 16, 16);
            var revision = ReadProductRevision(inquiryData, false);

            if (!string.IsNullOrWhiteSpace(vendor) && string.IsNullOrWhiteSpace(device.Scsi.InquiryVendorID))
            {
                device.Scsi.InquiryVendorID = vendor;
            }

            if (!string.IsNullOrWhiteSpace(product) && string.IsNullOrWhiteSpace(device.Scsi.InquiryProductID))
            {
                device.Scsi.InquiryProductID = product;
            }

            if (!string.IsNullOrWhiteSpace(revision) && string.IsNullOrWhiteSpace(device.Scsi.InquiryProductRevision))
            {
                device.Scsi.InquiryProductRevision = revision;
            }

            if (!string.IsNullOrWhiteSpace(vendor) && string.IsNullOrWhiteSpace(device.VendorName))
            {
                device.VendorName = vendor;
            }

            if (!string.IsNullOrWhiteSpace(product))
            {
                if (string.IsNullOrWhiteSpace(device.ProductName))
                {
                    device.ProductName = product;
                }

                if (string.IsNullOrWhiteSpace(device.DisplayName) || device.DisplayName.Equals(StorageTextConstants.UnknownDisk, StringComparison.OrdinalIgnoreCase))
                {
                    device.DisplayName = product;
                }
            }

            if (!string.IsNullOrWhiteSpace(revision) && string.IsNullOrWhiteSpace(device.ProductRevision))
            {
                device.ProductRevision = revision;
            }
        }

        /// <summary>
        /// Applies unit serial.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="serialPage">The serial page used by the operation.</param>
        public static void ApplyUnitSerial(StorageDevice device, byte[] serialPage)
        {
            var serial = ReadUnitSerial(serialPage,  false);

            if (!string.IsNullOrWhiteSpace(serial) && string.IsNullOrWhiteSpace(device.SerialNumber))
            {
                device.SerialNumber = serial;
            }
        }

        /// <summary>
        /// Applies device identifier.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="deviceIDPage">The device ID page involved in the operation.</param>
        public static void ApplyDeviceIdentifier(StorageDevice device, byte[] deviceIDPage)
        {
            if (device == null || deviceIDPage == null || deviceIDPage.Length < 8)
            {
                return;
            }

            var pageLength = deviceIDPage.ToUInt16BigEndian(2);
            int offset     = 4;
            var pageEnd    = Math.Min(deviceIDPage.Length, 4 + pageLength);

            // VPD 0x83 contains variable-length descriptors. Advance by each validated descriptor boundary so malformed
            // lengths cannot move parsing outside the page.
            while (offset + 4 <= pageEnd)
            {
                int descriptorLength = deviceIDPage[offset + 3];
                int descriptorEnd    = offset + 4 + descriptorLength;

                if (descriptorEnd > pageEnd)
                {
                    break;
                }

                var codeSet        = (byte)(deviceIDPage[offset] & 0x0F);
                var identifierType = (byte)(deviceIDPage[offset + 1] & 0x0F);

                if ((identifierType == 3 || identifierType == 8 || identifierType == 2) && descriptorLength > 0)
                {
                    // Prefer standardized NAA, SCSI name, and EUI-style identifiers; other descriptor types are often
                    // relative port identifiers and are not stable device serials.
                    string value;

                    if (codeSet == 1)
                    {
                        value = ReadAscii(deviceIDPage, offset + 4, descriptorLength);
                    }
                    else
                    {
                        value = BitConverter.ToString(deviceIDPage, offset + 4, descriptorLength).Replace("-", string.Empty);
                    }

                    if (!string.IsNullOrWhiteSpace(value))
                    {
                        device.Scsi.DeviceIdentifier = value;

                        return;
                    }
                }

                offset = descriptorEnd;
            }
        }

        #endregion

        #region Internal

        /// <summary>
        /// Creates a six-byte SCSI INQUIRY command descriptor block.
        /// </summary>
        /// <param name="vpd">Whether to request a vital product data page.</param>
        /// <param name="page">The requested VPD page code, or zero for standard INQUIRY.</param>
        /// <param name="length">The allocation length in bytes.</param>
        /// <returns>The command descriptor block.</returns>
        internal static byte[] CreateInquiryCdb(bool vpd, byte page, byte length)
        {
            var cdb = new byte[6];

            cdb[0] = 0x12;
            cdb[1] = vpd ? (byte)1 : (byte)0;
            cdb[2] = page;
            cdb[4] = length;

            return cdb;
        }

        /// <summary>
        /// Reads the fixed-width product revision from standard INQUIRY data.
        /// </summary>
        /// <param name="inquiryData">The response, if available.</param>
        /// <param name="requireDeclaredLength">Whether the declared length must cover the revision field.</param>
        /// <returns>The revision, or an empty string if the field is missing.</returns>
        internal static string ReadProductRevision(byte[] inquiryData, bool requireDeclaredLength)
        {
            const int RevisionEnd = ProductRevisionOffset + ProductRevisionLength;

            if (inquiryData == null
             || inquiryData.Length < RevisionEnd
             || (requireDeclaredLength && inquiryData[InquiryHeaderLength - 1] < RevisionEnd - InquiryHeaderLength))
            {
                return string.Empty;
            }

            return ReadAscii(inquiryData, ProductRevisionOffset, ProductRevisionLength, trimPadding: !requireDeclaredLength);
        }

        /// <summary>
        /// Reads the serial string from a unit serial number VPD response.
        /// </summary>
        /// <param name="serialPage">The VPD response, if available.</param>
        /// <param name="requireCompletePage">Whether to require the serial page code and the full declared payload.</param>
        /// <returns>The serial string, or an empty string when the selected validation fails.</returns>
        internal static string ReadUnitSerial(byte[] serialPage, bool requireCompletePage)
        {
            if (serialPage == null
             || serialPage.Length < VpdHeaderLength
             || (requireCompletePage && serialPage[1] != UnitSerialPageCode))
            {
                return string.Empty;
            }

            var payloadLength = serialPage.ToUInt16BigEndian(2);
            var available     = serialPage.Length - VpdHeaderLength;

            if (requireCompletePage && payloadLength > available)
            {
                return string.Empty;
            }

            // Discovery accepts the bytes present when a device declares more data than its allocation returned.
            return ReadAscii(serialPage, VpdHeaderLength, Math.Min(payloadLength, available), !requireCompletePage);
        }

        #endregion

        #region Private

        /// <summary>
        /// Attempts to read standard inquiry.
        /// </summary>
        /// <param name="ioControl">The I/O control used by the operation.</param>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="inquiryData">When this method returns, contains the inquiry data result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryReadStandardInquiry(IStorageIoControl ioControl, SafeFileHandle handle, out byte[] inquiryData)
        {
            inquiryData = null;

            // Build a six-byte INQUIRY CDB inside the reusable pass-through structure and request enough bytes for the
            // fixed vendor, product, and revision fields.
            var request = SCSI_PASS_THROUGH_WITH_BUFFERS.CreateDefault();
            var cdb     = CreateInquiryCdb(false, 0, InquiryAllocationLength);

            request.Spt.Length             = (ushort)Marshal.SizeOf<SCSI_PASS_THROUGH>();
            request.Spt.CdbLength          = (byte)cdb.Length;
            request.Spt.SenseInfoLength    = 24;
            request.Spt.DataIn             = 1;
            request.Spt.DataTransferLength = InquiryAllocationLength;
            request.Spt.TimeOutValue       = 2;
            request.Spt.DataBufferOffset   = (uint)Marshal.OffsetOf<SCSI_PASS_THROUGH_WITH_BUFFERS>(nameof(SCSI_PASS_THROUGH_WITH_BUFFERS.DataBuf)).ToInt32();
            request.Spt.SenseInfoOffset    = (uint)Marshal.OffsetOf<SCSI_PASS_THROUGH_WITH_BUFFERS>(nameof(SCSI_PASS_THROUGH_WITH_BUFFERS.SenseBuf)).ToInt32();

            Buffer.BlockCopy(cdb, 0, request.Spt.Cdb, 0, cdb.Length);

            var buffer = MarshalExtensions.GetBytes(request);

            if (!ioControl.TryScsiPassThrough(handle, buffer, buffer, out var bytesReturned))
            {
                return false;
            }

            var response = MarshalExtensions.FromBytes<SCSI_PASS_THROUGH_WITH_BUFFERS>(buffer);

            inquiryData = new byte[InquiryAllocationLength];

            Buffer.BlockCopy(response.DataBuf, 0, inquiryData, 0, inquiryData.Length);

            return HasInquiryData(inquiryData);
        }

        /// <summary>
        /// Attempts to read unit serial page.
        /// </summary>
        /// <param name="ioControl">The I/O control used by the operation.</param>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="serialPage">When this method returns, contains the serial page result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryReadUnitSerialPage(IStorageIoControl ioControl, SafeFileHandle handle, out byte[] serialPage)
        {
            return TryReadVitalProductDataPage(ioControl, handle, UnitSerialPageCode, out serialPage);
        }

        /// <summary>
        /// Attempts to read vital product data page.
        /// </summary>
        /// <param name="ioControl">The I/O control used by the operation.</param>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="pageCode">The page code used by the operation.</param>
        /// <param name="page">When this method returns, contains the page result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryReadVitalProductDataPage(
            IStorageIoControl ioControl,
            SafeFileHandle handle,
            byte pageCode,
            out byte[] page)
        {
            page = null;

            // EVPD selects a vital-product-data page while retaining the same INQUIRY opcode and pass-through envelope.
            var request = SCSI_PASS_THROUGH_WITH_BUFFERS.CreateDefault();
            var cdb     = CreateInquiryCdb(true, pageCode, VpdSerialAllocationLength);

            request.Spt.Length             = (ushort)Marshal.SizeOf<SCSI_PASS_THROUGH>();
            request.Spt.CdbLength          = (byte)cdb.Length;
            request.Spt.SenseInfoLength    = 24;
            request.Spt.DataIn             = 1;
            request.Spt.DataTransferLength = VpdSerialAllocationLength;
            request.Spt.TimeOutValue       = 2;
            request.Spt.DataBufferOffset   = (uint)Marshal.OffsetOf<SCSI_PASS_THROUGH_WITH_BUFFERS>(nameof(SCSI_PASS_THROUGH_WITH_BUFFERS.DataBuf)).ToInt32();
            request.Spt.SenseInfoOffset    = (uint)Marshal.OffsetOf<SCSI_PASS_THROUGH_WITH_BUFFERS>(nameof(SCSI_PASS_THROUGH_WITH_BUFFERS.SenseBuf)).ToInt32();

            Buffer.BlockCopy(cdb, 0, request.Spt.Cdb, 0, cdb.Length);

            var buffer = MarshalExtensions.GetBytes(request);

            if (!ioControl.TryScsiPassThrough(handle, buffer, buffer, out var bytesReturned))
            {
                return false;
            }

            var response = MarshalExtensions.FromBytes<SCSI_PASS_THROUGH_WITH_BUFFERS>(buffer);

            page = new byte[VpdSerialAllocationLength];

            Buffer.BlockCopy(response.DataBuf, 0, page, 0, page.Length);

            // Confirm the echoed page code so a bridge that ignored EVPD is not parsed as serial or device-ID data.
            return page.Length >= VpdHeaderLength && page[1] == pageCode;
        }

        /// <summary>
        /// Attempts to read device ID page.
        /// </summary>
        /// <param name="ioControl">The I/O control used by the operation.</param>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="deviceIDPage">When this method returns, contains the device ID page result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryReadDeviceIDPage(IStorageIoControl ioControl, SafeFileHandle handle, out byte[] deviceIDPage)
        {
            return TryReadVitalProductDataPage(ioControl, handle, 0x83, out deviceIDPage);
        }

        /// <summary>
        /// Determines whether inquiry data.
        /// </summary>
        /// <param name="inquiryData">The inquiry data used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool HasInquiryData(byte[] inquiryData)
        {
            if (inquiryData == null || inquiryData.Length < ProductRevisionOffset + ProductRevisionLength)
            {
                return false;
            }

            // Check the vendor, product, and revision fields for a non-padding byte.
            for (int i = 8; i < ProductRevisionOffset + ProductRevisionLength; ++i)
            {
                if (inquiryData[i] != 0 && inquiryData[i] != 0x20)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Decodes an ASCII field from a SCSI response.
        /// </summary>
        /// <param name="buffer">The response buffer.</param>
        /// <param name="offset">The first byte of the field.</param>
        /// <param name="length">The number of bytes in the field.</param>
        /// <param name="trimPadding">Whether to remove surrounding whitespace and NUL bytes.</param>
        /// <returns>The decoded field, or an empty string when the buffer is missing or the offset/length check rejects it.</returns>
        private static string ReadAscii(byte[] buffer, int offset, int length, bool trimPadding = true)
        {
            if (buffer == null || offset < 0 || length <= 0 || offset + length > buffer.Length)
            {
                return string.Empty;
            }

            var text = Encoding.ASCII.GetString(buffer, offset, length);

            return trimPadding ? StringUtilities.TrimNullPadding(text) : text;
        }

        #endregion
    }
}
