// SPDX-License-Identifier: MPL-2.0

using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.GPU.Interop.AMD.Structures
{
    /// <summary>
    /// Represents AMD display library pm log start input data exchanged with the underlying platform.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    internal struct AmdDisplayLibraryPmLogStartInput
    {
        #region Fields

        /// <summary>
        /// Stores the known sensors entries used by this component.
        /// </summary>
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = AmdDisplayLibraryNativeMethods.MaxPmLogSensors)]
        public ushort[] Sensors;

        /// <summary>
        /// Carries the sample rate value exchanged with the native API.
        /// </summary>
        public uint SampleRate;

        /// <summary>
        /// Stores the known reserved entries used by this component.
        /// </summary>
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 15)]
        public int[] Reserved;

        #endregion
    }
}
