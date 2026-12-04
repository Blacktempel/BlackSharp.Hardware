// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.IO;
using BlackSharp.Hardware.CPU.Models;
using System.Globalization;

namespace BlackSharp.Hardware.CPU.Monitoring
{
    /// <summary>
    /// Reads Linux CPU sysfs data from the underlying device or platform.
    /// </summary>
    internal static class LinuxCPUSysfsReader
    {
        #region Public

        /// <summary>
        /// Reads the selected CPU metrics from sysfs.
        /// </summary>
        /// <param name="sysfsRoot">The sysfs root directory.</param>
        /// <param name="vendor">The CPU vendor used to identify matching hwmon devices.</param>
        /// <param name="packageID">The CPU package identifier.</param>
        /// <param name="processorIndexes">The logical processor indexes whose frequencies are needed.</param>
        /// <param name="readTemperatures">Whether to read hwmon temperature channels.</param>
        /// <param name="readPower">Whether to read package power.</param>
        /// <param name="readEnergy">Whether to read package energy.</param>
        /// <param name="snapshot">Receives the metrics read from sysfs.</param>
        /// <returns><see langword="true"/> when at least one requested reading is available; otherwise, <see langword="false"/>.</returns>
        public static bool TryRead(
            string sysfsRoot,
            CPUVendor vendor,
            int packageID,
            IEnumerable<int> processorIndexes,
            bool readTemperatures,
            bool readPower,
            bool readEnergy,
            out LinuxCPUSysfsSnapshot snapshot)
        {
            snapshot = new LinuxCPUSysfsSnapshot();

            if (string.IsNullOrWhiteSpace(sysfsRoot))
            {
                return false;
            }

            if (readTemperatures || readPower || readEnergy)
            {
                ReadHwmon(sysfsRoot, vendor, packageID, readTemperatures, readPower, readEnergy, snapshot);
            }

            ReadCpuFrequencies(sysfsRoot, processorIndexes, snapshot);

            return snapshot.HasValues;
        }

        #endregion

        #region Private

        /// <summary>
        /// Determines whether CPU hwmon name.
        /// </summary>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <param name="vendor">The detected hardware vendor.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool IsCpuHwmonName(string name, CPUVendor vendor)
        {
            if (vendor == CPUVendor.Intel)
            {
                return string.Equals(name, "coretemp", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(name, "x86_pkg_temp", StringComparison.OrdinalIgnoreCase);
            }

            if (vendor == CPUVendor.Amd)
            {
                return string.Equals(name, "k10temp", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(name, "zenpower", StringComparison.OrdinalIgnoreCase);
            }

            return false;
        }

        /// <summary>
        /// Processes matches package for the Linux CPU sysfs component.
        /// </summary>
        /// <param name="hwmonPath">The hwmon path used by the operation.</param>
        /// <param name="vendor">The detected hardware vendor.</param>
        /// <param name="packageID">The package identifier.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool MatchesPackage(string hwmonPath, CPUVendor vendor, int packageID)
        {
            // AMD k10temp instances already correspond to their PCI device. Intel coretemp exposes explicit package
            // labels and needs this additional filtering when a system contains multiple sockets.
            if (vendor != CPUVendor.Intel)
            {
                return true;
            }

            bool foundPackageLabel = false;

            // Match hwmon temperature labels to the requested package before accepting its sensor directory.
            foreach (var labelPath in FileUtilities.GetFilesOrEmpty(hwmonPath, "temp*_label"))
            {
                var label = FileUtilities.ReadAllTextOrEmpty(labelPath);

                if (!TryParseLabelIndex(label, "Package id ", out var labelPackageID))
                {
                    continue;
                }

                foundPackageLabel = true;

                if (labelPackageID == packageID)
                {
                    return true;
                }
            }

            // Older single-socket coretemp drivers omit package labels entirely; accept that unlabeled instance only
            // for package zero to avoid duplicating it for every detected socket.
            return !foundPackageLabel && packageID == 0;
        }

        /// <summary>
        /// Reads CPU frequencies from the underlying device or platform.
        /// </summary>
        /// <param name="sysfsRoot">The sysfs root used by the operation.</param>
        /// <param name="processorIndexes">The processor indexes used by the operation.</param>
        /// <param name="snapshot">The snapshot used by the operation.</param>
        private static void ReadCpuFrequencies(string sysfsRoot, IEnumerable<int> processorIndexes, LinuxCPUSysfsSnapshot snapshot)
        {
            if (processorIndexes == null)
            {
                return;
            }

            // Read the current frequency of every logical processor and retain valid positive samples.
            foreach (var processorIndex in processorIndexes.Distinct())
            {
                var path = Path.Combine(
                    sysfsRoot,
                    "devices",
                    "system",
                    "cpu",
                    "cpu" + processorIndex.ToString(CultureInfo.InvariantCulture),
                    "cpufreq",
                    "scaling_cur_freq");

                if (TryReadNumber(path, out var kilohertz) && kilohertz > 0)
                {
                    snapshot.ProcessorClockHertz[processorIndex] = kilohertz * 1000D;
                }
            }
        }

        /// <summary>
        /// Reads requested metrics from the hwmon directories associated with the package.
        /// </summary>
        /// <param name="sysfsRoot">The sysfs root used by the operation.</param>
        /// <param name="vendor">The detected hardware vendor.</param>
        /// <param name="packageID">The package identifier.</param>
        /// <param name="readTemperatures">Whether to read temperature channels.</param>
        /// <param name="readPower">Whether to read package power.</param>
        /// <param name="readEnergy">Whether to read package energy.</param>
        /// <param name="snapshot">The snapshot used by the operation.</param>
        private static void ReadHwmon(
            string sysfsRoot,
            CPUVendor vendor,
            int packageID,
            bool readTemperatures,
            bool readPower,
            bool readEnergy,
            LinuxCPUSysfsSnapshot snapshot)
        {
            // Match hwmon channels by label before falling back to index order, since kernel drivers may reorder optional CPU sensors.
            var hwmonRoot = Path.Combine(sysfsRoot, "class", "hwmon");

            var matchingPaths = FileUtilities.GetDirectoriesOrEmpty(hwmonRoot, "hwmon*")
                .Where(path => IsCpuHwmonName(FileUtilities.ReadAllTextOrEmpty(Path.Combine(path, "name")), vendor))
                .Where(path => MatchesPackage(path, vendor, packageID))
                .ToArray();

            if (vendor == CPUVendor.Amd && matchingPaths.Length > 1)
            {
                matchingPaths = packageID >= 0 && packageID < matchingPaths.Length
                    ? new[] { matchingPaths[packageID] }
                    : Array.Empty<string>();
            }

            // Merge temperature, power and energy telemetry from every hwmon source assigned to this package.
            foreach (var hwmonPath in matchingPaths)
            {
                if (readTemperatures)
                {
                    ReadHwmonTemperatures(hwmonPath, vendor, snapshot);
                }

                if (readPower && !snapshot.PackagePowerWatts.HasValue)
                {
                    snapshot.PackagePowerWatts = ReadHwmonScalar(hwmonPath, "power", 0.000001D);
                }

                if (readEnergy && !snapshot.PackageEnergyJoules.HasValue)
                {
                    snapshot.PackageEnergyJoules = ReadHwmonScalar(hwmonPath, "energy", 0.000001D);
                }
            }
        }

        /// <summary>
        /// Reads the first available value of a scalar metric in an hwmon directory.
        /// </summary>
        /// <param name="hwmonPath">The hwmon path used by the operation.</param>
        /// <param name="kind">The kind used by the operation.</param>
        /// <param name="scale">The scale used by the operation.</param>
        /// <returns>The scaled metric, or <see langword="null"/> when no candidate file can be read.</returns>
        private static double? ReadHwmonScalar(string hwmonPath, string kind, double scale)
        {
            // Some hwmon drivers publish only averaged power, whereas others provide an instantaneous input. Prefer
            // the latter by enumerating it first but retain the average file as a compatible fallback.
            var candidates = kind == "power"
                ? FileUtilities.GetFilesOrEmpty(hwmonPath, "power*_input")
                    .Concat(FileUtilities.GetFilesOrEmpty(hwmonPath, "power*_average"))
                : FileUtilities.GetFilesOrEmpty(hwmonPath, kind + "*_input");

            // Return the first readable candidate in preference order.
            foreach (var path in candidates)
            {
                if (TryReadNumber(path, out var rawValue))
                {
                    // sysfs uses integer base units such as millidegrees or microwatts; scale before publishing.
                    return rawValue * scale;
                }
            }

            return null;
        }

        /// <summary>
        /// Reads hwmon temperatures from the underlying device or platform.
        /// </summary>
        /// <param name="hwmonPath">The hwmon path used by the operation.</param>
        /// <param name="vendor">The detected hardware vendor.</param>
        /// <param name="snapshot">The snapshot used by the operation.</param>
        private static void ReadHwmonTemperatures(string hwmonPath, CPUVendor vendor, LinuxCPUSysfsSnapshot snapshot)
        {
            // Pair each tempN_input value with its optional label and normalize millidegrees to degrees Celsius.
            foreach (var inputPath in FileUtilities.GetFilesOrEmpty(hwmonPath, "temp*_input"))
            {
                if (!TryReadNumber(inputPath, out var rawValue))
                {
                    continue;
                }

                var prefix = Path.GetFileName(inputPath);
                var suffixIndex = prefix.IndexOf("_input", StringComparison.Ordinal);

                if (suffixIndex <= 4)
                {
                    continue;
                }

                var channel = prefix.Substring(0, suffixIndex);
                var label   = FileUtilities.ReadAllTextOrEmpty(Path.Combine(hwmonPath, channel + "_label"));
                var value   = rawValue * 0.001D;

                if (vendor == CPUVendor.Intel)
                {
                    if (TryParseLabelIndex(label, "Core ", out var coreID))
                    {
                        snapshot.CoreTemperatures[coreID] = value;
                    }
                    else if (label.StartsWith("Package id ", StringComparison.OrdinalIgnoreCase)
                          || !snapshot.PackageTemperature.HasValue)
                    {
                        snapshot.PackageTemperature = value;
                    }

                    continue;
                }

                if (string.Equals(label, "Tctl", StringComparison.OrdinalIgnoreCase))
                {
                    snapshot.TctlTemperature = value;
                }
                else if (string.Equals(label, "Tdie", StringComparison.OrdinalIgnoreCase))
                {
                    snapshot.TdieTemperature = value;
                }
                else if (string.Equals(label, "Tctl/Tdie", StringComparison.OrdinalIgnoreCase))
                {
                    snapshot.TctlTdieTemperature = value;
                }
                else if (TryParseLabelIndex(label, "Tccd", out var ccdNumber)
                      && ccdNumber > 0)
                {
                    snapshot.CcdTemperatures[ccdNumber - 1] = value;
                }
                else if (!snapshot.TctlTdieTemperature.HasValue)
                {
                    snapshot.TctlTdieTemperature = value;
                }
            }
        }

        /// <summary>
        /// Attempts to parse label index.
        /// </summary>
        /// <param name="label">The label used by the operation.</param>
        /// <param name="prefix">The prefix used by the operation.</param>
        /// <param name="value">When this method returns, contains the value result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryParseLabelIndex(string label, string prefix, out int value)
        {
            value = 0;

            return !string.IsNullOrWhiteSpace(label)
                && label.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)
                && int.TryParse(
                    label.Substring(prefix.Length).Trim(),
                    NumberStyles.None,
                    CultureInfo.InvariantCulture,
                    out value);
        }

        /// <summary>
        /// Attempts to read number.
        /// </summary>
        /// <param name="path">The platform path identifying the target resource.</param>
        /// <param name="value">When this method returns, contains the value result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryReadNumber(string path, out double value)
        {
            return FileUtilities.TryReadDouble(path, out value);
        }

        #endregion
    }

}
