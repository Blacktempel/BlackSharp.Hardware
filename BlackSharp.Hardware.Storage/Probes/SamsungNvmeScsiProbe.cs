// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Interop.Windows.Enums;
using BlackSharp.Hardware.Storage.Constants;
using BlackSharp.Hardware.Storage.Core;
using BlackSharp.Hardware.Storage.Devices;
using BlackSharp.Hardware.Storage.Utilities;
using Microsoft.Win32.SafeHandles;

namespace BlackSharp.Hardware.Storage.Probes
{
    /// <summary>
    /// Discovers Samsung NVMe SCSI entries exposed by the system.
    /// </summary>
    public static class SamsungNvmeScsiProbe
    {
        #region Fields

        /// <summary>
        /// Defines the expected size of buffer length.
        /// </summary>
        private const int BufferLength = 0x1050;

        /// <summary>
        /// Defines the expected size of transfer length.
        /// </summary>
        private const int TransferLength = 4096;

        /// <summary>
        /// Defines the byte offset used to locate data offset in the native payload.
        /// </summary>
        private const int DataOffset = 80;

        /// <summary>
        /// Defines the byte offset used to locate sense offset in the native payload.
        /// </summary>
        private const int SenseOffset = 56;

        /// <summary>
        /// Defines the expected size of identify length.
        /// </summary>
        private const int IdentifyLength = 4096;

        /// <summary>
        /// Defines the expected size of SMART length.
        /// </summary>
        private const int SmartLength = 512;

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
            if (!LooksLikeSamsungNvme(device) || ioControl == null || string.IsNullOrWhiteSpace(device.DevicePath))
            {
                return false;
            }

            // Samsung's SCSI translation endpoint exposes NVMe identify and SMART data through vendor CDBs on the disk handle.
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
                var identifyOk = TryReadIdentify(ioControl, handle, out var identifyData);

                if (identifyOk)
                {
                    device.Nvme.IdentifyControllerData = identifyData;

                    IntelNvmeProbeUtil.ApplyIdentifyControllerStrings(device, identifyData);

                    device.TransportKind = StorageTransportKind.Nvme;
                    device.BusType       = StorageBusType.Nvme;

                    if (string.IsNullOrWhiteSpace(device.Controller.Kind))
                    {
                        device.Controller.Kind = ControllerKindNames.NvmePci;
                    }
                }

                var smartOk = TryReadSmartLog(ioControl, handle, out var smartLogData);

                if (smartOk)
                {
                    device.Nvme.SmartLogData = smartLogData;

                    NvmeSmartLogParser.ApplySmartLog(device, smartLogData);

                    device.SupportsSmart = true;
                    device.TransportKind = StorageTransportKind.Nvme;
                    device.BusType       = StorageBusType.Nvme;
                }

                return identifyOk || smartOk;
            }
        }

        #endregion

        #region Private

        /// <summary>
        /// Processes looks like Samsung NVMe for the Samsung NVMe SCSI component.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool LooksLikeSamsungNvme(StorageDevice device)
        {
            var text = (device.ProductName ?? string.Empty) + " " + (device.DisplayName ?? string.Empty) + " " + (device.VendorName ?? string.Empty) + " " + (device.Controller.HardwareID ?? string.Empty);

            return text.IndexOf(UsbBridgeFamilyNames.Samsung, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        /// <summary>
        /// Attempts to read identify.
        /// </summary>
        /// <param name="ioControl">The I/O control used by the operation.</param>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="identifyData">When this method returns, contains the identify data result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryReadIdentify(IStorageIoControl ioControl, SafeFileHandle handle, out byte[] identifyData)
        {
            return TryReadPage(ioControl, handle, 0x06, 0x01, IdentifyLength, out identifyData);
        }

        /// <summary>
        /// Attempts to read SMART log.
        /// </summary>
        /// <param name="ioControl">The I/O control used by the operation.</param>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="smartLogData">When this method returns, contains the SMART log data result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryReadSmartLog(IStorageIoControl ioControl, SafeFileHandle handle, out byte[] smartLogData)
        {
            return TryReadPage(ioControl, handle, 0x02, 0x7F, SmartLength, out smartLogData);
        }

        /// <summary>
        /// Attempts to read page.
        /// </summary>
        /// <param name="ioControl">The I/O control used by the operation.</param>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="command">The command used by the operation.</param>
        /// <param name="parameter">The parameter used by the operation.</param>
        /// <param name="length">The number of bytes or entries to process.</param>
        /// <param name="data">When this method returns, contains the data result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryReadPage(
            IStorageIoControl ioControl,
            SafeFileHandle handle,
            byte command,
            byte parameter,
            int length,
            out byte[] data)
        {
            data = null;

            var buffer = CreateRequest(0xA2, 0xFE, 0x00, command, 0x00, 0x00, parameter, 0x00);

            if (!ioControl.TryScsiPassThrough(handle, buffer, buffer, out var bytesReturned))
            {
                return false;
            }

            if (buffer.Length > 2 && buffer[2] != 0)
            {
                return false;
            }

            data = new byte[length];

            Buffer.BlockCopy(buffer, DataOffset, data, 0, data.Length);

            return NvmeProbeUtil.HasAnyNonZeroByte(data);
        }

        /// <summary>
        /// Creates request.
        /// </summary>
        /// <param name="cdb0">The cdb 0 used by the operation.</param>
        /// <param name="cdb1">The cdb 1 used by the operation.</param>
        /// <param name="cdb2">The cdb 2 used by the operation.</param>
        /// <param name="cdb3">The cdb 3 used by the operation.</param>
        /// <param name="cdb4">The cdb 4 used by the operation.</param>
        /// <param name="cdb5">The cdb 5 used by the operation.</param>
        /// <param name="cdb8">The cdb 8 used by the operation.</param>
        /// <param name="cdb9">The cdb 9 used by the operation.</param>
        /// <returns>The newly created request entries.</returns>
        private static byte[] CreateRequest(byte cdb0, byte cdb1, byte cdb2, byte cdb3, byte cdb4, byte cdb5, byte cdb8, byte cdb9)
        {
            var buffer = new byte[BufferLength];

            ScsiPassThroughBuffer.BuildHeader(buffer, 16, 24, true, TransferLength, 2, DataOffset, SenseOffset);

            buffer[36] = cdb0;
            buffer[37] = cdb1;
            buffer[38] = cdb2;
            buffer[39] = cdb3;
            buffer[40] = cdb4;
            buffer[41] = cdb5;
            buffer[44] = cdb8;
            buffer[45] = cdb9;

            return buffer;
        }

        #endregion
    }
}
