// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.GPU.Interop.Intel.Enums;
using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.GPU.Interop.Intel.Structures
{
    /// <summary>
    /// Represents Intel system management PCI state data exchanged with the underlying platform.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    internal struct IntelSystemManagementPciState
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
        /// Carries the status value exchanged with the native API.
        /// </summary>
        public IntelSystemManagementPciLinkStatus Status;

        /// <summary>
        /// Carries the quality issues value exchanged with the native API.
        /// </summary>
        public uint                               QualityIssues;

        /// <summary>
        /// Carries the stability issues value exchanged with the native API.
        /// </summary>
        public uint                               StabilityIssues;

        /// <summary>
        /// Carries the speed value exchanged with the native API.
        /// </summary>
        public IntelSystemManagementPciSpeed      Speed;

        #endregion
    }
}
