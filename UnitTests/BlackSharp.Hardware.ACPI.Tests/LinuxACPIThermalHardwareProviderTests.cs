// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Abstractions.Interfaces;
using BlackSharp.Hardware.Abstractions.Units;
using BlackSharp.Hardware.ACPI.Linux;
using BlackSharp.Hardware.ACPI.Provider;
using PlatformOperatingSystem = BlackSharp.Core.Platform.OperatingSystem;

namespace BlackSharp.Hardware.ACPI.Tests.Linux
{
    /// <summary>
    /// Verifies Linux ACPI-zone selection and current-temperature readings.
    /// </summary>
    [TestClass]
    public sealed class LinuxACPIThermalHardwareProviderTests
    {
        #region Public

        /// <summary>
        /// Verifies that only ACPI zones become ACPI hardware and refresh their readings.
        /// </summary>
        [TestMethod]
        public void DiscoversOnlyACPIZonesAndRefreshesTemperature()
        {
            // Arrange
            var root = Path.Combine(Path.GetTempPath(), "BlackSharp-ACPI-" + Guid.NewGuid().ToString("N"));

            try
            {
                var acpi = CreateZone(root, "thermal_zone0", "acpitz", "27800");
                CreateZone(root, "thermal_zone1", "x86_pkg_temp", "33000");

                var provider = new ACPIHardwareProvider(new ACPIHardwareProviderOptions
                {
                    LinuxThermalRootPath = root,
                });

                // Act
                var hardware = provider.DiscoverLinuxHardware();

                // Assert
                Assert.HasCount(1, hardware);

                Assert.AreEqual(HardwareType.ACPI, hardware[0].HardwareType);
                Assert.AreEqual(27.8D, hardware[0].Sensors[0].Value);

                // Act
                File.WriteAllText(Path.Combine(acpi, "temp"), "30125");
                hardware[0].Refresh();

                // Assert
                Assert.AreEqual(30.125D, hardware[0].Sensors[0].Value);
            }
            finally
            {
                if (Directory.Exists(root))
                {
                    Directory.Delete(root, true);
                }
            }
        }

        /// <summary>
        /// Verifies that unavailable and implausible readings do not become valid sensor values.
        /// </summary>
        [TestMethod]
        public void RejectsInvalidTemperatureAndClearsFailedRefresh()
        {
            // Arrange
            var root = Path.Combine(Path.GetTempPath(), "BlackSharp-ACPI-" + Guid.NewGuid().ToString("N"));

            try
            {
                var acpi = CreateZone(root, "thermal_zone0", "acpitz", "42000");
                CreateZone(root, "thermal_zone1", "acpitz", "-274000");

                var hardware = LinuxACPIThermalHardwareProvider.DiscoverHardware(root);

                // Act
                File.WriteAllText(Path.Combine(acpi, "temp"), "not-a-temperature");
                hardware[0].Refresh();

                // Assert
                Assert.HasCount(1, hardware);

                Assert.IsFalse(((LinuxACPIThermalHardware)hardware[0]).LastRefreshSucceeded);

                Assert.IsNull(hardware[0].Sensors[0].Value);
            }
            finally
            {
                if (Directory.Exists(root))
                {
                    Directory.Delete(root, true);
                }
            }
        }

        /// <summary>
        /// Verifies that a zone with missing metadata does not hide the remaining ACPI zones.
        /// </summary>
        [TestMethod]
        public void DiscoversRemainingZonesWhenOneZoneHasNoTypeFile()
        {
            // Arrange
            var root = Path.Combine(Path.GetTempPath(), "BlackSharp-ACPI-" + Guid.NewGuid().ToString("N"));

            try
            {
                Directory.CreateDirectory(Path.Combine(root, "thermal_zone0"));
                CreateZone(root, "thermal_zone1", "acpitz", "34000");

                // Act
                var zone = LinuxACPIThermalHardwareProvider.DiscoverHardware(root).Single();

                // Assert
                Assert.AreEqual("ACPI thermal_zone1", zone.Name);
                Assert.AreEqual(34D, zone.Sensors.Single().Value);
            }
            finally
            {
                if (Directory.Exists(root))
                {
                    Directory.Delete(root, true);
                }
            }
        }

        /// <summary>
        /// Verifies that deleting the temperature file clears a previously good sample.
        /// </summary>
        [TestMethod]
        public void MissingTemperatureClearsTheExistingSample()
        {
            // Arrange
            var root = Path.Combine(Path.GetTempPath(), "BlackSharp-ACPI-" + Guid.NewGuid().ToString("N"));

            try
            {
                var path = CreateZone(root, "thermal_zone0", "acpitz", "27000");
                var zone = (LinuxACPIThermalHardware)LinuxACPIThermalHardwareProvider.DiscoverHardware(root).Single();

                File.Delete(Path.Combine(path, "temp"));

                // Act
                zone.Refresh();

                // Assert
                Assert.IsFalse(zone.LastRefreshSucceeded);
                Assert.IsNull(zone.Sensors.Single().Value);
            }
            finally
            {
                if (Directory.Exists(root))
                {
                    Directory.Delete(root, true);
                }
            }
        }

        /// <summary>
        /// Verifies disclosure of only temperature data after a zone with an unreadable temperature is rejected.
        /// </summary>
        [TestMethod]
        public void ReportsStableTemperatureOnlyHardwareAfterDiscardingUnreadableZone()
        {
            // Arrange
            var root = Path.Combine(Path.GetTempPath(), "BlackSharp-ACPI-" + Guid.NewGuid().ToString("N"));

            try
            {
                var unavailable = CreateZone(root, "thermal_zone0", "acpitz", "30000");
                var temperature = Path.Combine(unavailable, "temp");

                File.Delete(temperature);
                Directory.CreateDirectory(temperature);

                CreateZone(root, "thermal_zone1", "ACPiTZ", "35000");

                var provider = new ACPIHardwareProvider(new ACPIHardwareProviderOptions
                {
                    LinuxThermalRootPath = root,
                });

                // Act
                var first = DiscoverWithConfiguredRoot(provider).Single();
                var next  = DiscoverWithConfiguredRoot(provider).Single();

                // Assert
                Assert.AreEqual("ACPI thermal_zone1", first.Name);
                Assert.AreEqual("ACPI", first.Model);
                Assert.AreEqual(first.ID, next.ID);
                Assert.AreEqual(first.Sensors.Single().ID, next.Sensors.Single().ID);
                Assert.AreEqual(HardwareUnits.Celsius, next.Sensors.Single().Unit);
                Assert.AreEqual(35D, next.Sensors.Single().Value);

                Assert.IsEmpty(first.Information);
                Assert.IsEmpty(first.Controls);
                Assert.IsEmpty(first.SubHardware);

                Assert.AreEqual(string.Empty, first.Manufacturer);
                Assert.AreEqual(string.Empty, first.SerialNumber);
            }
            finally
            {
                if (Directory.Exists(root))
                {
                    Directory.Delete(root, true);
                }
            }
        }

        /// <summary>
        /// Verifies that a missing thermal-class directory does not produce a phantom sensor.
        /// </summary>
        [TestMethod]
        public void MissingThermalRootDoesNotCreateHardware()
        {
            // Arrange
            var provider = new ACPIHardwareProvider(new ACPIHardwareProviderOptions
            {
                LinuxThermalRootPath = Path.Combine(Path.GetTempPath(), "BlackSharp-ACPI-" + Guid.NewGuid().ToString("N")),
            });

            // Act
            var hardware = DiscoverWithConfiguredRoot(provider);

            // Assert
            Assert.IsEmpty(hardware);
        }

        #endregion

        #region Private

        /// <summary>
        /// Runs configured Linux discovery through its public entry point when the current platform supports it.
        /// </summary>
        /// <param name="provider">The provider configured with a synthetic thermal root.</param>
        /// <returns>The hardware found in the synthetic root.</returns>
        private static IReadOnlyList<IHardware> DiscoverWithConfiguredRoot(ACPIHardwareProvider provider)
        {
            return PlatformOperatingSystem.IsLinux()
                 ? provider.DiscoverHardware()
                 : provider.DiscoverLinuxHardware();
        }

        /// <summary>
        /// Creates a synthetic Linux thermal-zone directory for a provider test.
        /// </summary>
        /// <param name="root">The synthetic thermal class directory.</param>
        /// <param name="name">The thermal-zone directory name.</param>
        /// <param name="type">The reported thermal-zone type.</param>
        /// <param name="temperature">The millidegree temperature.</param>
        /// <returns>The created thermal-zone path.</returns>
        private static string CreateZone(string root, string name, string type, string temperature)
        {
            var zone = Path.Combine(root, name);

            Directory.CreateDirectory(zone);

            File.WriteAllText(Path.Combine(zone, "type"), type);
            File.WriteAllText(Path.Combine(zone, "temp"), temperature);

            return zone;
        }

        #endregion
    }
}
