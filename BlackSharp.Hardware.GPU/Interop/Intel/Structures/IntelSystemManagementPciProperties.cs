// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.GPU.Interop.Intel.Enums;
using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.GPU.Interop.Intel.Structures
{
    /// <summary>
    /// Represents Intel system management PCI properties data exchanged with the underlying platform.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    internal struct IntelSystemManagementPciProperties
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
        /// Carries the address value exchanged with the native API.
        /// </summary>
        public IntelSystemManagementPciAddress    Address;

        /// <summary>
        /// Carries the max speed value exchanged with the native API.
        /// </summary>
        public IntelSystemManagementPciSpeed      MaxSpeed;

        /// <summary>
        /// Carries the have bandwidth counters value exchanged with the native API.
        /// </summary>
        public byte                               HaveBandwidthCounters;

        /// <summary>
        /// Carries the have packet counters value exchanged with the native API.
        /// </summary>
        public byte                               HavePacketCounters;

        /// <summary>
        /// Carries the have replay counters value exchanged with the native API.
        /// </summary>
        public byte                               HaveReplayCounters;

        #endregion
    }
}
