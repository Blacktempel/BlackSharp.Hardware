// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Abstractions.Interfaces;
using BlackSharp.Hardware.Abstractions.Models;
using BlackSharp.Hardware.Abstractions.Units;
using BlackSharp.Hardware.SuperIO.Linux;
using BlackSharp.Hardware.SuperIO.Provider.Linux;

namespace BlackSharp.Hardware.SuperIO.Tests.Provider.Linux
{
    /// <summary>
    /// Verifies the behavior of Linux hwmon hardware provider.
    /// </summary>
    [TestClass]
    public sealed class LinuxHwmonHardwareProviderTests
    {
        #region Public

        /// <summary>
        /// Verifies that reads labels and scales supported hwmon sensor families.
        /// </summary>
        [TestMethod]
        public void ReadsLabelsAndScalesSupportedHwmonSensorFamilies()
        {
            // Arrange
            var root = CreateTemporaryDirectory();

            try
            {
                var hwmon = CreateHwmonDevice(root, 0, "nct6798", "Mainboard Monitor");

                WriteAttribute(hwmon, "temp1_input"  , "42500");
                WriteAttribute(hwmon, "temp1_label"  , "CPU Socket");
                WriteAttribute(hwmon, "in0_input"    , "1200");
                WriteAttribute(hwmon, "in0_label"    , "Vcore");
                WriteAttribute(hwmon, "fan1_input"   , "1350");
                WriteAttribute(hwmon, "fan1_label"   , "CPU Fan");
                WriteAttribute(hwmon, "curr1_input"  , "2500");
                WriteAttribute(hwmon, "curr1_label"  , "CPU Current");
                WriteAttribute(hwmon, "power1_input" , "45000000");
                WriteAttribute(hwmon, "power1_label" , "Package Power");
                WriteAttribute(hwmon, "energy1_input", "12500000");
                WriteAttribute(hwmon, "energy1_label", "Package Energy");
                WriteAttribute(hwmon, "freq1_input"  , "24000000");
                WriteAttribute(hwmon, "freq1_label"  , "PWM Clock");
                WriteAttribute(hwmon, "pwm1"         , "128");
                WriteAttribute(hwmon, "pwm1_label"   , "CPU Fan Duty");

                // Act
                var hardware = Discover(root).Single();

                // Assert
                Assert.AreEqual("Mainboard Monitor" , hardware.Name          );
                Assert.AreEqual("nct6798"           , hardware.Model         );
                Assert.AreEqual("Nuvoton"           , hardware.Manufacturer  );
                Assert.AreEqual(HardwareType.SuperIO, hardware.HardwareType  );
                Assert.AreEqual(1                   , hardware.Controls.Count);
                Assert.AreEqual(8                   , hardware.Sensors.Count );

                Assert.IsTrue(hardware.Controls.Single().IsWriteRestricted);

                AssertSensor(hardware, "CPU Socket"    , SensorType.Temperature, HardwareUnits.Celsius             , 42.5D);
                AssertSensor(hardware, "Vcore"         , SensorType.Voltage    , HardwareUnits.Volts               , 1.2D);
                AssertSensor(hardware, "CPU Fan"       , SensorType.Fan        , HardwareUnits.RevolutionsPerMinute, 1350D);
                AssertSensor(hardware, "CPU Fan Duty"  , SensorType.Level      , HardwareUnits.Percent             , 128D * 100D / 255D);
                AssertSensor(hardware, "CPU Current"   , SensorType.Current    , HardwareUnits.Amperes             , 2.5D);
                AssertSensor(hardware, "Package Power" , SensorType.Power      , HardwareUnits.Watts               , 45D);
                AssertSensor(hardware, "Package Energy", SensorType.Energy     , HardwareUnits.Joules              , 12.5D);
                AssertSensor(hardware, "PWM Clock"     , SensorType.Clock      , HardwareUnits.Hertz                , 24_000_000D);
            }
            finally
            {
                Directory.Delete(root, true);
            }
        }

        /// <summary>
        /// Verifies that classifies super I/O embedded controller and Dell SMM devices.
        /// </summary>
        [TestMethod]
        public void ClassifiesSuperIOEmbeddedControllerAndDellSmmDevices()
        {
            // Act
            var root = CreateTemporaryDirectory();

            // Assert
            try
            {
                CreateHwmonDevice(root, 0, "nct6775");
                CreateHwmonDevice(root, 1, "asus_ec_sensors");
                CreateHwmonDevice(root, 2, "dell_smm");

                var hardware = Discover(root);

                Assert.AreEqual(3, hardware.Count);

                Assert.AreEqual(HardwareType.SuperIO, hardware.Single(item => item.Model == "nct6775").HardwareType);
                Assert.AreEqual(
                    HardwareType.EmbeddedController,
                    hardware.Single(item => item.Model == "asus_ec_sensors").HardwareType);

                var dell = hardware.Single(item => item.Model == "dell_smm");

                Assert.AreEqual(HardwareType.EmbeddedController, dell.HardwareType);
                Assert.AreEqual("Dell"                         , dell.Manufacturer);
            }
            finally
            {
                Directory.Delete(root, true);
            }
        }

        /// <summary>
        /// Verifies that returns no data for invalid disabled or faulted readings.
        /// </summary>
        [TestMethod]
        public void ReturnsNoDataForInvalidDisabledOrFaultedReadings()
        {
            // Act
            var root = CreateTemporaryDirectory();

            // Assert
            try
            {
                var hwmon = CreateHwmonDevice(root, 0, "hp_wmi_sensors");

                WriteAttribute(hwmon, "temp1_input", "not-a-number");
                WriteAttribute(hwmon, "temp2_input", "51000");
                WriteAttribute(hwmon, "temp2_fault", "1");
                WriteAttribute(hwmon, "in0_input"  , "1200");
                WriteAttribute(hwmon, "in0_enable" , "0");
                WriteAttribute(hwmon, "fan1_input" , "900");

                var hardware = (LinuxHwmonHardware)Discover(root).Single();

                Assert.IsTrue(hardware.LastRefreshSucceeded);

                Assert.AreEqual(1      , hardware.Sensors.Count        );
                Assert.AreEqual("Fan 1", hardware.Sensors.Single().Name);

                WriteAttribute(hwmon, "fan1_input", "unavailable");

                hardware.Refresh();

                Assert.IsFalse(hardware.LastRefreshSucceeded);

                Assert.AreEqual(1, hardware.Sensors.Count);

                Assert.IsFalse(hardware.Sensors.Single().Value.HasValue);

                var removalThreshold = new SensorLifecycleOptions().MissingValueRemovalThreshold;

                for (int missingSample = 1; missingSample < removalThreshold; ++missingSample)
                {
                    hardware.Refresh();
                }

                Assert.AreEqual(0, hardware.Sensors.Count);
            }
            finally
            {
                Directory.Delete(root, true);
            }
        }

        /// <summary>
        /// Verifies that uses average power when instantaneous power is absent.
        /// </summary>
        [TestMethod]
        public void UsesAveragePowerWhenInstantaneousPowerIsAbsent()
        {
            // Arrange
            var root = CreateTemporaryDirectory();

            // Act and assert
            try
            {
                var hwmon = CreateHwmonDevice(root, 0, "coretemp");

                WriteAttribute(hwmon, "power1_average", "27500000");

                var hardware = Discover(root).Single();

                AssertSensor(hardware, "Power 1", SensorType.Power, HardwareUnits.Watts, 27.5D);
            }
            finally
            {
                Directory.Delete(root, true);
            }
        }

        /// <summary>
        /// Verifies that missing hwmon root returns empty result.
        /// </summary>
        [TestMethod]
        public void MissingHwmonRootReturnsEmptyResult()
        {
            // Act
            var root = Path.Combine(Path.GetTempPath(), "BlackSharp.Hardware.SuperIO.Tests", Guid.NewGuid().ToString("N"));

            // Assert
            Assert.AreEqual(0, Discover(root).Count);
        }

        /// <summary>
        /// Verifies that writes manual duty and restores automatic mode.
        /// </summary>
        [TestMethod]
        public void WritesManualDutyAndRestoresAutomaticMode()
        {
            // Act
            var root = CreateTemporaryDirectory();

            // Assert
            try
            {
                var hwmon = CreateHwmonDevice(root, 0, "nct6798");

                WriteAttribute(hwmon, "fan1_input", "1200");
                WriteAttribute(hwmon, "pwm1"      , "128" );
                WriteAttribute(hwmon, "pwm1_min"  , "64"  );
                WriteAttribute(hwmon, "pwm1_max"  , "255" );
                WriteAttribute(hwmon, "pwm1_enable", "2"  );

                var hardware   = Discover(root, true).Single();
                var control    = (IFanControl)hardware.Controls.Single();
                var controller = (IFanControlController)hardware;

                Assert.IsTrue(control.CanSetManualDuty);
                Assert.IsTrue(control.CanSetAutomaticMode);

                Assert.AreEqual(FanControlMode.Automatic, control.CurrentMode);

                Assert.IsTrue(controller.TrySetManualFanDutyPercent(control, 50));

                Assert.AreEqual("1"  , File.ReadAllText(Path.Combine(hwmon, "pwm1_enable")).Trim());
                Assert.AreEqual("160", File.ReadAllText(Path.Combine(hwmon, "pwm1")).Trim()       );

                Assert.IsTrue(controller.TrySetAutomaticFanControl(control));

                Assert.AreEqual("2", File.ReadAllText(Path.Combine(hwmon, "pwm1_enable")).Trim());
            }
            finally
            {
                Directory.Delete(root, true);
            }
        }

        #endregion

        #region Private

        /// <summary>
        /// Asserts sensor.
        /// </summary>
        /// <param name="hardware">The hardware used by the operation.</param>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <param name="sensorType">The sensor type used by the operation.</param>
        /// <param name="unit">The unit used by the operation.</param>
        /// <param name="expectedValue">The expected value used by the operation.</param>
        private static void AssertSensor(IHardware hardware, string name, SensorType sensorType, string unit, double expectedValue)
        {
            var sensor = hardware.Sensors.Single(item => item.Name == name);

            Assert.AreEqual(sensorType, sensor.SensorType);
            Assert.AreEqual(unit      , sensor.Unit      );
            Assert.AreEqual(expectedValue, sensor.Value.GetValueOrDefault(), 0.000001D);
        }

        /// <summary>
        /// Verifies that create hwmon device.
        /// </summary>
        /// <param name="root">The root used by the operation.</param>
        /// <param name="index">The zero-based index of the target entry.</param>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <param name="label">The label used by the operation.</param>
        /// <returns>A new hwmon device instance.</returns>
        private static string CreateHwmonDevice(string root, int index, string name, string label = null)
        {
            var path = Path.Combine(root, "hwmon" + index);

            Directory.CreateDirectory(path);

            WriteAttribute(path, "name", name);

            if (!string.IsNullOrWhiteSpace(label))
            {
                WriteAttribute(path, "label", label);
            }

            return path;
        }

        /// <summary>
        /// Verifies that create temporary directory.
        /// </summary>
        /// <returns>A new temporary directory instance.</returns>
        private static string CreateTemporaryDirectory()
        {
            var path = Path.Combine(Path.GetTempPath(), "BlackSharp.Hardware.SuperIO.Tests", Guid.NewGuid().ToString("N"));

            Directory.CreateDirectory(path);

            return path;
        }

        /// <summary>
        /// Verifies that discover.
        /// </summary>
        /// <param name="root">The root used by the operation.</param>
        /// <returns>The discover entries.</returns>
        private static IReadOnlyList<IHardware> Discover(string root)
        {
            return Discover(root, false);
        }

        /// <summary>
        /// Verifies that discover.
        /// </summary>
        /// <param name="root">The root used by the operation.</param>
        /// <param name="enableFanControlWrites">The enable fan control writes used by the operation.</param>
        /// <returns>The discover entries.</returns>
        private static IReadOnlyList<IHardware> Discover(string root, bool enableFanControlWrites)
        {
            return new LinuxHwmonHardwareProvider(root, new SensorLifecycleOptions(), enableFanControlWrites).DiscoverHardware();
        }

        /// <summary>
        /// Verifies that write attribute.
        /// </summary>
        /// <param name="directory">The directory used by the operation.</param>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <param name="value">The value to write to the target device or register.</param>
        private static void WriteAttribute(string directory, string name, string value)
        {
            File.WriteAllText(Path.Combine(directory, name), value + "\n");
        }

        #endregion
    }
}
