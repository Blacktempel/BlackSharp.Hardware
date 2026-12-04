// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.GPU.Interop.Intel.Enums;
using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.GPU.Interop.Intel.Structures
{
    /// <summary>
    /// Represents Intel control telemetry item data exchanged with the underlying platform.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    internal struct IntelControlTelemetryItem
    {
        #region Fields

        /// <summary>
        /// Carries the supported value exchanged with the native API.
        /// </summary>
        [MarshalAs(UnmanagedType.Bool)]
        public bool                       Supported;

        /// <summary>
        /// Carries the units value exchanged with the native API.
        /// </summary>
        public IntelControlUnits          Units;

        /// <summary>
        /// Carries the type value exchanged with the native API.
        /// </summary>
        public IntelControlDataType       Type;

        /// <summary>
        /// Carries the value value exchanged with the native API.
        /// </summary>
        public IntelControlTelemetryValue Value;

        #endregion
    }
}
