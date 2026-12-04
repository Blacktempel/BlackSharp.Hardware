// SPDX-License-Identifier: MPL-2.0

using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.GPU.Interop.AMD.Structures
{
    /// <summary>
    /// Represents AMD display library activity data exchanged with the underlying platform.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    internal struct AmdDisplayLibraryActivity
    {
        #region Fields

        /// <summary>
        /// Defines the expected size of size.
        /// </summary>
        public int Size;

        /// <summary>
        /// Synchronizes access to state shared by concurrent operations.
        /// </summary>
        public int EngineClock;

        /// <summary>
        /// Synchronizes access to state shared by concurrent operations.
        /// </summary>
        public int MemoryClock;

        /// <summary>
        /// Carries the vddc value exchanged with the native API.
        /// </summary>
        public int Vddc;

        /// <summary>
        /// Carries the activity percent value exchanged with the native API.
        /// </summary>
        public int ActivityPercent;

        /// <summary>
        /// Carries the current performance level value exchanged with the native API.
        /// </summary>
        public int CurrentPerformanceLevel;

        /// <summary>
        /// Carries the current bus speed value exchanged with the native API.
        /// </summary>
        public int CurrentBusSpeed;

        /// <summary>
        /// Carries the current bus lanes value exchanged with the native API.
        /// </summary>
        public int CurrentBusLanes;

        /// <summary>
        /// Carries the maximum bus lanes value exchanged with the native API.
        /// </summary>
        public int MaximumBusLanes;

        /// <summary>
        /// Carries the reserved value exchanged with the native API.
        /// </summary>
        public int Reserved;

        #endregion
    }
}
