// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Driver.Devices;
using BlackSharp.Hardware.Abstractions.Interfaces;
using BlackSharp.Hardware.Abstractions.Logging;
using BlackSharp.Hardware.ACPI.Linux;
using PlatformOperatingSystem = BlackSharp.Core.Platform.OperatingSystem;

namespace BlackSharp.Hardware.ACPI.Provider
{
    /// <summary>
    /// Discovers ACPI thermal zones using the native interface of the current operating system.
    /// </summary>
    public sealed class ACPIHardwareProvider : IHardwareProvider
    {
        #region Constructor

        /// <summary>
        /// Initializes a provider for Linux ACPI thermal zones.
        /// </summary>
        public ACPIHardwareProvider()
            : this(null, new ACPIHardwareProviderOptions())
        {
        }

        /// <summary>
        /// Initializes a provider with custom thermal-zone discovery options.
        /// </summary>
        /// <param name="options">The discovery options.</param>
        public ACPIHardwareProvider(ACPIHardwareProviderOptions options)
            : this(null, options)
        {
        }

        /// <summary>
        /// Initializes a provider capable of querying Windows zones through a driver.
        /// </summary>
        /// <param name="driver">The open driver.</param>
        /// <param name="options">The discovery options.</param>
        public ACPIHardwareProvider(DriverDevice driver, ACPIHardwareProviderOptions options)
        {
            _driver = driver;
            _options = (options ?? throw new ArgumentNullException(nameof(options))).Clone();

            HardwareAssemblyLog<ACPIHardwareProvider>.ConfigureFilePath(_options.LogFilePath);
        }

        #endregion

        #region Fields

        /// <summary>
        /// Provides kernel access for Windows thermal-zone queries.
        /// </summary>
        private readonly DriverDevice _driver;

        /// <summary>
        /// Stores the Linux thermal-class path and other discovery options.
        /// </summary>
        private readonly ACPIHardwareProviderOptions _options;

        #endregion

        #region Public

        /// <inheritdoc/>
        public IReadOnlyList<IHardware> DiscoverHardware()
        {
            if (PlatformOperatingSystem.IsWindows())
            {
                return _driver == null
                     ? Array.Empty<IHardware>()
                     : new WindowsAcpiThermalHardwareProvider(_driver).DiscoverHardware();
            }

            return PlatformOperatingSystem.IsLinux()
                 ? DiscoverLinuxHardware()
                 : Array.Empty<IHardware>();
        }

        #endregion

        #region Internal

        /// <summary>
        /// Discovers ACPI thermal zones in the configured Linux thermal class directory.
        /// </summary>
        /// <returns>The zones with readable current temperatures.</returns>
        internal IReadOnlyList<IHardware> DiscoverLinuxHardware()
        {
            return LinuxACPIThermalHardwareProvider.DiscoverHardware(_options.LinuxThermalRootPath);
        }

        #endregion
    }
}
