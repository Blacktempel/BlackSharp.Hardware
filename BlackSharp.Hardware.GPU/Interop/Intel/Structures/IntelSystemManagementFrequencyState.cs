// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.GPU.Interop.Intel.Enums;
using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.GPU.Interop.Intel.Structures
{
    /// <summary>
    /// Represents Intel system management frequency state data exchanged with the underlying platform.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    internal struct IntelSystemManagementFrequencyState
    {
        #region Fields

        /// <summary>
        /// Carries the stype value exchanged with the native API.
        /// </summary>
        public IntelSystemManagementStructureType Stype;

        /// <summary>
        /// Carries the P next value exchanged with the native API.
        /// </summary>
        public IntPtr                             PNext;

        /// <summary>
        /// Carries the current voltage value exchanged with the native API.
        /// </summary>
        public double                             CurrentVoltage;

        /// <summary>
        /// Carries the request value exchanged with the native API.
        /// </summary>
        public double                             Request;

        /// <summary>
        /// Carries the TDP value exchanged with the native API.
        /// </summary>
        public double                             Tdp;

        /// <summary>
        /// Carries the efficient value exchanged with the native API.
        /// </summary>
        public double                             Efficient;

        /// <summary>
        /// Carries the actual value exchanged with the native API.
        /// </summary>
        public double                             Actual;

        /// <summary>
        /// Carries the throttle reasons value exchanged with the native API.
        /// </summary>
        public uint                               ThrottleReasons;

        #endregion
    }
}
