// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Interop.Windows.Native;
using BlackSharp.Hardware.Storage.Core;
using BlackSharp.Hardware.Storage.Interop;
using BlackSharp.Hardware.Storage.Utilities;
using System.ComponentModel;

namespace BlackSharp.Hardware.Storage.Partitions
{
    /// <summary>
    /// Shares one volume-to-disk lookup between all disks in a partition scan.
    /// Failed lookups are cached as well, so a problematic volume is not queried again in the same scan.
    /// </summary>
    internal sealed class WindowsVolumeExtentMap
    {
        #region Constructor

        /// <summary>
        /// Creates a lookup cache for one partition scan.
        /// </summary>
        /// <param name="ioControl">The I/O implementation used to query volumes.</param>
        /// <param name="volumeCatalog">The DOS volume catalog. Native Windows I/O uses the system catalog by default.</param>
        internal WindowsVolumeExtentMap(IStorageIoControl ioControl, IWindowsStorageVolumeCatalog volumeCatalog = null)
        {
            _ioControl = ioControl ?? throw new ArgumentNullException(nameof(ioControl));

            if (volumeCatalog != null || ioControl is WindowsStorageIoControl)
            {
                volumeCatalog ??= new WindowsStorageVolumeCatalog();

                _deviceNames    = new WindowsVolumeDeviceNameReader(volumeCatalog);
                _canReadVolumes = new Lazy<bool>(() => CanReadVolumes(volumeCatalog));
            }
        }

        #endregion

        #region Fields

        /// <summary>
        /// Stores the result of the PnP inventory check for this volume scan.
        /// </summary>
        private readonly Lazy<bool> _canReadVolumes;

        /// <summary>
        /// Reads the volume extent table when it is not already cached.
        /// </summary>
        private readonly IStorageIoControl _ioControl;

        /// <summary>
        /// Resolves drive letters to NT device names.
        /// </summary>
        private readonly WindowsVolumeDeviceNameReader _deviceNames;

        /// <summary>
        /// Caches both successful and failed lookups for one scan.
        /// </summary>
        private readonly Dictionary<char, VolumeExtentLookupResult> _responses = new();

        #endregion

        #region Internal

        /// <summary>
        /// Queries the available bytes of a volume read through the native Windows backend.
        /// </summary>
        /// <param name="volumePath">The volume root path.</param>
        /// <param name="freeBytes">Receives the bytes available to the caller.</param>
        /// <returns>Whether the native volume query succeeded.</returns>
        internal bool TryGetAvailableFreeSpace(string volumePath, out ulong freeBytes)
        {
            freeBytes = 0;

            return _ioControl is WindowsStorageIoControl
                && _canReadVolumes.Value
                && Kernel32.GetDiskFreeSpaceEx(volumePath, out freeBytes, out _, out _);
        }

        /// <summary>
        /// Reads the extent table for a non-optical volume. Caches the lookup result for the scan.
        /// </summary>
        /// <param name="driveLetter">The volume's drive letter.</param>
        /// <param name="extents">The complete extent table when the lookup succeeds.</param>
        /// <param name="severeFailure">Whether the request timed out or had a severe device error.</param>
        /// <param name="queryFailed">Whether an opened volume returned an incomplete or failed response.</param>
        /// <returns>Whether a complete extent table was read.</returns>
        internal bool TryGet(char driveLetter, out IReadOnlyList<DISK_EXTENT_RAW> extents,
            out bool severeFailure, out bool queryFailed)
        {
            if (!_responses.TryGetValue(driveLetter, out var response))
            {
                response = ReadVolumeExtents(driveLetter);

                _responses.Add(driveLetter, response);
            }

            extents       = response.Extents;
            severeFailure = response.SevereFailure;
            queryFailed   = response.QueryFailed;

            return response.Success;
        }

        #endregion

        #region Private

        /// <summary>
        /// Checks the current disk inventory for models that prohibit volume queries.
        /// </summary>
        /// <param name="catalog">The source of the disk interface metadata.</param>
        /// <returns>Whether enumeration succeeded and every disk permits volume queries.</returns>
        private static bool CanReadVolumes(IWindowsStorageVolumeCatalog catalog)
        {
            try
            {
                return !catalog.EnumerateDiskInterfaces().Any(StorageDeviceFilter.IsExcluded);
            }
            catch (Win32Exception)
            {
                return false;
            }
        }

        /// <summary>
        /// Reads a volume's complete extent table.
        /// </summary>
        /// <param name="driveLetter">The volume's drive letter.</param>
        /// <returns>The extent lookup result. Optical drives return no extents or error flags.</returns>
        private VolumeExtentLookupResult ReadVolumeExtents(char driveLetter)
        {
            string dosDeviceName = $"{driveLetter}:";

            // Skip excluded models so the extent reader never opens them.
            // Skip optical volumes at the symbolic link so the extent reader never opens them.
            if (_canReadVolumes?.Value == false || WindowsVolumeDeviceNameReader.IsOptical(_deviceNames?.Read(dosDeviceName)))
            {
                return new VolumeExtentLookupResult(false, null, false, false);
            }

            string path = $@"\\.\{dosDeviceName}";

            bool success = WindowsVolumeDiskExtentReader.TryRead(path, _ioControl, out var readExtents);

            bool severe = !success && _ioControl is WindowsStorageIoControl failedIo
                && (failedIo.LastOpenDeviceTimedOut || failedIo.LastIoControlWasSevereDeviceError);

            bool failedAfterOpen = !success && _ioControl is WindowsStorageIoControl queriedIo
                && queriedIo.LastOpenDeviceSucceeded;

            if (success && _ioControl is WindowsStorageIoControl windowsIo)
            {
                windowsIo.RegisterVolumeAlias(path, readExtents);
            }

            return new VolumeExtentLookupResult(success, readExtents, severe, failedAfterOpen);
        }

        #endregion

        #region Nested Types

        /// <summary>
        /// Stores one complete volume lookup result for reuse during a partition scan.
        /// </summary>
        private sealed class VolumeExtentLookupResult
        {
            #region Constructor

            /// <summary>
            /// Creates an immutable result from a volume extent lookup.
            /// </summary>
            /// <param name="success">Whether the complete extent table was read.</param>
            /// <param name="extents">The validated extents on success.</param>
            /// <param name="severeFailure">Whether the request timed out or had a severe device error.</param>
            /// <param name="queryFailed">Whether an opened volume returned an incomplete or failed response.</param>
            public VolumeExtentLookupResult(bool success, IReadOnlyList<DISK_EXTENT_RAW> extents,
                bool severeFailure, bool queryFailed)
            {
                Success       = success;
                Extents       = extents;
                SevereFailure = severeFailure;
                QueryFailed   = queryFailed;
            }

            #endregion

            #region Properties

            /// <summary>
            /// Gets whether the complete extent table was read.
            /// </summary>
            public bool Success { get; }

            /// <summary>
            /// Gets the validated extents on success.
            /// </summary>
            public IReadOnlyList<DISK_EXTENT_RAW> Extents { get; }

            /// <summary>
            /// Gets whether the request timed out or had a severe device error.
            /// </summary>
            public bool SevereFailure { get; }

            /// <summary>
            /// Gets whether an opened volume returned an incomplete or failed response.
            /// </summary>
            public bool QueryFailed { get; }

            #endregion
        }

        #endregion
    }
}
