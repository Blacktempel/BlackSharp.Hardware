// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Driver.Backends;
using BlackSharp.Driver.Devices;
using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Memory.Enums;
using BlackSharp.Hardware.Memory.Hardware;
using BlackSharp.Hardware.Memory.Localization;
using BlackSharp.Hardware.Memory.Models;
using BlackSharp.Hardware.Memory.Provider;
using BlackSharp.Hardware.Memory.Reporting;

namespace BlackSharp.Hardware.Memory.Tests.Reporting
{
    /// <summary>
    /// Verifies rich diagnostic formatting and hardware wrappers with simulated DIMMs.
    /// </summary>
    [TestClass]
    public sealed class MemoryHardwareReportingCoverageTests
    {
        #region Public

        /// <summary>
        /// Verifies all optional module report and information sections with a complete synthetic snapshot.
        /// </summary>
        [TestMethod]
        public void RichModuleSnapshot_ReportsAllOptionalSections()
        {
            // Arrange
            var snapshot = CreateRichSnapshot();

            // Act
            var information = MemoryHardwareInformationFactory.Create(snapshot);
            var report      = MemoryHardwareReportBuilder.Build(snapshot);

            // Assert
            Assert.IsTrue(information.Count > 35);

            var numericInformation = information
                .Where(item => item.InformationKind == HardwareInformationKind.Integer
                            || item.InformationKind == HardwareInformationKind.Number)
                .ToArray();

            Assert.IsNotEmpty(numericInformation);
            Assert.IsTrue(numericInformation.All(item => !string.IsNullOrWhiteSpace(item.RawValue)));

            Assert.AreEqual(
                "32",
                information.Single(item => item.ID.EndsWith("/CapacityGB", StringComparison.Ordinal)).RawValue);
            Assert.AreEqual(
                "1.25",
                information.Single(item => item.ID.EndsWith("/MediumTimeBase", StringComparison.Ordinal)).RawValue);

            StringAssert.Contains(report, "ExtensionProfiles");
            StringAssert.Contains(report, "PMICTelemetry");
            StringAssert.Contains(report, "SPDFields");
            StringAssert.Contains(report, "0000:");

            Assert.ThrowsExactly<ArgumentNullException>(() => MemoryHardwareReportBuilder.Build(null));
        }

        /// <summary>
        /// Verifies that the controller and system memory reports distinguish populated snapshots from missing ones.
        /// </summary>
        [TestMethod]
        public void SnapshotReports_PopulatedAndNull_RenderDeterministically()
        {
            // Act and assert
            var timestamp = new DateTime(2026, 1, 2, 3, 4, 5, DateTimeKind.Utc);
            var controller = new MemoryControllerSnapshot(
                1, 2, 3, 4, 5, 6, 7, 8, 9, 2, "test", timestamp);
            var system = new SystemMemorySnapshot(1000, 250, 2000, 500, timestamp);

            Assert.IsTrue(controller.HasAnyData);

            Assert.AreEqual(75.0, system.PhysicalLoadPercent);
            Assert.AreEqual(75.0, system.VirtualLoadPercent );

            StringAssert.Contains(MemoryControllerHardwareReportBuilder.Build(controller), "MemoryClockHz: 1");
            StringAssert.Contains(MemoryControllerHardwareReportBuilder.Build(null), "(null)");
            StringAssert.Contains(SystemMemoryHardwareReportBuilder.Build(system), "PhysicalUsedBytes: 750");
            StringAssert.Contains(SystemMemoryHardwareReportBuilder.Build(null), "(null)");

            var invalid = new SystemMemorySnapshot(10, 20, null, null, timestamp);

            Assert.AreEqual((ulong)0, invalid.PhysicalUsedBytes  );
            Assert.AreEqual(0.0     , invalid.PhysicalLoadPercent);

            Assert.IsNull(invalid.VirtualUsedBytes);
            Assert.IsNull(invalid.VirtualLoadPercent);
        }

        /// <summary>
        /// Verifies memory controller provider behavior when its backend is unavailable.
        /// </summary>
        [TestMethod]
        public void MemoryControllerProviderHandlesUnavailableBackend()
        {
            // Arrange
            using var backend = new UnavailableBackend();

            using var driver = new DriverDevice(backend);

            var controllerProvider = new MemoryControllerHardwareProvider(driver);
            int controllerChanges  = 0;

            controllerProvider.HardwareChanged += (_, _) => ++controllerChanges;

            // Act and assert
            Assert.IsEmpty(controllerProvider.DiscoverMemoryControllerHardware());
            Assert.IsEmpty(controllerProvider.DiscoverHardware());
            Assert.IsEmpty(controllerProvider.Hardware);

            Assert.AreEqual(0, controllerChanges);

            Assert.ThrowsExactly<ArgumentNullException>(() => new MemoryControllerHardwareProvider(null));
        }

        /// <summary>
        /// Verifies PMIC and thermal location cloning retains independent probe state.
        /// </summary>
        [TestMethod]
        public void LocationProbeCopies_UpdateOnlyRequestedEvidence()
        {
            // Act
            var pmic     = new MemoryPMICLocation(1, 0x50, "PMIC");
            var probed   = pmic.WithProbeData(2, 3, 4);
            var location = new MemoryModuleLocation(2, 3, 0x52, 0x18, 0x58, new[] { pmic });
            var withPmic = location.WithPMICProbe(new[] { probed });
            var withThermal = withPmic.WithThermalSensorProbe(new MemoryVolatileData
            {
                HasThermalSensor     = true,
                ThermalSensorEnabled = false,
            });
            var withoutThermal = location.WithThermalSensorProbe(null);

            // Assert
            Assert.IsTrue(probed.IsPresent);

            Assert.AreEqual((byte)2, probed.RevisionID);
            Assert.AreEqual((byte)3, probed.VendorID0 );
            Assert.AreEqual((byte)4, probed.VendorID1 );

            Assert.HasCount(1, withPmic.PMICLocations);

            Assert.AreEqual(true , withThermal.HasThermalSensor    );
            Assert.AreEqual(false, withThermal.ThermalSensorEnabled);

            Assert.IsNull(withoutThermal.ThermalSensorAddress);
        }

        #endregion

        #region Private

        private static MemoryModuleSnapshot CreateRichSnapshot()
        {
            var timings = new MemoryTimingData
            {
                CASLatenciesSupported = new[] { 20, 22, 24 },
            };

            foreach (var property in typeof(MemoryTimingData).GetProperties()
                         .Where(property => property.PropertyType == typeof(decimal?)))
            {
                property.SetValue(timings, (decimal?)1.25m);
            }

            var voltages = new MemoryVoltageData[]
            {
                new MemoryVoltageData(
                    10,
                    MemoryVoltageRail.MemoryController,
                    1.1,
                    MemoryVoltageCapability.Nominal | MemoryVoltageCapability.Operable |
                    MemoryVoltageCapability.Endurant | MemoryVoltageCapability.Present,
                    0xAA),
                new MemoryVoltageData(11, MemoryVoltageRail.Unknown, null, 0, 0xBB),
                new MemoryVoltageData(
                    12,
                    MemoryVoltageRail.Unknown,
                    null,
                    0,
                    0xCC,
                    MemoryVoltageDataKind.RegulatorSourcing,
                    1,
                    new[] { MemoryVoltageRail.MemoryController, MemoryVoltageRail.VDD }),
            };
            var profile = new MemoryExtensionProfile(
                MemoryExtensionProfileKind.XMP,
                0x180,
                "3.0",
                1,
                true,
                2,
                5,
                0x12,
                0x34,
                voltages);
            var staticData = new MemoryStaticData
            {
                MemoryType                  = MemoryType.DDR5,
                SPDMemoryTypeCode           = 0x12,
                SPDRevision                 = "1.0",
                ModuleType                  = "UDIMM",
                ModuleManufacturer          = "Test Manufacturer",
                ModuleManufacturingLocation = "01",
                ModuleManufacturingDate     = "2026-W01",
                ModuleSerialNumber          = "1234",
                ModulePartNumber            = "TEST-DIMM",
                ModuleRevisionCode          = "A",
                DRAMManufacturer            = "Test DRAM",
                DRAMStepping                = "B",
                ModuleOrganization          = "2 ranks",
                ModuleMemoryBusWidth        = "64 bit",
                CapacityGB                  = 32,
                HasThermalSensor            = true,
                SPDLength                   = 1024,
                BaseCRC                     = "ABCD",
                BaseCRCValid                = true,
                Voltages                    = voltages,
                SDRAMTimings                = timings,
                ExtensionProfiles           = new[] { profile },
                SPDFields = new[]
                {
                    new MemorySPDField(0, 2, MemoryTextKey.CategoryBase, MemoryTextKey.BaseModuleTypeSection, "1.0", "0x10"),
                },
            };
            var volatileData = new MemoryVolatileData
            {
                TemperatureCelsius                    = 42,
                TemperatureResolutionCelsius          = 0.25,
                RawTemperature                        = 0x1234,
                HasThermalSensor                      = true,
                ThermalSensorEnabled                  = true,
                ThermalSensorCapabilitiesRegister     = 1,
                ThermalSensorConfigurationRegister    = 2,
                ThermalSensorLowLimitCelsius          = 10,
                ThermalSensorHighLimitCelsius         = 80,
                ThermalSensorCriticalLimitCelsius     = 90,
                ThermalSensorCriticalLowLimitCelsius  = 5,
                ThermalSensorCriticalHighLimitCelsius = 95,
                ThermalSensorManufacturerID           = 0x11,
                ThermalSensorDeviceID                 = 0x22,
                ThermalSensorStatus                   = "OK",
                TemperatureSource                     = "Test",
                TimestampUtc                          = DateTime.UtcNow,
                PMICTelemetry = new[]
                {
                    new MemoryPMICTelemetryData("PMIC", Abstractions.Enums.SensorType.Voltage, 1.1, "V", 0x50, 1, 2, 3, "Test"),
                },
            };
            var location = new MemoryModuleLocation(
                0,
                1,
                0x50,
                0x18,
                0x58,
                new[] { new MemoryPMICLocation(0, 0x50, "PMIC", true, 1, 2, 3) },
                true,
                true);

            return new MemoryModuleSnapshot(location, MemoryType.DDR5, staticData, volatileData, Enumerable.Range(0, 40).Select(value => (byte)value).ToArray());
        }

        private sealed class UnavailableBackend : NativeHardwareBackend
        {
            #region Properties

            public override bool IsAvailable => true;

            public override string ExtractedFilePath => string.Empty;

            #endregion

            #region Public

            public override bool TryControl(uint controlCode, IntPtr inputBuffer, uint inputBufferSize, IntPtr outputBuffer, uint outputBufferSize, out uint bytesReturned, out int errorCode)
            {
                bytesReturned = 0;
                errorCode     = 1;

                return false;
            }

            public override void Dispose()
            {
            }

            #endregion
        }

        #endregion
    }
}
