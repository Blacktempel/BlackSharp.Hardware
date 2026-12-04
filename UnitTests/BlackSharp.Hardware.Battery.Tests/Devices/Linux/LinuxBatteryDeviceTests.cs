// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Battery.Devices.Linux;
using BlackSharp.Hardware.Battery.Hardware;
using BlackSharp.Hardware.Battery.Interop;
using BlackSharp.Hardware.Battery.Models;

namespace BlackSharp.Hardware.Battery.Tests.Devices.Linux
{
    /// <summary>
    /// Verifies the behavior of Linux battery device.
    /// </summary>
    [TestClass]
    public sealed class LinuxBatteryDeviceTests
    {
        #region Public

        /// <summary>
        /// Verifies that try read status reads power supply metadata and sensors.
        /// </summary>
        [TestMethod]
        public void TryReadStatus_ReadsPowerSupplyMetadataAndSensors()
        {
            // Arrange
            var root = CreateTemporaryPowerSupplyRoot();

            try
            {
                var batteryPath = Path.Combine(root, "BAT0");

                Directory.CreateDirectory(batteryPath);
                WriteAttribute(batteryPath, "type"              , "Battery"  );
                WriteAttribute(batteryPath, "present"           , "1"        );
                WriteAttribute(batteryPath, "status"            , "Discharging");
                WriteAttribute(batteryPath, "technology"        , "Li-ion"   );
                WriteAttribute(batteryPath, "manufacturer"      , "Contoso"  );
                WriteAttribute(batteryPath, "model_name"        , "Linux Pack");
                WriteAttribute(batteryPath, "serial_number"     , "LINUX-123");
                WriteAttribute(batteryPath, "cycle_count"       , "42"       );
                WriteAttribute(batteryPath, "energy_full_design", "60000000" );
                WriteAttribute(batteryPath, "energy_full"       , "54000000" );
                WriteAttribute(batteryPath, "energy_now"        , "27000000" );
                WriteAttribute(batteryPath, "power_now"         , "15000000" );
                WriteAttribute(batteryPath, "voltage_now"       , "12000000" );
                WriteAttribute(batteryPath, "capacity"          , "50"       );
                WriteAttribute(batteryPath, "temp"              , "310"      );
                WriteAttribute(batteryPath, "time_to_empty_now" , "7200"     );

                var adapterPath = Path.Combine(root, "AC0");

                Directory.CreateDirectory(adapterPath);
                WriteAttribute(adapterPath, "type", "Mains");

                // Act
                var device = LinuxBatteryDeviceEnumerator
                    .GetSystemBatteries(root)
                    .Single();

                using var hardware = new BatteryHardware(device);

                hardware.Refresh();

                // Assert
                Assert.AreEqual("Linux Pack"               , hardware.Name        );
                Assert.AreEqual("Contoso"                  , hardware.Manufacturer);
                Assert.AreEqual("LINUX-123"                , hardware.SerialNumber);
                Assert.AreEqual(BatteryChemistry.LithiumIon, hardware.Chemistry   );
                Assert.AreEqual(60000.0, hardware.DesignedCapacity.GetValueOrDefault()   , 0.001);
                Assert.AreEqual(54000.0, hardware.FullChargedCapacity.GetValueOrDefault(), 0.001);
                Assert.AreEqual(27000.0, hardware.RemainingCapacity.GetValueOrDefault()  , 0.001);
                Assert.AreEqual(50.0   , hardware.ChargeLevel.GetValueOrDefault()        , 0.001);
                Assert.AreEqual(12.0   , hardware.Voltage.GetValueOrDefault()            , 0.001);
                Assert.AreEqual(-15.0  , hardware.ChargeDischargeRate.GetValueOrDefault(), 0.001);
                Assert.AreEqual(7200.0 , hardware.RemainingTime.GetValueOrDefault()      , 0.001);
                Assert.AreEqual(31.05  , hardware.Temperature.GetValueOrDefault()        , 0.001);

                Assert.IsTrue(hardware.LastRefreshSucceeded);
            }
            finally
            {
                Directory.Delete(root, true);
            }
        }

        /// <summary>
        /// Verifies that try read status converts charge based capacity to milliwatt hours.
        /// </summary>
        [TestMethod]
        public void TryReadStatus_ConvertsChargeBasedCapacityToMilliwattHours()
        {
            // Arrange
            var root = CreateTemporaryPowerSupplyRoot();

            try
            {
                var batteryPath = Path.Combine(root, "BAT1");

                Directory.CreateDirectory(batteryPath);
                WriteAttribute(batteryPath, "type"              , "Battery");
                WriteAttribute(batteryPath, "present"           , "1"      );
                WriteAttribute(batteryPath, "technology"        , "Li-poly");
                WriteAttribute(batteryPath, "charge_full_design", "5000000");
                WriteAttribute(batteryPath, "charge_full"       , "4500000");
                WriteAttribute(batteryPath, "charge_now"        , "2250000");
                WriteAttribute(batteryPath, "voltage_min_design", "12000000");
                WriteAttribute(batteryPath, "voltage_now"       , "12000000");

                // Act
                var device = LinuxBatteryDeviceEnumerator
                    .GetSystemBatteries(root)
                    .Single();

                using var hardware = new BatteryHardware(device);

                hardware.Refresh();

                // Assert
                Assert.AreEqual(60000.0, hardware.DesignedCapacity.GetValueOrDefault()   , 0.001);
                Assert.AreEqual(54000.0, hardware.FullChargedCapacity.GetValueOrDefault(), 0.001);
                Assert.AreEqual(27000.0, hardware.RemainingCapacity.GetValueOrDefault()  , 0.001);
            }
            finally
            {
                Directory.Delete(root, true);
            }
        }

        /// <summary>
        /// Verifies charging, full, critical, current-derived and unavailable Linux readings.
        /// </summary>
        [TestMethod]
        public void TryReadStatus_CoversStatusAndFallbackBranches()
        {
            // Arrange
            var root = CreateTemporaryPowerSupplyRoot();

            // Act and assert
            try
            {
                var chargingPath = Path.Combine(root, "BAT-CHARGING");

                Directory.CreateDirectory(chargingPath);
                WriteAttribute(chargingPath, "type", "Battery");
                WriteAttribute(chargingPath, "present", "1");
                WriteAttribute(chargingPath, "status", "Charging");
                WriteAttribute(chargingPath, "capacity", "2");
                WriteAttribute(chargingPath, "energy_now", "1000000");
                WriteAttribute(chargingPath, "voltage_now", "12000000");
                WriteAttribute(chargingPath, "current_now", "-2000000");
                WriteAttribute(chargingPath, "time_to_full_avg", "321");
                WriteAttribute(chargingPath, "technology", "NiMH");

                using var charging = new LinuxBatteryDevice(chargingPath);

                Assert.IsTrue(charging.TryReadStatus(out var chargingStatus));
                Assert.IsTrue((chargingStatus.PowerState & BatteryNativeMethods.BatteryPowerCharging) != 0);
                Assert.IsTrue((chargingStatus.PowerState & BatteryNativeMethods.BatteryPowerOnLine) != 0);
                Assert.IsTrue((chargingStatus.PowerState & BatteryNativeMethods.BatteryPowerCritical) != 0);
                Assert.IsTrue(chargingStatus.Rate > 0);
                Assert.IsTrue(charging.TryReadEstimatedTime(out var chargingTime));
                Assert.AreEqual(321U                               , chargingTime      );
                Assert.AreEqual(BatteryChemistry.NickelMetalHydride, charging.Chemistry);

                WriteAttribute(chargingPath, "status", "Full");

                Assert.IsTrue(charging.TryReadStatus(out var fullStatus));
                Assert.IsTrue((fullStatus.PowerState & BatteryNativeMethods.BatteryPowerOnLine) != 0);

                WriteAttribute(chargingPath, "status", "Not charging");

                Assert.IsTrue(charging.TryReadStatus(out var notChargingStatus));
                Assert.IsTrue((notChargingStatus.PowerState & BatteryNativeMethods.BatteryPowerOnLine) != 0);

                var unavailablePath = Path.Combine(root, "BAT-EMPTY");

                Directory.CreateDirectory(unavailablePath);
                WriteAttribute(unavailablePath, "type", "Battery");
                WriteAttribute(unavailablePath, "present", "1");

                using var unavailable = new LinuxBatteryDevice(unavailablePath);

                Assert.IsFalse(unavailable.TryReadStatus(out _));
                Assert.IsFalse(unavailable.TryReadEstimatedTime(out _));
                Assert.IsFalse(unavailable.TryReadTemperature(out _));

                unavailable.Dispose();

                Assert.IsFalse(unavailable.TryReadStatus(out _));
                Assert.IsFalse(unavailable.TryReadEstimatedTime(out _));
            }
            finally
            {
                Directory.Delete(root, true);
            }
        }

        /// <summary>
        /// Verifies chemistry variants, numeric saturation and invalid temperature handling.
        /// </summary>
        [TestMethod]
        public void LinuxDevice_CoversChemistryAndNumericBoundaries()
        {
            // Arrange
            var root = CreateTemporaryPowerSupplyRoot();

            // Act and assert
            try
            {
                var chemistryCases = new[]
                {
                    new { Technology = "NiCd", Expected = BatteryChemistry.NickelCadmium },
                    new { Technology = "LiFe", Expected = BatteryChemistry.Unknown },
                    new { Technology = "Other", Expected = BatteryChemistry.Unknown },
                };

                for (int index = 0; index < chemistryCases.Length; ++index)
                {
                    var path = Path.Combine(root, "BAT-CHEM-" + index.ToString());

                    Directory.CreateDirectory(path);
                    WriteAttribute(path, "type", "Battery");
                    WriteAttribute(path, "present", "1");
                    WriteAttribute(path, "technology", chemistryCases[index].Technology);

                    using var device = new LinuxBatteryDevice(path);

                    Assert.AreEqual(chemistryCases[index].Expected, device.Chemistry);
                }

                var boundaryPath = Path.Combine(root, "BAT-BOUNDARY");

                Directory.CreateDirectory(boundaryPath);
                WriteAttribute(boundaryPath, "type", "Battery");
                WriteAttribute(boundaryPath, "present", "1");
                WriteAttribute(boundaryPath, "status", "Discharging");
                WriteAttribute(boundaryPath, "energy_now", long.MaxValue.ToString());
                WriteAttribute(boundaryPath, "power_now", long.MaxValue.ToString());
                WriteAttribute(boundaryPath, "voltage_now", "1");
                WriteAttribute(boundaryPath, "temp", "-3000");

                using var boundary = new LinuxBatteryDevice(boundaryPath);

                Assert.IsTrue(boundary.TryReadStatus(out var boundaryStatus));
                Assert.AreEqual(uint.MaxValue - 1, boundaryStatus.Capacity);
                Assert.AreEqual(-int.MaxValue    , boundaryStatus.Rate    );

                Assert.IsFalse(boundary.TryReadTemperature(out _));

                WriteAttribute(boundaryPath, "power_now", long.MinValue.ToString());
                WriteAttribute(boundaryPath, "status", "Unknown");

                Assert.IsTrue(boundary.TryReadStatus(out boundaryStatus));

                Assert.AreEqual(int.MinValue, boundaryStatus.Rate);
            }
            finally
            {
                Directory.Delete(root, true);
            }
        }

        /// <summary>
        /// Verifies Linux enumeration validation and detached battery filtering.
        /// </summary>
        [TestMethod]
        public void LinuxEnumerator_HandlesMissingAndDetachedEntries()
        {
            // Act and assert
            Assert.AreEqual(0, LinuxBatteryDeviceEnumerator.GetSystemBatteries(null).Count                                                          );
            Assert.AreEqual(0, LinuxBatteryDeviceEnumerator.GetSystemBatteries(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"))).Count);

            var root = CreateTemporaryPowerSupplyRoot();

            try
            {
                var mainsPath    = Path.Combine(root, "AC0");
                var detachedPath = Path.Combine(root, "BAT-DETACHED");

                Directory.CreateDirectory(mainsPath);
                WriteAttribute(mainsPath, "type", "Mains");
                Directory.CreateDirectory(detachedPath);
                WriteAttribute(detachedPath, "type", "Battery");
                WriteAttribute(detachedPath, "present", "0");

                Assert.AreEqual(0, LinuxBatteryDeviceEnumerator.GetSystemBatteries(root).Count);

                Assert.IsFalse(LinuxBatteryDevice.IsBattery(mainsPath));

                Assert.IsTrue(LinuxBatteryDevice.IsBattery(detachedPath));
            }
            finally
            {
                Directory.Delete(root, true);
            }
        }

        /// <summary>
        /// Verifies Linux enumeration of multiple batteries and filtering of non-battery entries.
        /// </summary>
        /// <param name="percentage">The kernel-reported charge percentage.</param>
        [TestMethod]
        [DataRow(0)]
        [DataRow(63)]
        [DataRow(100)]
        public void TryReadStatus_UsesPercentageOnlyPowerSupply(int percentage)
        {
            // Arrange
            var root = CreateTemporaryPowerSupplyRoot();

            try
            {
                WriteAttribute(root, "type", "Battery");
                WriteAttribute(root, "capacity", percentage.ToString(System.Globalization.CultureInfo.InvariantCulture));

                using var device = new LinuxBatteryDevice(root);
                using var hardware = new BatteryHardware(device);

                // Act
                hardware.Refresh();

                // Assert
                Assert.IsTrue(hardware.LastRefreshSucceeded);

                Assert.AreEqual((double)percentage, hardware.ChargeLevel);

                Assert.IsFalse(hardware.RemainingCapacity.HasValue);
                Assert.IsFalse(hardware.FullChargedCapacity.HasValue);

                // Act
                WriteAttribute(root, "capacity", "101");
                hardware.Refresh();

                // Assert
                Assert.IsFalse(hardware.LastRefreshSucceeded);

                Assert.IsNull(hardware.ChargeLevel);

                // Act
                WriteAttribute(root, "capacity", "42");
                hardware.Refresh();

                // Assert
                Assert.IsTrue(hardware.LastRefreshSucceeded);

                Assert.AreEqual(42.0, hardware.ChargeLevel);

                // Act
                device.Dispose();

                Assert.IsFalse(device.TryReadStatus(out _));

                Assert.IsNull(device.ChargeLevel);
            }
            finally
            {
                Directory.Delete(root, true);
            }
        }

        #endregion

        #region Private

        /// <summary>
        /// Verifies that create temporary power supply root.
        /// </summary>
        /// <returns>A new temporary power supply root instance.</returns>
        private static string CreateTemporaryPowerSupplyRoot()
        {
            var path = Path.Combine(Path.GetTempPath(), "BlackSharp.Battery.Linux.Tests", Guid.NewGuid().ToString("N"));

            Directory.CreateDirectory(path);

            return path;
        }

        /// <summary>
        /// Verifies that write attribute.
        /// </summary>
        /// <param name="devicePath">The platform-specific path identifying the device.</param>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <param name="value">The value to write to the target device or register.</param>
        private static void WriteAttribute(string devicePath, string name, string value)
        {
            File.WriteAllText(Path.Combine(devicePath, name), value);
        }

        #endregion
    }
}
