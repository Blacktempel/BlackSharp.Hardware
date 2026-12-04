// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Abstractions.Interfaces;
using BlackSharp.Hardware.Battery.Devices;
using BlackSharp.Hardware.Battery.Devices.Windows;
using BlackSharp.Hardware.Battery.Hardware;
using BlackSharp.Hardware.Battery.Interop;
using BlackSharp.Hardware.Battery.Interop.Structures;
using BlackSharp.Hardware.Battery.Models;
using BlackSharp.Hardware.Localization;
using Microsoft.Win32.SafeHandles;
using System.Globalization;

namespace BlackSharp.Hardware.Battery.Tests.Hardware
{
    /// <summary>
    /// Verifies the behavior of battery hardware.
    /// </summary>
    [TestClass]
    [DoNotParallelize]
    public sealed class BatteryHardwareTests
    {
        #region Fields

        /// <summary>
        /// Stores the previous hardware culture state associated with this instance.
        /// </summary>
        private CultureInfo _previousHardwareCulture;

        #endregion

        #region Public

        /// <summary>
        /// Verifies that initialize.
        /// </summary>
        [TestInitialize]
        public void Initialize()
        {
            _previousHardwareCulture     = HardwareLocalization.Culture;
            HardwareLocalization.Culture = CultureInfo.InvariantCulture;
        }

        /// <summary>
        /// Verifies that cleanup.
        /// </summary>
        [TestCleanup]
        public void Cleanup()
        {
            HardwareLocalization.Culture = _previousHardwareCulture;
        }

        /// <summary>
        /// Verifies that device metadata populates the battery's identity and report.
        /// </summary>
        [TestMethod]
        public void Constructor_UsesDeviceMetadataForIdentityAndReport()
        {
            // Act
            using BatteryHardware hardware = CreateBatteryHardware(
                @"ACPI\Battery 0",
                "Internal Battery",
                "Contoso",
                "SN123",
                "UID-123",
                batteryTag: 7,
                designedCapacity: 50000,
                fullChargedCapacity: 45000,
                cycleCount: 123);

            // Assert
            Assert.AreEqual("Battery/ACPI_Battery_0"   , hardware.ID          );
            Assert.AreEqual(HardwareType.Battery       , hardware.HardwareType);
            Assert.AreEqual("Internal Battery"         , hardware.Name        );
            Assert.AreEqual("Contoso"                  , hardware.Manufacturer);
            Assert.AreEqual("SN123"                    , hardware.SerialNumber);
            Assert.AreEqual(BatteryChemistry.LithiumIon, hardware.Chemistry   );
            Assert.AreEqual("Lithium Ion"              , hardware.Model       );
            Assert.AreEqual(50000.0, hardware.DesignedCapacity.GetValueOrDefault()   , 0.0001);
            Assert.AreEqual(45000.0, hardware.FullChargedCapacity.GetValueOrDefault(), 0.0001);
            Assert.AreEqual(10.0   , hardware.DegradationLevel.GetValueOrDefault()   , 0.0001);

            var information = hardware.Information;

            AssertInformation(information, "Battery Tag"    , "7"                                , "0x00000007"   );
            AssertInformation(information, "Chemistry"      , "Lithium Ion"                      , "LION"         );
            AssertInformation(information, "Is Rechargeable", "Yes"                              , bool.TrueString);
            AssertInformation(information, "Capabilities"   , "System Battery, Relative Capacity", "0xC0000000"   );
            AssertInformation(information, "Unique ID"      , "UID-123"                          , "UID-123"      );
            AssertInformation(information, "Cycle Count"    , "123"                              , "0x0000007B"   );

            var report = hardware.GetReport();

            StringAssert.Contains(report, "Name: Internal Battery"           );
            StringAssert.Contains(report, "Manufacturer: Contoso"            );
            StringAssert.Contains(report, "Serial Number: SN123"             );
            StringAssert.Contains(report, "Chemistry: Lithium Ion"           );
            StringAssert.Contains(report, "Degradation Level: 10 %"          );
            StringAssert.Contains(report, "Designed Capacity: 50000 mWh"     );
            StringAssert.Contains(report, "Fully-Charged Capacity: 45000 mWh");
        }

        /// <summary>
        /// Verifies that battery hardware falls back to unique ID when device path is missing.
        /// </summary>
        [TestMethod]
        public void Constructor_UsesUniqueIDWithoutDevicePath()
        {
            // Act
            using BatteryHardware hardware = CreateBatteryHardware(
                string.Empty,
                "Battery",
                string.Empty,
                string.Empty,
                "Unique ID/With Spaces",
                batteryTag: 1,
                designedCapacity: 1,
                fullChargedCapacity: 1,
                cycleCount: 0);

            // Assert
            Assert.AreEqual("Battery/Unique_ID_With_Spaces", hardware.ID);

            Assert.IsFalse(hardware.Information.Any(item => item.Name == "Cycle Count"));
        }

        /// <summary>
        /// Verifies that battery hardware reports detached battery tag only.
        /// </summary>
        [TestMethod]
        public void Constructor_ReportsDetachedBatteryTag()
        {
            // Act
            using BatteryHardware hardware = CreateBatteryHardware(
                string.Empty,
                "Detached",
                string.Empty,
                string.Empty,
                string.Empty,
                batteryTag: 0,
                designedCapacity: 50000,
                fullChargedCapacity: 45000,
                cycleCount: 0);

            // Assert
            Assert.AreEqual("Battery/Detached", hardware.ID);

            Assert.IsFalse(hardware.DesignedCapacity.HasValue);

            Assert.AreEqual(1, hardware.Information.Count);

            AssertInformation(hardware.Information, "Battery Tag", "0", "0x00000000");
        }

        /// <summary>
        /// Verifies how the battery reports charging, discharging, or unavailable readings.
        /// A failed status read clears the cached measurements.
        /// </summary>
        [TestMethod]
        public void Refresh_UpdatesDynamicState()
        {
            // Arrange
            var device = new FakeBatteryDevice
            {
                DevicePath = "test-device",
                Information = new BatteryInformation
                {
                    Capabilities        = BatteryNativeMethods.BatterySystemBattery | BatteryNativeMethods.BatteryIsShortTerm,
                    Technology          = 1,
                    DesignedCapacity    = 60_000,
                    FullChargedCapacity = 50_000,
                },
                StatusSucceeded        = false,
                EstimatedTimeSucceeded = false,
                TemperatureSucceeded   = false,
            };

            // Act and assert
            using var hardware = new BatteryHardware(device);

            Assert.AreEqual(0, hardware.Controls.Count   );
            Assert.AreEqual(0, hardware.SubHardware.Count);

            Assert.IsNotNull(hardware.Sensors);

            hardware.Refresh();

            Assert.IsFalse(hardware.LastRefreshSucceeded);
            Assert.IsFalse(hardware.RemainingCapacity.HasValue);
            Assert.IsFalse(hardware.ChargeDischargeRate.HasValue);

            device.StatusSucceeded        = true;
            device.EstimatedTimeSucceeded = true;
            device.TemperatureSucceeded   = true;
            device.EstimatedSeconds       = 600;
            device.TenthsKelvin           = 3000;
            device.Status = new BatteryStatus
            {
                Capacity = 25_000,
                Voltage  = 10_000,
                Rate     = 5_000,
            };

            hardware.Refresh();

            Assert.IsTrue(hardware.LastRefreshSucceeded);

            Assert.AreEqual(5.0  , hardware.ChargeDischargeRate   );
            Assert.AreEqual(0.5  , hardware.ChargeDischargeCurrent);
            Assert.AreEqual(600.0, hardware.RemainingTime         );

            StringAssert.Contains(hardware.GetReport(), "Charge Rate");
            StringAssert.Contains(hardware.GetReport(), "Remaining Time (Estimated)");

            device.Status = new BatteryStatus
            {
                Capacity = BatteryNativeMethods.BatteryUnknownCapacity,
                Voltage  = BatteryNativeMethods.BatteryUnknownVoltage,
                Rate     = -5_000,
            };
            device.EstimatedSeconds = BatteryNativeMethods.BatteryUnknownTime;

            hardware.Refresh();

            Assert.AreEqual(-5.0, hardware.ChargeDischargeRate);

            Assert.IsFalse(hardware.ChargeDischargeCurrent.HasValue);
            Assert.IsFalse(hardware.RemainingTime.HasValue);

            StringAssert.Contains(hardware.GetReport(), "Discharge Rate");

            device.Status = new BatteryStatus
            {
                Capacity = 1,
                Voltage  = 1,
                Rate     = unchecked((int)BatteryNativeMethods.BatteryUnknownRate),
            };

            hardware.Refresh();

            Assert.IsFalse(hardware.ChargeDischargeRate.HasValue);
        }

        /// <summary>
        /// Verifies stable-ID fallbacks, information cache invalidation and chemistry mappings.
        /// </summary>
        [TestMethod]
        public void Constructor_IdentityAndChemistryBranches()
        {
            // Act and assert
            Assert.ThrowsExactly<ArgumentNullException>(() => new BatteryHardware(null));
            Assert.ThrowsExactly<ArgumentNullException>(() => BatteryHardware.CreateHardwareID(null));

            var serialDevice = new FakeBatteryDevice
            {
                DevicePath   = string.Empty,
                UniqueID     = string.Empty,
                SerialNumber = "SERIAL ONLY",
            };

            using (var serialHardware = new BatteryHardware(serialDevice))
            {
                Assert.AreEqual("Battery/SERIAL_ONLY", serialHardware.ID);
            }

            foreach (var chemistry in new[]
            {
                BatteryChemistry.LeadAcid,
                BatteryChemistry.NickelCadmium,
                BatteryChemistry.NickelMetalHydride,
                BatteryChemistry.LithiumIon,
                BatteryChemistry.NickelZinc,
                BatteryChemistry.AlkalineManganese,
                BatteryChemistry.Unknown,
            })
            {
                var chemistryDevice = new FakeBatteryDevice
                {
                    DevicePath = "chemistry-" + chemistry,
                    Chemistry  = chemistry,
                };

                using var chemistryHardware = new BatteryHardware(chemistryDevice);

                Assert.IsNotNull(chemistryHardware.Model);
            }

            var cacheDevice = new FakeBatteryDevice
            {
                DevicePath = "cache",
                Information = new BatteryInformation
                {
                    Capabilities = 0,
                    Technology   = 0,
                    CycleCount   = BatteryNativeMethods.BatteryUnknownCapacity,
                },
            };

            using var cacheHardware = new BatteryHardware(cacheDevice);

            var firstInformation = cacheHardware.Information;

            HardwareLocalization.Culture = CultureInfo.GetCultureInfo("de-DE");

            Assert.AreNotSame(firstInformation, cacheHardware.Information);
        }

        /// <summary>
        /// Verifies direct percentages take precedence over derived values.
        /// </summary>
        /// <param name="percentage">The reported percentage, including empty and full boundaries.</param>
        [TestMethod]
        [DataRow(0)]
        [DataRow(63)]
        [DataRow(100)]
        public void Refresh_UsesDirectPercentageWithoutPhysicalCapacity(int percentage)
        {
            // Arrange
            var device = new FakeBatteryDevice
            {
                ChargeLevel     = percentage,
                StatusSucceeded = true,
                Information     = new BatteryInformation
                {
                    DesignedCapacity    = BatteryNativeMethods.BatteryUnknownCapacity,
                    FullChargedCapacity = BatteryNativeMethods.BatteryUnknownCapacity,
                },
                Status          = new BatteryStatus
                {
                    Capacity = BatteryNativeMethods.BatteryUnknownCapacity,
                    Voltage  = BatteryNativeMethods.BatteryUnknownVoltage,
                    Rate     = unchecked((int)BatteryNativeMethods.BatteryUnknownRate),
                },
            };

            using var hardware = new BatteryHardware(device);

            // Act
            hardware.Refresh();

            // Assert
            Assert.AreEqual((double)percentage, hardware.ChargeLevel);

            Assert.IsFalse(hardware.RemainingCapacity.HasValue);
            Assert.IsFalse(hardware.DesignedCapacity.HasValue);
            Assert.IsFalse(hardware.FullChargedCapacity.HasValue);

            // Act
            device.StatusSucceeded = false;
            hardware.Refresh();

            // Assert
            Assert.IsNull(hardware.ChargeLevel);
        }

        /// <summary>
        /// Verifies invalid direct percentages do not override an available capacity-derived value.
        /// </summary>
        [TestMethod]
        public void Refresh_InvalidDirectPercentageFallsBackToPhysicalCapacity()
        {
            // Arrange
            var device = new FakeBatteryDevice
            {
                ChargeLevel     = double.NaN,
                StatusSucceeded = true,
                Status          = new BatteryStatus
                {
                    Capacity = 25_000,
                    Voltage  = BatteryNativeMethods.BatteryUnknownVoltage,
                    Rate     = unchecked((int)BatteryNativeMethods.BatteryUnknownRate),
                },
            };

            using var hardware = new BatteryHardware(device);

            // Act
            hardware.Refresh();

            // Assert
            Assert.AreEqual(50.0, hardware.ChargeLevel);

            // Act
            device.ChargeLevel = 75;
            hardware.Refresh();

            // Assert
            Assert.AreEqual(75.0, hardware.ChargeLevel);
        }

        #endregion

        #region Private

        /// <summary>
        /// Asserts the battery information exposed by the hardware instance.
        /// </summary>
        /// <param name="information">The information used by the operation.</param>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <param name="value">The value to use for assert information.</param>
        /// <param name="rawValue">The raw value used by the operation.</param>
        private static void AssertInformation(
            IReadOnlyList<IHardwareInformation> information,
            string name,
            string value,
            string rawValue)
        {
            var item = information.Single(current => current.Name == name);

            Assert.AreEqual(value   , item.Value   );
            Assert.AreEqual(rawValue, item.RawValue);
        }

        /// <summary>
        /// Verifies that create battery hardware.
        /// </summary>
        /// <param name="devicePath">The platform-specific path identifying the device.</param>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <param name="manufacturer">The manufacturer used by the operation.</param>
        /// <param name="serialNumber">The serial number used by the operation.</param>
        /// <param name="uniqueID">The unique identifier.</param>
        /// <param name="batteryTag">The battery tag used by the operation.</param>
        /// <param name="designedCapacity">The designed capacity used by the operation.</param>
        /// <param name="fullChargedCapacity">The full charged capacity used by the operation.</param>
        /// <param name="cycleCount">The cycle count used by the operation.</param>
        /// <returns>A new battery hardware instance.</returns>
        private static BatteryHardware CreateBatteryHardware(
            string devicePath,
            string name,
            string manufacturer,
            string serialNumber,
            string uniqueID,
            uint batteryTag,
            uint designedCapacity,
            uint fullChargedCapacity,
            uint cycleCount)
        {
            var information = new BatteryInformation
            {
                Capabilities        = 0xC0000000u,
                Technology          = 1,
                Chemistry0          = (byte)'L',
                Chemistry1          = (byte)'I',
                Chemistry2          = (byte)'O',
                Chemistry3          = (byte)'N',
                DesignedCapacity    = designedCapacity,
                FullChargedCapacity = fullChargedCapacity,
                CycleCount          = cycleCount,
            };

            var device = new BatteryDevice(
                devicePath,
                batteryTag == 0
                    ? new SafeFileHandle(new IntPtr(  -1), false)
                    : new SafeFileHandle(new IntPtr(1234), false),
                batteryTag,
                information,
                name,
                manufacturer,
                serialNumber,
                uniqueID);

            return new BatteryHardware(device);
        }

        /// <summary>
        /// Supplies deterministic battery metadata and readings to hardware model tests.
        /// </summary>
        sealed class FakeBatteryDevice : IBatteryDevice
        {
            #region Properties

            /// <inheritdoc/>
            public uint BatteryTag { get; set; } = 1;

            /// <inheritdoc/>
            public double? ChargeLevel { get; set; }

            /// <inheritdoc/>
            public bool IsChargeLevelEstimated { get; set; }

            /// <inheritdoc/>
            public BatteryChemistry Chemistry { get; set; } = BatteryChemistry.LithiumIon;

            /// <inheritdoc/>
            public string ChemistryCode { get; set; } = "LION";

            /// <inheritdoc/>
            public string DevicePath { get; set; } = "device";

            /// <summary>
            /// Gets or sets the estimated time returned by the fake.
            /// </summary>
            public uint EstimatedSeconds { get; set; }

            /// <summary>
            /// Gets or sets whether estimated-time reads succeed.
            /// </summary>
            public bool EstimatedTimeSucceeded { get; set; }

            /// <inheritdoc/>
            public BatteryInformation Information { get; set; } = new BatteryInformation
            {
                Capabilities        = BatteryNativeMethods.BatterySystemBattery,
                Technology          = 1,
                DesignedCapacity    = 60_000,
                FullChargedCapacity = 50_000,
            };

            /// <inheritdoc/>
            public bool IsAttached { get; set; } = true;

            /// <inheritdoc/>
            public string Manufacturer { get; set; } = "Manufacturer";

            /// <inheritdoc/>
            public string Name { get; set; } = "Battery";

            /// <inheritdoc/>
            public string SerialNumber { get; set; } = string.Empty;

            /// <summary>
            /// Gets or sets the status returned by the fake.
            /// </summary>
            public BatteryStatus Status { get; set; }

            /// <summary>
            /// Gets or sets whether status reads succeed.
            /// </summary>
            public bool StatusSucceeded { get; set; }

            /// <summary>
            /// Gets or sets the temperature returned by the fake.
            /// </summary>
            public uint TenthsKelvin { get; set; }

            /// <summary>
            /// Gets or sets whether temperature reads succeed.
            /// </summary>
            public bool TemperatureSucceeded { get; set; }

            /// <inheritdoc/>
            public string UniqueID { get; set; } = string.Empty;

            #endregion

            #region Public

            /// <inheritdoc/>
            public void Dispose()
            {
            }

            /// <inheritdoc/>
            public bool TryReadEstimatedTime(out uint seconds)
            {
                seconds = EstimatedSeconds;

                return EstimatedTimeSucceeded;
            }

            /// <inheritdoc/>
            public bool TryReadStatus(out BatteryStatus status)
            {
                status = Status;

                return StatusSucceeded;
            }

            /// <inheritdoc/>
            public bool TryReadTemperature(out uint tenthsKelvin)
            {
                tenthsKelvin = TenthsKelvin;

                return TemperatureSucceeded;
            }

            #endregion
        }

        #endregion
    }
}
