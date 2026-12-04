// SPDX-License-Identifier: MPL-2.0

using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.GPU.Interop.Intel.Structures
{
    /// <summary>
    /// Represents Intel control adapter bdf data exchanged with the underlying platform.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    internal struct IntelControlAdapterBdf
    {
        #region Fields

        /// <summary>
        /// Carries the bus value exchanged with the native API.
        /// </summary>
        public byte Bus;

        /// <summary>
        /// Carries the device value exchanged with the native API.
        /// </summary>
        public byte Device;

        /// <summary>
        /// Carries the function value exchanged with the native API.
        /// </summary>
        public byte Function;

        #endregion
    }
}
