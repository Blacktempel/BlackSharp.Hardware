// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions.Models;

namespace BlackSharp.Hardware.EmbeddedController.Provider
{
    /// <summary>
    /// Configures read-only local BMC sensor monitoring.
    /// </summary>
    public sealed class IPMIHardwareProviderOptions
    {
        #region Properties

        /// <summary>
        /// Gets or sets the interval between SDR repository change checks.
        /// </summary>
        public TimeSpan RepositoryRefreshInterval { get; set; } = TimeSpan.FromMinutes(1);

        /// <summary>
        /// Gets or sets the lifecycle settings applied to unavailable sensors.
        /// </summary>
        public SensorLifecycleOptions SensorLifecycleOptions { get; set; } = new();

        /// <summary>
        /// Gets or sets the embedded-controller assembly's optional log destination.
        /// </summary>
        public string LogFilePath { get; set; }

        #endregion

        #region Internal

        /// <summary>
        /// Copies mutable options before provider initialization.
        /// </summary>
        /// <returns>An independent configuration.</returns>
        internal IPMIHardwareProviderOptions Clone()
        {
            if (RepositoryRefreshInterval < TimeSpan.Zero)
            {
                throw new ArgumentOutOfRangeException(nameof(RepositoryRefreshInterval));
            }

            return new IPMIHardwareProviderOptions
            {
                RepositoryRefreshInterval = RepositoryRefreshInterval,
                SensorLifecycleOptions    = SensorLifecycleOptions?.Clone() ?? new SensorLifecycleOptions(),
                LogFilePath               = LogFilePath,
            };
        }

        #endregion
    }
}
