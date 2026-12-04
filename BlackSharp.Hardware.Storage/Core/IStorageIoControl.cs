// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Interop.Windows.Enums;
using BlackSharp.Hardware.Storage.Devices;
using BlackSharp.Hardware.Storage.Models;
using Microsoft.Win32.SafeHandles;

namespace BlackSharp.Hardware.Storage.Core
{
    /// <summary>
    /// Defines the contract for storage I/O control operations.
    /// </summary>
    public interface IStorageIoControl
    {
        #region Public

        /// <summary>
        /// Opens device.
        /// </summary>
        /// <param name="path">The platform path identifying the target resource.</param>
        /// <param name="desiredAccess">The desired access used by the operation.</param>
        /// <param name="shareMode">The share mode used by the operation.</param>
        /// <param name="creationDisposition">The creation disposition used by the operation.</param>
        /// <param name="flagsAndAttributes">The flags and attributes used by the operation.</param>
        /// <returns>The value produced by open device.</returns>
        SafeFileHandle OpenDevice(string path, DesiredAccess desiredAccess, FileShareMode shareMode, FileCreationDisposition creationDisposition, FileFlagsAndAttributes flagsAndAttributes);

        /// <summary>
        /// Sends raw I/O control.
        /// </summary>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="ioControlCode">The I/O control code used by the operation.</param>
        /// <param name="inBuffer">The in buffer used by the operation.</param>
        /// <param name="outBuffer">The out buffer used by the operation.</param>
        /// <param name="bytesReturned">When this method returns, contains the bytes returned result.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        bool SendRawIoControl(SafeFileHandle handle, uint ioControlCode, byte[] inBuffer, byte[] outBuffer, out int bytesReturned);

        /// <summary>
        /// Attempts to get storage device descriptor.
        /// </summary>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="descriptor">When this method returns, contains the descriptor result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        bool TryGetStorageDeviceDescriptor(SafeFileHandle handle, out StorageDeviceDescriptorInfo descriptor);

        /// <summary>
        /// Attempts to get storage adapter descriptor.
        /// </summary>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="descriptor">When this method returns, contains the descriptor result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        bool TryGetStorageAdapterDescriptor(SafeFileHandle handle, out StorageAdapterDescriptorInfo descriptor);

        /// <summary>
        /// Attempts to get drive layout.
        /// </summary>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="rawLayout">When this method returns, contains the raw layout result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        bool TryGetDriveLayout(SafeFileHandle handle, out byte[] rawLayout);

        /// <summary>
        /// Attempts to get SCSI address.
        /// </summary>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="scsiAddress">When this method returns, contains the SCSI address result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        bool TryGetScsiAddress(SafeFileHandle handle, out ScsiAddressInfo scsiAddress);

        /// <summary>
        /// Attempts to get storage device number.
        /// </summary>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="info">When this method returns, contains the info result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        bool TryGetStorageDeviceNumber(SafeFileHandle handle, out StorageDeviceNumberInfo info);

        /// <summary>
        /// Attempts to get drive geometry ex.
        /// </summary>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="info">When this method returns, contains the info result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        bool TryGetDriveGeometryEx(SafeFileHandle handle, out DiskGeometryInfo info);

        /// <summary>
        /// Attempts to get predict failure.
        /// </summary>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="info">When this method returns, contains the info result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        bool TryGetPredictFailure(SafeFileHandle handle, out PredictFailureInfo info);

        /// <summary>
        /// Attempts to get sff disk device protocol.
        /// </summary>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="protocolType">When this method returns, contains the protocol type result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        bool TryGetSffDiskDeviceProtocol(SafeFileHandle handle, out StorageProtocolType protocolType);

        /// <summary>
        /// Attempts to get SMART version.
        /// </summary>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="info">When this method returns, contains the info result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        bool TryGetSmartVersion(SafeFileHandle handle, out SmartVersionInfo info);

        /// <summary>
        /// Attempts to SCSI pass through.
        /// </summary>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="requestBuffer">The request buffer used by the operation.</param>
        /// <param name="responseBuffer">The response buffer used by the operation.</param>
        /// <param name="bytesReturned">When this method returns, contains the bytes returned result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        bool TryScsiPassThrough(SafeFileHandle handle, byte[] requestBuffer, byte[] responseBuffer, out int bytesReturned);

        /// <summary>
        /// Attempts to SCSI miniport.
        /// </summary>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="requestBuffer">The request buffer used by the operation.</param>
        /// <param name="responseBuffer">The response buffer used by the operation.</param>
        /// <param name="bytesReturned">When this method returns, contains the bytes returned result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        bool TryScsiMiniport(SafeFileHandle handle, byte[] requestBuffer, byte[] responseBuffer, out int bytesReturned);

        /// <summary>
        /// Attempts to ATA pass through.
        /// </summary>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="requestBuffer">The request buffer used by the operation.</param>
        /// <param name="responseBuffer">The response buffer used by the operation.</param>
        /// <param name="bytesReturned">When this method returns, contains the bytes returned result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        bool TryAtaPassThrough(SafeFileHandle handle, byte[] requestBuffer, byte[] responseBuffer, out int bytesReturned);

        /// <summary>
        /// Attempts to ide pass through.
        /// </summary>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="requestBuffer">The request buffer used by the operation.</param>
        /// <param name="responseBuffer">The response buffer used by the operation.</param>
        /// <param name="bytesReturned">When this method returns, contains the bytes returned result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        bool TryIdePassThrough(SafeFileHandle handle, byte[] requestBuffer, byte[] responseBuffer, out int bytesReturned);

        /// <summary>
        /// Attempts to SMART receive drive data.
        /// </summary>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="requestBuffer">The request buffer used by the operation.</param>
        /// <param name="responseBuffer">The response buffer used by the operation.</param>
        /// <param name="bytesReturned">When this method returns, contains the bytes returned result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        bool TrySmartReceiveDriveData(SafeFileHandle handle, byte[] requestBuffer, byte[] responseBuffer, out int bytesReturned);

        /// <summary>
        /// Attempts to SMART send drive command.
        /// </summary>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="requestBuffer">The request buffer used by the operation.</param>
        /// <param name="responseBuffer">The response buffer used by the operation.</param>
        /// <param name="bytesReturned">When this method returns, contains the bytes returned result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        bool TrySmartSendDriveCommand(SafeFileHandle handle, byte[] requestBuffer, byte[] responseBuffer, out int bytesReturned);

        /// <summary>
        /// Attempts to Intel NVMe pass through.
        /// </summary>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="requestBuffer">The request buffer used by the operation.</param>
        /// <param name="responseBuffer">The response buffer used by the operation.</param>
        /// <param name="bytesReturned">When this method returns, contains the bytes returned result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        bool TryIntelNvmePassThrough(SafeFileHandle handle, byte[] requestBuffer, byte[] responseBuffer, out int bytesReturned);

        #endregion
    }
}
