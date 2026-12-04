// SPDX-License-Identifier: MPL-2.0

using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.CPU.Interop
{
    /// <summary>
    /// Represents system processor performance information data exchanged with the underlying platform.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    struct SystemProcessorPerformanceInformation
    {
        #region Fields

        /// <summary>
        /// Carries the idle time value exchanged with the native API.
        /// </summary>
        public long IdleTime;

        /// <summary>
        /// Carries the kernel time value exchanged with the native API.
        /// </summary>
        public long KernelTime;

        /// <summary>
        /// Carries the user time value exchanged with the native API.
        /// </summary>
        public long UserTime;

        /// <summary>
        /// Carries the dpc time value exchanged with the native API.
        /// </summary>
        public long DpcTime;

        /// <summary>
        /// Carries the interrupt time value exchanged with the native API.
        /// </summary>
        public long InterruptTime;

        /// <summary>
        /// Defines the expected size of interrupt count.
        /// </summary>
        public uint InterruptCount;

        #endregion
    }
}
