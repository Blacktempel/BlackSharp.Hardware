// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.ACPI.Models;
using PlatformOperatingSystem = BlackSharp.Core.Platform.OperatingSystem;

#pragma warning disable CA1416 // This call site is reachable on all platforms.

namespace BlackSharp.Hardware.ACPI.Reader
{
    /// <summary>
    /// Reads raw ACPI tables without executing AML methods or accessing EC registers.
    /// </summary>
    public static class ACPITableReader
    {
        #region Public

        /// <summary>
        /// Reads every table instance exposed by the supported operating-system interfaces.
        /// </summary>
        /// <returns>The available tables together with any known omissions or read failures.</returns>
        /// <remarks>
        /// Windows firmware enumeration exposes only the first table of each repeated signature.
        /// The reader also checks the Windows ACPI registry for distinct DSDT and SSDT instances.
        /// A result with issues must not be presented as a complete firmware dump.
        /// Raw ACPI tables can contain device identifiers or other sensitive firmware data.
        /// </remarks>
        public static ACPITableReadResult ReadAll()
        {
            if (PlatformOperatingSystem.IsWindows())
            {
                return WindowsACPITableReader.ReadAll();
            }

            if (PlatformOperatingSystem.IsLinux())
            {
                return LinuxACPITableReader.ReadAll();
            }

            return new ACPITableReadResult(
                Array.Empty<ACPITable>(),
                new[] { new ACPITableReadIssue("ACPI", ACPITableReadIssueReason.UnsupportedPlatform) });
        }

        #endregion
    }
}

#pragma warning restore CA1416
