// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Logging;
using BlackSharp.Hardware.Abstractions.Interfaces;
using HardwareLog = BlackSharp.Hardware.Abstractions.Logging.HardwareAssemblyLog<BlackSharp.Hardware.ACPI.Provider.ACPIHardwareProvider>;

namespace BlackSharp.Hardware.ACPI.Linux
{
    /// <summary>
    /// Discovers Linux thermal-class zones that are supplied by ACPI firmware.
    /// </summary>
    internal static class LinuxACPIThermalHardwareProvider
    {
        #region Public

        /// <summary>
        /// Discovers readable ACPI thermal zones below a thermal class directory.
        /// </summary>
        /// <param name="rootPath">The Linux thermal class directory.</param>
        /// <returns>The discovered ACPI thermal-zone hardware.</returns>
        public static IReadOnlyList<IHardware> DiscoverHardware(string rootPath)
        {
            if (string.IsNullOrWhiteSpace(rootPath) || !Directory.Exists(rootPath))
            {
                HardwareLog.Debug($"Linux ACPI thermal-class path '{rootPath}' is unavailable.");

                return Array.Empty<IHardware>();
            }

            var hardware = new List<IHardware>();

            try
            {
                // Read the ACPI zones in path order. Handle read errors for each zone separately.
                foreach (var zonePath in Directory.EnumerateDirectories(rootPath, "thermal_zone*")
                    .OrderBy(path => path, StringComparer.Ordinal))
                {
                    try
                    {
                        var type = File.ReadAllText(Path.Combine(zonePath, "type")).Trim();

                        if (!string.Equals(type, "acpitz", StringComparison.OrdinalIgnoreCase))
                        {
                            HardwareLog.Debug($"Thermal zone '{zonePath}' was skipped because its type is '{type}', not ACPI.");

                            continue;
                        }

                        var zone = new LinuxACPIThermalHardware(zonePath);

                        if (zone.LastRefreshSucceeded)
                        {
                            hardware.Add(zone);
                        }
                        else
                        {
                            HardwareLog.Debug($"ACPI thermal zone '{zonePath}' did not return a valid initial reading.");
                        }
                    }
                    catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
                    {
                        // An inaccessible or disappearing zone must not hide other ACPI zones.
                        HardwareLog.Log(LogLevel.Warn, $"ACPI thermal zone '{zonePath}' could not be read.", exception);
                    }
                }
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                // The caller receives the readable zones discovered before access failed.
                HardwareLog.Log(LogLevel.Warn, "Linux ACPI thermal-zone enumeration failed; already discovered zones remain available.", exception);
            }

            HardwareLog.Debug($"Linux ACPI thermal-zone discovery returned {hardware.Count} usable zone(s).");

            return hardware;
        }

        #endregion
    }
}
