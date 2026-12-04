// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.GPU.Interop.Intel.Enums;
using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.GPU.Interop.Intel.Structures
{
    /// <summary>
    /// Represents Intel system management frequency properties data exchanged with the underlying platform.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    internal struct IntelSystemManagementFrequencyProperties
    {
        #region Fields

        /// <summary>
        /// Carries the stype value exchanged with the native API.
        /// </summary>
        public IntelSystemManagementStructureType   Stype;

        /// <summary>
        /// Carries the P next value exchanged with the native API.
        /// </summary>
        public IntPtr                               PNext;

        /// <summary>
        /// Carries the type value exchanged with the native API.
        /// </summary>
        public IntelSystemManagementFrequencyDomain Type;

        /// <summary>
        /// Carries the on subdevice value exchanged with the native API.
        /// </summary>
        public byte                                 OnSubdevice;

        /// <summary>
        /// Carries the subdevice ID value exchanged with the native API.
        /// </summary>
        public uint                                 SubdeviceID;

        /// <summary>
        /// Carries the can control value exchanged with the native API.
        /// </summary>
        public byte                                 CanControl;

        /// <summary>
        /// Carries the is throttle event supported value exchanged with the native API.
        /// </summary>
        public byte                                 IsThrottleEventSupported;

        /// <summary>
        /// Carries the min value exchanged with the native API.
        /// </summary>
        public double                               Min;

        /// <summary>
        /// Carries the max value exchanged with the native API.
        /// </summary>
        public double                               Max;

        #endregion
    }
}
