// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Extensions;
using BlackSharp.Core.Interop.Windows.Enums;
using BlackSharp.Core.Interop.Windows.Mutexes;
using BlackSharp.Core.Utilities;
using BlackSharp.Hardware.Storage.Constants;
using BlackSharp.Hardware.Storage.Core;
using BlackSharp.Hardware.Storage.Devices;
using BlackSharp.Hardware.Storage.Globals;
using BlackSharp.Hardware.Storage.Utilities;
using Microsoft.Win32.SafeHandles;

namespace BlackSharp.Hardware.Storage.Probes
{
    /// <summary>
    /// Discovers USB NVMe bridge entries exposed by the system.
    /// </summary>
    public static class UsbNvmeBridgeProbe
    {
        #region Fields

        /// <summary>
        /// Defines the fixed NVMe identify bytes value used by this component.
        /// </summary>
        private const int NvmeIdentifyBytes = 512;

        /// <summary>
        /// Defines the fixed NVMe SMART log bytes value used by this component.
        /// </summary>
        private const int NvmeSmartLogBytes = 512;

        /// <summary>
        /// Defines the transfer buffer size for Realtek bridge commands.
        /// </summary>
        private const int RealtekTransferBufferLength = 0x105C;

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
            // Bridge pass-through requires a real disk interface and a read/write SCSI handle. Reject controller-only
            // records before issuing any vendor command.
            if (device == null || ioControl == null || string.IsNullOrWhiteSpace(device.DevicePath))
            {
                return false;
            }

            var handle = ioControl.OpenDevice(
                device.DevicePath,
                DesiredAccess.GenericRead | DesiredAccess.GenericWrite,
                FileShareMode.ReadWrite,
                FileCreationDisposition.OpenExisting,
                FileFlagsAndAttributes.Normal);

            if (handle == null || handle.IsInvalid)
            {
                return false;
            }

            using (handle)
            {
                bool any = false;

                var service = StringUtilities.TrimNullPadding(device.Controller.Service);

                // Samsung's secnvme service uses a vendor SCSI surface; the standard storage query is known not to be
                // the authoritative path there. Other bridges get the documented Windows query first.
                if (!service.Equals(ControllerServiceNames.SecNvme, StringComparison.OrdinalIgnoreCase))
                {
                    if (NvmeProbe.TryPopulateStandardNvmeData(device, ioControl))
                    {
                        ProbeTraceRecorder.Add(device, "USB NVMe: standard storage query succeeded.");

                        any = true;
                    }
                }

                if (!any)
                {
                    byte[] identifyData = null;

                    // Select exactly one vendor layout from prior bridge classification. Do not spray all vendor
                    // command sets at an unknown bridge.
                    if (TryReadIdentify(device, ioControl, handle, out identifyData))
                    {
                        device.Nvme.IdentifyControllerData = identifyData;

                        ApplyUsbNvmeIdentifyControllerStrings(device, identifyData);

                        ProbeTraceRecorder.Add(device, "USB NVMe: " + device.Usb.NvmeSetupMode + " identify succeeded.");

                        any = true;
                    }
                }

                if (!any && LooksLikeSamsungUsbNvme(device))
                {
                    // Samsung enclosures expose their NVMe pages through a separate vendor SCSI implementation.
                    if (SamsungNvmeScsiProbe.TryPopulateData(device, ioControl))
                    {
                        ProbeTraceRecorder.Add(device, "USB NVMe: Samsung vendor SCSI fallback succeeded.");

                        any = true;
                    }
                }

                if (!any)
                {
                    return false;
                }

                if (device.Nvme.SmartLogData == null || device.Nvme.SmartLogData.Length == 0)
                {
                    // Preserve health data already returned by standard probing; vendor log pages are fallback-only.
                    byte[] smartLogData = null;

                    if (TryReadSmartLog(device, ioControl, handle, out smartLogData))
                    {
                        device.Nvme.SmartLogData = smartLogData;
                        device.SupportsSmart     = true;

                        NvmeSmartLogParser.Apply(device, smartLogData);

                        ProbeTraceRecorder.Add(device, "USB NVMe: " + device.Usb.NvmeSetupMode + " SMART succeeded.");
                    }
                }

                if ((device.Nvme.SmartLogData == null || device.Nvme.SmartLogData.Length == 0) && LooksLikeSamsungUsbNvme(device))
                {
                    if (SamsungNvmeScsiProbe.TryPopulateData(device, ioControl))
                    {
                        ProbeTraceRecorder.Add(device, "USB NVMe: Samsung SMART fallback succeeded.");
                    }
                }

                device.TransportKind   = StorageTransportKind.Nvme;
                device.BusType         = StorageBusType.Usb;

                // A valid identify result proves NVMe media behind a USB transport. Keep any more specific controller
                // label that an earlier classifier already supplied.
                device.Controller.Kind = string.IsNullOrWhiteSpace(device.Controller.Kind) ? ControllerKindNames.NvmeUsb : device.Controller.Kind;

                return true;
            }
        }

        #endregion

        #region Private

        /// <summary>
        /// Processes looks like Samsung USB NVMe for the USB NVMe bridge component.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool LooksLikeSamsungUsbNvme(StorageDevice device)
        {
            if (device == null)
            {
                return false;
            }

            if (device.Controller.VendorID.GetValueOrDefault() == VendorIDConstants.Samsung)
            {
                // Prefer numeric identity; localized display strings are fallback evidence only.
                return true;
            }

            var service = StringUtilities.TrimNullPadding(device.Controller.Service);

            if (service.Equals(ControllerServiceNames.SecNvme, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            var text = ((device.Controller.HardwareID ?? string.Empty) + " " + (device.DisplayName ?? string.Empty) + " " + (device.ProductName ?? string.Empty));

            return text.IndexOf(UsbBridgeFamilyNames.Samsung, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        /// <summary>
        /// Attempts to read identify.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="ioControl">The I/O control used by the operation.</param>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="identifyData">When this method returns, contains the identify data result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryReadIdentify(StorageDevice device, IStorageIoControl ioControl, SafeFileHandle handle, out byte[] identifyData)
        {
            return TryReadPage(device, ioControl, handle, false, out identifyData);
        }

        /// <summary>
        /// Attempts to read page.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="ioControl">The I/O control used by the operation.</param>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="readSmartLog">The read SMART log used by the operation.</param>
        /// <param name="data">When this method returns, contains the data result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryReadPage(
            StorageDevice device,
            IStorageIoControl ioControl,
            SafeFileHandle handle,
            bool readSmartLog,
            out byte[] data)
        {
            data = null;

            // Each bridge family uses a different vendor CDB and response offset. Classification controls dispatch so
            // command bytes from one family never reach another.
            if (UsesBridgePassThrough(device, UsbNvmeSetupModeNames.ASMediaPassThrough, UsbBridgeFamilyNames.Asmedia, VendorIDConstants.Asmedia))
            {
                return readSmartLog
                     ? TryAsmediaSmartLog(ioControl, handle, out data)
                     : TryAsmediaIdentify(ioControl, handle, out data);
            }

            if (UsesBridgePassThrough(device, UsbNvmeSetupModeNames.RealtekPassThrough, UsbBridgeFamilyNames.Realtek, VendorIDConstants.Realtek))
            {
                return readSmartLog
                     ? TryRealtekSmartLog(ioControl, handle, out data)
                     : TryRealtekIdentify(ioControl, handle, out data);
            }

            if (UsesBridgePassThrough(device, UsbNvmeSetupModeNames.JMicronPassThrough, UsbBridgeFamilyNames.JMicron, VendorIDConstants.JMicron))
            {
                return readSmartLog
                     ? TryJmicronSmartLog(ioControl, handle, out data)
                     : TryJmicronIdentify(ioControl, handle, out data);
            }

            return false;
        }

        /// <summary>
        /// Attempts to read SMART log.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="ioControl">The I/O control used by the operation.</param>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="smartLogData">When this method returns, contains the SMART log data result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryReadSmartLog(StorageDevice device, IStorageIoControl ioControl, SafeFileHandle handle, out byte[] smartLogData)
        {
            return TryReadPage(device, ioControl, handle, true, out smartLogData);
        }

        /// <summary>
        /// Applies USB NVMe identify controller strings.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="identifyData">The identify data used by the operation.</param>
        private static void ApplyUsbNvmeIdentifyControllerStrings(StorageDevice device, byte[] identifyData)
        {
            // Apply the standard serial/model/firmware fields first, then guard the display name separately because a
            // corrupt USB transfer can still contain non-zero data that passed the low-level probe.
            NvmeProbeUtil.ApplyIdentifyControllerStrings(device, identifyData);

            var model = NvmeProbeUtil.ReadIdentifyControllerModel(identifyData);

            if (!IsPlausibleIdentifyText(model, NvmeProbeUtil.IdentifyModelLength))
            {
                return;
            }

            device.ProductName = model;
            device.DisplayName = model;
        }

        /// <summary>
        /// Determines whether plausible identify text.
        /// </summary>
        /// <param name="value">The value to use for is plausible identify text.</param>
        /// <param name="maxLength">The max length used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool IsPlausibleIdentifyText(string value, int maxLength)
        {
            if (string.IsNullOrWhiteSpace(value) || value.Length > maxLength)
            {
                return false;
            }

            bool hasAlphaNumeric = false;

            // NVMe identify strings are printable ASCII padded with spaces. Reject control and high-bit bytes that
            // usually indicate an incorrect response offset or vendor command layout.
            for (int i = 0; i < value.Length; ++i)
            {
                char c = value[i];

                if (c < 0x20 || c > 0x7E)
                {
                    return false;
                }

                if (char.IsLetterOrDigit(c))
                {
                    hasAlphaNumeric = true;
                }
            }

            return hasAlphaNumeric;
        }

        /// <summary>
        /// Processes uses bridge pass through for the USB NVMe bridge component.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="setupMode">The setup mode used by the operation.</param>
        /// <param name="bridgeFamily">The bridge family used by the operation.</param>
        /// <param name="nativeVendorID">The native vendor identifier.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool UsesBridgePassThrough(StorageDevice device, string setupMode, string bridgeFamily, ushort nativeVendorID)
        {
            if (device == null)
            {
                return false;
            }

            if (StringUtilities.TrimNullPadding(device.Usb.NvmeSetupMode).Equals(setupMode, StringComparison.OrdinalIgnoreCase))
            {
                // An explicit setup mode is the strongest evidence because it records the classifier's final route.
                return true;
            }

            if (StringUtilities.TrimNullPadding(device.Usb.BridgeFamily).Equals(bridgeFamily, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            // Native vendor ID is the weakest fallback: enclosure OEMs can rebrand or replace the bridge silicon.
            return device.Controller.VendorID.GetValueOrDefault() == nativeVendorID;
        }

        /// <summary>
        /// Attempts to asmedia identify.
        /// </summary>
        /// <param name="ioControl">The I/O control used by the operation.</param>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="identifyData">When this method returns, contains the identify data result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryAsmediaIdentify(IStorageIoControl ioControl, SafeFileHandle handle, out byte[] identifyData)
        {
            identifyData = null;

            var buffer = new byte[92 + BufferSizeConstants.Size4K];

            // ASMedia returns the NVMe page after a 92-byte SCSI_PASS_THROUGH_DIRECT wrapper. Opcode E6 carries an
            // NVMe Identify Controller command encoded in the vendor CDB extension.
            ScsiPassThroughBuffer.BuildHeader(buffer, 16, 24, true, BufferSizeConstants.Size4K, 2, 92, 60);

            buffer[36] = 0xE6;

            buffer.WriteUInt16LittleEndian(37, 6);

            buffer.WriteUInt32LittleEndian(39, 1);
            buffer.WriteUInt32LittleEndian(43, 0);

            if (!ioControl.TryScsiPassThrough(handle, buffer, buffer, out var bytesReturned))
            {
                return false;
            }

            if (buffer[2] != 0)
            {
                // SCSI status is stored in the common pass-through header even when DeviceIoControl succeeded.
                return false;
            }

            identifyData = new byte[NvmeIdentifyBytes];

            Buffer.BlockCopy(buffer, 92, identifyData, 0, identifyData.Length);

            return NvmeProbeUtil.HasAnyNonZeroByte(identifyData);
        }

        /// <summary>
        /// Attempts to Realtek identify.
        /// </summary>
        /// <param name="ioControl">The I/O control used by the operation.</param>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="identifyData">When this method returns, contains the identify data result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryRealtekIdentify(IStorageIoControl ioControl, SafeFileHandle handle, out byte[] identifyData)
        {
            identifyData = null;

            var buffer = new byte[RealtekTransferBufferLength];

            // Realtek uses a 32-byte sense area and vendor opcode E4. The embedded command dwords request CNS 1,
            // which is the NVMe controller identify page.
            ScsiPassThroughBuffer.BuildHeader(buffer, 16, 32, true, BufferSizeConstants.Size4K, 2, 92, 60);

            buffer[36] = 0xE4;
            buffer[37] = buffer[12];
            buffer[38] = 16;
            buffer[39] = 6;

            buffer.WriteUInt32LittleEndian(40, 1);
            buffer.WriteUInt32LittleEndian(44, 0);
            buffer.WriteUInt32LittleEndian(48, 0);

            if (!ioControl.TryScsiPassThrough(handle, buffer, buffer, out var bytesReturned))
            {
                return false;
            }

            if (buffer[2] != 0)
            {
                return false;
            }

            identifyData = new byte[NvmeIdentifyBytes];

            Buffer.BlockCopy(buffer, 92, identifyData, 0, identifyData.Length);

            return NvmeProbeUtil.HasAnyNonZeroByte(identifyData);
        }

        /// <summary>
        /// Attempts to jmicron identify.
        /// </summary>
        /// <param name="ioControl">The I/O control used by the operation.</param>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="identifyData">When this method returns, contains the identify data result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryJmicronIdentify(IStorageIoControl ioControl, SafeFileHandle handle, out byte[] identifyData)
        {
            identifyData = null;

            // JMicron's protocol is a two-step global bridge transaction. Serialize it across processes so a second
            // tool cannot replace the staged request before this call fetches the response.
            using var guard = new WorldMutexGuard(WorldMutexManager.WorldJMicronMutex);

            var buffer = new byte[0x250];

            ScsiPassThroughBuffer.BuildHeader(buffer, 12, 24, false, 512, 2, 80, 56);

            buffer[36] = 0xA1;
            buffer[37] = 0x80;
            buffer[40] = 2;
            buffer[80] = (byte)'N';
            buffer[81] = (byte)'V';
            buffer[82] = (byte)'M';
            buffer[83] = (byte)'E';

            // Stage the NVMe request with an outbound vendor CDB.
            if (!ioControl.TryScsiPassThrough(handle, buffer, buffer, out var bytesReturned))
            {
                return false;
            }

            if (buffer[2] != 0)
            {
                return false;
            }

            Array.Clear(buffer, 36, 16);

            // Rebuild the same buffer as an inbound response fetch; returned data begins at offset 80.
            ScsiPassThroughBuffer.BuildHeader(buffer, 12, 24, true, 512, 2, 80, 56);

            buffer[36] = 0xA1;
            buffer[37] = 0x82;
            buffer[40] = 2;

            if (!ioControl.TryScsiPassThrough(handle, buffer, buffer, out bytesReturned))
            {
                return false;
            }

            if (buffer[2] != 0)
            {
                return false;
            }

            identifyData = new byte[NvmeIdentifyBytes];

            Buffer.BlockCopy(buffer, 80, identifyData, 0, identifyData.Length);

            return NvmeProbeUtil.HasAnyNonZeroByte(identifyData);
        }

        /// <summary>
        /// Attempts to asmedia SMART log.
        /// </summary>
        /// <param name="ioControl">The I/O control used by the operation.</param>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="smartLogData">When this method returns, contains the SMART log data result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryAsmediaSmartLog(IStorageIoControl ioControl, SafeFileHandle handle, out byte[] smartLogData)
        {
            smartLogData = null;

            var buffer = new byte[92 + NvmeSmartLogBytes];

            // ASMedia opcode E6 with log-page selector 02 requests the standard NVMe health information page.
            ScsiPassThroughBuffer.BuildHeader(buffer, 16, 24, true, NvmeSmartLogBytes, 2, 92, 60);

            buffer[36] = 0xE6;
            buffer[37] = 0x02;
            buffer[39] = 0x02;
            buffer[43] = 0x7F;

            if (!ioControl.TryScsiPassThrough(handle, buffer, buffer, out var bytesReturned))
            {
                return false;
            }

            if (buffer[2] != 0)
            {
                return false;
            }

            smartLogData = new byte[NvmeSmartLogBytes];

            Buffer.BlockCopy(buffer, 92, smartLogData, 0, smartLogData.Length);

            return NvmeProbeUtil.HasAnyNonZeroByte(smartLogData);
        }

        /// <summary>
        /// Attempts to Realtek SMART log.
        /// </summary>
        /// <param name="ioControl">The I/O control used by the operation.</param>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="smartLogData">When this method returns, contains the SMART log data result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryRealtekSmartLog(IStorageIoControl ioControl, SafeFileHandle handle, out byte[] smartLogData)
        {
            smartLogData = null;

            var buffer = new byte[RealtekTransferBufferLength];

            // Realtek reuses opcode E4; command byte 02 selects Get Log Page and log identifier 02 selects health.
            ScsiPassThroughBuffer.BuildHeader(buffer, 16, 32, true, BufferSizeConstants.Size4K, 2, 92, 60);

            buffer[36] = 0xE4;
            buffer[37] = 0;
            buffer[38] = 2;
            buffer[39] = 0x02;

            if (!ioControl.TryScsiPassThrough(handle, buffer, buffer, out var bytesReturned))
            {
                return false;
            }

            if (buffer[2] != 0)
            {
                return false;
            }

            smartLogData = new byte[512];

            Buffer.BlockCopy(buffer, 92, smartLogData, 0, smartLogData.Length);

            return NvmeProbeUtil.HasAnyNonZeroByte(smartLogData);
        }

        /// <summary>
        /// Attempts to jmicron SMART log.
        /// </summary>
        /// <param name="ioControl">The I/O control used by the operation.</param>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="smartLogData">When this method returns, contains the SMART log data result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryJmicronSmartLog(IStorageIoControl ioControl, SafeFileHandle handle, out byte[] smartLogData)
        {
            smartLogData = null;

            // Keep the staged Get Log Page and response fetch indivisible across all monitoring processes.
            using var guard = new WorldMutexGuard(WorldMutexManager.WorldJMicronMutex);

            var buffer = new byte[0x250];

            ScsiPassThroughBuffer.BuildHeader(buffer, 12, 24, false, 512, 2, 80, 56);

            buffer[36]   = 0xA1;
            buffer[37]   = 0x80;
            buffer[40]   = 0x02;
            buffer[80]   = (byte)'N';
            buffer[81]   = (byte)'V';
            buffer[82]   = (byte)'M';
            buffer[83]   = (byte)'E';
            buffer[88]   = 0x02;
            buffer[90]   = 0x56;
            buffer[92]   = 0xFF;
            buffer[93]   = 0xFF;
            buffer[94]   = 0xFF;
            buffer[95]   = 0xFF;
            buffer[0xA1] = 0x40;
            buffer[0xA2] = 0x7A;
            buffer[0xB0] = 0x02;
            buffer[0xB2] = 0x7F;

            // The vendor payload contains the NVMe opcode, namespace and CDW10/11 fields expected by the bridge.
            if (!ioControl.TryScsiPassThrough(handle, buffer, buffer, out var bytesReturned))
            {
                return false;
            }

            if (buffer[2] != 0)
            {
                return false;
            }

            Array.Clear(buffer, 36, 16);

            // Fetch the 512-byte standard health page staged by the first command.
            ScsiPassThroughBuffer.BuildHeader(buffer, 12, 24, true, 512, 2, 80, 56);

            buffer[36] = 0xA1;
            buffer[37] = 0x82;
            buffer[40] = 0x02;

            if (!ioControl.TryScsiPassThrough(handle, buffer, buffer, out bytesReturned))
            {
                return false;
            }

            if (buffer[2] != 0)
            {
                return false;
            }

            smartLogData = new byte[512];

            Buffer.BlockCopy(buffer, 80, smartLogData, 0, smartLogData.Length);

            return NvmeProbeUtil.HasAnyNonZeroByte(smartLogData);
        }

        #endregion
    }
}
