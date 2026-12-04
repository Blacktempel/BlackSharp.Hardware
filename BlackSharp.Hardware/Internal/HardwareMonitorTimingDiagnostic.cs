// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.Internal
{
    /// <summary>
    /// Provides the hardware monitor timing diagnostic implementation used by the hardware monitoring system.
    /// </summary>
    internal sealed class HardwareMonitorTimingDiagnostic
    {
        #region Properties

        /// <summary>
        /// Gets or sets the last open duration milliseconds.
        /// </summary>
        public long? LastOpenDurationMilliseconds { get; set; }

        /// <summary>
        /// Gets or sets the last provider discovery duration milliseconds.
        /// </summary>
        public long? LastProviderDiscoveryDurationMilliseconds { get; set; }

        /// <summary>
        /// Gets or sets the last provider discovery parallelism.
        /// </summary>
        public int LastProviderDiscoveryParallelism { get; set; }

        /// <summary>
        /// Gets or sets the last provider discovery provider count.
        /// </summary>
        public int LastProviderDiscoveryProviderCount { get; set; }

        /// <summary>
        /// Gets or sets the last provider initialization duration milliseconds.
        /// </summary>
        public long? LastProviderInitializationDurationMilliseconds { get; set; }

        /// <summary>
        /// Gets or sets the last provider initialization parallelism.
        /// </summary>
        public int LastProviderInitializationParallelism { get; set; }

        /// <summary>
        /// Gets or sets the last provider initialization provider count.
        /// </summary>
        public int LastProviderInitializationProviderCount { get; set; }

        #endregion
    }
}
