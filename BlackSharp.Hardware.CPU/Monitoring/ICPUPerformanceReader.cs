// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.CPU.Monitoring
{
    /// <summary>
    /// Supplies cumulative logical processor time counters.
    /// </summary>
    internal interface ICPUPerformanceReader
    {
        #region Public

        /// <summary>
        /// Reads one performance sample per logical processor.
        /// </summary>
        /// <param name="processorCount">The number of logical processors to read.</param>
        /// <param name="samples">Receives the sampled processor counters.</param>
        /// <returns><see langword="true"/> when counters were read successfully.</returns>
        bool TryRead(int processorCount, out CPUPerformanceSample[] samples);

        #endregion
    }
}
