// SPDX-License-Identifier: MPL-2.0

using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.GPU.Interop.Intel.Structures
{
    /// <summary>
    /// Represents Intel control API handle data exchanged with the underlying platform.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    internal struct IntelControlApiHandle
    {
        #region Fields

        /// <summary>
        /// Carries the pointer value exchanged with the native API.
        /// </summary>
        private readonly IntPtr _pointer;

        #endregion

        #region Properties

        /// <summary>
        /// Gets a value indicating whether the null condition is present.
        /// </summary>
        public bool IsNull => _pointer == IntPtr.Zero;

        #endregion
    }
}
