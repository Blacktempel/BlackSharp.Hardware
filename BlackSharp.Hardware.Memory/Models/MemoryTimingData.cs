// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.Memory.Models
{
    /// <summary>
    /// Provides the memory timing data implementation used by the hardware monitoring system.
    /// </summary>
    public sealed class MemoryTimingData
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MemoryTimingData"/> class.
        /// </summary>
        public MemoryTimingData()
        {
            CASLatenciesSupported = Array.Empty<int>();
        }

        #endregion

        #region Properties

        /// <summary>
        /// Gets or sets the medium time base nanoseconds.
        /// </summary>
        public decimal? MediumTimeBaseNanoseconds { get; set; }

        /// <summary>
        /// Gets or sets the fine time base nanoseconds.
        /// </summary>
        public decimal? FineTimeBaseNanoseconds { get; set; }

        /// <summary>
        /// Gets or sets the minimum cycle time nanoseconds.
        /// </summary>
        public decimal? MinimumCycleTimeNanoseconds { get; set; }

        /// <summary>
        /// Gets or sets the maximum cycle time nanoseconds.
        /// </summary>
        public decimal? MaximumCycleTimeNanoseconds { get; set; }

        /// <summary>
        /// Gets or sets the CAS latencies supported associated with this instance.
        /// </summary>
        public IReadOnlyList<int> CASLatenciesSupported { get; set; }

        /// <summary>
        /// Gets or sets the minimum CAS latency time nanoseconds.
        /// </summary>
        public decimal? MinimumCASLatencyTimeNanoseconds { get; set; }

        /// <summary>
        /// Gets or sets the minimum write recovery time nanoseconds.
        /// </summary>
        public decimal? MinimumWriteRecoveryTimeNanoseconds { get; set; }

        /// <summary>
        /// Gets or sets the minimum RAS to CAS delay time nanoseconds.
        /// </summary>
        public decimal? MinimumRASToCASDelayTimeNanoseconds { get; set; }

        /// <summary>
        /// Gets or sets the minimum activate to activate delay time nanoseconds.
        /// </summary>
        public decimal? MinimumActivateToActivateDelayTimeNanoseconds { get; set; }

        /// <summary>
        /// Gets or sets the minimum row precharge delay time nanoseconds.
        /// </summary>
        public decimal? MinimumRowPrechargeDelayTimeNanoseconds { get; set; }

        /// <summary>
        /// Gets or sets the minimum active to precharge delay time nanoseconds.
        /// </summary>
        public decimal? MinimumActiveToPrechargeDelayTimeNanoseconds { get; set; }

        /// <summary>
        /// Gets or sets the minimum active to active refresh delay time nanoseconds.
        /// </summary>
        public decimal? MinimumActiveToActiveRefreshDelayTimeNanoseconds { get; set; }

        /// <summary>
        /// Gets or sets the minimum refresh recovery delay time nanoseconds.
        /// </summary>
        public decimal? MinimumRefreshRecoveryDelayTimeNanoseconds { get; set; }

        /// <summary>
        /// Gets or sets the minimum refresh recovery delay time 1 nanoseconds.
        /// </summary>
        public decimal? MinimumRefreshRecoveryDelayTime1Nanoseconds { get; set; }

        /// <summary>
        /// Gets or sets the minimum refresh recovery delay time 2 nanoseconds.
        /// </summary>
        public decimal? MinimumRefreshRecoveryDelayTime2Nanoseconds { get; set; }

        /// <summary>
        /// Gets or sets the minimum refresh recovery delay time 4 nanoseconds.
        /// </summary>
        public decimal? MinimumRefreshRecoveryDelayTime4Nanoseconds { get; set; }

        /// <summary>
        /// Gets or sets the minimum write to read time nanoseconds.
        /// </summary>
        public decimal? MinimumWriteToReadTimeNanoseconds { get; set; }

        /// <summary>
        /// Gets or sets the minimum read to precharge time nanoseconds.
        /// </summary>
        public decimal? MinimumReadToPrechargeTimeNanoseconds { get; set; }

        /// <summary>
        /// Gets or sets the minimum four activate window time nanoseconds.
        /// </summary>
        public decimal? MinimumFourActivateWindowTimeNanoseconds { get; set; }

        /// <summary>
        /// Gets or sets the minimum activate to activate delay different bank group nanoseconds.
        /// </summary>
        public decimal? MinimumActivateToActivateDelayDifferentBankGroupNanoseconds { get; set; }

        /// <summary>
        /// Gets or sets the minimum activate to activate delay same bank group nanoseconds.
        /// </summary>
        public decimal? MinimumActivateToActivateDelaySameBankGroupNanoseconds { get; set; }

        /// <summary>
        /// Gets or sets the minimum CAS to CAS delay same bank group nanoseconds.
        /// </summary>
        public decimal? MinimumCASToCASDelaySameBankGroupNanoseconds { get; set; }

        /// <summary>
        /// Gets or sets the minimum write to read time different bank group nanoseconds.
        /// </summary>
        public decimal? MinimumWriteToReadTimeDifferentBankGroupNanoseconds { get; set; }

        /// <summary>
        /// Gets or sets the minimum write to read time same bank group nanoseconds.
        /// </summary>
        public decimal? MinimumWriteToReadTimeSameBankGroupNanoseconds { get; set; }

        /// <summary>
        /// Gets or sets the same bank refresh recovery time nanoseconds.
        /// </summary>
        public decimal? SameBankRefreshRecoveryTimeNanoseconds { get; set; }

        /// <summary>
        /// Gets or sets the normal refresh recovery time for a different logical rank in a 3DS device, in nanoseconds.
        /// </summary>
        public decimal? NormalRefreshRecoveryTime3DSDifferentLogicalRankNanoseconds { get; set; }

        /// <summary>
        /// Gets or sets the fine-granularity refresh recovery time for a different logical rank in a 3DS device, in nanoseconds.
        /// </summary>
        public decimal? FineGranularityRefreshRecoveryTime3DSDifferentLogicalRankNanoseconds { get; set; }

        /// <summary>
        /// Gets or sets the same-bank refresh recovery time for a different logical rank in a 3DS device, in nanoseconds.
        /// </summary>
        public decimal? SameBankRefreshRecoveryTime3DSDifferentLogicalRankNanoseconds { get; set; }

        #endregion
    }
}
