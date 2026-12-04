// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Logging;
using BlackSharp.Driver.Devices;
using BlackSharp.Hardware.Abstractions.Interfaces;
using BlackSharp.Hardware.ACPI.Windows;
using HardwareLog = BlackSharp.Hardware.Abstractions.Logging.HardwareAssemblyLog<BlackSharp.Hardware.ACPI.Provider.ACPIHardwareProvider>;

namespace BlackSharp.Hardware.ACPI.Provider
{
    /// <summary>
    /// Discovers ACPI thermal zones exposed by Windows as device interfaces.
    /// </summary>
    public sealed class WindowsAcpiThermalHardwareProvider : IHardwareProvider
    {
        #region Constructor

        /// <summary>
        /// Initializes a provider that reads Windows ACPI thermal zones.
        /// </summary>
        /// <param name="driver">The open driver.</param>
        public WindowsAcpiThermalHardwareProvider(DriverDevice driver)
        {
            _driver = driver ?? throw new ArgumentNullException(nameof(driver));
        }

        #endregion

        #region Fields

        /// <summary>
        /// Stores the driver used to read discovered thermal zones.
        /// </summary>
        private readonly DriverDevice _driver;

        #endregion

        #region Public

        /// <inheritdoc/>
        public IReadOnlyList<IHardware> DiscoverHardware()
        {
            return DiscoverHardware(WindowsAcpiThermalDeviceEnumerator.EnumerateDevicePaths());
        }

        #endregion

        #region Internal

        /// <summary>
        /// Creates hardware for enumerated thermal zones that return a valid temperature.
        /// </summary>
        /// <param name="devicePaths">The device-interface paths to query.</param>
        /// <returns>The zones with valid initial readings.</returns>
        internal IReadOnlyList<IHardware> DiscoverHardware(IReadOnlyList<string> devicePaths)
        {
            var hardware       = new List<IHardware>();
            int candidateCount = 0;

            // Enumerate all device paths for ACPI thermal zones and create a hardware object for each.
            foreach (var devicePath in devicePaths)
            {
                ++candidateCount;

                try
                {
                    var zone = new WindowsAcpiThermalHardware(_driver, devicePath);

                    if (zone.LastRefreshSucceeded)
                    {
                        hardware.Add(zone);
                    }
                    else
                    {
                        HardwareLog.Debug($"ACPI thermal zone '{devicePath}' did not return a valid initial reading.");
                    }
                }
                catch (Exception ex)
                {
                    // One unavailable thermal zone must not hide the remaining zones.
                    HardwareLog.Log(LogLevel.Warn, $"ACPI thermal zone '{devicePath}' could not be initialized.", ex);
                }
            }

            HardwareLog.Debug($"Windows ACPI thermal-zone discovery: candidates={candidateCount}, usable={hardware.Count}.");

            return hardware;
        }

        #endregion
    }
}
