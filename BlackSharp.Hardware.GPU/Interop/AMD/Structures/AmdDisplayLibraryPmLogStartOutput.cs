// SPDX-License-Identifier: MPL-2.0

using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.GPU.Interop.AMD.Structures
{
    /// <summary>
    /// Represents AMD display library pm log start output data exchanged with the underlying platform.
    /// </summary>
    [StructLayout(LayoutKind.Explicit)]
    internal struct AmdDisplayLibraryPmLogStartOutput
    {
        #region Fields

        /// <summary>
        /// Carries the logging address value exchanged with the native API.
        /// </summary>
        [FieldOffset(0)]
        public IntPtr LoggingAddress;

        #endregion
    }
}
