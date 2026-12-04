// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.GPU.Interop.Intel.Enums;
using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.GPU.Interop.Intel.Structures
{
    /// <summary>
    /// Represents Intel control frequency properties data exchanged with the underlying platform.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    internal struct IntelControlFrequencyProperties
    {
        #region Fields

        /// <summary>
        /// Defines the expected size of size.
        /// </summary>
        public uint                        Size;

        /// <summary>
        /// Carries the version value exchanged with the native API.
        /// </summary>
        public byte                        Version;

        /// <summary>
        /// Carries the type value exchanged with the native API.
        /// </summary>
        public IntelControlFrequencyDomain Type;

        /// <summary>
        /// Carries the can control value exchanged with the native API.
        /// </summary>
        [MarshalAs(UnmanagedType.Bool)]
        public bool   CanControl;

        /// <summary>
        /// Carries the min value exchanged with the native API.
        /// </summary>
        public double Min;

        /// <summary>
        /// Carries the max value exchanged with the native API.
        /// </summary>
        public double Max;

        #endregion
    }
}
