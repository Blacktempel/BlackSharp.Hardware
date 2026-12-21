// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.Storage.Core
{
    /// <summary>
    /// Resolves the current NT device name of a DOS volume through its symbolic link.
    /// </summary>
    internal sealed class WindowsVolumeDeviceNameReader
    {
        #region Constructor

        /// <summary>
        /// Creates a reader for the supplied DOS volume catalog.
        /// </summary>
        /// <param name="volumeCatalog">The source of DOS volume mappings.</param>
        internal WindowsVolumeDeviceNameReader(IWindowsStorageVolumeCatalog volumeCatalog)
        {
            _volumeCatalog = volumeCatalog;
        }

        #endregion

        #region Fields

        /// <summary>
        /// Identifies NT device names assigned to optical drives.
        /// </summary>
        private const string OpticalDevicePrefix = @"\Device\CdRom";

        /// <summary>
        /// Sets the capacity of the DOS device target buffer in characters.
        /// </summary>
        private const int TargetBufferCharacters = 1024;

        /// <summary>
        /// Queries the DOS device symbolic link.
        /// </summary>
        private readonly IWindowsStorageVolumeCatalog _volumeCatalog;

        /// <summary>
        /// Receives the null-terminated targets of each DOS device query.
        /// </summary>
        private readonly char[] _targetPath = new char[TargetBufferCharacters];

        #endregion

        #region Internal

        /// <summary>
        /// Checks whether an NT device name identifies an optical drive.
        /// </summary>
        /// <param name="deviceName">The NT device name, or <see langword="null"/> if it is unknown.</param>
        /// <returns>Whether the name starts with the optical device prefix.</returns>
        internal static bool IsOptical(string deviceName)
        {
            return deviceName?.StartsWith(OpticalDevicePrefix, StringComparison.OrdinalIgnoreCase) == true;
        }

        /// <summary>
        /// Reads the current target of the DOS device symbolic link.
        /// </summary>
        /// <param name="dosDeviceName">The drive letter or volume name with its device-path prefix removed.</param>
        /// <returns>The NT device name, or <see langword="null"/> when the current target cannot be read.</returns>
        internal string Read(string dosDeviceName)
        {
            var length = _volumeCatalog.QueryDosVolume(dosDeviceName, _targetPath);

            if (length == 0 || length > (uint)_targetPath.Length)
            {
                return null;
            }

            // QueryDosDevice lists the current target first, followed by any previous mappings.
            int terminator = Array.IndexOf(_targetPath, '\0', 0, (int)length);

            return terminator > 0 ? new string(_targetPath, 0, terminator) : null;
        }

        #endregion
    }
}
