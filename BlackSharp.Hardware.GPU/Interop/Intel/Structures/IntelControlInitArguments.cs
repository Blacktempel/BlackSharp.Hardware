// SPDX-License-Identifier: MPL-2.0

using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.GPU.Interop.Intel.Structures
{
    /// <summary>
    /// Represents Intel control init arguments data exchanged with the underlying platform.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    internal struct IntelControlInitArguments
    {
        #region Fields

        /// <summary>
        /// Defines the expected size of size.
        /// </summary>
        public uint                      Size;

        /// <summary>
        /// Carries the version value exchanged with the native API.
        /// </summary>
        public byte                      Version;

        /// <summary>
        /// Carries the app version value exchanged with the native API.
        /// </summary>
        public uint                      AppVersion;

        /// <summary>
        /// Carries the flags value exchanged with the native API.
        /// </summary>
        public uint                      Flags;

        /// <summary>
        /// Carries the supported version value exchanged with the native API.
        /// </summary>
        public uint                      SupportedVersion;

        /// <summary>
        /// Carries the application UID value exchanged with the native API.
        /// </summary>
        public IntelControlApplicationID ApplicationUID;

        #endregion
    }
}
