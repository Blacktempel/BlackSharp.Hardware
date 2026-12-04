// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.ACPI.Models;
using Microsoft.Win32;
using System.Security;
using System.Text;

#pragma warning disable CA1416 // This call site is reachable on all platforms.

namespace BlackSharp.Hardware.ACPI.Reader
{
    /// <summary>
    /// Provides access to the Windows ACPI firmware tables through both the registry and the Kernel32 API.
    /// </summary>
    internal static class WindowsACPITableReader
    {
        #region Fields

        /// <summary>
        /// Locates the firmware tables that Windows keeps in its hardware registry hive.
        /// </summary>
        private const string ACPIRegistryPath = @"HARDWARE\ACPI";

        /// <summary>
        /// Maximum byte length accepted for the firmware table-identifier list.
        /// </summary>
        private const int MaximumEnumerationSize = 64 * 1024;

        #endregion

        #region Internal

        /// <summary>
        /// Reads all individually accessible tables, including registry-backed SSDT instances.
        /// </summary>
        /// <returns>The tables and any known omissions or failures.</returns>
        internal static ACPITableReadResult ReadAll()
        {
            using var hive = new WindowsACPIRegistryKey(RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Default));

            return ReadAll(hive, ACPIRegistryPath, new WindowsACPIFirmwareSource());
        }

        /// <summary>
        /// Combines table instances from a registry subtree with the remaining signatures exposed by firmware.
        /// </summary>
        /// <param name="hive">The registry hive containing the ACPI table tree.</param>
        /// <param name="registryPath">The ACPI table root relative to the hive.</param>
        /// <param name="firmware">The firmware table source.</param>
        /// <returns>The combined tables and any known omissions or failures.</returns>
        internal static ACPITableReadResult ReadAll(IWindowsACPIRegistryKey hive, string registryPath, IWindowsACPIFirmwareSource firmware)
        {
            var tables = new List<ACPITable>();
            var issues = new List<ACPITableReadIssue>();

            ReadRegistryTables(hive, registryPath, tables, issues);

            return CompleteRead(firmware, tables, issues);
        }

        /// <summary>
        /// Supplements individually available ACPI tables with firmware API results.
        /// </summary>
        /// <param name="firmware">The firmware table source.</param>
        /// <param name="tables">The table instances already collected from the registry.</param>
        /// <param name="issues">The issues already reported by the registry reader.</param>
        /// <returns>The combined tables and known omissions.</returns>
        internal static ACPITableReadResult CompleteRead(
            IWindowsACPIFirmwareSource firmware,
            List<ACPITable> tables,
            List<ACPITableReadIssue> issues)
        {
            ReadFirmwareTables(firmware, tables, issues);

            if (!tables.Any(table => table.Signature == "DSDT"))
            {
                issues.Add(new ACPITableReadIssue("DSDT", ACPITableReadIssueReason.MissingInstances));
            }

            return new ACPITableReadResult(tables.AsReadOnly(), issues.AsReadOnly());
        }

        /// <summary>
        /// Reads distinct table instances below an ACPI registry root.
        /// </summary>
        /// <param name="hive">The registry hive containing the ACPI table tree.</param>
        /// <param name="registryPath">The path of the ACPI table root.</param>
        /// <param name="tables">The collection receiving valid tables.</param>
        /// <param name="issues">The collection receiving enumeration and read errors.</param>
        internal static void ReadRegistryTables(
            IWindowsACPIRegistryKey hive,
            string registryPath,
            List<ACPITable> tables,
            List<ACPITableReadIssue> issues)
        {
            try
            {
                using var root = hive.OpenSubKey(registryPath);

                if (root == null)
                {
                    issues.Add(new ACPITableReadIssue(registryPath, ACPITableReadIssueReason.EnumerationFailed));
                    return;
                }

                ReadRegistryKey(root, "Registry", tables, issues);
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or SecurityException)
            {
                issues.Add(new ACPITableReadIssue(registryPath, ACPITableReadIssueReason.EnumerationFailed));
            }
        }

        #endregion

        #region Private

        /// <summary>
        /// Traverses one registry branch and preserves each binary table instance separately.
        /// </summary>
        /// <param name="key">The open registry key containing ACPI table values or subkeys.</param>
        /// <param name="path">The table-instance path corresponding to the key.</param>
        /// <param name="tables">The collection receiving valid tables.</param>
        /// <param name="issues">The collection receiving invalid tables and read errors.</param>
        private static void ReadRegistryKey(
            IWindowsACPIRegistryKey key,
            string path,
            List<ACPITable> tables,
            List<ACPITableReadIssue> issues)
        {
            try
            {
                // Enumerate the binary values in this key as individual tables.
                foreach (var valueName in key.GetValueNames())
                {
                    if (!key.TryReadBinaryValue(valueName, out var data))
                    {
                        continue;
                    }

                    var name = path + "/" + valueName;

                    if (ACPITableValidator.TryCreate(name, data, out var table))
                    {
                        tables.Add(table);
                    }
                    else
                    {
                        issues.Add(new ACPITableReadIssue(name, data != null && data.Length > ACPITableValidator.MaximumTableSize
                            ? ACPITableReadIssueReason.TooLarge
                            : ACPITableReadIssueReason.InvalidTable));
                    }
                }

                // Recurse into any child keys to find additional tables.
                foreach (var childName in key.GetSubKeyNames())
                {
                    using var child = key.OpenSubKey(childName);

                    if (child == null)
                    {
                        issues.Add(new ACPITableReadIssue(path + "/" + childName, ACPITableReadIssueReason.ReadFailed));
                        continue;
                    }

                    ReadRegistryKey(child, path + "/" + childName, tables, issues);
                }
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or SecurityException)
            {
                issues.Add(new ACPITableReadIssue(path, ACPITableReadIssueReason.ReadFailed));
            }
        }

        /// <summary>
        /// Enumerates the remaining ACPI signatures through the Windows firmware API.
        /// </summary>
        private static void ReadFirmwareTables(
            IWindowsACPIFirmwareSource firmware,
            List<ACPITable> tables,
            List<ACPITableReadIssue> issues)
        {
            if (!TryEnumerateSignatures(firmware, out var identifiers))
            {
                issues.Add(new ACPITableReadIssue("Windows firmware API", ACPITableReadIssueReason.EnumerationFailed));
                return;
            }

            var counts = new Dictionary<string, int>(StringComparer.Ordinal);

            // Count the number of instances for each signature, since GetSystemFirmwareTable only returns the first instance.
            for (int index = 0; index < identifiers.Length; index += 4)
            {
                var signature = Encoding.ASCII.GetString(identifiers, index, 4);

                if (!counts.TryGetValue(signature, out var count))
                {
                    count = 0;
                }

                counts[signature] = count + 1;
            }

            // Read each signature and ensure that the expected number of instances is present.
            foreach (var pair in counts.OrderBy(pair => pair.Key, StringComparer.Ordinal))
            {
                var available = tables.Count(table => table.Signature == pair.Key);

                if (available >= pair.Value)
                {
                    continue;
                }

                // GetSystemFirmwareTable exposes only the first instance of a repeated signature.
                if (TryReadFirmwareTable(firmware, pair.Key, out var table, out var issue))
                {
                    if (!tables.Any(existing => existing.Signature == table.Signature && existing.Data.SequenceEqual(table.Data)))
                    {
                        tables.Add(table);

                        ++available;
                    }
                }
                else if (issue != null)
                {
                    issues.Add(issue);
                }

                if (available < pair.Value)
                {
                    issues.Add(new ACPITableReadIssue(pair.Key, ACPITableReadIssueReason.MissingInstances));
                }
            }
        }

        /// <summary>
        /// Enumerates the ACPI table signatures through the Windows firmware API.
        /// </summary>
        private static bool TryEnumerateSignatures(IWindowsACPIFirmwareSource firmware, out byte[] identifiers)
        {
            identifiers = Array.Empty<byte>();

            var size = firmware.Enumerate(null, 0);

            if (size == 0 || size > MaximumEnumerationSize || size % 4 != 0)
            {
                return false;
            }

            identifiers = new byte[(int)size];

            var actual = firmware.Enumerate(identifiers, size);

            if (actual == 0 || actual > size || actual % 4 != 0)
            {
                identifiers = Array.Empty<byte>();
                return false;
            }

            if (actual < size)
            {
                Array.Resize(ref identifiers, (int)actual);
            }

            return true;
        }

        /// <summary>
        /// Reads the first Windows firmware-table instance for a signature.
        /// </summary>
        private static bool TryReadFirmwareTable(
            IWindowsACPIFirmwareSource firmware,
            string signature,
            out ACPITable table,
            out ACPITableReadIssue issue)
        {
            table = null;
            issue = null;

            var identifier = BitConverter.ToUInt32(Encoding.ASCII.GetBytes(signature), 0);

            var size = firmware.Read(identifier, null, 0);

            if (size == 0)
            {
                issue = new ACPITableReadIssue(signature, ACPITableReadIssueReason.ReadFailed);
                return false;
            }

            if (size > ACPITableValidator.MaximumTableSize)
            {
                issue = new ACPITableReadIssue(signature, ACPITableReadIssueReason.TooLarge);
                return false;
            }

            var data = new byte[(int)size];

            var actual = firmware.Read(identifier, data, size);

            if (actual == 0 || actual > ACPITableValidator.MaximumTableSize)
            {
                issue = new ACPITableReadIssue(signature, ACPITableReadIssueReason.ReadFailed);
                return false;
            }

            if (actual > data.Length)
            {
                data   = new byte[(int)actual];
                actual = firmware.Read(identifier, data, actual);
            }

            if (actual == 0 || actual > data.Length)
            {
                issue = new ACPITableReadIssue(signature, ACPITableReadIssueReason.ReadFailed);
                return false;
            }

            if (actual < data.Length)
            {
                Array.Resize(ref data, (int)actual);
            }

            if (!ACPITableValidator.TryCreate("Windows firmware API/" + signature, data, out table))
            {
                issue = new ACPITableReadIssue(signature, ACPITableReadIssueReason.InvalidTable);
                return false;
            }

            return true;
        }

        #endregion
    }
}

#pragma warning restore CA1416
