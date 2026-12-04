// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Abstractions.Models;
using BlackSharp.Hardware.Abstractions.Units;
using BlackSharp.Hardware.AuxiliaryControllers.MSI.Nuc126.Devices;
using BlackSharp.Hardware.AuxiliaryControllers.MSI.Nuc126.Monitoring;
using BlackSharp.Hardware.AuxiliaryControllers.MSI.Nuc126.Profiles;
using BlackSharp.Hardware.AuxiliaryControllers.MSI.Nuc126.Protocol;

namespace BlackSharp.Hardware.AuxiliaryControllers.Tests.MSI.Nuc126.Monitoring
{
    /// <summary>
    /// Verifies the behavior of nuc 126 hardware.
    /// </summary>
    [TestClass]
    public sealed class Nuc126HardwareTests
    {
        #region Public

        /// <summary>
        /// Verifies that failed refresh retains previously published sensors until default missing value limit.
        /// </summary>
        [TestMethod]
        public void Refresh_FailureRetainsPublishedSensors()
        {
            // Act and assert
            Assert.IsTrue(Nuc126BoardProfileRegistry.TryResolve("MS-7D75", out var profile));

            var device = new TestNuc126Device(
                profile,
                new Nuc126SensorSnapshot(
                    new double?[] { 1.1, 1.8, 0.925 },
                    null,
                    null,
                    null));

            var lifecycleOptions = new SensorLifecycleOptions();
            var hardware         = new Nuc126Hardware(device, lifecycleOptions);

            hardware.Refresh();

            device.Succeeds = false;

            hardware.Refresh();

            Assert.IsFalse(hardware.LastRefreshSucceeded);

            Assert.AreEqual(3, hardware.Sensors.Count);

            Assert.IsTrue(hardware.Sensors.All(sensor => !sensor.Value.HasValue));

            for (int missingSample = 1; missingSample < lifecycleOptions.MissingValueRemovalThreshold; ++missingSample)
            {
                hardware.Refresh();
            }

            Assert.AreEqual(0, hardware.Sensors.Count);
        }

        /// <summary>
        /// Verifies that legacy profile publishes configured sensor kinds and names.
        /// </summary>
        [TestMethod]
        public void LegacyProfilePublishesConfiguredSensorKindsAndNames()
        {
            // Act and assert
            Assert.IsTrue(Nuc126BoardProfileRegistry.TryResolve("MS-7C34", out var profile));

            var voltages = new double?[Nuc126SensorSnapshot.VoltageCount];

            voltages[4] = 1.8;
            voltages[5] = 1.05;
            voltages[6] = 0.9;

            var temperatures = new double?[Nuc126SensorSnapshot.TemperatureCount];

            temperatures[0] = 30;
            temperatures[1] = 31;
            temperatures[2] = 32;
            temperatures[7] = 33.125;
            temperatures[8] = 34.25;

            var fanSpeeds = new double?[Nuc126SensorSnapshot.FanCount];

            fanSpeeds[0] = 1000;
            fanSpeeds[1] = 1100;
            fanSpeeds[4] = 1200;

            var device = new TestNuc126Device(profile, new Nuc126SensorSnapshot(voltages, temperatures, fanSpeeds, 10.0));

            var hardware = new Nuc126Hardware(device);

            hardware.Refresh();

            Assert.AreEqual(12, hardware.Sensors.Count);
            CollectionAssert.AreEqual(
                new[]
                {
                    "System 5",
                    "System 6",
                    "System 7",
                    "CPU +1.8V",
                    "CHIP SoC",
                    "CHIP CLDO ",
                    "PCIE 1",
                    "PCIE 3",
                    "M.2_3",
                    "T_SEN1",
                    "T_SEN2",
                    "Water Flow",
                },
                hardware.Sensors.Select(sensor => sensor.Name).ToArray());
            Assert.AreEqual(SensorType.Fan               , hardware.Sensors[0].SensorType );
            Assert.AreEqual(SensorType.Voltage           , hardware.Sensors[3].SensorType );
            Assert.AreEqual(SensorType.Temperature       , hardware.Sensors[6].SensorType );
            Assert.AreEqual(SensorType.Flow              , hardware.Sensors[11].SensorType);
            Assert.AreEqual(HardwareUnits.LitersPerMinute, hardware.Sensors[11].Unit      );
        }

        /// <summary>
        /// Verifies that MS7D75 publishes only three defined voltage sensors.
        /// </summary>
        [TestMethod]
        public void Ms7D75PublishesOnlyThreeDefinedVoltageSensors()
        {
            // Act and assert
            Assert.IsTrue(Nuc126BoardProfileRegistry.TryResolve("MS-7D75", out var profile));

            var device = new TestNuc126Device(
                profile,
                new Nuc126SensorSnapshot(
                    new double?[] { 1.1, 1.8, 0.925, 1.2 },
                    null,
                    null,
                    null));

            var hardware = new Nuc126Hardware(device);

            hardware.Refresh();

            Assert.IsTrue(hardware.LastRefreshSucceeded);

            Assert.AreEqual(HardwareType.AuxiliaryController, hardware.HardwareType );
            Assert.AreEqual(3                               , hardware.Sensors.Count);
            CollectionAssert.AreEqual(
                new[] { "VDD MISC", "CPU +1.8V", "Chipset Core" },
                hardware.Sensors.Select(sensor => sensor.Name).ToArray());
            CollectionAssert.AreEqual(
                new[] { "NUC126.V0", "NUC126.V1", "NUC126.V2" },
                hardware.Sensors.Select(sensor => sensor.ID).ToArray());
        }

        /// <summary>
        /// Verifies that MS7D85 publishes visible godlike voltage and temperature sensors.
        /// </summary>
        [TestMethod]
        public void Ms7D85PublishesVisibleGodlikeVoltageAndTemperatureSensors()
        {
            // Act and assert
            Assert.IsTrue(Nuc126BoardProfileRegistry.TryResolve("MSI", "MEG Z790 GODLIKE MAX (MS-7D85)", out var profile));

            var voltages = new double?[Nuc126SensorSnapshot.VoltageCount];

            voltages[0] = 1.0;
            voltages[1] = 1.1;
            voltages[2] = 1.2;
            voltages[4] = 1.2;
            voltages[5] = 1.3;
            voltages[6] = 1.14;

            var temperatures = new double?[Nuc126SensorSnapshot.TemperatureCount];

            temperatures[0] = 30;
            temperatures[1] = 31;
            temperatures[2] = 32;

            var device = new TestNuc126Device(profile, new Nuc126SensorSnapshot(voltages, temperatures, null, null));

            var hardware = new Nuc126Hardware(device);

            hardware.Refresh();

            Assert.AreEqual(9, hardware.Sensors.Count);
            CollectionAssert.AreEqual(
                new[]
                {
                    "NUC126.T0",
                    "NUC126.T1",
                    "NUC126.T2",
                    "NUC126.V0",
                    "NUC126.V1",
                    "NUC126.V2",
                    "NUC126.V4",
                    "NUC126.V5",
                    "NUC126.V6",
                },
                hardware.Sensors.Select(sensor => sensor.ID).ToArray());
        }

        /// <summary>
        /// Verifies that reappearing sensors return to profile order.
        /// </summary>
        [TestMethod]
        public void ReappearingSensorsReturnToProfileOrder()
        {
            // Act and assert
            Assert.IsTrue(Nuc126BoardProfileRegistry.TryResolve("MS-7D75", out var profile));

            var device = new TestNuc126Device(
                profile,
                new Nuc126SensorSnapshot(
                    new double?[] { 1.1, null, 0.925 },
                    null,
                    null,
                    null));

            var hardware = new Nuc126Hardware(device);

            hardware.Refresh();

            device.Snapshot = new Nuc126SensorSnapshot(
                new double?[] { 1.1, 1.8, 0.925 },
                null,
                null,
                null);

            hardware.Refresh();

            CollectionAssert.AreEqual(
                new[] { "NUC126.V0", "NUC126.V1", "NUC126.V2" },
                hardware.Sensors.Select(sensor => sensor.ID).ToArray());
        }

        /// <summary>
        /// Verifies that refresh hides unavailable defined sensors.
        /// </summary>
        [TestMethod]
        public void Refresh_HidesUnavailableDefinedSensors()
        {
            // Act and assert
            Assert.IsTrue(Nuc126BoardProfileRegistry.TryResolve("MS-7D75", out var profile));

            var device = new TestNuc126Device(
                profile,
                new Nuc126SensorSnapshot(
                    new double?[] { 1.1, null, double.NaN, 1.2 },
                    null,
                    null,
                    null));

            var hardware = new Nuc126Hardware(device);

            hardware.Refresh();

            Assert.AreEqual(1          , hardware.Sensors.Count);
            Assert.AreEqual("NUC126.V0", hardware.Sensors[0].ID);
        }

        /// <summary>
        /// Verifies that refresh retains published sensor until configured missing value limit.
        /// </summary>
        [TestMethod]
        public void Refresh_RetainsPublishedSensorUntilConfiguredMissingValueLimit()
        {
            // Act and assert
            Assert.IsTrue(Nuc126BoardProfileRegistry.TryResolve("MS-7D75", out var profile));

            var device = new TestNuc126Device(
                profile,
                new Nuc126SensorSnapshot(
                    new double?[] { 1.1, 1.8, 0.925 },
                    null,
                    null,
                    null));

            var hardware = new Nuc126Hardware(
                device,
                new SensorLifecycleOptions
                {
                    MissingValueRemovalThreshold = 2,
                });

            hardware.Refresh();

            device.Snapshot = new Nuc126SensorSnapshot(
                new double?[] { 1.1, null, 0.925 },
                null,
                null,
                null);

            hardware.Refresh();

            Assert.AreEqual(3, hardware.Sensors.Count);

            var sensor = hardware.Sensors.Single(item => item.ID == "NUC126.V1");

            Assert.IsFalse(sensor.Value.HasValue);

            hardware.Refresh();

            CollectionAssert.AreEqual(
                new[] { "NUC126.V0", "NUC126.V2" },
                hardware.Sensors.Select(item => item.ID).ToArray());
        }

        #endregion

        #region Nested Types

        /// <summary>
        /// Provides the test nuc 126 device implementation used by the hardware monitoring system.
        /// </summary>
        private sealed class TestNuc126Device : INuc126SensorDevice
        {
            #region Constructor

            /// <summary>
            /// Initializes a new instance of the <see cref="TestNuc126Device"/> class.
            /// </summary>
            /// <param name="profile">The hardware or device profile that controls interpretation of the data.</param>
            /// <param name="snapshot">The snapshot used by the operation.</param>
            public TestNuc126Device(Nuc126BoardProfile profile, Nuc126SensorSnapshot snapshot)
            {
                Profile   = profile;
                _snapshot = snapshot;
            }

            #endregion

            #region Fields

            private Nuc126SensorSnapshot _snapshot;

            #endregion

            #region Properties

            /// <inheritdoc/>
            public string ID => "TEST-NUC126";

            /// <inheritdoc/>
            public Nuc126BoardProfile Profile { get; }

            /// <summary>
            /// Gets or sets the snapshot.
            /// </summary>
            public Nuc126SensorSnapshot Snapshot
            {
                get => _snapshot;
                set => _snapshot = value;
            }

            /// <summary>
            /// Gets or sets the succeeds.
            /// </summary>
            public bool Succeeds { get; set; } = true;

            #endregion

            #region Public

            /// <inheritdoc/>
            public void Dispose()
            {
            }

            /// <inheritdoc/>
            public bool TryReadSensors(out Nuc126SensorSnapshot snapshot)
            {
                snapshot = _snapshot;

                return Succeeds;
            }

            #endregion
        }

        #endregion
    }
}
