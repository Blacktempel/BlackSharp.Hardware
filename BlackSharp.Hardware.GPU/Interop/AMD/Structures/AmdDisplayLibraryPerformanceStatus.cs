// SPDX-License-Identifier: MPL-2.0

using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.GPU.Interop.AMD.Structures
{
    /// <summary>
    /// Represents AMD display library performance status data exchanged with the underlying platform.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    internal struct AmdDisplayLibraryPerformanceStatus
    {
        #region Fields

        /// <summary>
        /// Synchronizes access to state shared by concurrent operations.
        /// </summary>
        public int CoreClock;

        /// <summary>
        /// Synchronizes access to state shared by concurrent operations.
        /// </summary>
        public int MemoryClock;

        /// <summary>
        /// Synchronizes access to state shared by concurrent operations.
        /// </summary>
        public int DcefClock;

        /// <summary>
        /// Synchronizes access to state shared by concurrent operations.
        /// </summary>
        public int GfxClock;

        /// <summary>
        /// Synchronizes access to state shared by concurrent operations.
        /// </summary>
        public int UvdClock;

        /// <summary>
        /// Synchronizes access to state shared by concurrent operations.
        /// </summary>
        public int VceClock;

        /// <summary>
        /// Carries the GPU activity percent value exchanged with the native API.
        /// </summary>
        public int GpuActivityPercent;

        /// <summary>
        /// Carries the current core performance level value exchanged with the native API.
        /// </summary>
        public int CurrentCorePerformanceLevel;

        /// <summary>
        /// Carries the current memory performance level value exchanged with the native API.
        /// </summary>
        public int CurrentMemoryPerformanceLevel;

        /// <summary>
        /// Carries the current dcef performance level value exchanged with the native API.
        /// </summary>
        public int CurrentDcefPerformanceLevel;

        /// <summary>
        /// Carries the current gfx performance level value exchanged with the native API.
        /// </summary>
        public int CurrentGfxPerformanceLevel;

        /// <summary>
        /// Carries the uvd performance level value exchanged with the native API.
        /// </summary>
        public int UvdPerformanceLevel;

        /// <summary>
        /// Carries the vce performance level value exchanged with the native API.
        /// </summary>
        public int VcePerformanceLevel;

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
        /// Carries the vddc value exchanged with the native API.
        /// </summary>
        public int Vddc;

        /// <summary>
        /// Carries the vddci value exchanged with the native API.
        /// </summary>
        public int Vddci;

        #endregion
    }
}
