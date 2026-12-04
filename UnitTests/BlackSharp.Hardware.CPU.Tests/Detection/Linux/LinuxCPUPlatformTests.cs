// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.CPU.Detection;
using BlackSharp.Hardware.CPU.Models;
using BlackSharp.Hardware.CPU.Monitoring;

namespace BlackSharp.Hardware.CPU.Tests.Detection.Linux
{
    /// <summary>
    /// Verifies the behavior of Linux CPU platform.
    /// </summary>
    [TestClass]
    public sealed class LinuxCPUPlatformTests
    {
        #region Public

        /// <summary>
        /// Verifies that CPU list parser expands ranges and removes duplicates.
        /// </summary>
        [TestMethod]
        public void CpuListParserExpandsRangesAndRemovesDuplicates()
        {
            // Act and assert
            CollectionAssert.AreEqual(
                new[] { 0, 1, 2, 3, 7, 9, 10 },
                CPUDetector.ParseLinuxCpuList("0-3,7,9-10,3").ToArray());
        }

        /// <summary>
        /// Verifies that CPU list parser ignores invalid and out of range entries.
        /// </summary>
        [TestMethod]
        public void CpuListParserIgnoresInvalidAndOutOfRangeEntries()
        {
            // Act and assert
            CollectionAssert.AreEqual(
                new[] { 2, 4, 5 },
                CPUDetector.ParseLinuxCpuList("-1,2,4-5,7-3,1024,bad").ToArray());
        }

        /// <summary>
        /// Verifies that discovery filters online CPUs by process affinity.
        /// </summary>
        [TestMethod]
        public void LinuxTargetEnumerationIntersectsOnlineProcessorsWithProcessAffinity()
        {
            // Arrange
            var root = CreateTemporaryDirectory();

            try
            {
                WriteFile(root, "online", "2,7,63-65,129");
                WriteFile(root, "status", "Name:\ttest\nCpus_allowed:\tff\nCpus_allowed_list:\t2,5,64-65,129");

                // Act
                var targets = CPUDetector.EnumerateLinuxTargets(
                    Path.Combine(root, "online"),
                    Path.Combine(root, "status"),
                    2);

                // Assert
                CollectionAssert.AreEqual(
                    new[] { 2, 64, 65, 129 },
                    targets.Select(target => target.Group * 64 + target.Number).ToArray());
            }
            finally
            {
                Directory.Delete(root, true);
            }
        }

        /// <summary>
        /// Verifies the process-affinity, system-wide and processor-count fallbacks when a CPU list is unavailable.
        /// </summary>
        [TestMethod]
        public void LinuxTargetEnumerationUsesTheAvailableTopologySource()
        {
            // Arrange
            var root = CreateTemporaryDirectory();

            try
            {
                var onlinePath = Path.Combine(root, "online");
                var statusPath = Path.Combine(root, "status");
                WriteFile(root, "online", "14,77");
                WriteFile(root, "status", "Cpus_allowed_list:\t12,1023");

                // Act
                var onlyOnline   = CPUDetector.EnumerateLinuxTargets(onlinePath, statusPath + ".missing", 2);
                var onlyAffinity = CPUDetector.EnumerateLinuxTargets(onlinePath + ".missing", statusPath, 2);
                var fallback     = CPUDetector.EnumerateLinuxTargets(onlinePath + ".missing", statusPath + ".missing", 2);

                // Assert
                CollectionAssert.AreEqual(new[] { 14, 77 }, onlyOnline.Select(target => target.Group * 64 + target.Number).ToArray());
                CollectionAssert.AreEqual(new[] { 12, 1023 }, onlyAffinity.Select(target => target.Group * 64 + target.Number).ToArray());
                CollectionAssert.AreEqual(new[] { 0, 1 }, fallback.Select(target => target.Group * 64 + target.Number).ToArray());
            }
            finally
            {
                Directory.Delete(root, true);
            }
        }

        /// <summary>
        /// Verifies that proc stat parser maps Linux counters to monitor samples.
        /// </summary>
        [TestMethod]
        public void ProcStatParserMapsLinuxCountersToMonitorSamples()
        {
            // Arrange
            var lines = new[]
            {
                "cpu  100 5 30 200 10 4 6 2 0 0",
                "cpu0 100 5 30 200 10 4 6 2 0 0",
                "cpu2 20 1 8 90 2 1 3 0 0 0",
                "intr 12345",
            };

            // Act and assert
            Assert.IsTrue(CPUPerformanceReader.TryParseLinux(lines, 3, out var samples));
            Assert.AreEqual(3, samples.Length);

            Assert.AreEqual(210L, samples[0].IdleTime     );
            Assert.AreEqual(252L, samples[0].KernelTime   );
            Assert.AreEqual(105L, samples[0].UserTime     );
            Assert.AreEqual(6L  , samples[0].DpcTime      );
            Assert.AreEqual(4L  , samples[0].InterruptTime);

            Assert.AreEqual(92L , samples[2].IdleTime  );
            Assert.AreEqual(104L, samples[2].KernelTime);
            Assert.AreEqual(21L , samples[2].UserTime  );
        }

        /// <summary>
        /// Verifies that the proc-stat parser rejects input missing per-processor rows.
        /// </summary>
        [TestMethod]
        public void ProcStatParserRejectsInputWithoutPerProcessorRows()
        {
            // Act and assert
            Assert.IsFalse(
                CPUPerformanceReader.TryParseLinux(
                    new[] { "cpu  100 5 30 200" },
                    1,
                    out var samples));
            Assert.AreEqual(0, samples.Length);
        }

        /// <summary>
        /// Verifies that sparse CPU rows retain their indices.
        /// </summary>
        [TestMethod]
        public void ProcStatParserSkipsMalformedRowsAndSaturatesCumulativeCounters()
        {
            // Arrange
            var rows = new[]
            {
                "cpu2 9223372036854775805 5 4 9223372036854775805 5",
                "cpu0 99 5 -3 80",
                "cpu12 20 1 8 90",
                "cpu1 14 1 5 90",
            };

            // Act
            var parsed = CPUPerformanceReader.TryParseLinux(rows, 3, out var samples);

            // Assert
            Assert.IsTrue(parsed);
            Assert.HasCount(3, samples);

            Assert.AreEqual(0L, samples[0].UserTime);
            Assert.AreEqual(15L, samples[1].UserTime);
            Assert.AreEqual(95L, samples[1].KernelTime);
            Assert.AreEqual(long.MaxValue, samples[2].UserTime);
            Assert.AreEqual(long.MaxValue, samples[2].IdleTime);
            Assert.AreEqual(long.MaxValue, samples[2].KernelTime);
        }

        /// <summary>
        /// Verifies that the sysfs reader maps Intel hwmon, clock values and omits unrequested metrics.
        /// </summary>
        [TestMethod]
        public void SysfsReaderMapsIntelHwmonAndCpuFrequency()
        {
            // Arrange
            var root = CreateTemporaryDirectory();

            try
            {
                var hwmon   = Path.Combine(root, "class", "hwmon", "hwmon0");
                var cpufreq = Path.Combine(root, "devices", "system", "cpu", "cpu0", "cpufreq");

                Directory.CreateDirectory(hwmon);
                Directory.CreateDirectory(cpufreq);

                WriteFile(hwmon, "name", "coretemp");
                WriteFile(hwmon, "temp1_label", "Package id 0");
                WriteFile(hwmon, "temp1_input", "51000");
                WriteFile(hwmon, "temp2_label", "Core 0");
                WriteFile(hwmon, "temp2_input", "47500");
                WriteFile(hwmon, "power1_input", "65000000");
                WriteFile(hwmon, "energy1_input", "12500000");
                WriteFile(cpufreq, "scaling_cur_freq", "4200000");

                // Act
                var hasMetrics = LinuxCPUSysfsReader.TryRead(
                    root,
                    CPUVendor.Intel,
                    0,
                    new[] { 0 },
                    true,
                    true,
                    true,
                    out var snapshot);

                // Assert
                Assert.IsTrue(hasMetrics);
                Assert.AreEqual(51D        , snapshot.PackageTemperature.Value , 0.0001D);
                Assert.AreEqual(47.5D      , snapshot.CoreTemperatures[0]      , 0.0001D);
                Assert.AreEqual(65D        , snapshot.PackagePowerWatts.Value  , 0.0001D);
                Assert.AreEqual(12.5D      , snapshot.PackageEnergyJoules.Value, 0.0001D);
                Assert.AreEqual(4200000000D, snapshot.ProcessorClockHertz[0]   , 0.1D   );

                // Act
                var hasEnergyOnly = LinuxCPUSysfsReader.TryRead(
                    root,
                    CPUVendor.Intel,
                    0,
                    Array.Empty<int>(),
                    false,
                    false,
                    true,
                    out var energyOnly);

                // Assert
                Assert.IsTrue(hasEnergyOnly);

                Assert.AreEqual(12.5D, energyOnly.PackageEnergyJoules.Value, 0.0001D);

                Assert.IsFalse(energyOnly.PackagePowerWatts.HasValue);
                Assert.IsFalse(energyOnly.PackageTemperature.HasValue);

                Assert.AreEqual(0, energyOnly.CoreTemperatures.Count);
                Assert.AreEqual(0, energyOnly.ProcessorClockHertz.Count);
            }
            finally
            {
                Directory.Delete(root, true);
            }
        }

        /// <summary>
        /// Verifies that sysfs reader maps AMD temperature labels.
        /// </summary>
        [TestMethod]
        public void SysfsReaderMapsAmdTemperatureLabels()
        {
            // Arrange
            var root = CreateTemporaryDirectory();

            try
            {
                var hwmon = Path.Combine(root, "class", "hwmon", "hwmon0");

                Directory.CreateDirectory(hwmon);

                WriteFile(hwmon, "name", "k10temp");
                WriteFile(hwmon, "temp1_label", "Tctl");
                WriteFile(hwmon, "temp1_input", "62000");
                WriteFile(hwmon, "temp2_label", "Tdie");
                WriteFile(hwmon, "temp2_input", "58000");
                WriteFile(hwmon, "temp3_label", "Tccd1");
                WriteFile(hwmon, "temp3_input", "55000");

                // Act
                var hasTemperatures = LinuxCPUSysfsReader.TryRead(
                    root,
                    CPUVendor.Amd,
                    0,
                    Array.Empty<int>(),
                    true,
                    false,
                    false,
                    out var snapshot);

                // Assert
                Assert.IsTrue(hasTemperatures);

                Assert.AreEqual(62D, snapshot.TctlTemperature.Value, 0.0001D);
                Assert.AreEqual(58D, snapshot.TdieTemperature.Value, 0.0001D);
                Assert.AreEqual(55D, snapshot.CcdTemperatures[0]   , 0.0001D);
            }
            finally
            {
                Directory.Delete(root, true);
            }
        }

        /// <summary>
        /// Verifies that a legacy unlabeled Intel hwmon device belongs to package zero only.
        /// </summary>
        [TestMethod]
        public void IntelHwmonDoesNotDuplicateUnlabeledDeviceAcrossPackages()
        {
            // Arrange
            var root = CreateTemporaryDirectory();

            try
            {
                var legacy = Path.Combine(root, "class", "hwmon", "hwmon0");
                var second = Path.Combine(root, "class", "hwmon", "hwmon1");

                Directory.CreateDirectory(legacy);
                Directory.CreateDirectory(second);
                WriteFile(legacy, "name"       , "coretemp");
                WriteFile(legacy, "temp1_input", "55000");
                WriteFile(second, "name"       , "coretemp");
                WriteFile(second, "temp1_label", "Package id 1");
                WriteFile(second, "temp1_input", "72000");
                WriteFile(second, "temp2_label", "Core 3");
                WriteFile(second, "temp2_input", "fault");

                // Act
                var firstFound  = LinuxCPUSysfsReader.TryRead(root, CPUVendor.Intel, 0, null, true, true, false, out var firstSnapshot);
                var secondFound = LinuxCPUSysfsReader.TryRead(root, CPUVendor.Intel, 1, null, true, true, false, out var secondSnapshot);
                var otherFound  = LinuxCPUSysfsReader.TryRead(root, CPUVendor.Intel, 2, null, true, true, false, out var otherSnapshot);

                // Assert
                Assert.IsTrue(firstFound);
                Assert.AreEqual(55D, firstSnapshot.PackageTemperature);
                Assert.IsNull(firstSnapshot.PackagePowerWatts);

                Assert.IsTrue(secondFound);
                Assert.AreEqual(72D, secondSnapshot.PackageTemperature);
                Assert.IsEmpty(secondSnapshot.CoreTemperatures);

                Assert.IsFalse(otherFound);
                Assert.IsNull(otherSnapshot.PackageTemperature);
            }
            finally
            {
                Directory.Delete(root, true);
            }
        }

        /// <summary>
        /// Verifies that combined AMD temperature and average-only power remain separate metrics.
        /// </summary>
        [TestMethod]
        public void AmdHwmonReadsCombinedTemperatureAndAverageOnlyPower()
        {
            // Arrange
            var root = CreateTemporaryDirectory();

            try
            {
                var hwmon = Path.Combine(root, "class", "hwmon", "hwmon0");
                Directory.CreateDirectory(hwmon);
                WriteFile(hwmon, "name"          , "zenpower");
                WriteFile(hwmon, "temp1_label"   , "Tctl/Tdie");
                WriteFile(hwmon, "temp1_input"   , "53000");
                WriteFile(hwmon, "power1_input"  , "unavailable");
                WriteFile(hwmon, "power1_average", "42000000");

                // Act
                var found = LinuxCPUSysfsReader.TryRead(root, CPUVendor.Amd, 0, null, true, true, false, out var snapshot);

                // Assert
                Assert.IsTrue(found);
                Assert.AreEqual(53D, snapshot.TctlTdieTemperature);

                Assert.IsNull(snapshot.TctlTemperature);
                Assert.IsNull(snapshot.TdieTemperature);

                Assert.AreEqual(42D, snapshot.PackagePowerWatts);
            }
            finally
            {
                Directory.Delete(root, true);
            }
        }

        #endregion

        #region Private

        /// <summary>
        /// Verifies that create temporary directory.
        /// </summary>
        /// <returns>A new temporary directory instance.</returns>
        private static string CreateTemporaryDirectory()
        {
            var path = Path.Combine(Path.GetTempPath(), "BlackSharp.Hardware.CPU.Tests", Guid.NewGuid().ToString("N"));

            Directory.CreateDirectory(path);

            return path;
        }

        /// <summary>
        /// Verifies that write file.
        /// </summary>
        /// <param name="directory">The directory used by the operation.</param>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <param name="value">The value to write to the target device or register.</param>
        private static void WriteFile(string directory, string name, string value)
        {
            File.WriteAllText(Path.Combine(directory, name), value);
        }

        #endregion
    }
}
