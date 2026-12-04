// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Interop.Windows.Enums;
using BlackSharp.Hardware.Storage.Constants;
using BlackSharp.Hardware.Storage.Interop;
using Microsoft.Win32.SafeHandles;
using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.Storage.Core
{
    /// <summary>
    /// Reads complete Windows volume disk extent tables through a shared IOCTL path.
    /// </summary>
    internal static class WindowsVolumeDiskExtentReader
    {
        #region Fields

        // Bound the variable response before allocating memory for an untrusted extent count.
        private const int MaximumVolumeExtents = 4096;

        #endregion

        #region Internal

        /// <summary>
        /// Opens a volume and reads all disk extents, retrying when the first buffer is too small.
        /// </summary>
        /// <param name="volumeDevicePath">Drive path or volume GUID path ending at the volume identifier.</param>
        /// <param name="ioControl">Platform IOCTL implementation.</param>
        /// <param name="extents">The complete validated table on success.</param>
        /// <returns>Whether the complete table was read.</returns>
        internal static bool TryRead(string volumeDevicePath, IStorageIoControl ioControl, out IReadOnlyList<DISK_EXTENT_RAW> extents)
        {
            extents = null;

            if (string.IsNullOrWhiteSpace(volumeDevicePath) || ioControl == null)
            {
                return false;
            }

            SafeFileHandle handle = ioControl.OpenDevice(volumeDevicePath,
                DesiredAccess.None,
                FileShareMode.All,
                FileCreationDisposition.OpenExisting,
                FileFlagsAndAttributes.Normal);

            if (handle == null || handle.IsInvalid)
            {
                return false;
            }

            using (handle)
            {
                return TryReadResponse(buffer =>
                {
                    bool success = ioControl.SendRawIoControl(handle, IoControlCodes.IOCTL_VOLUME_GET_VOLUME_DISK_EXTENTS, null, buffer, out int bytesReturned);

                    return new IoctlResponse(success, bytesReturned);
                }, out extents);
            }
        }

        /// <summary>
        /// Reads and validates the volume disk extent response.
        /// </summary>
        /// <param name="request">Writes one response into the supplied buffer.</param>
        /// <param name="extents">The complete table on success.</param>
        /// <returns>Whether the complete table was read.</returns>
        internal static bool TryReadResponse(Func<byte[], IoctlResponse> request, out IReadOnlyList<DISK_EXTENT_RAW> extents)
        {
            extents = null;
            if (request == null)
            {
                throw new ArgumentNullException(nameof(request));
            }

            int extentOffset = (int)Marshal.OffsetOf<VOLUME_DISK_EXTENTS_RAW>(nameof(VOLUME_DISK_EXTENTS_RAW.FirstExtent));
            int extentSize   = Marshal.SizeOf<DISK_EXTENT_RAW>();
            var buffer   = new byte[BufferSizeConstants.Size4K];

            var response = request(buffer);

            // An insufficient output buffer can still contain the extent count. The previous
            // fixed 4-KB reader silently missed volumes whose table did not fit in that buffer.
            if (!response.Success)
            {
                if (response.BytesReturned < sizeof(uint) || response.BytesReturned > buffer.Length
                 || !TryGetTableSize(BitConverter.ToUInt32(buffer, 0), extentOffset, extentSize, out int requiredSize)
                 || requiredSize <= buffer.Length)
                {
                    return false;
                }

                buffer = new byte[requiredSize];
                response = request(buffer);
            }

            if (!response.Success || response.BytesReturned < extentOffset || response.BytesReturned > buffer.Length
             || !TryGetTableSize(BitConverter.ToUInt32(buffer, 0), extentOffset, extentSize, out int tableSize)
             || tableSize > response.BytesReturned)
            {
                return false;
            }

            int count            = (int)BitConverter.ToUInt32(buffer, 0);

            int diskNumberOffset = (int)Marshal.OffsetOf<DISK_EXTENT_RAW>(nameof(DISK_EXTENT_RAW.DiskNumber    ));
            int startingOffset   = (int)Marshal.OffsetOf<DISK_EXTENT_RAW>(nameof(DISK_EXTENT_RAW.StartingOffset));
            int lengthOffset     = (int)Marshal.OffsetOf<DISK_EXTENT_RAW>(nameof(DISK_EXTENT_RAW.ExtentLength  ));

            var result = new List<DISK_EXTENT_RAW>(count);

            for (int i = 0; i < count; ++i)
            {
                int offset = extentOffset + i * extentSize;

                result.Add(new DISK_EXTENT_RAW
                {
                    DiskNumber     = BitConverter.ToUInt32(buffer, offset + diskNumberOffset),
                    StartingOffset = BitConverter.ToInt64 (buffer, offset + startingOffset  ),
                    ExtentLength   = BitConverter.ToInt64 (buffer, offset + lengthOffset    )
                });
            }

            extents = result;

            return true;
        }

        #endregion

        #region Private

        /// <summary>
        /// Rejects unsupported extent counts and calculates the required response size.
        /// </summary>
        /// <param name="count">Extent count returned by the volume manager.</param>
        /// <param name="extentOffset">Offset of the first record.</param>
        /// <param name="extentSize">Size of one record.</param>
        /// <param name="tableSize">Required response size.</param>
        /// <returns>Whether the count is supported.</returns>
        private static bool TryGetTableSize(uint count, int extentOffset, int extentSize, out int tableSize)
        {
            tableSize = 0;

            if (count == 0 || count > MaximumVolumeExtents)
            {
                return false;
            }

            tableSize = checked(extentOffset + (int)count * extentSize);

            return true;
        }

        #endregion

        #region Nested Types

        /// <summary>
        /// Stores the status of a volume extent request.
        /// </summary>
        internal readonly struct IoctlResponse
        {
            #region Constructor

            /// <summary>
            /// Initializes a value that stores the status of a volume extent request.
            /// </summary>
            /// <param name="success">Whether the request succeeded.</param>
            /// <param name="bytesReturned">The number of bytes reported by the request.</param>
            public IoctlResponse(bool success, int bytesReturned)
            {
                Success       = success;
                BytesReturned = bytesReturned;
            }

            #endregion

            #region Properties

            /// <summary>
            /// Gets whether the request succeeded.
            /// </summary>
            public bool Success { get; }

            /// <summary>
            /// Gets the number of bytes reported by the request.
            /// </summary>
            public int BytesReturned { get; }

            #endregion
        }

        #endregion
    }
}
