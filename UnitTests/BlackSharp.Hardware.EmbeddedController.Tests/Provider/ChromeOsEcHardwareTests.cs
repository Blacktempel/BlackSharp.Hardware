// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Driver.Interop;
using BlackSharp.Driver.Interop.Enums;
using BlackSharp.Driver.Models;
using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.EmbeddedController.Access;
using BlackSharp.Hardware.EmbeddedController.Models;
using BlackSharp.Hardware.EmbeddedController.Provider;
using BlackSharp.Hardware.SuperIO.Access;
using BlackSharp.Hardware.SuperIO.Identity;

namespace BlackSharp.Hardware.EmbeddedController.Tests.Provider
{
    /// <summary>
    /// Verifies ChromeOS EC temperature and fan decoding using simulated responses.
    /// </summary>
    [TestClass]
    public sealed class ChromeOsEcHardwareTests
    {
        #region Public

        /// <summary>
        /// Verifies both temperature banks, firmware names, and little-endian fan speeds.
        /// </summary>
        [TestMethod]
        public void InitialSnapshotPublishesTemperatureAndFanSensors()
        {
            // Arrange
            var map = EmptyMap();
            map[0]  = 100;
            map[0x18] = 110;
            map[16] = 0x78;
            map[17] = 0x04;

            var access = new TestChromeOsEcAccess(map);
            access.Names.Add(0, "CPU");
            access.Names.Add(16, "Battery");

            // Act
            var hardware = new ChromeOsEcHardware(access, FrameworkBoard(), null, map);

            // Assert
            Assert.AreEqual(HardwareType.EmbeddedController, hardware.HardwareType);
            Assert.AreEqual(3, hardware.Sensors.Count);
            Assert.AreEqual(27.0, hardware.Sensors.Single(sensor => sensor.Name == "CPU").Value);
            Assert.AreEqual(37.0, hardware.Sensors.Single(sensor => sensor.Name == "Battery").Value);
            Assert.AreEqual(1144.0, hardware.Sensors.Single(sensor => sensor.SensorType == SensorType.Fan).Value);
            Assert.AreEqual(2, access.NameRequests);
        }

        /// <summary>
        /// Verifies that protocol status bytes are not displayed as temperatures.
        /// </summary>
        [TestMethod]
        public void StatusValuesAreNotRenderedAsTemperatures()
        {
            // Arrange
            var map = EmptyMap();
            map[0]  = 0xFC;
            map[1]  = 0xFD;
            map[2]  = 0xFE;
            map[3]  = 0xFF;
            map[4]  = 90;
            map[16] = 0xFE;
            map[17] = 0xFF;

            // Act
            var hardware = new ChromeOsEcHardware(new TestChromeOsEcAccess(map), FrameworkBoard(), null, map);

            // Assert
            Assert.AreEqual(2, hardware.Sensors.Count);
            Assert.AreEqual(17.0, hardware.Sensors.Single(sensor => sensor.SensorType == SensorType.Temperature).Value);
            Assert.AreEqual(0.0, hardware.Sensors.Single(sensor => sensor.SensorType == SensorType.Fan).Value);
        }

        /// <summary>
        /// Verifies that refresh adds a slot and retains existing sensor IDs.
        /// </summary>
        [TestMethod]
        public void RefreshReusesSensorIdentityAndDiscoversNewSlots()
        {
            // Arrange
            var map = EmptyMap();
            map[0] = 100;

            var access   = new TestChromeOsEcAccess(map);
            var hardware = new ChromeOsEcHardware(access, FrameworkBoard(), null, map);
            var id       = hardware.Sensors.Single().ID;

            var updated = EmptyMap();
            updated[0]  = 101;
            updated[1]  = 102;
            access.Data  = updated;

            // Act
            hardware.Refresh();

            // Assert
            Assert.AreEqual(2, hardware.Sensors.Count);
            Assert.AreEqual(id, hardware.Sensors.First().ID);
            Assert.AreEqual(28.0, hardware.Sensors.First().Value);
            Assert.AreEqual(2, access.NameRequests);
        }

        /// <summary>
        /// Verifies that an unavailable read leaves the last valid values intact.
        /// </summary>
        [TestMethod]
        public void FailedRefreshPreservesLastSensorValues()
        {
            // Arrange
            var map = EmptyMap();
            map[0] = 100;

            var access   = new TestChromeOsEcAccess(map);
            var hardware = new ChromeOsEcHardware(access, FrameworkBoard(), null, map);

            access.FailReads = true;

            // Act
            hardware.Refresh();

            // Assert
            Assert.AreEqual(27.0, hardware.Sensors.Single().Value);
        }

        /// <summary>
        /// Verifies that only known Framework board identities trigger LPC probing.
        /// </summary>
        [TestMethod]
        public void FrameworkBoardDetectionAcceptsVendorOrBoardCode()
        {
            // Arrange
            var vendorBoard = FrameworkBoard();
            var codedBoard  = new MainboardIdentity("", "FRANMDCP05");
            var otherBoard  = new MainboardIdentity("Other", "Desktop");

            // Act
            var vendorAccepted = EmbeddedControllerHardwareProvider.IsFrameworkMainboard(vendorBoard);
            var codeAccepted   = EmbeddedControllerHardwareProvider.IsFrameworkMainboard(codedBoard);
            var otherAccepted  = EmbeddedControllerHardwareProvider.IsFrameworkMainboard(otherBoard);
            var nullAccepted   = EmbeddedControllerHardwareProvider.IsFrameworkMainboard(null);

            // Assert
            Assert.IsTrue(vendorAccepted);
            Assert.IsTrue(codeAccepted);
            Assert.IsFalse(otherAccepted);
            Assert.IsFalse(nullAccepted);
        }

        /// <summary>
        /// Verifies discovery publishes only a usable EC memory map for the supplied board identity.
        /// </summary>
        /// <param name="mapType">Selects a valid, empty, malformed or unavailable response.</param>
        [TestMethod]
        [DataRow(0)]
        [DataRow(1)]
        [DataRow(2)]
        [DataRow(3)]
        public void ProviderPublishesOnlyUsableMemoryMaps(int mapType)
        {
            // Arrange
            var map = mapType == 2 ? new byte[4] : EmptyMap();
            if (mapType == 0)
            {
                map[0] = 105;
            }

            var access = new TestChromeOsEcAccess(map) { FailReads = mapType == 3 };
            access.Names.Add(0, "Fixture temperature");

            var options = new EmbeddedControllerHardwareProviderOptions
            {
                MainboardIdentityProvider        = new FixtureMainboardIdentityProvider(FrameworkBoard()),
                ChromeOsEcAccess                 = access,
                LinuxHwmonPath                   = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N")),
                IncludeSuperIOFanControlFallback = false,
            };

            // The direct discovery path also needs a chip inventory, even when all sensors come from the ChromeOS transport.
            var provider = new EmbeddedControllerHardwareProvider(access, options);

            // Act
            var hardware = provider.DiscoverHardware();

            // Assert
            Assert.AreEqual(0, access.RegisterQueries);
            if (mapType == 0)
            {
                var controller = (ChromeOsEcHardware)hardware.Single();
                var temperature = controller.Sensors.Single();
                Assert.AreEqual(FrameworkBoard().ProductName, controller.Name);
                Assert.AreEqual("Fixture temperature", temperature.Name);
                Assert.AreEqual(32D, temperature.Value);
                Assert.AreEqual(1, access.NameRequests);
            }
            else
            {
                Assert.IsEmpty(hardware);
                Assert.AreEqual(0, access.NameRequests);
            }
        }

        /// <summary>
        /// Verifies that Linux discovery prefers the direct ChromeOS readings and falls back to hwmon when the direct read fails.
        /// </summary>
        [TestMethod]
        public void LinuxDiscoveryUsesHwmonOnlyWhenTheDirectChromeOsResponseIsUnavailable()
        {
            // Arrange
            var root = Path.Combine(Path.GetTempPath(), "BlackSharp-ChromeOs-" + Guid.NewGuid().ToString("N"));
            var devicePath = Path.Combine(root, "hwmon0");
            Directory.CreateDirectory(devicePath);

            try
            {
                File.WriteAllText(Path.Combine(devicePath, "name"), "cros_ec");
                File.WriteAllText(Path.Combine(devicePath, "temp1_input"), "45000");

                var map = EmptyMap();
                map[0] = 105;
                var access = new TestChromeOsEcAccess(map);

                var options = new EmbeddedControllerHardwareProviderOptions
                {
                    MainboardIdentityProvider = new FixtureMainboardIdentityProvider(FrameworkBoard()),
                    ChromeOsEcAccess          = access,
                    LinuxHwmonPath            = root,
                };

                var provider = new EmbeddedControllerHardwareProvider((IMainboardChipAccess)null, options);

                // Act
                var direct = provider.DiscoverLinuxHardware().Single();

                access.FailReads = true;
                var fallback = provider.DiscoverLinuxHardware().Single();

                // Assert
                Assert.IsInstanceOfType<ChromeOsEcHardware>(direct);
                Assert.AreEqual(32D, direct.Sensors.Single().Value);
                Assert.AreNotEqual(direct.ID, fallback.ID);
                Assert.AreEqual(45D, fallback.Sensors.Single().Value);
                Assert.AreEqual(0, access.RegisterQueries);
            }
            finally
            {
                Directory.Delete(root, true);
            }
        }

        #endregion

        #region Private

        /// <summary>
        /// Creates a memory map whose sensor slots are initially absent.
        /// </summary>
        /// <returns>The blank sensor memory map.</returns>
        private static byte[] EmptyMap()
        {
            return Enumerable.Repeat((byte)0xFF, ChromeOsEcConstants.SensorMemoryMapLength).ToArray();
        }

        /// <summary>
        /// Creates a representative Framework SMBIOS identity.
        /// </summary>
        /// <returns>The mainboard identity.</returns>
        private static MainboardIdentity FrameworkBoard()
        {
            return new MainboardIdentity("Framework", "FRANMDCP05");
        }

        #endregion

        #region Nested Types

        /// <summary>
        /// Supplies deterministic EC responses to hardware tests.
        /// </summary>
        private sealed class TestChromeOsEcAccess : IChromeOsEcAccess, IMainboardChipAccess
        {
            #region Constructor

            /// <summary>
            /// Initializes the fake access with one memory map.
            /// </summary>
            /// <param name="data">The initial memory map.</param>
            public TestChromeOsEcAccess(byte[] data)
            {
                Data = data;
            }

            #endregion

            #region Properties

            /// <summary>
            /// Gets or sets the next memory-map response.
            /// </summary>
            public byte[] Data { get; set; }

            /// <summary>
            /// Gets or sets whether memory-map reads should fail.
            /// </summary>
            public bool FailReads { get; set; }

            /// <summary>
            /// Gets the number of firmware-name requests.
            /// </summary>
            public int NameRequests { get; private set; }

            /// <summary>
            /// Gets the number of queries made outside the ChromeOS memory-map path.
            /// </summary>
            public int RegisterQueries { get; private set; }

            /// <summary>
            /// Gets the firmware names by temperature index.
            /// </summary>
            public Dictionary<uint, string> Names { get; } = new();

            #endregion

            #region Public

            /// <inheritdoc/>
            public bool TryReadSensorMemoryMap(out byte[] data)
            {
                data = FailReads ? Array.Empty<byte>() : Data;

                return !FailReads;
            }

            /// <inheritdoc/>
            public bool TryReadTemperatureSensorName(uint index, out string name)
            {
                ++NameRequests;

                return Names.TryGetValue(index, out name);
            }

            /// <inheritdoc/>
            public bool TryGetMainboardChips(out IReadOnlyList<MainboardChipDevice> chips, out DriverIoctlFailure? failure)
            {
                chips   = Array.Empty<MainboardChipDevice>();
                failure = null;

                return true;
            }

            /// <inheritdoc/>
            public bool TryReadRegister(uint chipIndex, MainboardChipRegisterSpace space, byte registerIndex,
                byte bank, MainboardChipRegisterAccessFlags flags, out byte value, out DriverIoctlFailure? failure)
            {
                ++RegisterQueries;

                value   = 0;
                failure = null;

                return false;
            }

            /// <inheritdoc/>
            public bool TryWriteRegister(uint chipIndex, MainboardChipRegisterSpace space, byte registerIndex,
                byte value, byte bank, MainboardChipRegisterAccessFlags flags, out DriverIoctlFailure? failure)
            {
                ++RegisterQueries;

                failure = null;

                return false;
            }

            #endregion
        }

        #endregion
    }
}
