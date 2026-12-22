// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Extensions;
using BlackSharp.Core.Interop.Windows.Enums;
using BlackSharp.Core.Utilities;
using BlackSharp.Driver.Devices;
using BlackSharp.Driver.Models;
using BlackSharp.Hardware.Storage.Constants;
using BlackSharp.Hardware.Storage.Core.Windows;
using BlackSharp.Hardware.Storage.Devices;
using BlackSharp.Hardware.Storage.Interop;
using BlackSharp.Hardware.Storage.Models;
using Microsoft.Win32.SafeHandles;
using System.Collections.Concurrent;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;
using Kernel32 = BlackSharp.Core.Interop.Windows.Native.Kernel32;

namespace BlackSharp.Hardware.Storage.Core
{
    /// <summary>
    /// Provides the Windows storage I/O control implementation used by the hardware monitoring system.
    /// </summary>
    [ExcludeFromCodeCoverage]
    public sealed class WindowsStorageIoControl : IStorageIoControl, IStorageIoControlErrorSource
    {
        #region Constructor

        /// <summary>
        /// Creates Windows storage I/O access.
        /// </summary>
        public WindowsStorageIoControl()
            : this(null)
        {
        }

        /// <summary>
        /// Creates Windows storage I/O access with an optional SMART fallback.
        /// </summary>
        /// <param name="kernelSmartDriver">The driver used for kernel SMART requests. Null disables the fallback.</param>
        internal WindowsStorageIoControl(DriverDevice kernelSmartDriver)
        {
            KernelDriver = kernelSmartDriver;
        }

        #endregion

        #region Fields

        /// <summary>
        /// Prefixes cooldown entries for paths whose device identity is not known.
        /// </summary>
        private const string KeyPrefix = "PATH:";

        /// <summary>
        /// Prefixes cooldown entries associated with a verified device instance.
        /// </summary>
        private const string InstancePrefix = "INSTANCE:";

        /// <summary>
        /// Defines the maximum duration allowed for default open device timeout milliseconds.
        /// </summary>
        private const int DefaultOpenDeviceTimeoutMilliseconds = 5000;

        /// <summary>
        /// Defines the default maximum wait for one device control request.
        /// </summary>
        private const int DefaultIoControlTimeoutMilliseconds = 3000;

        /// <summary>
        /// Win32 error returned when a device I/O operation fails.
        /// </summary>
        internal const int ErrorIoDevice = 1117;

        /// <summary>
        /// Win32 error returned when an operation times out.
        /// </summary>
        private const int ErrorTimeout = 1460;

        /// <summary>
        /// Defines the maximum duration allowed for default open device timeout cooldown milliseconds.
        /// </summary>
        private const int DefaultOpenDeviceTimeoutCooldownMilliseconds = 300000;

        /// <summary>
        /// Defines how many distinct paths may remain in the timeout cooldown cache.
        /// </summary>
        private const int MaximumOpenDeviceTimeoutCount = 1024;

        /// <summary>
        /// Defines how often expired timeout entries are swept during normal access.
        /// </summary>
        private const int OpenDeviceTimeoutCleanupInterval = 64;

        /// <summary>
        /// Defines the maximum duration allowed for open device timeouts.
        /// </summary>
        private static readonly ConcurrentDictionary<string, DateTime> OpenDeviceTimeouts = new(StringComparer.OrdinalIgnoreCase);

        /// <summary>
        /// Associates overlapped handles with their timeout and cooldown state.
        /// </summary>
        private static readonly ConditionalWeakTable<SafeFileHandle, DeviceHandleState> DeviceHandles = new();

        /// <summary>
        /// Synchronizes access to state shared by concurrent operations.
        /// </summary>
        private static readonly object OpenDeviceWorkerSyncRoot = new();

        /// <summary>
        /// Stores the timeout cache operation count, used to schedule inexpensive periodic cleanup.
        /// </summary>
        private static int _openDeviceTimeoutOperationCount;

        /// <summary>
        /// Stores the shared open device worker state used across component instances.
        /// </summary>
        private static OpenDeviceWorker _openDeviceWorker;

        /// <summary>
        /// Stores the shared open device worker sequence state used across component instances.
        /// </summary>
        private static int _openDeviceWorkerSequence;

        /// <summary>
        /// Maps verified device paths to cooldown identities for this I/O session.
        /// </summary>
        private readonly ConcurrentDictionary<string, string> _deviceKeysByPath = new(StringComparer.OrdinalIgnoreCase);

        /// <summary>
        /// Maps detected physical disk numbers to verified cooldown identities.
        /// </summary>
        private readonly ConcurrentDictionary<uint, string> _deviceKeysByNumber = new();

        #endregion

        #region Properties

        /// <summary>
        /// Gets or sets the open device timeout milliseconds.
        /// </summary>
        public static int OpenDeviceTimeoutMilliseconds { get; set; } = DefaultOpenDeviceTimeoutMilliseconds;

        /// <summary>
        /// Gets or sets the device control timeout in milliseconds; zero or less waits indefinitely.
        /// </summary>
        public static int IoControlTimeoutMilliseconds { get; set; } = DefaultIoControlTimeoutMilliseconds;

        /// <summary>
        /// Gets or sets the open device timeout cooldown milliseconds.
        /// </summary>
        public static int OpenDeviceTimeoutCooldownMilliseconds { get; set; } = DefaultOpenDeviceTimeoutCooldownMilliseconds;

        /// <summary>
        /// Gets or sets the last I/O control code.
        /// </summary>
        public uint LastIoControlCode { get; private set; }

        /// <summary>
        /// Gets or sets the last I/O control error.
        /// </summary>
        public int LastIoControlError { get; private set; }

        /// <summary>
        /// Gets or sets the last I/O control succeeded.
        /// </summary>
        public bool LastIoControlSucceeded { get; private set; }

        /// <summary>
        /// Gets whether the latest device open timed out or was skipped during its cooldown.
        /// </summary>
        public bool LastOpenDeviceTimedOut { get; private set; }

        /// <summary>
        /// Gets the last I/O control was severe device error.
        /// </summary>
        public bool LastIoControlWasSevereDeviceError
        {
            get { return !LastIoControlSucceeded && IsSevereDeviceIoError(LastIoControlError); }
        }

        /// <summary>
        /// Gets the driver used for kernel SMART requests.
        /// </summary>
        internal DriverDevice KernelDriver { get; }

        /// <summary>
        /// Gets whether the latest device open succeeded.
        /// </summary>
        internal bool LastOpenDeviceSucceeded { get; private set; }

        #endregion

        #region Public

        /// <inheritdoc/>
        /// <remarks>Handles opened through this method use overlapped device control requests.</remarks>
        public SafeFileHandle OpenDevice(string path, DesiredAccess desiredAccess, FileShareMode shareMode, FileCreationDisposition creationDisposition, FileFlagsAndAttributes flagsAndAttributes)
        {
            return OpenDeviceInternal(path, desiredAccess, shareMode, creationDisposition, flagsAndAttributes | FileFlagsAndAttributes.Overlapped, true);
        }

        /// <inheritdoc/>
        /// <remarks>A timeout cancels the request. Native resources remain valid until it completes.</remarks>
        public bool SendRawIoControl(SafeFileHandle handle, uint ioControlCode, byte[] inBuffer, byte[] outBuffer, out int bytesReturned)
        {
            if (StorageProbeIoScope.ShouldStop(this))
            {
                bytesReturned = 0;

                return false;
            }

            bool success;
            int lastError;

            if (handle != null && DeviceHandles.TryGetValue(handle, out DeviceHandleState state))
            {
                if (state.TimedOut || !OverlappedIoControlRequest.TryReserve())
                {
                    bytesReturned = 0;
                    success = false;
                    lastError = ErrorTimeout;
                }
                else
                {
                    var request = new OverlappedIoControlRequest(handle, inBuffer, outBuffer);

                    success = request.Execute(
                        ioControlCode,
                        inBuffer,
                        outBuffer,
                        IoControlTimeoutMilliseconds,
                        out bytesReturned,
                        out lastError);

                    if (lastError == ErrorTimeout)
                    {
                        state.TimedOut = true;
                        RememberOpenDeviceTimeout(state.CooldownKey);
                    }
                }
            }
            else
            {
                // Capture the Win32 error before any managed work can replace the thread-local value.
                success = Kernel32.DeviceIoControl(
                    handle,
                    ioControlCode,
                    inBuffer,
                    inBuffer != null ? inBuffer.Length : 0,
                    outBuffer,
                    outBuffer != null ? outBuffer.Length : 0,
                    out bytesReturned,
                    IntPtr.Zero);

                lastError = success ? 0 : Marshal.GetLastWin32Error();
            }

            LastIoControlCode      = ioControlCode;
            LastIoControlSucceeded = success;
            LastIoControlError     = success ? 0 : lastError;

            if (!success)
            {
                StorageProbeIoScope.RecordFailure(this, lastError, ioControlCode);
            }

            return success;
        }

        /// <inheritdoc/>
        public bool TryGetStorageDeviceDescriptor(SafeFileHandle handle, out StorageDeviceDescriptorInfo descriptor)
        {
            descriptor = new StorageDeviceDescriptorInfo();

            var query = STORAGE_PROPERTY_QUERY.CreateDefault();

            query.PropertyID = 0;
            query.QueryType  = 0;

            var inBuffer = MarshalExtensions.GetBytes(query);

            var outBuffer = new byte[1024];
            int bytesReturned;

            if (!SendRawIoControl(handle, IoControlCodes.IOCTL_STORAGE_QUERY_PROPERTY, inBuffer, outBuffer, out bytesReturned))
            {
                return false;
            }

            if (bytesReturned < Marshal.SizeOf<STORAGE_DEVICE_DESCRIPTOR>())
            {
                return false;
            }

            var nativeDescriptor = MarshalExtensions.FromBytes<STORAGE_DEVICE_DESCRIPTOR>(outBuffer);

            // Read descriptor strings at the byte offsets stored in the native header.
            descriptor.RemovableMedia  = nativeDescriptor.RemovableMedia != 0;
            descriptor.BusType         = (StorageBusType)nativeDescriptor.BusType;
            descriptor.VendorID        = ReadAnsiString(outBuffer, (int)nativeDescriptor.VendorIDOffset       );
            descriptor.ProductID       = ReadAnsiString(outBuffer, (int)nativeDescriptor.ProductIDOffset      );
            descriptor.ProductRevision = ReadAnsiString(outBuffer, (int)nativeDescriptor.ProductRevisionOffset);
            descriptor.SerialNumber    = ReadAnsiString(outBuffer, (int)nativeDescriptor.SerialNumberOffset   );

            return true;
        }

        /// <inheritdoc/>
        public bool TryGetStorageAdapterDescriptor(SafeFileHandle handle, out StorageAdapterDescriptorInfo descriptor)
        {
            descriptor = new StorageAdapterDescriptorInfo();

            var query = STORAGE_PROPERTY_QUERY.CreateDefault();

            query.PropertyID = 1;
            query.QueryType  = 0;

            var inBuffer = MarshalExtensions.GetBytes(query);

            var outBuffer = new byte[256];

            if (!SendRawIoControl(handle, IoControlCodes.IOCTL_STORAGE_QUERY_PROPERTY, inBuffer, outBuffer, out var bytesReturned))
            {
                return false;
            }

            if (bytesReturned < Marshal.SizeOf<STORAGE_ADAPTER_DESCRIPTOR>())
            {
                return false;
            }

            var nativeDescriptor = MarshalExtensions.FromBytes<STORAGE_ADAPTER_DESCRIPTOR>(outBuffer);

            // Keep transfer and alignment limits with the bus type because protocol probes use them to choose safe
            // request sizes for this adapter.
            descriptor.BusType               = (StorageBusType)nativeDescriptor.BusType;
            descriptor.MaximumTransferLength = nativeDescriptor.MaximumTransferLength;
            descriptor.MaximumPhysicalPages  = nativeDescriptor.MaximumPhysicalPages;
            descriptor.AlignmentMask         = nativeDescriptor.AlignmentMask;

            return true;
        }

        /// <inheritdoc/>
        public bool TryGetDriveLayout(SafeFileHandle handle, out byte[] rawLayout)
        {
            // The layout has a variable number of partition entries. Start with a 4-KiB buffer and return only
            // the bytes initialized by the kernel so parsers cannot mistake zero padding for extra entries.
            rawLayout = new byte[BufferSizeConstants.Size4K];

            if (!SendRawIoControl(handle, IoControlCodes.IOCTL_DISK_GET_DRIVE_LAYOUT_EX, null, rawLayout, out var bytesReturned))
            {
                rawLayout = null;

                return false;
            }

            if (bytesReturned <= 0 || bytesReturned > rawLayout.Length)
            {
                rawLayout = null;

                return false;
            }

            if (bytesReturned != rawLayout.Length)
            {
                var trimmed = new byte[bytesReturned];

                Buffer.BlockCopy(rawLayout, 0, trimmed, 0, bytesReturned);

                rawLayout = trimmed;
            }

            return true;
        }

        /// <inheritdoc/>
        public bool TryGetScsiAddress(SafeFileHandle handle, out ScsiAddressInfo scsiAddress)
        {
            scsiAddress = new ScsiAddressInfo();

            var outBuffer = new byte[Marshal.SizeOf<SCSI_ADDRESS>()];

            if (!SendRawIoControl(handle, IoControlCodes.IOCTL_SCSI_GET_ADDRESS, null, outBuffer, out var bytesReturned))
            {
                return false;
            }

            if (bytesReturned < Marshal.SizeOf<SCSI_ADDRESS>())
            {
                return false;
            }

            var nativeAddress = MarshalExtensions.FromBytes<SCSI_ADDRESS>(outBuffer);

            scsiAddress.Length     = nativeAddress.Length;
            scsiAddress.PortNumber = nativeAddress.PortNumber;
            scsiAddress.PathID     = nativeAddress.PathID;
            scsiAddress.TargetID   = nativeAddress.TargetID;
            scsiAddress.Lun        = nativeAddress.Lun;

            return true;
        }

        /// <inheritdoc/>
        public bool TryGetStorageDeviceNumber(SafeFileHandle handle, out StorageDeviceNumberInfo info)
        {
            info = new StorageDeviceNumberInfo();

            var outBuffer = new byte[Marshal.SizeOf<STORAGE_DEVICE_NUMBER>()];

            if (!SendRawIoControl(handle, IoControlCodes.IOCTL_STORAGE_GET_DEVICE_NUMBER, null, outBuffer, out var bytesReturned))
            {
                return false;
            }

            if (bytesReturned < Marshal.SizeOf<STORAGE_DEVICE_NUMBER>())
            {
                return false;
            }

            var nativeInfo = MarshalExtensions.FromBytes<STORAGE_DEVICE_NUMBER>(outBuffer);

            info.DeviceType      = nativeInfo.DeviceType;
            info.DeviceNumber    = nativeInfo.DeviceNumber;
            info.PartitionNumber = nativeInfo.PartitionNumber;

            return true;
        }

        /// <inheritdoc/>
        public bool TryGetDriveGeometryEx(SafeFileHandle handle, out DiskGeometryInfo info)
        {
            info = new DiskGeometryInfo();

            var outBuffer = new byte[Marshal.SizeOf<DISK_GEOMETRY_EX>()];

            if (!SendRawIoControl(handle, IoControlCodes.IOCTL_DISK_GET_DRIVE_GEOMETRY_EX, null, outBuffer, out var bytesReturned))
            {
                return false;
            }

            if (bytesReturned < Marshal.SizeOf<DISK_GEOMETRY_EX>())
            {
                return false;
            }

            var nativeGeometry = MarshalExtensions.FromBytes<DISK_GEOMETRY_EX>(outBuffer);

            info.Cylinders         = nativeGeometry.Geometry.Cylinders;
            info.MediaType         = nativeGeometry.Geometry.MediaType;
            info.TracksPerCylinder = nativeGeometry.Geometry.TracksPerCylinder;
            info.SectorsPerTrack   = nativeGeometry.Geometry.SectorsPerTrack;
            info.BytesPerSector    = nativeGeometry.Geometry.BytesPerSector;
            info.DiskSize          = (ulong)nativeGeometry.DiskSize;

            return true;
        }

        /// <inheritdoc/>
        public bool TryGetPredictFailure(SafeFileHandle handle, out PredictFailureInfo info)
        {
            info = new PredictFailureInfo();

            var outBuffer = new byte[Marshal.SizeOf<STORAGE_PREDICT_FAILURE>()];

            if (!SendRawIoControl(handle, IoControlCodes.IOCTL_STORAGE_PREDICT_FAILURE, null, outBuffer, out var bytesReturned))
            {
                return false;
            }

            if (bytesReturned < Marshal.SizeOf<STORAGE_PREDICT_FAILURE>())
            {
                return false;
            }

            var nativeInfo = MarshalExtensions.FromBytes<STORAGE_PREDICT_FAILURE>(outBuffer);

            info.PredictsFailure    = nativeInfo.PredictFailure != 0;
            info.VendorSpecificData = nativeInfo.VendorSpecific ?? Array.Empty<byte>();

            return true;
        }

        /// <inheritdoc/>
        public bool TryGetSffDiskDeviceProtocol(SafeFileHandle handle, out StorageProtocolType protocolType)
        {
            // A successful query with an unfamiliar GUID is different from an IOCTL failure: the caller can retain the
            // device and simply leave its SD/MMC subtype unknown.
            protocolType = StorageProtocolType.Unknown;

            var queryResult = new SFFDISK_QUERY_DEVICE_PROTOCOL_DATA();

            queryResult.Size = (ushort)Marshal.SizeOf<SFFDISK_QUERY_DEVICE_PROTOCOL_DATA>();

            var outBuffer = MarshalExtensions.GetBytes(queryResult);

            if (!SendRawIoControl(handle, IoControlCodes.IOCTL_SFFDISK_QUERY_DEVICE_PROTOCOL, null, outBuffer, out var bytesReturned))
            {
                return false;
            }

            if (bytesReturned < Marshal.SizeOf<SFFDISK_QUERY_DEVICE_PROTOCOL_DATA>())
            {
                return false;
            }

            var nativeInfo = MarshalExtensions.FromBytes<SFFDISK_QUERY_DEVICE_PROTOCOL_DATA>(outBuffer);

            // Windows exposes both SD and MMC through the SFF disk class; the protocol GUID is the authoritative subtype.
            if (nativeInfo.ProtocolGuid == SffDiskProtocolGuids.SecureDigital)
            {
                protocolType = StorageProtocolType.SecureDigital;
            }
            else if (nativeInfo.ProtocolGuid == SffDiskProtocolGuids.MultiMediaCard)
            {
                protocolType = StorageProtocolType.MultiMediaCard;
            }
            else
            {
                protocolType = StorageProtocolType.Unknown;
            }

            return true;
        }

        /// <inheritdoc/>
        public bool TryGetSmartVersion(SafeFileHandle handle, out SmartVersionInfo info)
        {
            info = new SmartVersionInfo();

            var outBuffer = new byte[Marshal.SizeOf<GETVERSIONINPARAMS>()];
            int bytesReturned;

            if (!SendRawIoControl(handle, IoControlCodes.IOCTL_SMART_GET_VERSION, null, outBuffer, out bytesReturned))
            {
                return false;
            }

            if (bytesReturned < Marshal.SizeOf<GETVERSIONINPARAMS>())
            {
                return false;
            }

            var nativeInfo = MarshalExtensions.FromBytes<GETVERSIONINPARAMS>(outBuffer);

            info.Version        = nativeInfo.bVersion;
            info.Revision       = nativeInfo.bRevision;
            info.Reserved       = nativeInfo.bReserved;
            info.IdeDeviceMap   = nativeInfo.bIDEDeviceMap;
            info.Capabilities   = nativeInfo.fCapabilities;
            info.ReservedValues = nativeInfo.dwReserved ?? Array.Empty<uint>();

            return true;
        }

        /// <inheritdoc/>
        public bool TryScsiPassThrough(SafeFileHandle handle, byte[] requestBuffer, byte[] responseBuffer, out int bytesReturned)
        {
            return SendRawIoControl(handle, IoControlCodes.IOCTL_SCSI_PASS_THROUGH, requestBuffer, responseBuffer, out bytesReturned);
        }

        /// <inheritdoc/>
        public bool TryScsiMiniport(SafeFileHandle handle, byte[] requestBuffer, byte[] responseBuffer, out int bytesReturned)
        {
            return SendRawIoControl(handle, IoControlCodes.IOCTL_SCSI_MINIPORT, requestBuffer, responseBuffer, out bytesReturned);
        }

        /// <inheritdoc/>
        public bool TryAtaPassThrough(SafeFileHandle handle, byte[] requestBuffer, byte[] responseBuffer, out int bytesReturned)
        {
            return SendRawIoControl(handle, IoControlCodes.IOCTL_ATA_PASS_THROUGH, requestBuffer, responseBuffer, out bytesReturned);
        }

        /// <inheritdoc/>
        public bool TryIdePassThrough(SafeFileHandle handle, byte[] requestBuffer, byte[] responseBuffer, out int bytesReturned)
        {
            return SendRawIoControl(handle, IoControlCodes.IOCTL_IDE_PASS_THROUGH, requestBuffer, responseBuffer, out bytesReturned);
        }

        /// <inheritdoc/>
        public bool TrySmartReceiveDriveData(SafeFileHandle handle, byte[] requestBuffer, byte[] responseBuffer, out int bytesReturned)
        {
            return SendRawIoControl(handle, IoControlCodes.DFP_RECEIVE_DRIVE_DATA, requestBuffer, responseBuffer, out bytesReturned);
        }

        /// <inheritdoc/>
        public bool TrySmartSendDriveCommand(SafeFileHandle handle, byte[] requestBuffer, byte[] responseBuffer, out int bytesReturned)
        {
            return SendRawIoControl(handle, IoControlCodes.DFP_SEND_DRIVE_COMMAND, requestBuffer, responseBuffer, out bytesReturned);
        }

        /// <inheritdoc/>
        public bool TryIntelNvmePassThrough(SafeFileHandle handle, byte[] requestBuffer, byte[] responseBuffer, out int bytesReturned)
        {
            return SendRawIoControl(handle, IoControlCodes.IOCTL_INTEL_NVME_PASS_THROUGH, requestBuffer, responseBuffer, out bytesReturned);
        }

        /// <summary>
        /// Determines whether severe device I/O error.
        /// </summary>
        /// <param name="error">The error used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        public static bool IsSevereDeviceIoError(int error)
        {
            return error == 55    //ERROR_DEV_NOT_EXIST
                || error == ErrorIoDevice
                || error == 1167  //ERROR_DEVICE_NOT_CONNECTED
                || error == ErrorTimeout;
        }

        #endregion

        #region Internal

        /// <summary>
        /// Reads an ATA SMART page through the configured kernel backend.
        /// </summary>
        /// <param name="diskNumber">The Windows physical disk number.</param>
        /// <param name="feature">The ATA SMART subcommand.</param>
        /// <param name="data">Receives the page data on success.</param>
        /// <returns>Whether the page was read.</returns>
        internal bool TryReadKernelSmartPage(uint diskNumber, byte feature, out byte[] data)
        {
            data = null;

            if (KernelDriver == null || StorageProbeIoScope.ShouldStop(this))
            {
                return false;
            }

            if (KernelDriver.TryReadStorageSmartPage(diskNumber, feature, out data, out var failure))
            {
                return true;
            }

            RecordKernelSmartFailure(failure);

            return false;
        }

        /// <summary>
        /// Reports a native kernel SMART transport failure to the active probe.
        /// </summary>
        /// <param name="failure">The failure reported by the kernel backend.</param>
        internal void RecordKernelSmartFailure(DriverIoctlFailure? failure)
        {
            if (failure.HasValue
             && !failure.Value.IsInvalidResponse
             && !failure.Value.IsAccessMutexTimeout
             && string.Equals(failure.Value.NativeErrorDomain, "Win32", StringComparison.Ordinal))
            {
                StorageProbeIoScope.RecordFailure(this, failure.Value.NativeErrorCode, failure.Value.ControlCode);
            }
        }

        /// <summary>
        /// Associates verified paths and the physical disk number with one device cooldown identity.
        /// </summary>
        /// <param name="device">The disk whose aliases are registered.</param>
        internal void RegisterDeviceAliases(StorageDevice device)
        {
            if (device == null)
            {
                return;
            }

            string identity = GetDeviceIdentity(device);
            if (identity == KeyPrefix)
            {
                return;
            }

            RegisterAlias(device.DevicePath         , identity);
            RegisterAlias(device.AlternateDevicePath, identity);

            if (device.StorageDeviceNumber.HasValue)
            {
                uint number = device.StorageDeviceNumber.Value;

                _deviceKeysByNumber[number] = identity;

                RegisterAlias($@"\\.\PhysicalDrive{number.ToString(CultureInfo.InvariantCulture)}", identity);
            }
        }

        /// <summary>
        /// Associates a volume path with a disk only when all its extents belong to that disk.
        /// </summary>
        /// <param name="path">The volume path.</param>
        /// <param name="extents">The complete validated disk extents.</param>
        internal void RegisterVolumeAlias(string path, IReadOnlyList<DISK_EXTENT_RAW> extents)
        {
            if (extents == null || extents.Count == 0)
            {
                return;
            }

            uint number = extents[0].DiskNumber;
            if (extents.Any(extent => extent.DiskNumber != number)
             || !_deviceKeysByNumber.TryGetValue(number, out string identity))
            {
                return;
            }

            RegisterAlias(path, identity);
        }

        /// <summary>
        /// Clears stale cooldowns after a verified device addition, removal, or renumbering.
        /// </summary>
        /// <param name="changedDevices">The devices whose topology changed.</param>
        internal static void ClearTimeoutCooldownForTopologyChange(IEnumerable<StorageDevice> changedDevices)
        {
            foreach (var device in changedDevices)
            {
                string identity = GetDeviceIdentity(device);

                if (identity != KeyPrefix)
                {
                    OpenDeviceTimeouts.TryRemove(identity, out _);
                }

                ClearPathTimeout(device.DevicePath);
                ClearPathTimeout(device.AlternateDevicePath);

                if (device.StorageDeviceNumber.HasValue)
                {
                    ClearPathTimeout($@"\\.\PhysicalDrive{device.StorageDeviceNumber.Value.ToString(CultureInfo.InvariantCulture)}");
                }

                if (device.Partitions != null)
                {
                    foreach (var partition in device.Partitions)
                    {
                        if (partition.DriveLetter.HasValue)
                        {
                            ClearPathTimeout($@"\\.\{partition.DriveLetter.Value}:");
                        }
                    }
                }
            }
        }

        /// <summary>
        /// Resolves a known device identity or uses a path-specific cooldown key.
        /// </summary>
        /// <param name="path">The device or volume path.</param>
        /// <returns>The key used for timeout cooldowns.</returns>
        internal string GetCooldownKey(string path)
        {
            string normalized = StringUtilities.TrimNullPadding(path);

            if (string.IsNullOrWhiteSpace(normalized))
            {
                return KeyPrefix;
            }

            return _deviceKeysByPath.TryGetValue(normalized, out string identity)
                 ? identity
                 : KeyPrefix + normalized;
        }

        /// <summary>
        /// Opens a synchronous handle for callers that use synchronous file reads.
        /// </summary>
        /// <param name="path">The device path.</param>
        /// <param name="desiredAccess">The requested access.</param>
        /// <param name="shareMode">The requested sharing mode.</param>
        /// <param name="creationDisposition">The handle creation mode.</param>
        /// <param name="flagsAndAttributes">Additional handle flags.</param>
        /// <returns>The opened handle, or an invalid handle on failure.</returns>
        internal SafeFileHandle OpenDeviceSynchronous(string path, DesiredAccess desiredAccess,
            FileShareMode shareMode, FileCreationDisposition creationDisposition,
            FileFlagsAndAttributes flagsAndAttributes)
        {
            return OpenDeviceInternal(path, desiredAccess, shareMode, creationDisposition, flagsAndAttributes, false);
        }

        /// <summary>
        /// Opens a Windows device and captures the error code from a failed open.
        /// </summary>
        /// <param name="path">The platform path identifying the target resource.</param>
        /// <param name="desiredAccess">The desired access used by the operation.</param>
        /// <param name="shareMode">The share mode used by the operation.</param>
        /// <param name="creationDisposition">The creation disposition used by the operation.</param>
        /// <param name="flagsAndAttributes">The flags and attributes used by the operation.</param>
        /// <param name="error">Receives the Win32 error on failure, or zero on success.</param>
        /// <returns>The handle returned by Windows.</returns>
        internal static SafeFileHandle OpenDeviceCore(string path, DesiredAccess desiredAccess, FileShareMode shareMode, FileCreationDisposition creationDisposition, FileFlagsAndAttributes flagsAndAttributes, out int error)
        {
            var handle = Kernel32.CreateFileS(
                path,
                desiredAccess,
                shareMode,
                IntPtr.Zero,
                creationDisposition,
                flagsAndAttributes,
                IntPtr.Zero);

            var lastError = Marshal.GetLastWin32Error();
            error = handle == null || handle.IsInvalid ? lastError : 0;

            return handle;
        }

        /// <summary>
        /// Reads ansi string from the underlying device or platform.
        /// </summary>
        /// <param name="buffer">The buffer that receives or supplies the operation data.</param>
        /// <param name="offset">The zero-based byte offset at which processing begins.</param>
        /// <returns>The ansi string value read from the underlying device or platform.</returns>
        internal static string ReadAnsiString(byte[] buffer, int offset)
        {
            if (offset <= 0 || offset >= buffer.Length)
            {
                return string.Empty;
            }

            int end = offset;

            while (end < buffer.Length && buffer[end] != 0)
            {
                ++end;
            }

            return StringUtilities.TrimNullPadding(Encoding.ASCII.GetString(buffer, offset, end - offset));
        }

        #endregion

        #region Private

        /// <summary>
        /// Applies the open timeout and tracks handles eligible for overlapped I/O.
        /// </summary>
        /// <param name="path">The device path.</param>
        /// <param name="desiredAccess">The requested access.</param>
        /// <param name="shareMode">The requested sharing mode.</param>
        /// <param name="creationDisposition">The handle creation mode.</param>
        /// <param name="flagsAndAttributes">Additional handle flags.</param>
        /// <param name="overlapped">Whether the handle uses overlapped device control requests.</param>
        /// <returns>The opened handle, or an invalid handle on failure.</returns>
        private SafeFileHandle OpenDeviceInternal(string path, DesiredAccess desiredAccess,
            FileShareMode shareMode, FileCreationDisposition creationDisposition,
            FileFlagsAndAttributes flagsAndAttributes, bool overlapped)
        {
            if (StorageProbeIoScope.ShouldStop(this))
            {
                return CreateInvalidFileHandle();
            }

            LastIoControlCode       = 0;
            LastIoControlError      = 0;
            LastIoControlSucceeded  = true;
            LastOpenDeviceTimedOut  = false;
            LastOpenDeviceSucceeded = false;

            string cooldownKey = GetCooldownKey(path);

            if (IsOpenDeviceInTimeoutCooldown(cooldownKey))
            {
                LastOpenDeviceTimedOut = true;
                StorageProbeIoScope.RecordFailure(this, ErrorTimeout, 0);

                return CreateInvalidFileHandle();
            }

            SafeFileHandle handle;
            int openError;

            if (OpenDeviceTimeoutMilliseconds <= 0)
            {
                handle = OpenDeviceCore(path, desiredAccess, shareMode, creationDisposition, flagsAndAttributes, out openError);
            }
            else
            {
                handle = OpenDeviceWithTimeout(
                    path,
                    desiredAccess,
                    shareMode,
                    creationDisposition,
                    flagsAndAttributes,
                    OpenDeviceTimeoutMilliseconds,
                    cooldownKey,
                    out bool timedOut,
                    out openError);

                LastOpenDeviceTimedOut = timedOut;

                if (timedOut)
                {
                    openError = ErrorTimeout;
                }
            }

            StorageProbeIoScope.RecordFailure(this, openError, 0);

            if (overlapped && handle != null && !handle.IsInvalid)
            {
                DeviceHandles.Add(handle, new DeviceHandleState(cooldownKey));
            }

            LastOpenDeviceSucceeded = handle != null && !handle.IsInvalid;

            return handle;
        }

        /// <summary>
        /// Opens device with timeout.
        /// </summary>
        /// <param name="path">The platform path identifying the target resource.</param>
        /// <param name="desiredAccess">The desired access used by the operation.</param>
        /// <param name="shareMode">The share mode used by the operation.</param>
        /// <param name="creationDisposition">The creation disposition used by the operation.</param>
        /// <param name="flagsAndAttributes">The flags and attributes used by the operation.</param>
        /// <param name="timeoutMilliseconds">The timeout milliseconds used by the operation.</param>
        /// <param name="cooldownKey">The key to cool down after a timeout.</param>
        /// <param name="timedOut">Whether the open timed out or could not be queued.</param>
        /// <param name="openError">Receives the Win32 error captured by the worker, or zero if none was returned.</param>
        /// <returns>The value produced by open device with timeout.</returns>
        private static SafeFileHandle OpenDeviceWithTimeout(string path, DesiredAccess desiredAccess,
            FileShareMode shareMode, FileCreationDisposition creationDisposition,
            FileFlagsAndAttributes flagsAndAttributes, int timeoutMilliseconds,
            string cooldownKey, out bool timedOut, out int openError)
        {
            timedOut = false;
            openError = 0;

            var request = new OpenDeviceRequest(path, desiredAccess, shareMode, creationDisposition, flagsAndAttributes);

            // Isolate CreateFile on a reusable worker because some storage filter drivers can block device opens indefinitely.
            try
            {
                OpenDeviceWorker worker;

                lock (OpenDeviceWorkerSyncRoot)
                {
                    worker = GetOrCreateOpenDeviceWorker();

                    if (!worker.TryEnqueue(request))
                    {
                        worker.MarkAbandoned();

                        worker = CreateOpenDeviceWorker();

                        if (!worker.TryEnqueue(request))
                        {
                            timedOut = true;

                            RememberOpenDeviceTimeout(cooldownKey);

                            return CreateInvalidFileHandle();
                        }
                    }

                    if (!request.Wait(timeoutMilliseconds) && request.MarkTimedOut())
                    {
                        timedOut = true;

                        worker.MarkAbandoned();

                        if (ReferenceEquals(_openDeviceWorker, worker))
                        {
                            _openDeviceWorker = null;
                        }

                        RememberOpenDeviceTimeout(cooldownKey);

                        return CreateInvalidFileHandle();
                    }
                }

                if (request.Exception != null)
                {
                    throw request.Exception;
                }

                openError = request.ErrorCode;

                return request.Result ?? CreateInvalidFileHandle();
            }
            finally
            {
                request.Dispose();
            }
        }

        /// <summary>
        /// Retrieves or create open device worker.
        /// </summary>
        /// <returns>The requested or create open device worker.</returns>
        private static OpenDeviceWorker GetOrCreateOpenDeviceWorker()
        {
            if (_openDeviceWorker == null || !_openDeviceWorker.CanAcceptWork)
            {
                _openDeviceWorker = CreateOpenDeviceWorker();
            }

            return _openDeviceWorker;
        }

        /// <summary>
        /// Creates open device worker.
        /// </summary>
        /// <returns>A new open device worker instance.</returns>
        private static OpenDeviceWorker CreateOpenDeviceWorker()
        {
            var id = Interlocked.Increment(ref _openDeviceWorkerSequence);

            return new OpenDeviceWorker(id);
        }

        /// <summary>
        /// Associates one verified path with a device cooldown identity.
        /// </summary>
        /// <param name="path">The path to register.</param>
        /// <param name="identity">The device cooldown key.</param>
        private void RegisterAlias(string path, string identity)
        {
            var normalized = StringUtilities.TrimNullPadding(path);

            if (!string.IsNullOrWhiteSpace(normalized))
            {
                _deviceKeysByPath[normalized] = identity;
            }
        }

        /// <summary>
        /// Removes a path-specific cooldown after the path may have changed owners.
        /// </summary>
        /// <param name="path">The path whose cooldown is removed.</param>
        private static void ClearPathTimeout(string path)
        {
            var normalized = StringUtilities.TrimNullPadding(path);

            if (!string.IsNullOrWhiteSpace(normalized))
            {
                OpenDeviceTimeouts.TryRemove(KeyPrefix + normalized, out _);
            }
        }

        /// <summary>
        /// Selects a stable device instance identity or a known path.
        /// </summary>
        /// <param name="device">The detected disk.</param>
        /// <returns>The cooldown identity.</returns>
        private static string GetDeviceIdentity(StorageDevice device)
        {
            return !string.IsNullOrWhiteSpace(device?.DeviceInstanceID)
                 ? InstancePrefix + StringUtilities.TrimNullPadding(device.DeviceInstanceID)
                 : KeyPrefix + StringUtilities.TrimNullPadding(
                     StringUtilities.FirstNonEmpty(device?.DevicePath, device?.AlternateDevicePath));
        }

        /// <summary>
        /// Determines whether a device or path remains in timeout cooldown.
        /// </summary>
        /// <param name="key">The cooldown key.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool IsOpenDeviceInTimeoutCooldown(string key)
        {
            if (string.IsNullOrWhiteSpace(key) || key == KeyPrefix)
            {
                return false;
            }

            var nowUtc = DateTime.UtcNow;

            CleanupOpenDeviceTimeouts(nowUtc);

            if (!OpenDeviceTimeouts.TryGetValue(key, out var blockedUntilUtc))
            {
                return false;
            }

            if (nowUtc < blockedUntilUtc)
            {
                return true;
            }

            OpenDeviceTimeouts.TryRemove(key, out _);

            return false;
        }

        /// <summary>
        /// Starts or extends the timeout cooldown for a device or path.
        /// </summary>
        /// <param name="key">The cooldown key.</param>
        private static void RememberOpenDeviceTimeout(string key)
        {
            if (string.IsNullOrWhiteSpace(key) || key == KeyPrefix || OpenDeviceTimeoutCooldownMilliseconds <= 0)
            {
                return;
            }

            var nowUtc          = DateTime.UtcNow;
            var blockedUntilUtc = nowUtc.AddMilliseconds(OpenDeviceTimeoutCooldownMilliseconds);

            OpenDeviceTimeouts[key] = blockedUntilUtc;

            CleanupOpenDeviceTimeouts(nowUtc);
        }

        /// <summary>
        /// Cleans expired cooldown entries and reduces excess active entries by expiry time.
        /// </summary>
        /// <param name="nowUtc">The current UTC timestamp.</param>
        private static void CleanupOpenDeviceTimeouts(DateTime nowUtc)
        {
            var operation = Interlocked.Increment(ref _openDeviceTimeoutOperationCount);

            if (OpenDeviceTimeouts.Count <= MaximumOpenDeviceTimeoutCount
             && operation % OpenDeviceTimeoutCleanupInterval != 0)
            {
                return;
            }

            foreach (var entry in OpenDeviceTimeouts)
            {
                if (entry.Value <= nowUtc)
                {
                    OpenDeviceTimeouts.TryRemove(entry.Key, out _);
                }
            }

            var overflow = OpenDeviceTimeouts.Count - MaximumOpenDeviceTimeoutCount;

            if (overflow <= 0)
            {
                return;
            }

            // Cooldowns expiring soonest are the least valuable entries if the defensive limit is reached.
            var activeEntries = OpenDeviceTimeouts.ToArray();

            Array.Sort(activeEntries, static (left, right) => left.Value.CompareTo(right.Value));

            for (int i = 0; i < overflow && i < activeEntries.Length; i++)
            {
                OpenDeviceTimeouts.TryRemove(activeEntries[i].Key, out _);
            }
        }

        /// <summary>
        /// Creates invalid file handle.
        /// </summary>
        /// <returns>A new invalid file handle instance.</returns>
        private static SafeFileHandle CreateInvalidFileHandle()
        {
            return new SafeFileHandle(IntPtr.Zero, true);
        }

        #endregion

        #region Nested Types

        /// <summary>
        /// Tracks an overlapped handle and retires it after a timed-out request.
        /// </summary>
        private sealed class DeviceHandleState
        {
            #region Constructor

            /// <summary>
            /// Initializes timeout state for one opened device.
            /// </summary>
            /// <param name="cooldownKey">The device cooldown identity.</param>
            public DeviceHandleState(string cooldownKey)
            {
                CooldownKey = cooldownKey;
            }

            #endregion

            #region Fields

            private int _timedOut;

            #endregion

            #region Properties

            /// <summary>
            /// Gets the cooldown identity shared by known paths to this device.
            /// </summary>
            public string CooldownKey { get; }

            /// <summary>
            /// Gets or sets whether the handle must no longer be used for I/O.
            /// </summary>
            public bool TimedOut
            {
                get { return Volatile.Read(ref _timedOut) != 0; }
                set { Volatile.Write(ref _timedOut, value ? 1 : 0); }
            }

            #endregion
        }

        #endregion
    }
}
