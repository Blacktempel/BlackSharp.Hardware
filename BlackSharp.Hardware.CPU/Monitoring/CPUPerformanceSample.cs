// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.CPU.Monitoring
{
    /// <summary>
    /// Represents CPU performance sample data.
    /// </summary>
    readonly struct CPUPerformanceSample
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="CPUPerformanceSample"/> class.
        /// </summary>
        /// <param name="idleTime">The idle time used by the operation.</param>
        /// <param name="kernelTime">The kernel time used by the operation.</param>
        /// <param name="userTime">The user time used by the operation.</param>
        /// <param name="dpcTime">The dpc time used by the operation.</param>
        /// <param name="interruptTime">The interrupt time used by the operation.</param>
        /// <param name="interruptCount">The interrupt count used by the operation.</param>
        public CPUPerformanceSample(
            long idleTime,
            long kernelTime,
            long userTime,
            long dpcTime,
            long interruptTime,
            uint interruptCount)
        {
            IdleTime       = idleTime;
            KernelTime     = kernelTime;
            UserTime       = userTime;
            DpcTime        = dpcTime;
            InterruptTime  = interruptTime;
            InterruptCount = interruptCount;
        }

        #endregion

        #region Properties

        /// <summary>
        /// Gets the idle time.
        /// </summary>
        public long IdleTime { get; }

        /// <summary>
        /// Gets the kernel time.
        /// </summary>
        public long KernelTime { get; }

        /// <summary>
        /// Gets a value indicating whether r time is enabled.
        /// </summary>
        public long UserTime { get; }

        /// <summary>
        /// Gets the dpc time.
        /// </summary>
        public long DpcTime { get; }

        /// <summary>
        /// Gets the interrupt time.
        /// </summary>
        public long InterruptTime { get; }

        /// <summary>
        /// Gets the interrupt count.
        /// </summary>
        public uint InterruptCount { get; }

        #endregion
    }
}
