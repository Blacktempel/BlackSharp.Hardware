// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.Abstractions.Interfaces
{
    /// <summary>
    /// Exposes the availability state of a sensor managed by a lifecycle collection.
    /// </summary>
    public interface ISensorLifecycleState
    {
        #region Properties

        /// <summary>
        /// Gets whether consecutive missing readings have made the sensor stale.
        /// </summary>
        bool IsStale { get; }

        /// <summary>
        /// Gets the last valid reading retained for display while the current reading is missing.
        /// </summary>
        double? LastValidValue { get; }

        /// <summary>
        /// Gets the number of consecutive missing readings required for stale marking.
        /// </summary>
        int StaleAfterMissingValues { get; }

        #endregion
    }
}
