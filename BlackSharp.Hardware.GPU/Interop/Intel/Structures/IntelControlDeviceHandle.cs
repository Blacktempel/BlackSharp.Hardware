// SPDX-License-Identifier: MPL-2.0

using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.GPU.Interop.Intel.Structures
{
    /// <summary>
    /// Represents Intel control device handle data exchanged with the underlying platform.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    internal struct IntelControlDeviceHandle
    {
        #region Fields

        /// <summary>
        /// Carries the pointer value exchanged with the native API.
        /// </summary>
        private readonly IntPtr _pointer;

        #endregion
    }
}
