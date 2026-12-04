// SPDX-License-Identifier: MPL-2.0

using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.GPU.Interop.Intel.Structures
{
    /// <summary>
    /// Represents Intel control frequency state data exchanged with the underlying platform.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    internal struct IntelControlFrequencyState
    {
        #region Fields

        /// <summary>
        /// Defines the expected size of size.
        /// </summary>
        public uint   Size;

        /// <summary>
        /// Carries the version value exchanged with the native API.
        /// </summary>
        public byte   Version;

        /// <summary>
        /// Carries the current voltage value exchanged with the native API.
        /// </summary>
        public double CurrentVoltage;

        /// <summary>
        /// Carries the request value exchanged with the native API.
        /// </summary>
        public double Request;

        /// <summary>
        /// Carries the TDP value exchanged with the native API.
        /// </summary>
        public double Tdp;

        /// <summary>
        /// Carries the efficient value exchanged with the native API.
        /// </summary>
        public double Efficient;

        /// <summary>
        /// Carries the actual value exchanged with the native API.
        /// </summary>
        public double Actual;

        /// <summary>
        /// Carries the throttle reasons value exchanged with the native API.
        /// </summary>
        public uint   ThrottleReasons;

        #endregion
    }
}
