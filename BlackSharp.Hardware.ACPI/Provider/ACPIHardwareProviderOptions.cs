// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.ACPI.Provider
{
    /// <summary>
    /// Configures ACPI thermal-zone discovery.
    /// </summary>
    public sealed class ACPIHardwareProviderOptions
    {
        #region Properties

        /// <summary>
        /// Gets or sets the Linux thermal class directory.
        /// </summary>
        public string LinuxThermalRootPath { get; set; } = "/sys/class/thermal";

        /// <summary>
        /// Gets or sets an optional destination for this assembly's diagnostic file.
        /// </summary>
        public string LogFilePath { get; set; }

        #endregion

        #region Internal

        /// <summary>
        /// Creates an independent copy of these options.
        /// </summary>
        /// <returns>The copied options.</returns>
        internal ACPIHardwareProviderOptions Clone()
        {
            return new ACPIHardwareProviderOptions
            {
                LinuxThermalRootPath = LinuxThermalRootPath,
                LogFilePath          = LogFilePath,
            };
        }

        #endregion
    }
}
