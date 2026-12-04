// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Driver.Interop.Structures;
using BlackSharp.Driver.Models;
using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.SuperIO.Access;
using BlackSharp.Hardware.SuperIO.Linux;
using BlackSharp.Hardware.SuperIO.Provider;
using BlackSharp.Hardware.SuperIO.Provider.SMBus;

namespace BlackSharp.Hardware.SuperIO.Tests.Provider.Linux
{
    /// <summary>
    /// Verifies the behavior of Linux super I/O hardware provider.
    /// </summary>
    [TestClass]
    public sealed class LinuxSuperIOHardwareProviderTests
    {
        #region Public

        /// <summary>
        /// Verifies that discover Linux hardware keeps unknown hwmon devices only.
        /// </summary>
        [TestMethod]
        public void DiscoverLinuxHardware_KeepsUnknownHwmonDevicesOnly()
        {
            // Arrange
            var root = CreateTemporaryHwmonRoot();

            try
            {
                CreateHwmonDevice(root, "hwmon0", "nct6798");
                CreateHwmonDevice(root, "hwmon1", "coretemp");
                CreateHwmonDevice(root, "hwmon2", "custom_board_monitor");
                CreateHwmonDevice(root, "hwmon3", "acpitz");

                // Act
                var hardware = new SuperIOHardwareProvider(new SuperIOHardwareProviderOptions())
                    .DiscoverLinuxHardware(root);

                // Assert
                Assert.AreEqual(1                     , hardware.Count          );
                Assert.AreEqual(HardwareType.Other    , hardware[0].HardwareType);
                Assert.AreEqual("custom_board_monitor", hardware[0].Name        );
                Assert.AreEqual(HardwareType.ACPI, LinuxHwmonDeviceClassifier.GetHardwareType("acpitz"));
            }
            finally
            {
                Directory.Delete(root, true);
            }
        }

        /// <summary>
        /// Verifies that discover Linux hardware adds SMBus super I/O devices to hwmon results.
        /// </summary>
        [TestMethod]
        public void DiscoverLinuxHardware_AddsSMBusSuperIoDevicesToHwmonResults()
        {
            // Arrange
            var root   = CreateTemporaryHwmonRoot();
            var access = new LinuxTestSMBusAccess();

            try
            {
                CreateHwmonDevice(root, "hwmon0", "nct6798");

                // Act
                var hardware = new SuperIOHardwareProvider(
                    null,
                    new SuperIOHardwareProviderOptions(),
                    new SMBusSuperIOHardwareProvider(access))
                    .DiscoverLinuxHardware(root);

                // Assert
                Assert.AreEqual(1, hardware.Count);

                Assert.IsTrue(hardware.Any(item => item.Name == "NCT7511Y/NCT7802Y"));

                Assert.IsFalse(hardware.Any(item => item.Name == "nct6798"));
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
            var path = Path.Combine(Path.GetTempPath(), "BlackSharp.SuperIO.Linux.Tests", Guid.NewGuid().ToString("N"));

            Directory.CreateDirectory(path);

            return path;
        }

        #endregion

        #region Nested Types

        /// <summary>
        /// Provides the Linux test SMBus access implementation used by the hardware monitoring system.
        /// </summary>
        private sealed class LinuxTestSMBusAccess : ISMBusAccess
        {
            #region Fields

            /// <summary>
            /// Stores the known registers entries used by this component.
            /// </summary>
            private readonly Dictionary<byte, byte> _registers = new()
            {
                [0x09] = 100,
                [0x0F] = 0xC0,
                [0xFE] = 0xC3,
                [0xFF] = 0x20,
            };

            #endregion

            #region Public

            /// <inheritdoc/>
            public bool TryGetSMBusControllers(out IReadOnlyList<SMBusIdentificationResult> controllers, out DriverIoctlFailure? failure)
            {
                failure = null;

                controllers = new[]
                {
                    new SMBusIdentificationResult
                    {
                        DriverIndex = 0,
                        IsIOEnabled = true,
                        Descriptor = new SMBusDescriptor
                        {
                            Name = new byte[32],
                        },
                    },
                };

                return true;
            }

            /// <inheritdoc/>
            public bool TryReadByte(uint controllerIndex, byte address, byte command, out byte value, out DriverIoctlFailure? failure)
            {
                failure = null;

                if (controllerIndex == 0 && address == 0x2D)
                {
                    return _registers.TryGetValue(command, out value);
                }

                value = 0;

                return false;
            }

            #endregion
        }

        #endregion
    }
}
