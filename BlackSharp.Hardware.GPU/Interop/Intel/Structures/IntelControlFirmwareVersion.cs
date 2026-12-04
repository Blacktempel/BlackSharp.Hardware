// SPDX-License-Identifier: MPL-2.0

using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.GPU.Interop.Intel.Structures
{
    /// <summary>
    /// Represents Intel control firmware version data exchanged with the underlying platform.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    internal struct IntelControlFirmwareVersion
    {
        #region Fields

        /// <summary>
        /// Carries the major version value exchanged with the native API.
        /// </summary>
        public ulong MajorVersion;

        /// <summary>
        /// Carries the minor version value exchanged with the native API.
        /// </summary>
        public ulong MinorVersion;

        /// <summary>
        /// Carries the build number value exchanged with the native API.
        /// </summary>
        public ulong BuildNumber;

        #endregion
    }
}
