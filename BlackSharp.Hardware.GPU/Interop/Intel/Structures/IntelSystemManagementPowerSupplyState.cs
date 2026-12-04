// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.GPU.Interop.Intel.Enums;
using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.GPU.Interop.Intel.Structures
{
    /// <summary>
    /// Represents Intel system management power supply state data exchanged with the underlying platform.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    internal struct IntelSystemManagementPowerSupplyState
    {
        #region Fields

        /// <summary>
        /// Carries the stype value exchanged with the native API.
        /// </summary>
        public IntelSystemManagementStructureType            Stype;

        /// <summary>
        /// Carries the P next value exchanged with the native API.
        /// </summary>
        public IntPtr                                        PNext;

        /// <summary>
        /// Carries the voltage status value exchanged with the native API.
        /// </summary>
        public IntelSystemManagementPowerSupplyVoltageStatus VoltageStatus;

        /// <summary>
        /// Carries the fan failed value exchanged with the native API.
        /// </summary>
        public byte                                          FanFailed;

        /// <summary>
        /// Carries the temperature value exchanged with the native API.
        /// </summary>
        public int                                           Temperature;

        /// <summary>
        /// Carries the current value exchanged with the native API.
        /// </summary>
        public int                                           Current;

        #endregion
    }
}
