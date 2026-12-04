// SPDX-License-Identifier: MPL-2.0

using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.GPU.Interop.Intel.Structures
{
    /// <summary>
    /// Represents Intel control PSU info data exchanged with the underlying platform.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    internal struct IntelControlPsuInfo
    {
        #region Fields

        /// <summary>
        /// Carries the supported value exchanged with the native API.
        /// </summary>
        [MarshalAs(UnmanagedType.Bool)]
        public bool                      Supported;

        /// <summary>
        /// Carries the type value exchanged with the native API.
        /// </summary>
        public int                       Type;

        /// <summary>
        /// Carries the energy counter value exchanged with the native API.
        /// </summary>
        public IntelControlTelemetryItem EnergyCounter;

        /// <summary>
        /// Carries the voltage value exchanged with the native API.
        /// </summary>
        public IntelControlTelemetryItem Voltage;

        #endregion
    }
}
