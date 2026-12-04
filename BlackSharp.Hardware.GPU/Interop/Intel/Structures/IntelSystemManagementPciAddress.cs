// SPDX-License-Identifier: MPL-2.0

using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.GPU.Interop.Intel.Structures
{
    /// <summary>
    /// Represents Intel system management PCI address data exchanged with the underlying platform.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    internal struct IntelSystemManagementPciAddress
    {
        #region Fields

        /// <summary>
        /// Carries the domain value exchanged with the native API.
        /// </summary>
        public uint Domain;

        /// <summary>
        /// Carries the bus value exchanged with the native API.
        /// </summary>
        public uint Bus;

        /// <summary>
        /// Carries the device value exchanged with the native API.
        /// </summary>
        public uint Device;

        /// <summary>
        /// Carries the function value exchanged with the native API.
        /// </summary>
        public uint Function;

        #endregion
    }
}
