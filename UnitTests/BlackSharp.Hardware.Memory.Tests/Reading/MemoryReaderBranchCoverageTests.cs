// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Driver.Backends;
using BlackSharp.Driver.Devices;
using BlackSharp.Driver.Models;
using BlackSharp.Hardware.Memory.Access;
using BlackSharp.Hardware.Memory.Enums;
using BlackSharp.Hardware.Memory.Hardware;
using BlackSharp.Hardware.Memory.Models;
using BlackSharp.Hardware.Memory.Provider;
using BlackSharp.Hardware.Memory.Reading;
using System.Globalization;

namespace BlackSharp.Hardware.Memory.Tests.Reading
{
    /// <summary>
    /// Verifies memory-reader discovery fallbacks and hardware lifecycle branches.
    /// </summary>
    [TestClass]
    public sealed class MemoryReaderBranchCoverageTests
    {
        #region Public

        /// <summary>
        /// Verifies unsupported memory, unavailable controllers, and zero-slot discovery results.
        /// </summary>
        [TestMethod]
        public void DiscoverModuleLocations_IncompleteInputs_ReturnsExplicitCompleteness()
        {
            // Arrange
            var otherReader = new MemoryReader(new ConfigurableAccess { MemoryType = MemoryType.Other });

            // Act and assert
            Assert.IsFalse(otherReader.DiscoverModuleLocations().IsComplete);

            var throwingReader = new MemoryReader(new ConfigurableAccess { ThrowOnControllers = true });

            Assert.IsFalse(throwingReader.DiscoverModuleLocations().IsComplete);

            var nullReader = new MemoryReader(new ConfigurableAccess { Controllers = null });

            Assert.IsFalse(nullReader.DiscoverModuleLocations().IsComplete);

            var disabledReader = new MemoryReader(new ConfigurableAccess
            {
                Controllers = new[]
                {
                    new MemorySMBusController
                    {
                        Type      = MemorySMBusControllerType.IntelI801,
                        IsEnabled = false,
                    },
                },
            });

            Assert.IsFalse(disabledReader.DiscoverModuleLocations().IsComplete);

            var zeroSlotReader = new MemoryReader(
                new ConfigurableAccess(),
                new MemoryReaderOptions { MaximumSlotCount = -1 });

            Assert.IsTrue(zeroSlotReader.DiscoverModuleLocations().IsComplete);

            Assert.AreEqual(0, zeroSlotReader.ReadModules().Count);

            Assert.IsNotEmpty(zeroSlotReader.GetPerformanceMeasurements());

            Assert.IsNotNull(zeroSlotReader.ReadVolatileData(null, MemoryType.Other));

            Assert.IsNull(zeroSlotReader.ReadModule(new MemoryModuleLocation(0, 0, 0x50, 0x18, 0x50), MemoryType.Other));
        }

        /// <summary>
        /// Verifies that denied SPD pages do not hide available DDR5 hub temperature and alarm limits.
        /// </summary>
        /// <param name="readVolatileData">Whether the reader should also request the current temperature.</param>
        [TestMethod]
        [DataRow(false)]
        [DataRow(true)]
        public void DDR5RetainsThermalTelemetryWhenSpdPagesAreUnavailable(bool readVolatileData)
        {
            // Arrange
            var transport = new ConfigurableAccess { MemoryType = MemoryType.DDR5 };
            transport.HubRegisters[0x05] = new byte[] { 0x02 };
            transport.HubRegisters[0x1A] = new byte[] { 0x00 };
            transport.HubRegisters[0x1C] = new byte[] { 0x00, 0x05 };
            transport.HubRegisters[0x31] = new byte[] { 0x80, 0x02 };

            var options = new MemoryReaderOptions
            {
                ReadVolatileData        = readVolatileData,
                SPDDataRetries          = 1,
                SPDConfigurationRetries = 1,
                SPDThermalSensorRetries  = 1,
                PMICTelemetryAccessMode  = MemoryPMICTelemetryAccessMode.Disabled,
            };
            var reader   = new MemoryReader(transport, options);
            var location = new MemoryModuleLocation(0, 3, 0x53, null, 0x53);

            // Act
            var snapshot = reader.ReadModule(location, MemoryType.DDR5);

            // Assert
            Assert.IsNotNull(snapshot);
            Assert.AreEqual(MemoryType.DDR5, snapshot.MemoryType);
            Assert.IsTrue(snapshot.StaticData.HasThermalSensor);
            Assert.IsEmpty(snapshot.DumpSPD());
            Assert.AreEqual(80D, snapshot.VolatileData.ThermalSensorHighLimitCelsius);
            Assert.AreEqual(readVolatileData ? 40D : (double?)null, snapshot.VolatileData.TemperatureCelsius);
        }

        /// <summary>
        /// Verifies that an independently constructed DDR5 location is probed before its first temperature read.
        /// </summary>
        [TestMethod]
        public void DDR5ProbesAnUnclassifiedHubBeforeReadingItsTemperature()
        {
            // Arrange
            var transport = new ConfigurableAccess { MemoryType = MemoryType.DDR5 };
            transport.HubRegisters[0x05] = new byte[] { 0x02 };
            transport.HubRegisters[0x1A] = new byte[] { 0x00 };
            transport.HubRegisters[0x31] = new byte[] { 0x90, 0x02 };

            var reader = new DDR5MemoryModuleReader(transport, new MemoryReaderOptions
            {
                SPDConfigurationRetries = 1,
                SPDThermalSensorRetries  = 1,
                PMICTelemetryAccessMode  = MemoryPMICTelemetryAccessMode.Disabled,
            });

            // Act
            var reading = reader.ReadVolatileData(new MemoryModuleLocation(0, 0, 0x50, null, 0x50));

            // Assert
            Assert.AreEqual(true, reading.HasThermalSensor);
            Assert.AreEqual(true, reading.ThermalSensorEnabled);
            Assert.AreEqual(41D, reading.TemperatureCelsius);
            Assert.IsTrue(reading.TimestampUtc.HasValue);
        }

        /// <summary>
        /// Verifies driver constructors and reader defaults using simulated access.
        /// </summary>
        [TestMethod]
        public void DriverConstructors_CreateAllGenerationReaders()
        {
            // Arrange
            using var backend = new UnavailableBackend();

            // Act
            using var device = new DriverDevice(backend);

            // Assert
            Assert.IsNotNull(new MemoryReader(device));
            Assert.IsNotNull(new MemoryReader(device, new MemoryReaderOptions()));
            Assert.IsNotNull(new DDR3MemoryModuleReader(new ConfigurableAccess()));
            Assert.IsNotNull(new DDR3MemoryModuleReader(new ConfigurableAccess(), new MemoryReaderOptions()));
            Assert.IsNotNull(new DDR4MemoryModuleReader(new ConfigurableAccess()));
            Assert.IsNotNull(new DDR4MemoryModuleReader(new ConfigurableAccess(), new MemoryReaderOptions()));
            Assert.IsNotNull(new DDR5MemoryModuleReader(new ConfigurableAccess()));

            Assert.ThrowsExactly<ArgumentNullException>(() => new MemoryReader((DriverDevice)null));
            Assert.ThrowsExactly<ArgumentNullException>(() => new MemoryReader((IMemorySMBusAccess)null));
            Assert.ThrowsExactly<ArgumentNullException>(() => new MemoryHardwareProvider((IMemorySMBusAccess)null));

            Assert.IsNotNull(new MemoryHardwareProvider(new ConfigurableAccess(), null));
            Assert.IsNotNull(new MemoryHardwareProvider(device));
            Assert.IsNotNull(new MemoryHardwareProvider(device, new MemoryHardwareProviderOptions()));
        }

        /// <summary>
        /// Verifies that missing optional capabilities produce empty providers.
        /// </summary>
        [TestMethod]
        public void AggregateAccess_MissingCapabilities_ReturnsEmptyProviders()
        {
            var access = new EmptyHardwareAccess();

            Assert.AreEqual(0, new MemoryHardwareProvider(access).DiscoverMemoryHardware().Count);
            Assert.AreEqual(0, new MemoryControllerHardwareProvider(access).DiscoverMemoryControllerHardware().Count);
        }

        /// <summary>
        /// Verifies memory hardware naming, localization refresh, sensor invalidation, and constructor guards.
        /// </summary>
        [TestMethod]
        public void MemoryHardware_LifecycleAndLocalizedInformation_AreMaintained()
        {
            // Act and assert
            var location = new MemoryModuleLocation(0, 2, 0x50, 0x18, 0x50);
            var snapshot = new MemoryModuleSnapshot(
                location,
                MemoryType.DDR5,
                new MemoryStaticData { MemoryType = MemoryType.DDR5 },
                null,
                Array.Empty<byte>());
            var reader   = new MemoryReader(new ConfigurableAccess());
            var hardware = new MemoryHardware(snapshot, reader);

            StringAssert.Contains(hardware.Name, "DDR5");

            Assert.AreEqual("Memory/2", hardware.ID               );
            Assert.AreEqual(0         , hardware.Controls.Count   );
            Assert.AreEqual(0         , hardware.SubHardware.Count);

            var originalCulture = CultureInfo.CurrentUICulture;

            try
            {
                CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("en-US");
                var originalInformation = hardware.Information;

                CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("de-DE");

                Assert.AreNotSame(originalInformation, hardware.Information);
            }
            finally
            {
                CultureInfo.CurrentUICulture = originalCulture;
            }

            hardware.Refresh();

            Assert.IsTrue(hardware.LastRefreshUtc.HasValue);

            hardware.MarkNotPresent();

            Assert.IsFalse(hardware.LastRefreshSucceeded);

            Assert.ThrowsExactly<ArgumentNullException>(() => new MemoryHardware(null, reader));
            Assert.ThrowsExactly<ArgumentNullException>(() => new MemoryHardware(snapshot, null));
        }

        /// <summary>
        /// Verifies that DDR4 publishes its single critical temperature limit.
        /// </summary>
        [TestMethod]
        public void MemoryHardware_DDR4PublishesSingleCriticalTemperatureLimit()
        {
            // Arrange
            var snapshot = new MemoryModuleSnapshot(
                new MemoryModuleLocation(0, 1, 0x51, 0x19, 0x51),
                MemoryType.DDR4,
                new MemoryStaticData
                {
                    MemoryType = MemoryType.DDR4,
                },
                new MemoryVolatileData
                {
                    HasThermalSensor                 = true,
                    TemperatureCelsius                = 40,
                    TemperatureResolutionCelsius      = 0.5,
                    ThermalSensorLowLimitCelsius      = 10,
                    ThermalSensorHighLimitCelsius     = 80,
                    ThermalSensorCriticalLimitCelsius = 90,
                },
                Array.Empty<byte>());

            // Act
            var hardware = new MemoryHardware(snapshot, new MemoryReader(new ConfigurableAccess()));

            // Assert
            Assert.AreEqual(5, hardware.Sensors.Count);
            Assert.IsTrue(
                hardware.Sensors.Any(
                    sensor => sensor.ID.EndsWith("/Temperature/CriticalLimit", StringComparison.Ordinal)));
            Assert.IsFalse(
                hardware.Sensors.Any(
                    sensor => sensor.ID.EndsWith("/Temperature/CriticalLowLimit", StringComparison.Ordinal)));
            Assert.IsFalse(
                hardware.Sensors.Any(
                    sensor => sensor.ID.EndsWith("/Temperature/CriticalHighLimit", StringComparison.Ordinal)));
        }

        /// <summary>
        /// Verifies that an explicitly absent thermal sensor does not publish configuration placeholders.
        /// </summary>
        [TestMethod]
        public void MemoryHardware_AbsentThermalSensorDoesNotPublishConfigurationPlaceholders()
        {
            // Arrange
            var snapshot = new MemoryModuleSnapshot(
                new MemoryModuleLocation(0, 1, 0x51, 0x19, 0x51),
                MemoryType.DDR4,
                new MemoryStaticData
                {
                    MemoryType = MemoryType.DDR4,
                },
                new MemoryVolatileData
                {
                    HasThermalSensor             = false,
                    TemperatureResolutionCelsius = 0.25,
                },
                Array.Empty<byte>());

            // Act
            var hardware = new MemoryHardware(snapshot, new MemoryReader(new ConfigurableAccess()));

            // Assert
            Assert.AreEqual(0, hardware.Sensors.Count);
        }

        #endregion

        #region Private

        private sealed class ConfigurableAccess : IMemorySMBusAccess
        {
            #region Properties

            public IReadOnlyList<MemorySMBusController> Controllers { get; set; } = new[]
            {
                new MemorySMBusController
                {
                    Type      = MemorySMBusControllerType.IntelSkylakeIMC,
                    IsEnabled = false,
                    Index     = 0,
                },
            };

            public MemoryType MemoryType { get; set; } = MemoryType.DDR4;

            public bool ThrowOnControllers { get; set; }

            /// <summary>
            /// Gets the simulated DDR5 hub register responses by command index.
            /// </summary>
            public Dictionary<ushort, byte[]> HubRegisters { get; } = new();

            #endregion

            #region Public

            public MemoryType GetSystemMemoryType()
            {
                return MemoryType;
            }

            public bool TryGetSMBusControllers(out IReadOnlyList<MemorySMBusController> controllers, out DriverIoctlFailure? failure)
            {
                failure = null;

                if (ThrowOnControllers)
                {
                    throw new InvalidOperationException();
                }

                controllers = Controllers;

                return true;
            }

            public bool TryReadSMBus(
                uint controllerIndex,
                ushort address,
                ushort command,
                ushort length,
                MemorySMBusAccessKind accessKind,
                MemorySMBusTransferFlags flags,
                out byte[] data,
                out MemoryAccessError error)
            {
                error = MemoryAccessError.None;

                if (accessKind == MemorySMBusAccessKind.SPDHubRegister
                 && HubRegisters.TryGetValue(command, out data))
                {
                    return true;
                }

                data = Array.Empty<byte>();

                return false;
            }

            #endregion
        }

        private sealed class EmptyHardwareAccess : IMemoryHardwareAccess
        {
            public IMemorySMBusTransport SMBus => null;

            public bool TryGetMemoryControllerAccess(out IMemoryControllerAccess access)
            {
                access = null;
                return false;
            }
        }

        private sealed class UnavailableBackend : NativeHardwareBackend
        {
            #region Properties

            public override string ExtractedFilePath => string.Empty;

            public override bool IsAvailable => true;

            #endregion

            #region Public

            public override void Dispose()
            {
            }

            public override bool TryControl(
                uint controlCode,
                IntPtr inputBuffer,
                uint inputBufferSize,
                IntPtr outputBuffer,
                uint outputBufferSize,
                out uint bytesReturned,
                out int errorCode)
            {
                bytesReturned = 0;
                errorCode     = 1;

                return false;
            }

            #endregion
        }

        #endregion
    }
}
