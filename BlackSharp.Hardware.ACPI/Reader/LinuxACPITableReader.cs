// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.ACPI.Models;
using System.Security;

namespace BlackSharp.Hardware.ACPI.Reader
{
    /// <summary>
    /// Reads static and dynamically installed Linux ACPI tables through sysfs.
    /// </summary>
    internal static class LinuxACPITableReader
    {
        #region Fields

        /// <summary>
        /// Locates the Linux kernel's raw ACPI table files.
        /// </summary>
        private const string DefaultTablesPath = "/sys/firmware/acpi/tables";

        #endregion

        #region Internal

        /// <summary>
        /// Reads ACPI tables from the system firmware-table directory.
        /// </summary>
        /// <returns>The tables and any known read failures.</returns>
        internal static ACPITableReadResult ReadAll()
        {
            return ReadAll(DefaultTablesPath);
        }

        /// <summary>
        /// Reads ACPI tables from a specified root, including its dynamic directory.
        /// </summary>
        /// <param name="tablesPath">The root containing the kernel-exposed ACPI tables.</param>
        /// <returns>The tables and any known read failures.</returns>
        internal static ACPITableReadResult ReadAll(string tablesPath)
        {
            var tables = new List<ACPITable>();
            var issues = new List<ACPITableReadIssue>();

            ReadDirectory(tablesPath, string.Empty, tables, issues);

            var dynamicPath = Path.Combine(tablesPath, "dynamic");

            if (Directory.Exists(dynamicPath))
            {
                ReadDirectory(dynamicPath, "dynamic/", tables, issues);
            }

            if (tables.Count == 0 && issues.Count == 0)
            {
                issues.Add(new ACPITableReadIssue(tablesPath, ACPITableReadIssueReason.EnumerationFailed));
            }

            return new ACPITableReadResult(tables.AsReadOnly(), issues.AsReadOnly());
        }

        #endregion

        #region Private

        /// <summary>
        /// Reads the table files directly in the specified sysfs directory.
        /// </summary>
        private static void ReadDirectory(
            string path,
            string namePrefix,
            List<ACPITable> tables,
            List<ACPITableReadIssue> issues)
        {
            string[] files;

            try
            {
                files = Directory.GetFiles(path);
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or SecurityException)
            {
                issues.Add(new ACPITableReadIssue(path, ACPITableReadIssueReason.EnumerationFailed));
                return;
            }

            Array.Sort(files, StringComparer.Ordinal);

            // Read each file in the directory and attempt to parse it as an ACPI table.
            foreach (var file in files)
            {
                var name = namePrefix + Path.GetFileName(file);

                try
                {
                    if (new FileInfo(file).Length > ACPITableValidator.MaximumTableSize)
                    {
                        issues.Add(new ACPITableReadIssue(name, ACPITableReadIssueReason.TooLarge));
                        continue;
                    }

                    var data = File.ReadAllBytes(file);

                    if (ACPITableValidator.TryCreate(name, data, out var table))
                    {
                        tables.Add(table);
                    }
                    else
                    {
                        issues.Add(new ACPITableReadIssue(name, data.Length > ACPITableValidator.MaximumTableSize
                            ? ACPITableReadIssueReason.TooLarge
                            : ACPITableReadIssueReason.InvalidTable));
                    }
                }
                catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or SecurityException)
                {
                    issues.Add(new ACPITableReadIssue(name, ACPITableReadIssueReason.ReadFailed));
                }
            }
        }

        #endregion
    }
}
