// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Provider;

namespace BlackSharp.Hardware.Tests.Provider.Linux
{
    /// <summary>
    /// Verifies the behavior of Linux mainboard hardware provider.
    /// </summary>
    [TestClass]
    public sealed class LinuxMainboardHardwareProviderTests
    {
        #region Public

        /// <summary>
        /// Verifies that Linux discovery filters known hwmon devices through metadata.
        /// </summary>
        [TestMethod]
        public void DiscoverLinuxHardware()
        {
            // Arrange
            var root = CreateTemporaryHwmonRoot();

            try
            {
                CreateHwmonDevice(root, "hwmon0", "nct6798");
                CreateHwmonDevice(root, "hwmon1", "dell_smm");
                CreateHwmonDevice(root, "hwmon2", "custom_board_monitor");

                var provider = new MainboardHardwareProvider(new MainboardHardwareProviderOptions
                {
                    LinuxHwmonPath = root,
                });

                // Act
                var hardware = provider.DiscoverLinuxHardware(root);

                // Assert
                Assert.AreEqual(1                     , hardware.Count          );
                Assert.AreEqual(HardwareType.Other    , hardware[0].HardwareType);
                Assert.AreEqual("custom_board_monitor", hardware[0].Name        );

                Assert.IsFalse(hardware.Any(item => item.Name == "nct6798"));
                Assert.IsFalse(hardware.Any(item => item.Name == "dell_smm"));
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
            var path = Path.Combine(Path.GetTempPath(), "BlackSharp.Hardware.Mainboard.Linux.Tests", Guid.NewGuid().ToString("N"));

            Directory.CreateDirectory(path);

            return path;
        }

        #endregion

    }
}
