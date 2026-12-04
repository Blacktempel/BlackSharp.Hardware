// SPDX-License-Identifier: MPL-2.0

using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.GPU.Interop.AMD.Structures
{
    /// <summary>
    /// Represents AMD display library single sensor data data exchanged with the underlying platform.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    internal struct AmdDisplayLibrarySingleSensorData
    {
        #region Fields

        /// <summary>
        /// Carries the supported value exchanged with the native API.
        /// </summary>
        public int Supported;

        /// <summary>
        /// Carries the value value exchanged with the native API.
        /// </summary>
        public int Value;

        #endregion
    }
}
