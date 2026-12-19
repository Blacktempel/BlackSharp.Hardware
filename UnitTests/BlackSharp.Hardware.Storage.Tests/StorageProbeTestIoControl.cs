// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Interop.Windows.Enums;
using BlackSharp.Hardware.Storage.Core;
using BlackSharp.Hardware.Storage.Devices;
using BlackSharp.Hardware.Storage.Models;
using Microsoft.Win32.SafeHandles;

namespace BlackSharp.Hardware.Storage.Tests
{
    /// <summary>
    /// Represents the callback used to process storage I/O buffer.
    /// </summary>
    /// <param name="handle">The native handle used by the operation.</param>
    /// <param name="requestBuffer">The request buffer used by the operation.</param>
    /// <param name="responseBuffer">The response buffer used by the operation.</param>
    /// <param name="bytesReturned">When this method returns, contains the bytes returned result.</param>
    /// <returns>
    /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
    /// </returns>
    internal delegate bool StorageIoBufferHandler(
        SafeFileHandle handle,
        byte[] requestBuffer,
        byte[] responseBuffer,
        out int bytesReturned);

    /// <summary>
    /// Provides the storage probe test I/O control implementation used by the hardware monitoring system.
    /// </summary>
    internal sealed class StorageProbeTestIoControl : IStorageIoControl, IStorageIoControlErrorSource
    {
        #region Properties

        /// <summary>
        /// Gets or sets the open device succeeds.
        /// </summary>
        public bool OpenDeviceSucceeds { get; set; } = true;

        /// <summary>
        /// Gets or sets the open device handler.
        /// </summary>
        public Func<string, SafeFileHandle> OpenDeviceHandler { get; set; }

        /// <summary>
        /// Gets or sets the raw I/O control handler.
        /// </summary>
        public StorageIoBufferHandler RawIoControlHandler { get; set; }

        /// <summary>
        /// Gets the code of the most recent raw I/O control request.
        /// </summary>
        public uint LastRawIoControlCode { get; private set; }

        /// <summary>
        /// Gets or sets the error reported for the most recent I/O control call.
        /// </summary>
        public int LastIoControlError { get; set; }

        /// <summary>
        /// Gets or sets the SCSI pass through handler.
        /// </summary>
        public StorageIoBufferHandler ScsiPassThroughHandler { get; set; }

        /// <summary>
        /// Gets or sets the SCSI miniport handler.
        /// </summary>
        public StorageIoBufferHandler ScsiMiniportHandler { get; set; }

        /// <summary>
        /// Gets or sets the ATA pass through handler.
        /// </summary>
        public StorageIoBufferHandler AtaPassThroughHandler { get; set; }

        /// <summary>
        /// Gets or sets the ide pass through handler.
        /// </summary>
        public StorageIoBufferHandler IdePassThroughHandler { get; set; }

        /// <summary>
        /// Gets or sets the SMART receive drive data handler.
        /// </summary>
        public StorageIoBufferHandler SmartReceiveDriveDataHandler { get; set; }

        /// <summary>
        /// Gets or sets the SMART send drive command handler.
        /// </summary>
        public StorageIoBufferHandler SmartSendDriveCommandHandler { get; set; }

        /// <summary>
        /// Gets or sets the Intel NVMe pass through handler.
        /// </summary>
        public StorageIoBufferHandler IntelNvmePassThroughHandler { get; set; }

        /// <summary>
        /// Gets or sets the storage device descriptor succeeds.
        /// </summary>
        public bool StorageDeviceDescriptorSucceeds { get; set; }

        /// <summary>
        /// Gets or sets the storage device descriptor.
        /// </summary>
        public StorageDeviceDescriptorInfo StorageDeviceDescriptor { get; set; }

        /// <summary>
        /// Gets or sets the storage adapter descriptor succeeds.
        /// </summary>
        public bool StorageAdapterDescriptorSucceeds { get; set; }

        /// <summary>
        /// Gets or sets the storage adapter descriptor.
        /// </summary>
        public StorageAdapterDescriptorInfo StorageAdapterDescriptor { get; set; }

        /// <summary>
        /// Gets or sets the drive layout succeeds.
        /// </summary>
        public bool DriveLayoutSucceeds { get; set; }

        /// <summary>
        /// Gets or sets the drive layout associated with this instance.
        /// </summary>
        public byte[] DriveLayout { get; set; }

        /// <summary>
        /// Gets or sets the SCSI address succeeds.
        /// </summary>
        public bool ScsiAddressSucceeds { get; set; }

        /// <summary>
        /// Gets or sets the SCSI address.
        /// </summary>
        public ScsiAddressInfo ScsiAddress { get; set; }

        /// <summary>
        /// Gets or sets the storage device number succeeds.
        /// </summary>
        public bool StorageDeviceNumberSucceeds { get; set; }

        /// <summary>
        /// Gets or sets the storage device number.
        /// </summary>
        public StorageDeviceNumberInfo StorageDeviceNumber { get; set; }

        /// <summary>
        /// Gets or sets the drive geometry succeeds.
        /// </summary>
        public bool DriveGeometrySucceeds { get; set; }

        /// <summary>
        /// Gets or sets the drive geometry.
        /// </summary>
        public DiskGeometryInfo DriveGeometry { get; set; }

        /// <summary>
        /// Gets or sets the predict failure succeeds.
        /// </summary>
        public bool PredictFailureSucceeds { get; set; }

        /// <summary>
        /// Gets or sets the predict failure.
        /// </summary>
        public PredictFailureInfo PredictFailure { get; set; }

        /// <summary>
        /// Gets or sets the sff disk device protocol succeeds.
        /// </summary>
        public bool SffDiskDeviceProtocolSucceeds { get; set; }

        /// <summary>
        /// Gets or sets the sff disk device protocol.
        /// </summary>
        public StorageProtocolType SffDiskDeviceProtocol { get; set; }

        /// <summary>
        /// Gets or sets the SMART version succeeds.
        /// </summary>
        public bool SmartVersionSucceeds { get; set; }

        /// <summary>
        /// Gets or sets the SMART version.
        /// </summary>
        public SmartVersionInfo SmartVersion { get; set; }

        /// <summary>
        /// Gets or sets the open device call count.
        /// </summary>
        public int OpenDeviceCallCount { get; private set; }

        /// <summary>
        /// Gets or sets the SCSI pass through call count.
        /// </summary>
        public int ScsiPassThroughCallCount { get; private set; }

        /// <summary>
        /// Gets or sets the SCSI miniport call count.
        /// </summary>
        public int ScsiMiniportCallCount { get; private set; }

        /// <summary>
        /// Gets or sets the ATA pass through call count.
        /// </summary>
        public int AtaPassThroughCallCount { get; private set; }

        /// <summary>
        /// Gets or sets the ide pass through call count.
        /// </summary>
        public int IdePassThroughCallCount { get; private set; }

        /// <summary>
        /// Gets or sets the SMART receive drive data call count.
        /// </summary>
        public int SmartReceiveDriveDataCallCount { get; private set; }

        /// <summary>
        /// Gets or sets the SMART send drive command call count.
        /// </summary>
        public int SmartSendDriveCommandCallCount { get; private set; }

        /// <summary>
        /// Gets or sets the Intel NVMe pass through call count.
        /// </summary>
        public int IntelNvmePassThroughCallCount { get; private set; }

        /// <summary>
        /// Gets or sets the last opened path.
        /// </summary>
        public string LastOpenedPath { get; private set; }

        #endregion

        #region Public

        /// <summary>
        /// Verifies that copy request and succeed.
        /// </summary>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="requestBuffer">The request buffer used by the operation.</param>
        /// <param name="responseBuffer">The response buffer used by the operation.</param>
        /// <param name="bytesReturned">When this method returns, contains the bytes returned result.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        public static bool CopyRequestAndSucceed(
            SafeFileHandle handle,
            byte[] requestBuffer,
            byte[] responseBuffer,
            out int bytesReturned)
        {
            Buffer.BlockCopy(requestBuffer, 0, responseBuffer, 0, Math.Min(requestBuffer.Length, responseBuffer.Length));

            bytesReturned = responseBuffer.Length;

            return true;
        }

        /// <inheritdoc/>
        public SafeFileHandle OpenDevice(
            string path,
            DesiredAccess desiredAccess,
            FileShareMode shareMode,
            FileCreationDisposition creationDisposition,
            FileFlagsAndAttributes flagsAndAttributes)
        {
            OpenDeviceCallCount++;
            LastOpenedPath = path;

            if (OpenDeviceHandler != null)
            {
                return OpenDeviceHandler(path);
            }

            return new SafeFileHandle(OpenDeviceSucceeds ? new IntPtr(1) : new IntPtr(-1), false);
        }

        /// <inheritdoc/>
        public bool SendRawIoControl(
            SafeFileHandle handle,
            uint ioControlCode,
            byte[] inBuffer,
            byte[] outBuffer,
            out int bytesReturned)
        {
            LastRawIoControlCode = ioControlCode;
            LastIoControlError   = 0;

            return Invoke(RawIoControlHandler, handle, inBuffer, outBuffer, out bytesReturned, ioControlCode);
        }

        /// <inheritdoc/>
        public bool TryGetStorageDeviceDescriptor(SafeFileHandle handle, out StorageDeviceDescriptorInfo descriptor)
        {
            descriptor = StorageDeviceDescriptor;

            return StorageDeviceDescriptorSucceeds;
        }

        /// <inheritdoc/>
        public bool TryGetStorageAdapterDescriptor(SafeFileHandle handle, out StorageAdapterDescriptorInfo descriptor)
        {
            descriptor = StorageAdapterDescriptor;

            return StorageAdapterDescriptorSucceeds;
        }

        /// <inheritdoc/>
        public bool TryGetDriveLayout(SafeFileHandle handle, out byte[] rawLayout)
        {
            rawLayout = DriveLayout;

            return DriveLayoutSucceeds;
        }

        /// <inheritdoc/>
        public bool TryGetScsiAddress(SafeFileHandle handle, out ScsiAddressInfo scsiAddress)
        {
            scsiAddress = ScsiAddress;

            return ScsiAddressSucceeds;
        }

        /// <inheritdoc/>
        public bool TryGetStorageDeviceNumber(SafeFileHandle handle, out StorageDeviceNumberInfo info)
        {
            info = StorageDeviceNumber;

            return StorageDeviceNumberSucceeds;
        }

        /// <inheritdoc/>
        public bool TryGetDriveGeometryEx(SafeFileHandle handle, out DiskGeometryInfo info)
        {
            info = DriveGeometry;

            return DriveGeometrySucceeds;
        }

        /// <inheritdoc/>
        public bool TryGetPredictFailure(SafeFileHandle handle, out PredictFailureInfo info)
        {
            info = PredictFailure;

            return PredictFailureSucceeds;
        }

        /// <inheritdoc/>
        public bool TryGetSffDiskDeviceProtocol(SafeFileHandle handle, out StorageProtocolType protocolType)
        {
            protocolType = SffDiskDeviceProtocol;

            return SffDiskDeviceProtocolSucceeds;
        }

        /// <inheritdoc/>
        public bool TryGetSmartVersion(SafeFileHandle handle, out SmartVersionInfo info)
        {
            info = SmartVersion;

            return SmartVersionSucceeds;
        }

        /// <inheritdoc/>
        public bool TryScsiPassThrough(
            SafeFileHandle handle,
            byte[] requestBuffer,
            byte[] responseBuffer,
            out int bytesReturned)
        {
            ScsiPassThroughCallCount++;

            return Invoke(ScsiPassThroughHandler, handle, requestBuffer, responseBuffer, out bytesReturned);
        }

        /// <inheritdoc/>
        public bool TryScsiMiniport(
            SafeFileHandle handle,
            byte[] requestBuffer,
            byte[] responseBuffer,
            out int bytesReturned)
        {
            ScsiMiniportCallCount++;

            return Invoke(ScsiMiniportHandler, handle, requestBuffer, responseBuffer, out bytesReturned);
        }

        /// <inheritdoc/>
        public bool TryAtaPassThrough(
            SafeFileHandle handle,
            byte[] requestBuffer,
            byte[] responseBuffer,
            out int bytesReturned)
        {
            AtaPassThroughCallCount++;

            return Invoke(AtaPassThroughHandler, handle, requestBuffer, responseBuffer, out bytesReturned);
        }

        /// <inheritdoc/>
        public bool TryIdePassThrough(
            SafeFileHandle handle,
            byte[] requestBuffer,
            byte[] responseBuffer,
            out int bytesReturned)
        {
            IdePassThroughCallCount++;

            return Invoke(IdePassThroughHandler, handle, requestBuffer, responseBuffer, out bytesReturned);
        }

        /// <inheritdoc/>
        public bool TrySmartReceiveDriveData(
            SafeFileHandle handle,
            byte[] requestBuffer,
            byte[] responseBuffer,
            out int bytesReturned)
        {
            SmartReceiveDriveDataCallCount++;

            return Invoke(SmartReceiveDriveDataHandler, handle, requestBuffer, responseBuffer, out bytesReturned);
        }

        /// <inheritdoc/>
        public bool TrySmartSendDriveCommand(
            SafeFileHandle handle,
            byte[] requestBuffer,
            byte[] responseBuffer,
            out int bytesReturned)
        {
            SmartSendDriveCommandCallCount++;

            return Invoke(SmartSendDriveCommandHandler, handle, requestBuffer, responseBuffer, out bytesReturned);
        }

        /// <inheritdoc/>
        public bool TryIntelNvmePassThrough(
            SafeFileHandle handle,
            byte[] requestBuffer,
            byte[] responseBuffer,
            out int bytesReturned)
        {
            IntelNvmePassThroughCallCount++;

            return Invoke(IntelNvmePassThroughHandler, handle, requestBuffer, responseBuffer, out bytesReturned);
        }

        #endregion

        #region Private

        /// <summary>
        /// Invokes a simulated I/O request. Failed requests report their error to the active probe.
        /// </summary>
        /// <param name="handler">The handler used by the operation.</param>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="requestBuffer">The request buffer used by the operation.</param>
        /// <param name="responseBuffer">The response buffer used by the operation.</param>
        /// <param name="bytesReturned">When this method returns, contains the bytes returned result.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        /// <param name="ioControlCode">The raw request code, or zero for a structured request.</param>
        private bool Invoke(
            StorageIoBufferHandler handler,
            SafeFileHandle handle,
            byte[] requestBuffer,
            byte[] responseBuffer,
            out int bytesReturned,
            uint ioControlCode = 0)
        {
            if (handler == null || StorageProbeIoScope.ShouldStop(this))
            {
                bytesReturned = 0;

                return false;
            }

            LastIoControlError = 0;

            var result = handler(handle, requestBuffer, responseBuffer, out bytesReturned);

            if (!result)
            {
                StorageProbeIoScope.RecordFailure(this, LastIoControlError, ioControlCode);
            }

            return result;
        }

        #endregion
    }
}
