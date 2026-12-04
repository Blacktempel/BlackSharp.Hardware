// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.EmbeddedController.Provider;
using BlackSharp.Hardware.SuperIO.Access;

namespace BlackSharp.Hardware.EmbeddedController.Tests.Provider
{
    /// <summary>
    /// Verifies the behavior of Linux embedded controller hardware provider.
    /// </summary>
    [TestClass]
    public sealed class LinuxEmbeddedControllerHardwareProviderTests
    {
        #region Public

        /// <summary>
        /// Verifies that discover Linux hardware ignores embedded controller hwmon devices.
        /// </summary>
        [TestMethod]
        public void DiscoverLinuxHardware_IgnoresEmbeddedControllerHwmonDevices()
        {
            // Arrange
            var root = CreateTemporaryHwmonRoot();

            try
            {
                CreateHwmonDevice(root, "hwmon0", "dell_smm");
                CreateHwmonDevice(root, "hwmon1", "asusec");
                CreateHwmonDevice(root, "hwmon2", "nct6798");

                var options = new EmbeddedControllerHardwareProviderOptions();

                options.LinuxHwmonPath = root;

                // Act
                var hardware = new EmbeddedControllerHardwareProvider((IMainboardChipAccess)null, options)
                    .DiscoverLinuxHardware();

                // Assert
                Assert.AreEqual(0, hardware.Count);
            }
            finally
            {
                Directory.Delete(root, true);
            }
        }

        /// <summary>
        /// Verifies that the kernel cros_ec hwmon device supplies read-only sensor fallback data.
        /// </summary>
        [TestMethod]
        public void DiscoverLinuxHardware_UsesChromeOsEcHwmonFallback()
        {
            // Arrange
            var root = CreateTemporaryHwmonRoot();

            try
            {
                CreateHwmonDevice(root, "hwmon0", "cros_ec");

                var hwmon = Path.Combine(root, "hwmon0");

                File.WriteAllText(Path.Combine(hwmon, "temp1_input"), "42500");
                File.WriteAllText(Path.Combine(hwmon, "fan1_input"), "1200");

                var options = new EmbeddedControllerHardwareProviderOptions
                {
                    LinuxHwmonPath = root,
                };

                // Act
                var hardware = new EmbeddedControllerHardwareProvider((IMainboardChipAccess)null, options)
                    .DiscoverLinuxHardware();

                // Assert
                Assert.AreEqual(1, hardware.Count);
                Assert.AreEqual(HardwareType.EmbeddedController, hardware[0].HardwareType);
                Assert.AreEqual(2, hardware[0].Sensors.Count);
            }
            finally
            {
                Directory.Delete(root, true);
            }
        }

        #endregion

        #region Private

        /// <summary>
        /// Verifies that create hwmon device.
        /// </summary>
        /// <param name="root">The root used by the operation.</param>
        /// <param name="directoryName">The directory name used by the operation.</param>
        /// <param name="name">The human-readable name associated with the target object.</param>
        private static void CreateHwmonDevice(string root, string directoryName, string name)
        {
            var path = Path.Combine(root, directoryName);

            Directory.CreateDirectory(path);
            File.WriteAllText(Path.Combine(path, "name"), name);
        }

        /// <summary>
        /// Verifies that create temporary hwmon root.
        /// </summary>
        /// <returns>A new temporary hwmon root instance.</returns>
        private static string CreateTemporaryHwmonRoot()
        {
            var path = Path.Combine(Path.GetTempPath(), "BlackSharp.EmbeddedController.Linux.Tests", Guid.NewGuid().ToString("N"));

            Directory.CreateDirectory(path);

            return path;
        }

        #endregion

    }
}
