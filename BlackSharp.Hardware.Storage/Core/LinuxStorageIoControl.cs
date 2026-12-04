// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Extensions;
using BlackSharp.Core.Interop.Linux;
using BlackSharp.Core.Interop.Windows.Enums;
using BlackSharp.Core.Utilities;
using BlackSharp.Hardware.Storage.Constants;
using BlackSharp.Hardware.Storage.Devices;
using BlackSharp.Hardware.Storage.Interop;
using BlackSharp.Hardware.Storage.Interop.Linux;
using BlackSharp.Hardware.Storage.Models;
using BlackSharp.Hardware.Storage.Native;
using Microsoft.Win32.SafeHandles;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using LibC = BlackSharp.Core.Interop.Linux.Native.LibC;

namespace BlackSharp.Hardware.Storage.Core
{
    /// <summary>
    /// Provides the Linux storage I/O control implementation used by the hardware monitoring system.
    /// </summary>
    [ExcludeFromCodeCoverage]
    public sealed class LinuxStorageIoControl : IStorageIoControl
    {
        #region Fields

        /// <summary>
        /// Defines the expected size of identify buffer length.
        /// </summary>
        private const int IdentifyBufferLength = 512;

        /// <summary>
        /// Defines the maximum duration allowed for default timeout milliseconds.
        /// </summary>
        private const int DefaultTimeoutMilliseconds = 5000;

        /// <summary>
        /// Defines the fixed ATA pass through 16 command value used by this component.
        /// </summary>
        private const byte AtaPassThrough16Command = 0x85;

        /// <summary>
        /// Defines the fixed ATA protocol non data value used by this component.
        /// </summary>
        private const byte AtaProtocolNonData = 3;

        /// <summary>
        /// Defines the fixed ATA protocol pio data in value used by this component.
        /// </summary>
        private const byte AtaProtocolPioDataIn = 4;

        /// <summary>
        /// Defines the fixed ATA protocol pio data out value used by this component.
        /// </summary>
        private const byte AtaProtocolPioDataOut = 5;

        /// <summary>
        /// Defines the fixed NVMe admin identify value used by this component.
        /// </summary>
        private const byte NvmeAdminIdentify = 0x06;

        /// <summary>
        /// Defines the fixed NVMe admin get log page value used by this component.
        /// </summary>
        private const byte NvmeAdminGetLogPage = 0x02;

        /// <summary>
        /// Defines the fixed NVMe data type identify value used by this component.
        /// </summary>
        private const uint NvmeDataTypeIdentify = 1;

        /// <summary>
        /// Defines the fixed NVMe data type log page value used by this component.
        /// </summary>
        private const uint NvmeDataTypeLogPage = 2;

        /// <summary>
        /// Defines the fixed NVMe log page SMART health information value used by this component.
        /// </summary>
        private const uint NvmeLogPageSmartHealthInformation = 2;

        /// <summary>
        /// Stores the known handle paths entries used by this component.
        /// </summary>
        private static readonly ConditionalWeakTable<SafeFileHandle, string> HandlePaths = new();

        #endregion

        #region Public

        /// <inheritdoc/>
        public SafeFileHandle OpenDevice(string path, DesiredAccess desiredAccess, FileShareMode shareMode, FileCreationDisposition creationDisposition, FileFlagsAndAttributes flagsAndAttributes)
        {
            int flags = ((desiredAccess & DesiredAccess.GenericWrite) != DesiredAccess.None)
                ? LinuxNative.O_RDWR
                : LinuxNative.O_RDONLY;

            flags |= LinuxNative.O_CLOEXEC;

            var handle = LinuxNative.OpenDevice(path, flags);

            if (handle != null && !handle.IsInvalid)
            {
                HandlePaths.GetValue(handle, _ => path ?? string.Empty);
            }

            return handle;
        }

        /// <inheritdoc/>
        public bool SendRawIoControl(SafeFileHandle handle, uint ioControlCode, byte[] inBuffer, byte[] outBuffer, out int bytesReturned)
        {
            bytesReturned = 0;

            if (handle == null || handle.IsInvalid)
            {
                return false;
            }

            if (ioControlCode == IoControlCodes.IOCTL_STORAGE_QUERY_PROPERTY)
            {
                return TryHandleStorageQueryProperty(handle, inBuffer, outBuffer, out bytesReturned);
            }

            return SendLinuxRawIoctl(handle, ioControlCode, inBuffer, outBuffer, out bytesReturned);
        }

        /// <inheritdoc/>
        public bool TryGetStorageDeviceDescriptor(SafeFileHandle handle, out StorageDeviceDescriptorInfo descriptor)
        {
            descriptor = new StorageDeviceDescriptorInfo();

            var blockName = GetBlockName(handle);

            if (string.IsNullOrWhiteSpace(blockName))
            {
                return false;
            }

            var deviceDirectory = GetSysBlockDeviceDirectory(blockName);

            descriptor.VendorID  = ReadSysfsString(deviceDirectory, "vendor");
            descriptor.ProductID = StringUtilities.FirstNonEmpty(ReadSysfsString(deviceDirectory, "model"), blockName);

            descriptor.ProductRevision = ReadSysfsString(deviceDirectory, "rev");

            if (string.IsNullOrWhiteSpace(descriptor.ProductRevision))
            {
                descriptor.ProductRevision = ReadSysfsString(deviceDirectory, "firmware_rev");
            }

            descriptor.SerialNumber   = ReadSysfsString(deviceDirectory, "serial");
            descriptor.RemovableMedia = ReadSysfsString(GetSysBlockDirectory(blockName), "removable") == "1";
            descriptor.BusType        = DetectBusType(blockName, deviceDirectory);

            return true;
        }

        /// <inheritdoc/>
        public bool TryGetStorageAdapterDescriptor(SafeFileHandle handle, out StorageAdapterDescriptorInfo descriptor)
        {
            descriptor = new StorageAdapterDescriptorInfo();

            var blockName = GetBlockName(handle);

            if (string.IsNullOrWhiteSpace(blockName))
            {
                return false;
            }

            descriptor.BusType = DetectBusType(blockName, GetSysBlockDeviceDirectory(blockName));

            return descriptor.BusType != StorageBusType.Unknown;
        }

        /// <inheritdoc/>
        public bool TryGetDriveLayout(SafeFileHandle handle, out byte[] rawLayout)
        {
            rawLayout = null;

            return false;
        }

        /// <inheritdoc/>
        public bool TryGetScsiAddress(SafeFileHandle handle, out ScsiAddressInfo scsiAddress)
        {
            scsiAddress = new ScsiAddressInfo();

            var blockName = GetBlockName(handle);

            if (string.IsNullOrWhiteSpace(blockName))
            {
                return false;
            }

            var realDevicePath = LinuxPathUtilities.ResolveRealPath(GetSysBlockDeviceDirectory(blockName));

            var match = Regex.Match(realDevicePath ?? string.Empty, @"(?<host>\d+):(?<bus>\d+):(?<target>\d+):(?<lun>\d+)");

            if (!match.Success)
            {
                return false;
            }

            scsiAddress.Length     = Marshal.SizeOf<SCSI_ADDRESS>();
            scsiAddress.PortNumber = byte.Parse(match.Groups["host"].Value  , CultureInfo.InvariantCulture);
            scsiAddress.PathID     = byte.Parse(match.Groups["bus"].Value   , CultureInfo.InvariantCulture);
            scsiAddress.TargetID   = byte.Parse(match.Groups["target"].Value, CultureInfo.InvariantCulture);
            scsiAddress.Lun        = byte.Parse(match.Groups["lun"].Value   , CultureInfo.InvariantCulture);

            return true;
        }

        /// <inheritdoc/>
        public bool TryGetStorageDeviceNumber(SafeFileHandle handle, out StorageDeviceNumberInfo info)
        {
            info = new StorageDeviceNumberInfo();

            return false;
        }

        /// <inheritdoc/>
        public bool TryGetDriveGeometryEx(SafeFileHandle handle, out DiskGeometryInfo info)
        {
            info = new DiskGeometryInfo();

            if (!TryIoctlUInt64(handle, LinuxNative.BLKGETSIZE64, out var diskSize))
            {
                return false;
            }

            info.DiskSize = diskSize;

            if (TryIoctlInt32(handle, LinuxNative.BLKSSZGET, out var sectorSize) && sectorSize > 0)
            {
                info.BytesPerSector = (uint)sectorSize;
            }

            return true;
        }

        /// <inheritdoc/>
        public bool TryGetPredictFailure(SafeFileHandle handle, out PredictFailureInfo info)
        {
            info = new PredictFailureInfo();

            return false;
        }

        /// <inheritdoc/>
        public bool TryGetSffDiskDeviceProtocol(SafeFileHandle handle, out StorageProtocolType protocolType)
        {
            protocolType = StorageProtocolType.Unknown;

            return false;
        }

        /// <inheritdoc/>
        public bool TryGetSmartVersion(SafeFileHandle handle, out SmartVersionInfo info)
        {
            info = new SmartVersionInfo();

            if (!TryReadAtaIdentify(handle, out _))
            {
                return false;
            }

            info.Version      = 1;
            info.Revision     = 1;
            info.IdeDeviceMap = 1;
            info.Capabilities = 1;

            return true;
        }

        /// <inheritdoc/>
        public bool TryScsiPassThrough(SafeFileHandle handle, byte[] requestBuffer, byte[] responseBuffer, out int bytesReturned)
        {
            return SendLinuxRawIoctl(handle, LinuxNative.SG_IO, requestBuffer, responseBuffer, out bytesReturned);
        }

        /// <inheritdoc/>
        public bool TryScsiMiniport(SafeFileHandle handle, byte[] requestBuffer, byte[] responseBuffer, out int bytesReturned)
        {
            bytesReturned = 0;

            return false;
        }

        /// <inheritdoc/>
        public bool TryAtaPassThrough(SafeFileHandle handle, byte[] requestBuffer, byte[] responseBuffer, out int bytesReturned)
        {
            return TryWindowsAtaPassThroughOnLinux(handle, requestBuffer, responseBuffer, out bytesReturned);
        }

        /// <inheritdoc/>
        public bool TryIdePassThrough(SafeFileHandle handle, byte[] requestBuffer, byte[] responseBuffer, out int bytesReturned)
        {
            return TryAtaPassThrough(handle, requestBuffer, responseBuffer, out bytesReturned);
        }

        /// <inheritdoc/>
        public bool TrySmartReceiveDriveData(SafeFileHandle handle, byte[] requestBuffer, byte[] responseBuffer, out int bytesReturned)
        {
            return TryWindowsSmartReceiveOnLinux(handle, requestBuffer, responseBuffer, out bytesReturned);
        }

        /// <inheritdoc/>
        public bool TrySmartSendDriveCommand(SafeFileHandle handle, byte[] requestBuffer, byte[] responseBuffer, out int bytesReturned)
        {
            return TryWindowsSmartSendOnLinux(handle, requestBuffer, responseBuffer, out bytesReturned);
        }

        /// <inheritdoc/>
        public bool TryIntelNvmePassThrough(SafeFileHandle handle, byte[] requestBuffer, byte[] responseBuffer, out int bytesReturned)
        {
            bytesReturned = 0;

            return false;
        }

        #endregion

        #region Internal

        /// <summary>
        /// Executes a read-only SCSI command and returns the transferred payload.
        /// </summary>
        /// <param name="handle">The open block device handle.</param>
        /// <param name="cdb">The SCSI command descriptor block.</param>
        /// <param name="length">The maximum response length in bytes.</param>
        /// <param name="timeoutSeconds">The command timeout in seconds.</param>
        /// <param name="data">The payload returned by the device.</param>
        /// <returns>Whether the command completed successfully.</returns>
        internal static bool TryReadScsiCommand(SafeFileHandle handle, byte[] cdb, int length, int timeoutSeconds, out byte[] data)
        {
            return ExecuteScsiCommand(handle, cdb, true, new byte[length], timeoutSeconds, out data, true);
        }

        /// <summary>
        /// Builds ATA pass through 16 cdb.
        /// </summary>
        /// <param name="regs">The regs used by the operation.</param>
        /// <param name="dataIn">The data in used by the operation.</param>
        /// <param name="dataOut">The data out used by the operation.</param>
        /// <param name="transferLength">The transfer length used by the operation.</param>
        /// <returns>The constructed ATA pass through 16 cdb entries.</returns>
        internal static byte[] BuildAtaPassThrough16Cdb(IDEREGS regs, bool dataIn, bool dataOut, int transferLength)
        {
            byte protocol;

            // SAT encodes the transfer direction in both the protocol and flags. Non-data
            // commands must leave all transfer bits clear.
            if (transferLength <= 0)
            {
                protocol = AtaProtocolNonData;
            }
            else if (dataOut)
            {
                protocol = AtaProtocolPioDataOut;
            }
            else
            {
                protocol = AtaProtocolPioDataIn;
            }

            byte transferFlags;

            if (transferLength <= 0)
            {
                transferFlags = 0;
            }
            else
            {
                transferFlags = (byte)((dataIn ? 0x08 : 0x00) | 0x04 | 0x02);
            }

            // ATA task-file registers occupy the low byte of each extendable SAT register pair.
            return new[]
            {
                AtaPassThrough16Command,
                (byte)(protocol << 1),
                transferFlags,
                (byte)0,
                regs.bFeaturesReg,
                (byte)0,
                regs.bSectorCountReg,
                (byte)0,
                regs.bSectorNumberReg,
                (byte)0,
                regs.bCylLowReg,
                (byte)0,
                regs.bCylHighReg,
                regs.bDriveHeadReg,
                regs.bCommandReg,
                (byte)0
            };
        }

        /// <summary>
        /// Normalizes NVMe namespace ID.
        /// </summary>
        /// <param name="namespaceID">The namespace ID used by the operation.</param>
        /// <returns>The normalized NVMe namespace ID value.</returns>
        internal static uint NormalizeNvmeNamespaceID(uint namespaceID)
        {
            if (namespaceID == 0 || namespaceID == 0xFFFFFFFF)
            {
                return 1;
            }

            return namespaceID;
        }

        /// <summary>
        /// Retrieves NVMe controller device path.
        /// </summary>
        /// <param name="devicePath">The platform-specific path identifying the device.</param>
        /// <returns>The requested NVMe controller device path.</returns>
        internal static string GetNvmeControllerDevicePath(string devicePath)
        {
            if (string.IsNullOrWhiteSpace(devicePath))
            {
                return devicePath ?? string.Empty;
            }

            var fileName = Path.GetFileName(devicePath);
            var match    = Regex.Match(fileName, @"^(?<controller>nvme\d+)n\d+(?:p\d+)?$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

            if (!match.Success)
            {
                return devicePath;
            }

            var directoryLength = devicePath.Length - fileName.Length;

            return devicePath.Substring(0, directoryLength) + match.Groups["controller"].Value;
        }

        /// <summary>
        /// Retrieves block name from path.
        /// </summary>
        /// <param name="path">The platform path identifying the target resource.</param>
        /// <returns>The requested block name from path.</returns>
        internal static string GetBlockNameFromPath(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                return string.Empty;
            }

            var name = Path.GetFileName(path);

            if (string.IsNullOrWhiteSpace(name))
            {
                return string.Empty;
            }

            if (Directory.Exists(GetSysBlockDirectory(name)))
            {
                return name;
            }

            var parent = TrimPartitionSuffix(name);

            return Directory.Exists(GetSysBlockDirectory(parent)) ? parent : name;
        }

        /// <summary>
        /// Processes trim partition suffix for the Linux storage I/O control component.
        /// </summary>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <returns>The value produced by trim partition suffix.</returns>
        internal static string TrimPartitionSuffix(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                return string.Empty;
            }

            // NVMe partitions use an explicit 'p' separator because the namespace name already ends in digits.
            if (name.StartsWith("nvme", StringComparison.OrdinalIgnoreCase))
            {
                var index = name.LastIndexOf('p');

                return index > 0 ? name.Substring(0, index) : name;
            }

            var end = name.Length;

            // Traditional block-device partitions append their numeric suffix directly.
            while (end > 0 && char.IsDigit(name[end - 1]))
            {
                --end;
            }

            return end > 0 ? name.Substring(0, end) : name;
        }

        /// <summary>
        /// Retrieves sys block directory.
        /// </summary>
        /// <param name="blockName">The block name used by the operation.</param>
        /// <returns>The requested sys block directory.</returns>
        internal static string GetSysBlockDirectory(string blockName)
        {
            return string.IsNullOrWhiteSpace(blockName) ? string.Empty : Path.Combine("/sys/block", blockName);
        }

        /// <summary>
        /// Retrieves sys block device directory.
        /// </summary>
        /// <param name="blockName">The block name used by the operation.</param>
        /// <returns>The requested sys block device directory.</returns>
        internal static string GetSysBlockDeviceDirectory(string blockName)
        {
            return Path.Combine(GetSysBlockDirectory(blockName), "device");
        }

        /// <summary>
        /// Detects bus type.
        /// </summary>
        /// <param name="blockName">The block name used by the operation.</param>
        /// <param name="deviceDirectory">The device directory involved in the operation.</param>
        /// <returns>The value produced by detect bus type.</returns>
        internal static StorageBusType DetectBusType(string blockName, string deviceDirectory)
        {
            var name = blockName ?? string.Empty;
            var path = LinuxPathUtilities.ResolveRealPath(deviceDirectory);

            // Infer transport from both block-device naming and resolved sysfs ancestry because virtual paths can hide either clue.
            var driver = LinuxPathUtilities.ResolveLink(
                LinuxPathUtilities.SearchUpwardsForEntry(LinuxPathUtilities.ResolveRealPath(deviceDirectory), "driver"));

            if (name.StartsWith("nvme", StringComparison.OrdinalIgnoreCase) || path.IndexOf("/nvme", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return StorageBusType.Nvme;
            }

            if (path.IndexOf("/usb", StringComparison.OrdinalIgnoreCase) >= 0 || driver.EndsWith("usb-storage", StringComparison.OrdinalIgnoreCase) || driver.EndsWith("uas", StringComparison.OrdinalIgnoreCase))
            {
                return StorageBusType.Usb;
            }

            if (driver.EndsWith("megaraid_sas", StringComparison.OrdinalIgnoreCase))
            {
                return StorageBusType.RAID;
            }

            if (path.IndexOf("/ata", StringComparison.OrdinalIgnoreCase) >= 0 || path.IndexOf("/sata", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return StorageBusType.Sata;
            }

            if (name.StartsWith("mmcblk", StringComparison.OrdinalIgnoreCase))
            {
                return StorageBusType.Mmc;
            }

            if (name.StartsWith("sd", StringComparison.OrdinalIgnoreCase))
            {
                return StorageBusType.Scsi;
            }

            return StorageBusType.Unknown;
        }

        /// <summary>
        /// Reads sysfs string from the underlying device or platform.
        /// </summary>
        /// <param name="directory">The directory used by the operation.</param>
        /// <param name="fileName">The file name used by the operation.</param>
        /// <returns>The sysfs string value read from the underlying device or platform.</returns>
        internal static string ReadSysfsString(string directory, string fileName)
        {
            if (string.IsNullOrWhiteSpace(directory))
            {
                return string.Empty;
            }

            try
            {
                var path = Path.Combine(directory, fileName);

                return File.Exists(path) ? StringUtilities.TrimNullPadding(File.ReadAllText(path)) : string.Empty;
            }
            catch
            {
                return string.Empty;
            }
        }

        #endregion

        #region Private

        /// <summary>
        /// Sends Linux raw IOCTL.
        /// </summary>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="request">The request used by the operation.</param>
        /// <param name="inBuffer">The in buffer used by the operation.</param>
        /// <param name="outBuffer">The out buffer used by the operation.</param>
        /// <param name="bytesReturned">When this method returns, contains the bytes returned result.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool SendLinuxRawIoctl(SafeFileHandle handle, uint request, byte[] inBuffer, byte[] outBuffer, out int bytesReturned)
        {
            bytesReturned = 0;

            // Linux ioctl uses one mutable buffer, so merge the caller's input and copy returned bytes back afterward.
            var length = Math.Max(inBuffer != null ? inBuffer.Length : 0, outBuffer != null ? outBuffer.Length : 0);

            if (length <= 0)
            {
                return LibC.ioctl(handle, (UIntPtr)request, IntPtr.Zero) == 0;
            }

            var nativeBuffer = Marshal.AllocHGlobal(length);

            try
            {
                for (int i = 0; i < length; ++i)
                {
                    Marshal.WriteByte(nativeBuffer, i, 0);
                }

                if (inBuffer != null && inBuffer.Length > 0)
                {
                    Marshal.Copy(inBuffer, 0, nativeBuffer, inBuffer.Length);
                }

                if (LibC.ioctl(handle, (UIntPtr)request, nativeBuffer) != 0)
                {
                    return false;
                }

                if (outBuffer != null && outBuffer.Length > 0)
                {
                    Marshal.Copy(nativeBuffer, outBuffer, 0, outBuffer.Length);

                    bytesReturned = outBuffer.Length;
                }

                return true;
            }
            finally
            {
                Marshal.FreeHGlobal(nativeBuffer);
            }
        }

        /// <summary>
        /// Attempts to Windows ATA pass through on Linux.
        /// </summary>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="requestBuffer">The request buffer used by the operation.</param>
        /// <param name="responseBuffer">The response buffer used by the operation.</param>
        /// <param name="bytesReturned">When this method returns, contains the bytes returned result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryWindowsAtaPassThroughOnLinux(SafeFileHandle handle, byte[] requestBuffer, byte[] responseBuffer, out int bytesReturned)
        {
            bytesReturned = 0;

            // Translate ATA_PASS_THROUGH_EX into SG_IO while preserving task-file registers and transfer direction.
            if (requestBuffer == null || requestBuffer.Length < Marshal.SizeOf<ATA_PASS_THROUGH_EX>())
            {
                return false;
            }

            var apt = MarshalExtensions.FromBytes<ATA_PASS_THROUGH_EX>(requestBuffer);

            bool dataIn  = (apt.AtaFlags & 0x02) != 0;
            bool dataOut = (apt.AtaFlags & 0x04) != 0;

            var dataLength = (int)Math.Min(apt.DataTransferLength, (uint)Math.Max(0, requestBuffer.Length));

            var data = new byte[Math.Max(0, dataLength)];

            if (dataOut && apt.DataBufferOffset < (ulong)requestBuffer.Length)
            {
                var sourceOffset = (int)apt.DataBufferOffset;
                var copyLength   = Math.Min(data.Length, requestBuffer.Length - sourceOffset);

                Buffer.BlockCopy(requestBuffer, sourceOffset, data, 0, copyLength);
            }

            if (!ExecuteAtaCommand(handle, apt.CurrentTaskFile, dataIn, dataOut, data, Math.Max(1, (int)apt.TimeOutValue), out var returnedData))
            {
                return false;
            }

            if (responseBuffer != null && responseBuffer.Length > 0)
            {
                Buffer.BlockCopy(requestBuffer, 0, responseBuffer, 0, Math.Min(requestBuffer.Length, responseBuffer.Length));

                if (dataIn && apt.DataBufferOffset < (ulong)responseBuffer.Length && returnedData != null)
                {
                    var targetOffset = (int)apt.DataBufferOffset;
                    var copyLength   = Math.Min(returnedData.Length, responseBuffer.Length - targetOffset);

                    Buffer.BlockCopy(returnedData, 0, responseBuffer, targetOffset, copyLength);
                }

                bytesReturned = responseBuffer.Length;
            }

            return true;
        }

        /// <summary>
        /// Attempts to Windows SMART receive on Linux.
        /// </summary>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="requestBuffer">The request buffer used by the operation.</param>
        /// <param name="responseBuffer">The response buffer used by the operation.</param>
        /// <param name="bytesReturned">When this method returns, contains the bytes returned result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryWindowsSmartReceiveOnLinux(SafeFileHandle handle, byte[] requestBuffer, byte[] responseBuffer, out int bytesReturned)
        {
            bytesReturned = 0;

            // Convert SMART_RCV_DRIVE_DATA into the corresponding ATA SMART READ DATA or IDENTIFY SG_IO request.
            if (requestBuffer == null || responseBuffer == null || requestBuffer.Length < Marshal.SizeOf<SENDCMDINPARAMS>())
            {
                return false;
            }

            var input = MarshalExtensions.FromBytes<SENDCMDINPARAMS>(requestBuffer);

            var dataLength = (int)Math.Max(0, input.cBufferSize);
            var data       = new byte[dataLength];

            if (!ExecuteAtaCommand(handle, input.irDriveRegs, true, false, data, DefaultTimeoutMilliseconds / 1000, out var returnedData))
            {
                return false;
            }

            int dataOffset = Marshal.SizeOf<SENDCMDOUTPARAMS>() - 1;

            if (dataOffset < 0 || dataOffset >= responseBuffer.Length)
            {
                return false;
            }

            for (int i = 0; i < responseBuffer.Length; ++i)
            {
                responseBuffer[i] = 0;
            }

            var sizeBytes = BitConverter.GetBytes((uint)(returnedData != null ? returnedData.Length : 0));

            Buffer.BlockCopy(sizeBytes, 0, responseBuffer, 0, Math.Min(sizeBytes.Length, responseBuffer.Length));

            var copyLength = Math.Min(returnedData != null ? returnedData.Length : 0, responseBuffer.Length - dataOffset);

            if (copyLength > 0)
            {
                Buffer.BlockCopy(returnedData, 0, responseBuffer, dataOffset, copyLength);
            }

            bytesReturned = dataOffset + copyLength;

            return true;
        }

        /// <summary>
        /// Attempts to Windows SMART send on Linux.
        /// </summary>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="requestBuffer">The request buffer used by the operation.</param>
        /// <param name="responseBuffer">The response buffer used by the operation.</param>
        /// <param name="bytesReturned">When this method returns, contains the bytes returned result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryWindowsSmartSendOnLinux(SafeFileHandle handle, byte[] requestBuffer, byte[] responseBuffer, out int bytesReturned)
        {
            bytesReturned = 0;

            if (requestBuffer == null || requestBuffer.Length < Marshal.SizeOf<SENDCMDINPARAMS>())
            {
                return false;
            }

            var input = MarshalExtensions.FromBytes<SENDCMDINPARAMS>(requestBuffer);

            var ok = ExecuteAtaCommand(handle, input.irDriveRegs, false, false, Array.Empty<byte>(), DefaultTimeoutMilliseconds / 1000, out _);

            if (ok && responseBuffer != null)
            {
                bytesReturned = responseBuffer.Length;
            }

            return ok;
        }

        /// <summary>
        /// Attempts to read ATA identify.
        /// </summary>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="identifyData">When this method returns, contains the identify data result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryReadAtaIdentify(SafeFileHandle handle, out byte[] identifyData)
        {
            identifyData = new byte[IdentifyBufferLength];

            var pinned = GCHandle.Alloc(identifyData, GCHandleType.Pinned);

            try
            {
                if (LibC.ioctl(handle, (UIntPtr)LinuxNative.HDIO_GET_IDENTITY, pinned.AddrOfPinnedObject()) == 0)
                {
                    return true;
                }
            }
            finally
            {
                pinned.Free();
            }

            var regs = new IDEREGS();

            regs.bCommandReg   = AtaProtocolConstants.IdentifyDeviceCommand;
            regs.bDriveHeadReg = 0xA0;

            return ExecuteAtaCommand(handle, regs, true, false, new byte[IdentifyBufferLength], DefaultTimeoutMilliseconds / 1000, out identifyData);
        }

        /// <summary>
        /// Executes ATA command.
        /// </summary>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="regs">The regs used by the operation.</param>
        /// <param name="dataIn">The data in used by the operation.</param>
        /// <param name="dataOut">The data out used by the operation.</param>
        /// <param name="dataBuffer">The data buffer used by the operation.</param>
        /// <param name="timeoutSeconds">The timeout seconds used by the operation.</param>
        /// <param name="returnedData">When this method returns, contains the returned data result.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool ExecuteAtaCommand(SafeFileHandle handle, IDEREGS regs, bool dataIn, bool dataOut, byte[] dataBuffer, int timeoutSeconds, out byte[] returnedData)
        {
            returnedData = null;
            dataBuffer   = dataBuffer ?? Array.Empty<byte>();

            var cdb = BuildAtaPassThrough16Cdb(regs, dataIn, dataOut, dataBuffer.Length);

            return ExecuteScsiCommand(handle, cdb, dataIn, dataBuffer, timeoutSeconds, out returnedData, false);
        }

        /// <summary>
        /// Sends a SCSI command through SG_IO with pinned command, sense and data buffers.
        /// </summary>
        /// <param name="handle">The open block device handle.</param>
        /// <param name="cdb">The SCSI command descriptor block.</param>
        /// <param name="dataIn">Whether data is transferred from the device.</param>
        /// <param name="dataBuffer">The data transfer buffer.</param>
        /// <param name="timeoutSeconds">The command timeout in seconds.</param>
        /// <param name="returnedData">The bytes transferred when the command succeeds.</param>
        /// <param name="trimResidual">Whether to return only bytes actually transferred.</param>
        /// <returns>Whether the ioctl and SCSI command completed successfully.</returns>
        private static bool ExecuteScsiCommand(SafeFileHandle handle, byte[] cdb, bool dataIn, byte[] dataBuffer, int timeoutSeconds, out byte[] returnedData, bool trimResidual)
        {
            returnedData = null;

            var sense = new byte[32];

            // SG_IO receives raw pointers, so every managed buffer must stay pinned for the complete ioctl.
            var cdbHandle   = GCHandle.Alloc(cdb       , GCHandleType.Pinned);
            var senseHandle = GCHandle.Alloc(sense     , GCHandleType.Pinned);
            var dataHandle  = GCHandle.Alloc(dataBuffer, GCHandleType.Pinned);

            var hdrPtr = IntPtr.Zero;

            try
            {
                var hdr = new SG_IO_HDR();

                hdr.interface_id = (int)'S';

                if (dataBuffer.Length == 0)
                {
                    hdr.dxfer_direction = LinuxNative.SG_DXFER_NONE;
                }
                else if (dataIn)
                {
                    hdr.dxfer_direction = LinuxNative.SG_DXFER_FROM_DEV;
                }
                else
                {
                    hdr.dxfer_direction = LinuxNative.SG_DXFER_TO_DEV;
                }

                hdr.cmd_len   = (byte)cdb.Length;
                hdr.mx_sb_len = (byte)sense.Length;
                hdr.dxfer_len = (uint)dataBuffer.Length;
                hdr.dxferp    = dataBuffer.Length == 0 ? IntPtr.Zero : dataHandle.AddrOfPinnedObject();
                hdr.cmdp      = cdbHandle.AddrOfPinnedObject();
                hdr.sbp       = senseHandle.AddrOfPinnedObject();
                hdr.timeout   = (uint)Math.Max(1, timeoutSeconds) * 1000;

                hdrPtr = Marshal.AllocHGlobal(Marshal.SizeOf<SG_IO_HDR>());

                Marshal.StructureToPtr(hdr, hdrPtr, false);

                if (LibC.ioctl(handle, (UIntPtr)LinuxNative.SG_IO, hdrPtr) != 0)
                {
                    return false;
                }

                var result = Marshal.PtrToStructure<SG_IO_HDR>(hdrPtr);

                if (result.status != 0 || result.host_status != 0 || result.driver_status != 0)
                {
                    return false;
                }

                if (trimResidual && (result.resid < 0 || result.resid > dataBuffer.Length))
                {
                    return false;
                }

                if (trimResidual && result.resid > 0)
                {
                    Array.Resize(ref dataBuffer, dataBuffer.Length - result.resid);
                }

                returnedData = dataBuffer;

                return true;
            }
            finally
            {
                if (hdrPtr != IntPtr.Zero)
                {
                    Marshal.FreeHGlobal(hdrPtr);
                }

                if (dataHandle.IsAllocated)
                {
                    dataHandle.Free();
                }

                if (senseHandle.IsAllocated)
                {
                    senseHandle.Free();
                }

                if (cdbHandle.IsAllocated)
                {
                    cdbHandle.Free();
                }
            }
        }

        /// <summary>
        /// Attempts to handle storage query property.
        /// </summary>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="inBuffer">The in buffer used by the operation.</param>
        /// <param name="outBuffer">The out buffer used by the operation.</param>
        /// <param name="bytesReturned">When this method returns, contains the bytes returned result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryHandleStorageQueryProperty(SafeFileHandle handle, byte[] inBuffer, byte[] outBuffer, out int bytesReturned)
        {
            // Emulate the Windows storage-property query from Linux metadata and report the exact structure length written.
            bytesReturned = 0;

            if (inBuffer == null || outBuffer == null)
            {
                return false;
            }

            var queryHeaderSize = Marshal.SizeOf<STORAGE_PROPERTY_QUERY_NVME>();
            var protocolSize    = Marshal.SizeOf<STORAGE_PROTOCOL_SPECIFIC_DATA>();

            if (inBuffer.Length < queryHeaderSize + protocolSize || outBuffer.Length < queryHeaderSize + protocolSize)
            {
                return false;
            }

            var protocolBytes = new byte[protocolSize];

            Buffer.BlockCopy(inBuffer, queryHeaderSize, protocolBytes, 0, protocolSize);

            var protocol = MarshalExtensions.FromBytes<STORAGE_PROTOCOL_SPECIFIC_DATA>(protocolBytes);

            if (protocol.ProtocolType != 3)
            {
                return false;
            }

            byte[] data;

            if (protocol.DataType == NvmeDataTypeIdentify)
            {
                data = new byte[Math.Max(IdentifyBufferLength, (int)protocol.ProtocolDataLength)];

                if (!TryNvmeIdentify(handle, protocol.ProtocolDataRequestValue, protocol.ProtocolDataRequestSubValue, data))
                {
                    return false;
                }
            }
            else if (protocol.DataType == NvmeDataTypeLogPage && protocol.ProtocolDataRequestValue == NvmeLogPageSmartHealthInformation)
            {
                data = new byte[Math.Max(512, (int)protocol.ProtocolDataLength)];

                if (!TryNvmeGetLogPage(handle, protocol.ProtocolDataRequestValue, protocol.ProtocolDataRequestSubValue, data))
                {
                    return false;
                }
            }
            else
            {
                return false;
            }

            var copyLength = Math.Min((int)protocol.ProtocolDataLength, data.Length);
            var dataOffset = protocol.ProtocolDataOffset;

            if (dataOffset < (uint)protocolSize)
            {
                dataOffset = (uint)protocolSize;
            }

            int payloadOffset = queryHeaderSize + (int)dataOffset;

            if (payloadOffset < 0 || payloadOffset + copyLength > outBuffer.Length)
            {
                return false;
            }

            Buffer.BlockCopy(inBuffer, 0, outBuffer, 0, Math.Min(inBuffer.Length, outBuffer.Length));

            protocol.ProtocolDataOffset = dataOffset;
            protocol.ProtocolDataLength = (uint)copyLength;

            var responseProtocolBytes = MarshalExtensions.GetBytes(protocol);

            Buffer.BlockCopy(responseProtocolBytes, 0, outBuffer, queryHeaderSize, responseProtocolBytes.Length);
            Buffer.BlockCopy(data                 , 0, outBuffer, payloadOffset  , copyLength                  );

            bytesReturned = payloadOffset + copyLength;

            return true;
        }

        /// <summary>
        /// Attempts to NVMe identify.
        /// </summary>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="cns">The cns used by the operation.</param>
        /// <param name="namespaceID">The namespace ID used by the operation.</param>
        /// <param name="data">The raw data to process.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryNvmeIdentify(SafeFileHandle handle, uint cns, uint namespaceID, byte[] data)
        {
            uint nsid = cns == 0 ? NormalizeNvmeNamespaceID(namespaceID) : 0;

            return ExecuteNvmeAdminCommand(handle, NvmeAdminIdentify, nsid, cns, 0, data);
        }

        /// <summary>
        /// Attempts to NVMe get log page.
        /// </summary>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="logPage">The log page used by the operation.</param>
        /// <param name="namespaceID">The namespace ID used by the operation.</param>
        /// <param name="data">The raw data to process.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryNvmeGetLogPage(SafeFileHandle handle, uint logPage, uint namespaceID, byte[] data)
        {
            uint dwords = (uint)Math.Max(1, data.Length / 4) - 1;
            uint cdw10  = (logPage & 0xFF) | (dwords << 16);
            var  nsid   = NormalizeNvmeNamespaceID(namespaceID);

            return ExecuteNvmeAdminCommand(handle, NvmeAdminGetLogPage, nsid, cdw10, 0, data)
                || ExecuteNvmeAdminCommand(handle, NvmeAdminGetLogPage, 0xFFFFFFFF, cdw10, 0, data)
                || ExecuteNvmeAdminCommand(handle, NvmeAdminGetLogPage, 1, cdw10, 0, data);
        }

        /// <summary>
        /// Executes NVMe admin command.
        /// </summary>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="opcode">The opcode used by the operation.</param>
        /// <param name="namespaceID">The namespace ID used by the operation.</param>
        /// <param name="cdw10">The CDW10 used by the operation.</param>
        /// <param name="cdw11">The CDW11 used by the operation.</param>
        /// <param name="data">The raw data to process.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool ExecuteNvmeAdminCommand(SafeFileHandle handle, byte opcode, uint namespaceID, uint cdw10, uint cdw11, byte[] data)
        {
            // The kernel reads or writes the managed payload directly, so pin it for the complete IOCTL call.
            var dataHandle = GCHandle.Alloc(data, GCHandleType.Pinned);
            var commandPtr = IntPtr.Zero;

            try
            {
                var command = new LINUX_NVME_ADMIN_CMD();

                command.opcode     = opcode;
                command.nsid       = namespaceID;
                command.addr       = (ulong)dataHandle.AddrOfPinnedObject().ToInt64();
                command.data_len   = (uint)data.Length;
                command.cdw10      = cdw10;
                command.cdw11      = cdw11;
                command.timeout_ms = DefaultTimeoutMilliseconds;

                // Marshal the command separately because ioctl expects a pointer to the native layout.
                commandPtr = Marshal.AllocHGlobal(Marshal.SizeOf<LINUX_NVME_ADMIN_CMD>());

                Marshal.StructureToPtr(command, commandPtr, false);

                return LibC.ioctl(handle, (UIntPtr)LinuxNative.NVME_IOCTL_ADMIN_CMD, commandPtr) == 0;
            }
            finally
            {
                if (commandPtr != IntPtr.Zero)
                {
                    Marshal.FreeHGlobal(commandPtr);
                }

                if (dataHandle.IsAllocated)
                {
                    dataHandle.Free();
                }
            }
        }

        /// <summary>
        /// Attempts to IOCTL UInt64.
        /// </summary>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="request">The request used by the operation.</param>
        /// <param name="value">When this method returns, contains the value result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryIoctlUInt64(SafeFileHandle handle, uint request, out ulong value)
        {
            value = 0;

            var buffer = Marshal.AllocHGlobal(sizeof(ulong));

            try
            {
                Marshal.WriteInt64(buffer, 0);

                if (LibC.ioctl(handle, (UIntPtr)request, buffer) != 0)
                {
                    return false;
                }

                value = (ulong)Marshal.ReadInt64(buffer);

                return true;
            }
            finally
            {
                Marshal.FreeHGlobal(buffer);
            }
        }

        /// <summary>
        /// Attempts to IOCTL Int32.
        /// </summary>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="request">The request used by the operation.</param>
        /// <param name="value">When this method returns, contains the value result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryIoctlInt32(SafeFileHandle handle, uint request, out int value)
        {
            value = 0;

            var buffer = Marshal.AllocHGlobal(sizeof(int));

            try
            {
                Marshal.WriteInt32(buffer, 0);

                if (LibC.ioctl(handle, (UIntPtr)request, buffer) != 0)
                {
                    return false;
                }

                value = Marshal.ReadInt32(buffer);

                return true;
            }
            finally
            {
                Marshal.FreeHGlobal(buffer);
            }
        }

        /// <summary>
        /// Retrieves block name.
        /// </summary>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <returns>The requested block name.</returns>
        private static string GetBlockName(SafeFileHandle handle)
        {
            if (handle == null || handle.IsInvalid)
            {
                return string.Empty;
            }

            if (!HandlePaths.TryGetValue(handle, out var path))
            {
                path = ResolveFileDescriptorPath(handle);
            }

            return GetBlockNameFromPath(path);
        }

        /// <summary>
        /// Resolves file descriptor path.
        /// </summary>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <returns>The resolved file descriptor path value.</returns>
        private static string ResolveFileDescriptorPath(SafeFileHandle handle)
        {
            var fdPath = "/proc/self/fd/" + handle.DangerousGetHandle().ToInt64().ToString(CultureInfo.InvariantCulture);

            return LinuxPathUtilities.ResolveLink(fdPath);
        }

        #endregion
    }
}
