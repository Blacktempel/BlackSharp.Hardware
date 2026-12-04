// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.Diagnostics
{
    /// <summary>
    /// Describes the latest initialization and discovery result of a hardware provider.
    /// </summary>
    public sealed class HardwareProviderDiagnosticSnapshot
    {
        #region Properties

        /// <summary>
        /// Gets the provider's registered name.
        /// </summary>
        public string Name { get; internal set; } = string.Empty;

        /// <summary>
        /// Gets whether provider initialization was skipped.
        /// </summary>
        public bool WasSkipped { get; internal set; }

        /// <summary>
        /// Gets whether provider initialization succeeded, or <see langword="null"/> before an attempt.
        /// </summary>
        public bool? InitializationSucceeded { get; internal set; }

        /// <summary>
        /// Gets whether the latest discovery succeeded, or <see langword="null"/> before discovery.
        /// </summary>
        public bool? DiscoverySucceeded { get; internal set; }

        /// <summary>
        /// Gets the number of hardware entries returned by the latest successful discovery.
        /// </summary>
        public int HardwareCount { get; internal set; }

        /// <summary>
        /// Gets the latest initialization or discovery error.
        /// </summary>
        public string Error { get; internal set; } = string.Empty;

        /// <summary>
        /// Gets the time of the latest initialization or discovery attempt in UTC.
        /// </summary>
        public DateTime? LastAttemptUtc { get; internal set; }

        #endregion
    }
}
