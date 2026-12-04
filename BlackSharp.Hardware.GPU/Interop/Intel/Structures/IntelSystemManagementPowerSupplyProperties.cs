// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.GPU.Interop.Intel.Enums;
using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.GPU.Interop.Intel.Structures
{
    /// <summary>
    /// Represents Intel system management power supply properties data exchanged with the underlying platform.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    internal struct IntelSystemManagementPowerSupplyProperties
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
        /// Carries the on subdevice value exchanged with the native API.
        /// </summary>
        public byte                               OnSubdevice;

        /// <summary>
        /// Carries the subdevice ID value exchanged with the native API.
        /// </summary>
        public uint                               SubdeviceID;

        /// <summary>
        /// Carries the have fan value exchanged with the native API.
        /// </summary>
        public byte                               HaveFan;

        /// <summary>
        /// Carries the amp limit value exchanged with the native API.
        /// </summary>
        public int                                AmpLimit;

        #endregion
    }
}
