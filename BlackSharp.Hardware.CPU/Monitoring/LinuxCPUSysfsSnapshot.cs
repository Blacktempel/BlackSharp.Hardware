// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.CPU.Monitoring
{
    /// <summary>
    /// Provides the Linux CPU sysfs snapshot implementation used by the hardware monitoring system.
    /// </summary>
    internal sealed class LinuxCPUSysfsSnapshot
    {
        #region Properties

        /// <summary>
        /// Gets the ccd temperatures.
        /// </summary>
        public Dictionary<int, double> CcdTemperatures { get; } = new();

        /// <summary>
        /// Gets the core temperatures.
        /// </summary>
        public Dictionary<int, double> CoreTemperatures { get; } = new();

        /// <summary>
        /// Gets a value indicating whether this instance has values.
        /// </summary>
        public bool HasValues =>
            PackageTemperature .HasValue
         || TctlTemperature    .HasValue
         || TdieTemperature    .HasValue
         || TctlTdieTemperature.HasValue
         || PackagePowerWatts  .HasValue
         || PackageEnergyJoules.HasValue
         || CcdTemperatures    .Count > 0
         || CoreTemperatures   .Count > 0
         || ProcessorClockHertz.Count > 0;

        /// <summary>
        /// Gets or sets the package energy joules.
        /// </summary>
        public double? PackageEnergyJoules { get; set; }

        /// <summary>
        /// Gets or sets the package power watts.
        /// </summary>
        public double? PackagePowerWatts { get; set; }

        /// <summary>
        /// Gets or sets the package temperature.
        /// </summary>
        public double? PackageTemperature { get; set; }

        /// <summary>
        /// Gets the processor clock hertz.
        /// </summary>
        public Dictionary<int, double> ProcessorClockHertz { get; } = new();

        /// <summary>
        /// Gets or sets the tctl temperature.
        /// </summary>
        public double? TctlTemperature { get; set; }

        /// <summary>
        /// Gets or sets the tctl tdie temperature.
        /// </summary>
        public double? TctlTdieTemperature { get; set; }

        /// <summary>
        /// Gets or sets the tdie temperature.
        /// </summary>
        public double? TdieTemperature { get; set; }

        #endregion
    }
}
