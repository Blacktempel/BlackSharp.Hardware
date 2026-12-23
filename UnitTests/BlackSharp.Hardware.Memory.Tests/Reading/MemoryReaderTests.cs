// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Logging;
using BlackSharp.Driver.Backends;
using BlackSharp.Driver.Devices;
using BlackSharp.Driver.Interop;
using BlackSharp.Driver.Models;
using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Abstractions.Events;
using BlackSharp.Hardware.Abstractions.Interfaces;
using BlackSharp.Hardware.Abstractions.Logging;
using BlackSharp.Hardware.Abstractions.Models;
using BlackSharp.Hardware.Localization;
using BlackSharp.Hardware.Memory.Access;
using BlackSharp.Hardware.Memory.Decoding;
using BlackSharp.Hardware.Memory.Enums;
using BlackSharp.Hardware.Memory.Hardware;
using BlackSharp.Hardware.Memory.Models;
using BlackSharp.Hardware.Memory.Provider;
using BlackSharp.Hardware.Memory.Reading;
using System.Runtime.InteropServices;
using System.Text;
using IoControlAccess = BlackSharp.Core.Interop.Windows.Enums.IoControlAccess;
using IoControlMethod = BlackSharp.Core.Interop.Windows.Enums.IoControlMethod;
using Kernel32 = BlackSharp.Core.Interop.Windows.Native.Kernel32;
using LinuxErrorCodes = BlackSharp.Core.Interop.Linux.LinuxErrorCodes;
using PlatformOperatingSystem = BlackSharp.Core.Platform.OperatingSystem;
using Win32ErrorCodes = BlackSharp.Core.Interop.Windows.Win32ErrorCodes;

namespace BlackSharp.Hardware.Memory.Tests.Reading
{
    /// <summary>
    /// Verifies the behavior of memory reader.
    /// </summary>
    [TestClass]
    public sealed class MemoryReaderTests
    {
        #region Fields

        /// <summary>
        /// Defines the native error code returned when an SMBus device is absent on the current platform.
        /// </summary>
        private static readonly int NativeNoSuchDeviceErrorCode =
            PlatformOperatingSystem.IsLinux()
                ? LinuxErrorCodes.NoSuchDevice
                : Win32ErrorCodes.NoSuchDevice;

        #endregion

        #region Public

        /// <summary>
        /// Verifies that memory diagnostics use the memory assembly's logger with caller-owned SMBus access.
        /// </summary>
        [TestMethod]
        [DoNotParallelize]
        public void MemoryProviderLogsIndependentlyOfTheDriver()
        {
            // Arrange
            var previousLevel = HardwareAssemblyLog<MemoryHardwareProvider>.LogLevel;
            var logFilePath   = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".log");

            try
            {
                HardwareAssemblyLog<MemoryHardwareProvider>.LogLevel = LogLevel.Trace;

                var provider = new MemoryHardwareProvider(
                    new TestSMBusAccess(MemoryType.DDR5, CreateDDR5SPD("MEMORY-LOG")),
                    new MemoryHardwareProviderOptions { LogFilePath = logFilePath });

                // Act
                provider.DiscoverMemoryHardware();

                // Assert
                Assert.AreEqual(logFilePath, HardwareAssemblyLog<MemoryHardwareProvider>.Logger.FilePath);

                StringAssert.Contains(File.ReadAllText(logFilePath), "Memory module discovery:");
            }
            finally
            {
                HardwareAssemblyLog<MemoryHardwareProvider>.ConfigureFilePath(null);
                HardwareAssemblyLog<MemoryHardwareProvider>.LogLevel = previousLevel;

                File.Delete(logFilePath);
            }
        }

        /// <summary>
        /// Verifies that memory hardware provider can skip memory module discovery.
        /// </summary>
        [TestMethod]
        public void MemoryHardwareProviderCanSkipMemoryModuleDiscovery()
        {
            // Act
            var SPD = CreateDDR5SPD("SKIP-DDR5");

            var provider = new MemoryHardwareProvider(
                new TestSMBusAccess(MemoryType.DDR5, SPD),
                new MemoryHardwareProviderOptions
                {
                    IncludeMemoryModules = false,
                });

            // Assert
            Assert.AreEqual(0, provider.DiscoverHardware().Count      );
            Assert.AreEqual(0, provider.DiscoverMemoryHardware().Count);
        }

        /// <summary>
        /// Verifies that memory hardware provider options clone copies hardware selection.
        /// </summary>
        [TestMethod]
        public void MemoryHardwareProviderOptionsCloneCopiesHardwareSelection()
        {
            // Arrange
            var options = new MemoryHardwareProviderOptions
            {
                IncludeMemoryModules            = false,
                IncludeSystemMemoryHardware     = false,
                IncludeMemoryControllerHardware = false,
                ProbeUnknownSMBusControllers    = true,
                SensorLifecycleOptions = new SensorLifecycleOptions
                {
                    MissingValueRemovalThreshold = 7,
                },
            };

            // Act
            var clone = options.Clone();

            // Assert
            Assert.IsFalse(clone.IncludeMemoryModules);
            Assert.IsFalse(clone.IncludeSystemMemoryHardware);
            Assert.IsFalse(clone.IncludeMemoryControllerHardware);
            Assert.IsTrue(clone.ProbeUnknownSMBusControllers);

            Assert.AreNotSame(options.ReaderOptions         , clone.ReaderOptions         );
            Assert.AreNotSame(options.SensorLifecycleOptions, clone.SensorLifecycleOptions);

            Assert.AreEqual(7, clone.SensorLifecycleOptions.MissingValueRemovalThreshold);
        }

        /// <summary>
        /// Verifies that memory controller snapshot treats clock reference fields as data.
        /// </summary>
        [TestMethod]
        public void MemoryControllerSnapshotTreatsClockReferenceFieldsAsData()
        {
            // Arrange
            var snapshot = new MemoryControllerSnapshot(
                null,
                4000000000.0,
                null,
                100000000.0,
                null,
                null,
                null,
                2000000000.0,
                null,
                null,
                "test",
                DateTime.UtcNow);

            // Act and assert
            Assert.IsTrue(snapshot.HasAnyData);

            Assert.AreEqual(4000000000.0, snapshot.MemoryEffectiveClockHz.GetValueOrDefault(), 0.000001);
            Assert.AreEqual(100000000.0 , snapshot.MemoryReferenceClockHz.GetValueOrDefault(), 0.000001);
            Assert.AreEqual(2000000000.0, snapshot.InfinityFabricClockHz.GetValueOrDefault() , 0.000001);
        }

        /// <summary>
        /// Verifies that DDR5 reader uses SPD memory type and dumps encoded SPD.
        /// </summary>
        [TestMethod]
        public void ReadModules_DDR5ReaderUsesSPDMemoryTypeAndDumpsEncodedSPD()
        {
            // Arrange
            var SPD    = CreateDDR5SPD("TEST-DDR5");
            var access = new TestSMBusAccess(MemoryType.DDR5, SPD);

            var reader = new MemoryReader(access, new MemoryReaderOptions { MaximumSlotCount = 2, IOReadDelayMilliseconds = 0, });

            // Act
            var modules = reader.ReadModules();

            // Assert
            Assert.AreEqual(1              , modules.Count              );
            Assert.AreEqual(MemoryType.DDR5, modules[0].MemoryType      );
            Assert.AreEqual(1024           , modules[0].DumpSPD().Length);

            Assert.IsTrue(access.MaximumSPDReadEnd <= 1024);

            Assert.AreEqual("TEST-DDR5", modules[0].StaticData.ModulePartNumber);
            Assert.AreEqual(25.0, modules[0].VolatileData.TemperatureCelsius.GetValueOrDefault(), 0.000001);

            Assert.IsTrue(modules[0].StaticData.HasThermalSensor);
        }

        /// <summary>
        /// Verifies that a failed SPD dump returns an empty result.
        /// </summary>
        [TestMethod]
        public void FailedSPDDumpReturnsEmptyInsteadOfThrowing()
        {
            // Act
            var access = new TestSMBusAccess(MemoryType.DDR5, CreateDDR5SPD("UNREADABLE-DDR5"), maximumReadableSPDBytes: 0);
            var options = new MemoryReaderOptions
            {
                IOReadDelayMilliseconds = 0,
                SPDDataRetries          = 1,
            };

            var location     = new MemoryModuleLocation(0, 0, 0x50, 0x18, 0x50);
            var dumpReader   = new SPDDumpReader(access, options);
            var moduleReader = new DDR5MemoryModuleReader(access, options);

            // Assert
            Assert.AreEqual(0, dumpReader.DumpSPD(location, 512).Length);

            Assert.IsNull(moduleReader.ReadModule(location));
        }

        /// <summary>
        /// Verifies that DDR5 decoder requires minimum dump length.
        /// </summary>
        [TestMethod]
        public void Decode_DDR5MinimumDumpLength()
        {
            // Arrange
            var shortSPD = new byte[512];
            bool thrown  = false;

            // Act
            try
            {
                DDR5SPDDecoder.Decode(shortSPD);
            }
            catch (ArgumentException)
            {
                thrown = true;
            }

            // Assert
            Assert.IsTrue(thrown);
        }

        /// <summary>
        /// Verifies that memory hardware uses generated JEP106 manufacturer names.
        /// </summary>
        [TestMethod]
        public void MemoryHardwareUsesGeneratedJEP106ManufacturerNames()
        {
            // Arrange
            var SPD = CreateDDR3SPD("JEP106-DDR3");

            SPD[117] = 1;
            SPD[118] = 0x4F;
            SPD[148] = 3;
            SPD[149] = 0x0B;

            var provider = new MemoryHardwareProvider(
                new TestSMBusAccess(MemoryType.DDR3, SPD),
                new MemoryHardwareProviderOptions
                {
                    ReaderOptions =
                    {
                        MaximumSlotCount        = 1,
                        IOReadDelayMilliseconds = 0,
                        ReadVolatileData        = false,
                    },
                });

            var hardware = provider.DiscoverHardware().Single();

            // Act
            var report = ((IHardwareReportProvider)hardware).GetReport();

            // Assert
            Assert.AreEqual("Transcend Information", hardware.Manufacturer);

            Assert.IsTrue(
                hardware.Information.Any(
                    information =>
                        information.Name == "Module Manufacturer"
                     && information.Value == "Transcend Information"));
            Assert.IsTrue(
                hardware.Information.Any(
                    information =>
                        information.Name == "DRAM Manufacturer"
                     && information.Value == "Nanya Technology"));

            StringAssert.Contains(report, "ModuleManufacturer: Transcend Information");
            StringAssert.Contains(report, "DRAMManufacturer: Nanya Technology"       );
        }

        /// <summary>
        /// Verifies that the DDR4 reader scans the Skylake IMC through its dedicated transport.
        /// </summary>
        [TestMethod]
        public void ReadModules_DDR4ReaderScansSkylakeIMCWithoutPciIoSpace()
        {
            // Arrange
            var SPD = CreateDDR4SPD("SKL-DDR4");

            var access = new TestSMBusAccess(MemoryType.DDR4, SPD, controllerType: MemorySMBusControllerType.IntelSkylakeIMC, isIOEnabled: false);

            var reader = new MemoryReader(access, new MemoryReaderOptions { MaximumSlotCount = 1, IOReadDelayMilliseconds = 0, });

            // Act
            var modules = reader.ReadModules();

            // Assert
            Assert.AreEqual(1              , modules.Count                         );
            Assert.AreEqual(MemoryType.DDR4, modules[0].MemoryType                 );
            Assert.AreEqual("SKL-DDR4"     , modules[0].StaticData.ModulePartNumber);
        }

        /// <summary>
        /// Verifies that DDR4 reader scans Nuvoton NCT67 SMBus.
        /// </summary>
        [TestMethod]
        public void ReadModules_DDR4ReaderScansNuvotonNct679xSMBus()
        {
            // Arrange
            var SPD = CreateDDR4SPD("NCT-DDR4");

            var access = new TestSMBusAccess(MemoryType.DDR4, SPD, controllerType: MemorySMBusControllerType.NuvotonNct679x);

            var reader = new MemoryReader(access, new MemoryReaderOptions { MaximumSlotCount = 1, IOReadDelayMilliseconds = 0, });

            // Act
            var modules = reader.ReadModules();

            // Assert
            Assert.AreEqual(1              , modules.Count                         );
            Assert.AreEqual(MemoryType.DDR4, modules[0].MemoryType                 );
            Assert.AreEqual("NCT-DDR4"     , modules[0].StaticData.ModulePartNumber);
        }

        /// <summary>
        /// Verifies that DDR3 reader detects thermal sensor when SPD flag is clear but TSOD responds.
        /// </summary>
        [TestMethod]
        public void ReadModules_DDR3DetectsUnflaggedTSOD()
        {
            // Arrange
            var SPD = CreateDDR3SPD("TSOD-DDR3");

            SPD[32] = 0x00;

            var access = new ThermalSensorFallbackAccess(MemoryType.DDR3, SPD);

            var reader = new MemoryReader(access, new MemoryReaderOptions { MaximumSlotCount = 1, IOReadDelayMilliseconds = 0, SPDConfigurationRetries = 1, SPDThermalSensorRetries = 1, });

            // Act
            var module = reader.ReadModules().Single();

            // Assert
            Assert.IsTrue(module.StaticData.HasThermalSensor);
            Assert.IsTrue(module.Location.HasThermalSensor.GetValueOrDefault());

            Assert.AreEqual(0x18, module.Location.ThermalSensorAddress.GetValueOrDefault());
            Assert.AreEqual(25.0, module.VolatileData.TemperatureCelsius.GetValueOrDefault(), 0.000001);
            Assert.AreEqual(1, access.GetThermalRegisterReadCount(0x00));
            Assert.AreEqual(1, access.GetThermalRegisterReadCount(0x05));
        }

        /// <summary>
        /// Verifies that DDR4 reader detects thermal sensor when SPD flag is clear but TSOD responds.
        /// </summary>
        [TestMethod]
        public void ReadModules_DDR4DetectsUnflaggedTSOD()
        {
            // Arrange
            var SPD = CreateDDR4SPD("TSOD-DDR4");

            SPD[14] = 0x00;

            var access = new ThermalSensorFallbackAccess(MemoryType.DDR4, SPD);

            var reader = new MemoryReader(access, new MemoryReaderOptions { MaximumSlotCount = 1, IOReadDelayMilliseconds = 0, SPDConfigurationRetries = 1, SPDThermalSensorRetries = 1, });

            // Act
            var module = reader.ReadModules().Single();

            // Assert
            Assert.AreEqual(MemoryType.DDR4, module.MemoryType);

            Assert.IsTrue(module.StaticData.HasThermalSensor);
            Assert.IsTrue(module.Location.HasThermalSensor.GetValueOrDefault());

            Assert.AreEqual(0x18, module.Location.ThermalSensorAddress.GetValueOrDefault());
            Assert.AreEqual(25.0, module.VolatileData.TemperatureCelsius.GetValueOrDefault(), 0.000001);
            Assert.AreEqual(1, access.GetThermalRegisterReadCount(0x00));
            Assert.AreEqual(1, access.GetThermalRegisterReadCount(0x05));
        }

        /// <summary>
        /// Verifies that Skylake DDR4 discovery finds a TSOD with the SPD flag clear and decodes its signed temperature.
        /// </summary>
        /// <param name="registerValue">The signed temperature and alarm bits of the TSOD register.</param>
        /// <param name="expectedTemperature">The expected temperature in degrees Celsius.</param>
        [TestMethod]
        [DataRow(0x0190, 25.0)]
        [DataRow(0xE000, 0.0)]
        [DataRow(0xFFFE, -0.125)]
        public void ReadModules_DDR4SkylakeDetectsUnflaggedTSOD(int registerValue, double expectedTemperature)
        {
            // Arrange
            var SPD = CreateDDR4SPD("SKL-TSOD");

            SPD[14] = 0x00;

            var access = new ThermalSensorFallbackAccess(MemoryType.DDR4, SPD, MemorySMBusControllerType.IntelSkylakeIMC, false)
            {
                TemperatureRegister = (ushort)registerValue,
            };

            var reader = new MemoryReader(access, new MemoryReaderOptions { MaximumSlotCount = 1, IOReadDelayMilliseconds = 0, SPDConfigurationRetries = 1, SPDThermalSensorRetries = 1, });

            // Act
            var module = reader.ReadModules().Single();

            // Assert
            Assert.AreEqual(MemoryType.DDR4, module.MemoryType);

            Assert.IsTrue(module.StaticData.HasThermalSensor);
            Assert.IsTrue(module.Location.HasThermalSensor.GetValueOrDefault());

            Assert.AreEqual(0x18, module.Location.ThermalSensorAddress.GetValueOrDefault());

            Assert.IsNotNull(module.VolatileData.TemperatureCelsius);

            Assert.AreEqual(expectedTemperature, module.VolatileData.TemperatureCelsius.Value, 0.000001);
            Assert.AreEqual(1, access.GetThermalRegisterReadCount(0x00));
            Assert.AreEqual(1, access.GetThermalRegisterReadCount(0x05));
        }

        /// <summary>
        /// Verifies that memory reader keeps multiple modules when serial is zero and part number matches.
        /// </summary>
        [TestMethod]
        public void ReadModules_KeepsMultipleModulesWhenSerialIsZeroAndPartNumberMatches()
        {
            // Arrange
            var firstSPD  = CreateDDR4SPD("F4-3600C17-16GTZR");
            var secondSPD = CreateDDR4SPD("F4-3600C17-16GTZR");

            ClearDDR4ModuleSerialNumber(firstSPD);
            ClearDDR4ModuleSerialNumber(secondSPD);

            var access = new MultiSlotSMBusAccess(
                MemoryType.DDR4,
                new Dictionary<byte, byte[]>
                {
                    { 0, firstSPD },
                    { 2, secondSPD },
                },
                MemorySMBusControllerType.IntelSkylakeIMC,
                false);

            var reader = new MemoryReader(access, new MemoryReaderOptions { MaximumSlotCount = 3, IOReadDelayMilliseconds = 0, SPDConfigurationRetries = 1, SPDThermalSensorRetries = 1, ReadVolatileData = false, });

            // Act
            var modules = reader.ReadModules();

            // Assert
            Assert.AreEqual(2, modules.Count);
            CollectionAssert.AreEqual(
                new int[] { 0, 2 },
                modules.Select(module => module.Location.SlotIndex).ToArray());

            Assert.IsTrue(modules.All(module => module.StaticData.ModuleSerialNumber == "00000000"));
            Assert.IsTrue(modules.All(module => module.StaticData.ModulePartNumber == "F4-3600C17-16GTZR"));
        }

        /// <summary>
        /// Verifies that memory reader keeps multiple modules when serial and part number match.
        /// </summary>
        [TestMethod]
        public void ReadModules_KeepsMultipleModulesWhenSerialAndPartNumberMatch()
        {
            // Arrange
            var SPD = CreateDDR4SPD("MATCHING-DDR4");
            var access = new MultiSlotSMBusAccess(
                MemoryType.DDR4,
                new Dictionary<byte, byte[]>
                {
                    { 0, SPD.ToArray() },
                    { 1, SPD.ToArray() },
                },
                MemorySMBusControllerType.IntelSkylakeIMC,
                false);
            var reader = new MemoryReader(
                access,
                new MemoryReaderOptions
                {
                    MaximumSlotCount        = 2,
                    IOReadDelayMilliseconds = 0,
                    ReadVolatileData        = false,
                });

            // Act
            var modules = reader.ReadModules();

            // Assert
            Assert.AreEqual(2, modules.Count);

            Assert.IsTrue(modules.All(module => module.StaticData.ModuleSerialNumber == "12345678"));
            Assert.IsTrue(modules.All(module => module.StaticData.ModulePartNumber == "MATCHING-DDR4"));
        }

        /// <summary>
        /// Verifies that memory reader retries zero SPD memory type reads for every DDR5 module.
        /// </summary>
        [TestMethod]
        public void ReadModules_RetriesZeroSPDMemoryTypeReadsForEveryDDR5Module()
        {
            // Arrange
            var access = new MultiSlotSMBusAccess(
                MemoryType.DDR5,
                new Dictionary<byte, byte[]>
                {
                    { 0, CreateDDR5SPD("FIRST-DDR5") },
                    { 1, CreateDDR5SPD("SECOND-DDR5") },
                    { 2, CreateDDR5SPD("THIRD-DDR5") },
                },
                MemorySMBusControllerType.IntelI801,
                true,
                1);
            var reader = new MemoryReader(
                access,
                new MemoryReaderOptions
                {
                    MaximumSlotCount        = 3,
                    SPDDataRetries          = 2,
                    IOReadDelayMilliseconds = 0,
                    ReadVolatileData        = false,
                });

            // Act
            var modules = reader.ReadModules();

            // Assert
            Assert.AreEqual(3, modules.Count);
            CollectionAssert.AreEqual(
                new string[] { "FIRST-DDR5", "SECOND-DDR5", "THIRD-DDR5" },
                modules.Select(module => module.StaticData.ModulePartNumber).ToArray());
            CollectionAssert.AreEqual(
                new int[] { 2, 2, 2 },
                Enumerable.Range(0, 3)
                    .Select(slot => access.GetMemoryTypeReadCount((byte)slot))
                    .ToArray());
        }

        /// <summary>
        /// Verifies that memory reader stops missing slot presence after first no such device error.
        /// </summary>
        [TestMethod]
        public void ReadModules_StopsMissingSlotPresenceAfterFirstNoSuchDeviceError()
        {
            // Arrange
            var access = new MutableMultiControllerSMBusAccess(
                MemoryType.DDR4,
                new uint[] { 7 });
            var reader = new MemoryReader(
                access,
                new MemoryReaderOptions
                {
                    MaximumSlotCount        = 1,
                    SPDDataRetries          = 5,
                    IOReadDelayMilliseconds = 0,
                    ReadVolatileData        = false,
                });

            // Act
            var modules = reader.ReadModules();

            // Assert
            Assert.AreEqual(0, modules.Count        );
            Assert.AreEqual(1, access.SMBusReadCount);
        }

        /// <summary>
        /// Verifies that memory reader retries initial system memory type detection.
        /// </summary>
        [TestMethod]
        public void ReadModules_RetriesInitialSystemMemoryTypeDetection()
        {
            // Arrange
            var access = new MutableMultiControllerSMBusAccess(
                MemoryType.DDR4,
                new uint[] { 7 },
                2);

            access.SetModule(7, 0, CreateDDR4SPD("RETRY-DDR4"));

            var reader = new MemoryReader(
                access,
                new MemoryReaderOptions
                {
                    MaximumSlotCount        = 1,
                    SPDDataRetries          = 3,
                    IOReadDelayMilliseconds = 0,
                    ReadVolatileData        = false,
                });

            // Act
            var module = reader.ReadModules().Single();

            // Assert
            Assert.AreEqual(3           , access.SystemMemoryTypeReadCount  );
            Assert.AreEqual("RETRY-DDR4", module.StaticData.ModulePartNumber);
        }

        /// <summary>
        /// Verifies that memory reader continues slot indices across SMBus controllers.
        /// </summary>
        [TestMethod]
        public void ReadModules_ContinuesSlotIndicesAcrossSMBusControllers()
        {
            // Arrange
            var access = new MutableMultiControllerSMBusAccess(
                MemoryType.DDR4,
                new uint[] { 7, 13 });

            access.SetModule(7, 0, CreateDDR4SPD("FIRST-DDR4"));
            access.SetModule(13, 0, CreateDDR4SPD("SECOND-DDR4"));

            var reader = new MemoryReader(
                access,
                new MemoryReaderOptions
                {
                    MaximumSlotCount        = 2,
                    SPDDataRetries          = 1,
                    IOReadDelayMilliseconds = 0,
                    ReadVolatileData        = false,
                });

            // Act
            var modules = reader.ReadModules();

            // Assert
            CollectionAssert.AreEqual(
                new int[] { 0, 2 },
                modules.Select(module => module.Location.SlotIndex).ToArray());
            CollectionAssert.AreEqual(
                new uint[] { 7, 13 },
                modules.Select(module => module.Location.SMBusControllerIndex).ToArray());
        }

        /// <summary>
        /// Verifies that memory hardware provider rediscovers added and removed modules.
        /// </summary>
        [TestMethod]
        public void MemoryHardwareProviderRediscoversAddedAndRemovedModules()
        {
            // Arrange
            var access = new MutableMultiControllerSMBusAccess(
                MemoryType.DDR4,
                new uint[] { 3 });
            var provider = new MemoryHardwareProvider(
                access,
                new MemoryHardwareProviderOptions
                {
                    ReaderOptions =
                    {
                        MaximumSlotCount        = 2,
                        SPDDataRetries          = 1,
                        IOReadDelayMilliseconds = 0,
                        ReadVolatileData        = false,
                    },
                });
            var changes = new List<HardwareChangedEventArgs<MemoryHardware>>();

            // Act
            provider.HardwareChanged += (_, change) => changes.Add(change);

            // Assert
            Assert.AreEqual(0, provider.DiscoverMemoryHardware().Count);

            access.SetModule(3, 1, CreateDDR4SPD("HOT-ADD-DDR4"));

            var module = provider.DiscoverMemoryHardware().Single();

            Assert.AreEqual("Memory/1"              , module.ID                  );
            Assert.AreEqual(HardwareChangeType.Added, changes.Single().ChangeType);

            changes.Clear();
            access.FailReads = true;

            var retainedModule = provider.DiscoverMemoryHardware().Single();

            Assert.AreSame(module, retainedModule);

            Assert.AreEqual(0, changes.Count);

            access.FailReads = false;
            access.RemoveModule(3, 1);

            Assert.AreEqual(0, provider.DiscoverMemoryHardware().Count);

            Assert.IsFalse(module.LastRefreshSucceeded);

            Assert.AreEqual(HardwareChangeType.Removed, changes.Single().ChangeType);
        }

        /// <summary>
        /// Verifies normalized SMBus missing-device errors.
        /// </summary>
        [TestMethod]
        public void SMBusMissingDeviceErrorsAreNormalized()
        {
            // Act and assert
            Assert.IsTrue(SMBusErrorCodeUtilities.IsDeviceMissing(
                new MemoryAccessError(MemoryAccessErrorKind.DeviceMissing, NativeNoSuchDeviceErrorCode)));
            Assert.IsFalse(SMBusErrorCodeUtilities.IsDeviceMissing(
                new MemoryAccessError(MemoryAccessErrorKind.TransportFailure, NativeNoSuchDeviceErrorCode)));
            Assert.IsFalse(SMBusErrorCodeUtilities.IsDeviceMissing(MemoryAccessError.None));
        }

        /// <summary>
        /// Verifies that a native board rejection stops discovery after the first page request.
        /// </summary>
        [TestMethod]
        public void H13SRABmcSpdProvider_StopsAfterNativeBoardRejection()
        {
            if (!PlatformOperatingSystem.IsWindows() && !PlatformOperatingSystem.IsLinux())
            {
                Assert.Inconclusive("The H13SRA-TF BMC driver operation is available on Windows and Linux.");
            }

            // Arrange
            var backend = new H13SRABmcBackend(Array.Empty<byte>()) { RejectBoard = true };

            using var device = new DriverDevice(backend);
            var provider = new H13SRABmcSpdProvider(device);

            // Act
            var modules = provider.DiscoverHardware();

            // Assert
            Assert.IsEmpty(modules);

            Assert.AreEqual(1, backend.PageReads);

            CollectionAssert.AreEqual(new byte[] { 0 }, backend.ProbedSlots.ToArray());
        }

        /// <summary>
        /// Verifies BMC discovery, SPD reporting and live temperature refresh.
        /// Checks that a thermal-only DIMM gains SPD information.
        /// </summary>
        [TestMethod]
        public void H13SRABmcSpdProvider_PublishesSpdAndThermalDimmHardware()
        {
            if (!PlatformOperatingSystem.IsWindows() && !PlatformOperatingSystem.IsLinux())
            {
                Assert.Inconclusive("The H13SRA-TF BMC driver operation is available on Windows and Linux.");
            }

            // Arrange
            var SPD = CreateDDR5SPD("BMC-DDR5");
            SPD[3] = 0x01; // Registered DIMM.

            UpdateDDR5BaseCRC(SPD);

            var backend = new H13SRABmcBackend(SPD);
            using var device = new DriverDevice(backend);

            var provider = new H13SRABmcSpdProvider(device, new MemoryHardwareProviderOptions
            {
                ReaderOptions =
                {
                    IOReadDelayMilliseconds = 0,
                    SPDThermalSensorRetries = 1,
                },
            });

            // Act
            var modules = provider.DiscoverHardware();

            // Assert
            Assert.AreEqual(2, modules.Count);

            var hardware    = (MemoryHardware)modules.Single(module => module.ID == "Memory/DIMMA1");
            var thermalOnly = (MemoryHardware)modules.Single(module => module.ID == "Memory/DIMME1");

            Assert.AreEqual(MemoryType.DDR5, thermalOnly.Snapshot.MemoryType);
            Assert.IsEmpty(thermalOnly.Snapshot.DumpSPD());

            Assert.AreEqual((double?)42.25, thermalOnly.Sensors.Single(sensor => sensor.ID == thermalOnly.ID + "/Temperature").Value);

            CollectionAssert.AreEquivalent(new byte[] { 0, 1, 2, 3 }, backend.ProbedSlots.ToArray());

            Assert.AreEqual("Memory/DIMMA1", hardware.ID);
            Assert.AreEqual(MemoryType.DDR5, hardware.Snapshot.MemoryType);
            Assert.AreEqual("BMC-DDR5", hardware.Model);

            Assert.IsTrue(hardware.Information.Any(information => information.Value.Contains("BMC-DDR5")));

            CollectionAssert.AreEqual(SPD, hardware.Snapshot.DumpSPD());

            StringAssert.Contains(hardware.GetReport(), "SlotName: DIMMA1");
            StringAssert.Contains(hardware.GetReport(), "AccessPath: BMC I2C bus 16");
            StringAssert.Contains(hardware.GetReport(), "ModulePartNumber: BMC-DDR5");
            StringAssert.Contains(hardware.GetReport(), "03F0:");

            var temperature = hardware.Sensors.Single(sensor => sensor.ID == hardware.ID + "/Temperature");
            Assert.AreEqual(SensorType.Temperature, temperature.SensorType);
            Assert.AreEqual((double?)42.25, temperature.Value);

            // Act: supply a new conversion, then reject the next sample.
            var pageReads = backend.PageReads;
            backend.RawTemperature = 0x0258;

            hardware.Refresh();

            // Assert
            Assert.AreEqual((double?)37.5, temperature.Value);
            Assert.AreEqual(pageReads, backend.PageReads);

            // Act
            backend.RawTemperature = null;
            hardware.Refresh();

            // Assert
            Assert.IsNull(hardware.Snapshot.VolatileData.TemperatureCelsius);

            Assert.AreEqual("BMC-DDR5", hardware.Model);
            Assert.AreEqual(pageReads, backend.PageReads);

            // Act
            backend.SecondSlotSPDReadable = true;
            var rediscovered = provider.DiscoverHardware();

            // Assert
            Assert.AreSame(hardware, rediscovered.Single(module => module.ID == "Memory/DIMMA1"));

            var recovered = (MemoryHardware)rediscovered.Single(module => module.ID == "Memory/DIMME1");

            CollectionAssert.AreEqual(SPD, recovered.Snapshot.DumpSPD());

            Assert.IsFalse(thermalOnly.LastRefreshSucceeded);
        }

        /// <summary>
        /// Verifies that memory hardware report always contains complete SPD dump.
        /// </summary>
        [TestMethod]
        public void MemoryHardwareReportAlwaysContainsCompleteSPDDump()
        {
            // Arrange
            var SPD = CreateDDR5SPD("REPORT-DDR5");

            var provider = new MemoryHardwareProvider(
                new TestSMBusAccess(MemoryType.DDR5, SPD),
                new MemoryHardwareProviderOptions
                {
                    ReaderOptions =
                    {
                        MaximumSlotCount        = 1,
                        IOReadDelayMilliseconds = 0,
                    },
                });

            var hardware = provider.DiscoverHardware().Single();

            // Act
            var report = ((IHardwareReportProvider)hardware).GetReport();

            // Assert
            StringAssert.Contains(report, "SPDDump"                      );
            StringAssert.Contains(report, "0000:"                        );
            StringAssert.Contains(report, "03F0:"                        );
            StringAssert.Contains(report, "ModulePartNumber: REPORT-DDR5");
            StringAssert.Contains(report, "Voltages"                     );
            StringAssert.Contains(report, "Rail: VDD"                    );
            StringAssert.Contains(report, "VoltageVolts: 1.1"            );
            StringAssert.Contains(report, "Rail: VPP"                    );
            StringAssert.Contains(report, "VoltageVolts: 1.8"            );
        }

        /// <summary>
        /// Verifies that memory hardware information contains SPD voltages.
        /// </summary>
        [TestMethod]
        public void MemoryHardwareInformationContainsSPDVoltages()
        {
            // Arrange
            var SPD = CreateDDR5SPD("INFO-DDR5");

            var provider = new MemoryHardwareProvider(
                new TestSMBusAccess(MemoryType.DDR5, SPD),
                new MemoryHardwareProviderOptions
                {
                    ReaderOptions =
                    {
                        MaximumSlotCount        = 1,
                        IOReadDelayMilliseconds = 0,
                    },
                });

            // Act
            var hardware = provider.DiscoverHardware().Single();

            // Assert
            Assert.IsTrue(
                hardware.Information.Any(
                    information =>
                        information.Category == "Voltages"
                     && information.Value.Contains("VDD 1.1 V")));
            Assert.IsTrue(
                hardware.Information.Any(
                    information =>
                        information.Category == "Voltages"
                     && information.Value.Contains("VPP 1.8 V")));
        }

        /// <summary>
        /// Verifies that memory hardware sensors contain active PMIC telemetry.
        /// </summary>
        [TestMethod]
        public void MemoryHardwareSensorsContainActivePMICTelemetry()
        {
            // Arrange
            var SPD = CreateDDR5SPDWithPMIC("SENSOR-DDR5");

            var provider = new MemoryHardwareProvider(
                new TestSMBusAccess(MemoryType.DDR5, SPD, true),
                new MemoryHardwareProviderOptions
                {
                    ReaderOptions =
                    {
                        MaximumSlotCount                         = 1,
                        IOReadDelayMilliseconds                  = 0,
                        PMICADCSelectionDelayMilliseconds        = 0,
                        PMICTotalPowerSelectionDelayMilliseconds = 0,
                        PMICVoltageRefreshMode                   = MemoryPMICVoltageRefreshMode.AllChannels,
                    },
                });

            // Act
            var hardware = provider.DiscoverHardware().Single();

            // Assert
            AssertSensor(hardware.Sensors, "VDD (SWA) Voltage" , SensorType.Voltage, 1.2  );
            AssertSensor(hardware.Sensors, "VDDQ (SWB) Voltage", SensorType.Voltage, 1.125);
            AssertSensor(hardware.Sensors, "VPP (SWC) Voltage" , SensorType.Voltage, 1.8  );
            AssertSensor(hardware.Sensors, "VIN Voltage"       , SensorType.Voltage, 11.97);
            AssertSensor(hardware.Sensors, "1.8V VOUT Voltage" , SensorType.Voltage, 1.8  );
            AssertSensor(hardware.Sensors, "1.0V VOUT Voltage" , SensorType.Voltage, 1.005);
            AssertSensor(hardware.Sensors, "Total Power"       , SensorType.Power  , 4.5  );
        }

        /// <summary>
        /// Verifies that memory hardware information contains SDRAM timings.
        /// </summary>
        [TestMethod]
        public void MemoryHardwareInformationContainsSDRAMTimings()
        {
            // Arrange
            var SPD = CreateDDR5SPD("TIMING-DDR5");

            SPD[0x14] = 0x20;
            SPD[0x18] = 0x01;

            UpdateDDR5BaseCRC(SPD);

            var provider = new MemoryHardwareProvider(
                new TestSMBusAccess(MemoryType.DDR5, SPD),
                new MemoryHardwareProviderOptions
                {
                    ReaderOptions =
                    {
                        MaximumSlotCount        = 1,
                        IOReadDelayMilliseconds = 0,
                    },
                });

            // Act
            var hardware = provider.DiscoverHardware().Single();

            // Assert
            Assert.IsTrue(
                hardware.Information.Any(
                    information =>
                        information.Category == "Timings"
                     && information.Name == "Minimum Cycle Time"
                     && information.Value == "0.032 ns"));
            Assert.IsTrue(
                hardware.Information.Any(
                    information =>
                        information.Category == "Timings"
                     && information.Name == "Supported CAS Latencies"
                     && information.Value.Contains("CL20")));

            StringAssert.Contains(((IHardwareReportProvider)hardware).GetReport(), "MinimumCycleTimeNanoseconds");
        }

        /// <summary>
        /// Verifies that memory SPD timing fields use hardware text keys directly.
        /// </summary>
        [TestMethod]
        public void MemorySPDTimingFieldsUseHardwareTextKeysDirectly()
        {
            // Arrange
            var data = DDR4SPDDecoder.Decode(CreateDDR4SPD("TIMING-KEYS"));

            // Act
            var field = data.SPDFields.Single(item => item.Offset == 38);

            // Assert
            Assert.IsNull(field.CategoryKey);

            Assert.AreEqual(HardwareTextKey.Timings, field.HardwareCategoryKey);

            Assert.IsNull(field.NameKey);

            Assert.AreEqual(HardwareTextKey.MinimumActivateToActivateDelayDifferentBankGroup, field.HardwareNameKey);
            Assert.AreEqual(
                HardwareTextTranslation.GetText(HardwareTextKey.MinimumActivateToActivateDelayDifferentBankGroup),
                field.Name);
        }

        /// <summary>
        /// Verifies that DDR5 skips PMIC accesses when SPD does not declare a supported PMIC.
        /// </summary>
        /// <param name="SPDDeviceInfo">The SPD byte that encodes PMIC presence and type.</param>
        /// <param name="vendorCode">The manufacturer code byte from the SPD descriptor.</param>
        [TestMethod]
        [DataRow((byte)0x02, (byte)0x8C, DisplayName = "PMIC not installed")]
        [DataRow((byte)0x8F, (byte)0x8C, DisplayName = "Reserved PMIC type")]
        [DataRow((byte)0x82, (byte)0x0C, DisplayName = "SPD vendor code with even parity")]
        [DataRow((byte)0x82, (byte)0x80, DisplayName = "Reserved SPD vendor code")]
        public void ReadModules_DDR5SkipsPMICWithUnusableSPDDescriptor(byte SPDDeviceInfo, byte vendorCode)
        {
            // Arrange
            var SPD = CreateDDR5SPDWithPMIC("PMIC-DDR5");

            SPD[0xC7] = vendorCode;
            SPD[0xC8] = SPDDeviceInfo;
            UpdateDDR5BaseCRC(SPD);

            var access = new TestSMBusAccess(MemoryType.DDR5, SPD, true);

            var reader = new MemoryReader(access, new MemoryReaderOptions
            {
                MaximumSlotCount        = 1,
                PMICTelemetryAccessMode = MemoryPMICTelemetryAccessMode.ActiveTelemetry,
            });

            // Act
            var module    = reader.ReadModules().Single();
            var refreshed = reader.ReadVolatileData(module.Location, MemoryType.DDR5);

            // Assert
            Assert.IsEmpty(access.PMICProbeAddresses);
            Assert.AreEqual(0, access.GetTotalPMICRegisterWriteCount());

            Assert.IsEmpty(module.VolatileData.PMICTelemetry);
            Assert.IsEmpty(refreshed.PMICTelemetry);
        }

        /// <summary>
        /// Verifies that DDR5 probes the SMBus address of the PMIC position marked present in SPD.
        /// </summary>
        /// <param name="SPDOffset">The SPD offset of the PMIC descriptor.</param>
        /// <param name="PMICAddress">The SMBus address of the PMIC position.</param>
        [TestMethod]
        [DataRow(0xC6, (ushort)0x48)]
        [DataRow(0xCA, (ushort)0x40)]
        [DataRow(0xCE, (ushort)0x60)]
        public void ReadModules_DDR5ProbesOnlyThePMICPositionDeclaredPresent(int SPDOffset, ushort PMICAddress)
        {
            // Arrange
            var SPD    = CreateDDR5SPDWithPMIC("PMIC-DDR5", SPDOffset);
            var access = new TestSMBusAccess(MemoryType.DDR5, SPD, true, PMICAddress: PMICAddress);

            var reader = new MemoryReader(access, new MemoryReaderOptions
            {
                MaximumSlotCount        = 1,
                PMICTelemetryAccessMode = MemoryPMICTelemetryAccessMode.ReadOnlyConfiguredRegisters,
            });

            // Act
            var module       = reader.ReadModules().Single();
            var PMICLocation = module.Location.PMICLocations.Single();

            // Assert
            CollectionAssert.AreEqual(new ushort[] { PMICAddress }, access.PMICProbeAddresses);

            Assert.AreEqual(PMICAddress, PMICLocation.Address);
            Assert.IsTrue(PMICLocation.IsPresent);

            Assert.IsNotEmpty(module.VolatileData.PMICTelemetry);
            Assert.AreEqual(0, access.GetTotalPMICRegisterWriteCount());
        }

        /// <summary>
        /// Verifies that DDR5 rejects PMIC telemetry when the live identity does not match the SPD descriptor.
        /// </summary>
        /// <param name="register">The PMIC identity register with an invalid value.</param>
        /// <param name="value">The value that fails the live type or vendor check.</param>
        [TestMethod]
        [DataRow((ushort)0x3B, (byte)0x52, DisplayName = "Type does not match the PMIC5100 SPD descriptor")]
        [DataRow((ushort)0x3C, (byte)0x0A, DisplayName = "Vendor continuation byte has even parity")]
        [DataRow((ushort)0x3D, (byte)0x0C, DisplayName = "Vendor code byte has even parity")]
        [DataRow((ushort)0x3D, (byte)0x8F, DisplayName = "Vendor code has odd parity but differs from SPD")]
        public void ReadModules_DDR5RejectsInvalidPMICIdentity(ushort register, byte value)
        {
            // Arrange
            var SPD    = CreateDDR5SPDWithPMIC("PMIC-DDR5");
            var access = new TestSMBusAccess(MemoryType.DDR5, SPD, true);

            var reader = new MemoryReader(access, new MemoryReaderOptions
            {
                MaximumSlotCount        = 1,
                PMICTelemetryAccessMode = MemoryPMICTelemetryAccessMode.ActiveTelemetry,
            });

            access.SetPMICRegister(register, value);

            // Act
            var module    = reader.ReadModules().Single();
            var refreshed = reader.ReadVolatileData(module.Location, MemoryType.DDR5);

            // Assert
            CollectionAssert.AreEqual(new ushort[] { 0x48 }, access.PMICProbeAddresses);

            Assert.AreEqual(0, access.GetPMICRegisterReadCount(0x30));
            Assert.AreEqual(0, access.GetPMICRegisterReadCount(0x31));
            Assert.AreEqual(0, access.GetPMICRegisterReadCount(0x0C));
            Assert.AreEqual(0, access.GetTotalPMICRegisterWriteCount());

            Assert.IsEmpty(module.VolatileData.PMICTelemetry);
            Assert.IsEmpty(refreshed.PMICTelemetry);
        }

        /// <summary>
        /// Verifies that a caller-provided presence flag does not authorize PMIC telemetry accesses.
        /// </summary>
        [TestMethod]
        public void ReadVolatileData_DDR5SkipsPMICLocationNotValidatedDuringDiscovery()
        {
            // Arrange
            var SPD    = CreateDDR5SPDWithPMIC("PMIC-DDR5");
            var access = new TestSMBusAccess(MemoryType.DDR5, SPD, true);

            var PMICLocation = new MemoryPMICLocation(0, 0x48, "PMIC", true, 0x12, 0x8A, 0x8C);
            var location     = new MemoryModuleLocation(0, 0, 0x50, null, null, new[] { PMICLocation });

            var reader = new MemoryReader(access, new MemoryReaderOptions
            {
                PMICTelemetryAccessMode = MemoryPMICTelemetryAccessMode.ActiveTelemetry,
            });

            // Act
            var data = reader.ReadVolatileData(location, MemoryType.DDR5);

            // Assert
            Assert.IsEmpty(data.PMICTelemetry);
            Assert.IsEmpty(access.PMICProbeAddresses);

            Assert.AreEqual(0, access.GetPMICRegisterReadCount(0x30));
            Assert.AreEqual(0, access.GetTotalPMICRegisterWriteCount());
        }

        /// <summary>
        /// Verifies that every standard PMIC type maps ADC selector 2 to its own rail.
        /// Verifies that a matching PMIC identity also enables its total power reading.
        /// </summary>
        /// <param name="SPDDeviceInfo">The SPD byte declaring the installed PMIC type.</param>
        /// <param name="revisionID">The matching live PMIC revision register value.</param>
        /// <param name="voltageName">The expected voltage name for ADC selector 2.</param>
        [TestMethod]
        [DataRow((byte)0x80, (byte)0x11, "SWC Voltage"       , DisplayName = "PMIC5000")]
        [DataRow((byte)0x81, (byte)0x12, "SWC Voltage"       , DisplayName = "PMIC5010")]
        [DataRow((byte)0x82, (byte)0x12, "VDDQ (SWB) Voltage", DisplayName = "PMIC5100")]
        [DataRow((byte)0x83, (byte)0x52, "SWC Voltage"       , DisplayName = "PMIC5020")]
        [DataRow((byte)0x84, (byte)0x52, "VDDQ (SWB) Voltage", DisplayName = "PMIC5120")]
        [DataRow((byte)0x85, (byte)0x11, "SWB Voltage"       , DisplayName = "PMIC5200")]
        [DataRow((byte)0x86, (byte)0x92, "SWC Voltage"       , DisplayName = "PMIC5030")]
        public void ReadModules_DDR5ReadsConfiguredRegistersForEveryStandardPMICType(
            byte SPDDeviceInfo,
            byte revisionID,
            string voltageName)
        {
            // Arrange
            var SPD = CreateDDR5SPDWithPMIC("PMIC-DDR5");

            SPD[0xC8] = SPDDeviceInfo;
            UpdateDDR5BaseCRC(SPD);

            var access = new TestSMBusAccess(MemoryType.DDR5, SPD, true);

            var reader = new MemoryReader(access, new MemoryReaderOptions
            {
                MaximumSlotCount        = 1,
                PMICTelemetryAccessMode = MemoryPMICTelemetryAccessMode.ReadOnlyConfiguredRegisters,
            });

            access.SetPMICRegister(0x3B, revisionID);
            access.SetPMICRegister(0x30, 0x90);

            // Act
            var module    = reader.ReadModules().Single();
            var telemetry = module.VolatileData.PMICTelemetry;

            // Assert
            Assert.IsTrue(module.Location.PMICLocations.Single().IsPresent);
            Assert.HasCount(2, telemetry);

            AssertPMICTelemetry(telemetry, voltageName  , SensorType.Voltage, 1.2);
            AssertPMICTelemetry(telemetry, "Total Power", SensorType.Power  , 4.5);

            Assert.AreEqual(0, access.GetTotalPMICRegisterWriteCount());
        }

        /// <summary>
        /// Verifies that a PMIC5100 does not expose a separate SWB voltage in parallel-phase mode.
        /// </summary>
        /// <param name="accessMode">The mode used to sample PMIC telemetry.</param>
        [TestMethod]
        [DataRow(MemoryPMICTelemetryAccessMode.ReadOnlyConfiguredRegisters)]
        [DataRow(MemoryPMICTelemetryAccessMode.ActiveTelemetry)]
        public void ReadModules_DDR5SkipsParallelPhasePMIC5100Voltage(MemoryPMICTelemetryAccessMode accessMode)
        {
            // Arrange
            var SPD    = CreateDDR5SPDWithPMIC("PMIC-DDR5");
            var access = new TestSMBusAccess(MemoryType.DDR5, SPD, true);

            var reader = new MemoryReader(access, new MemoryReaderOptions
            {
                MaximumSlotCount                         = 1,
                PMICADCSelectionDelayMilliseconds        = 0,
                PMICTotalPowerSelectionDelayMilliseconds = 0,
                PMICTelemetryAccessMode                  = accessMode,
                PMICVoltageRefreshMode                   = MemoryPMICVoltageRefreshMode.AllChannels,
            });

            access.SetPMICRegister(0x30, 0x90);
            access.SetPMICRegister(0x4F, 0x01);

            // Act
            var telemetry = reader.ReadModules().Single().VolatileData.PMICTelemetry;

            // Assert
            Assert.IsFalse(telemetry.Any(data => data.SensorType == SensorType.Voltage && data.Selector == 2));

            AssertPMICTelemetry(telemetry, "Total Power", SensorType.Power, 4.5);

            if (accessMode == MemoryPMICTelemetryAccessMode.ActiveTelemetry)
            {
                Assert.HasCount(6, telemetry);
            }
            else
            {
                Assert.HasCount(1, telemetry);
                Assert.AreEqual(0, access.GetPMICRegisterReadCount(0x31));
            }
        }

        /// <summary>
        /// Verifies that a PMIC5030 in an unsupported power format still exposes its configured voltage.
        /// </summary>
        [TestMethod]
        public void ReadModules_DDR5SkipsPMIC5030PowerWhenEightBitFormatIsNotSelected()
        {
            // Arrange
            var SPD = CreateDDR5SPDWithPMIC("PMIC-DDR5");

            SPD[0xC8] = 0x86;
            UpdateDDR5BaseCRC(SPD);

            var access = new TestSMBusAccess(MemoryType.DDR5, SPD, true);

            var reader = new MemoryReader(access, new MemoryReaderOptions
            {
                MaximumSlotCount        = 1,
                PMICTelemetryAccessMode = MemoryPMICTelemetryAccessMode.ReadOnlyConfiguredRegisters,
            });

            access.SetPMICRegister(0x3B, 0x92);
            access.SetPMICRegister(0x32, 0x01);

            // Act
            var telemetry = reader.ReadModules().Single().VolatileData.PMICTelemetry;

            // Assert
            Assert.AreEqual(SensorType.Voltage, telemetry.Single().SensorType);
            Assert.AreEqual(0, access.GetPMICRegisterReadCount(0x0C));
            Assert.AreEqual(0, access.GetTotalPMICRegisterWriteCount());
        }

        /// <summary>
        /// Verifies that DDR5 reader probes PMIC read only and never writes PMIC registers.
        /// </summary>
        [TestMethod]
        public void ReadModules_DDR5ReaderProbesPMICReadOnlyAndNeverWritesPMICRegisters()
        {
            // Arrange
            var SPD    = CreateDDR5SPDWithPMIC("PMIC-DDR5");
            var access = new TestSMBusAccess(MemoryType.DDR5, SPD, true);

            var reader = new MemoryReader(access, new MemoryReaderOptions { MaximumSlotCount = 1, IOReadDelayMilliseconds = 0, PMICProbeRetries = 1, PMICTelemetryRetries = 1, PMICTelemetryAccessMode = MemoryPMICTelemetryAccessMode.ReadOnlyConfiguredRegisters, });

            // Act
            var module = reader.ReadModules().Single();

            // Assert
            Assert.AreEqual(1   , module.Location.PMICLocations.Count     );
            Assert.AreEqual(0x48, module.Location.PMICLocations[0].Address);

            Assert.IsTrue(module.Location.PMICLocations[0].IsPresent);

            Assert.AreEqual(2, module.VolatileData.PMICTelemetry.Count);

            AssertPMICTelemetry(module.VolatileData.PMICTelemetry, "VDD (SWA) Voltage", SensorType.Voltage, 1.2);
            AssertPMICTelemetry(module.VolatileData.PMICTelemetry, "Total Power"      , SensorType.Power  , 4.5);

            Assert.AreEqual(0, access.GetTotalPMICRegisterWriteCount());

            var PMICTypeReadsAfterDiscovery         = access.GetPMICRegisterReadCount(0x3B);
            var ADCConfigurationReadsAfterDiscovery = access.GetPMICRegisterReadCount(0x30);
            var ADCValueReadsAfterDiscovery         = access.GetPMICRegisterReadCount(0x31);
            var powerModeReadsAfterDiscovery        = access.GetPMICRegisterReadCount(0x1B);
            var powerSelectReadsAfterDiscovery      = access.GetPMICRegisterReadCount(0x1A);
            var totalPowerReadsAfterDiscovery       = access.GetPMICRegisterReadCount(0x0C);

            reader.ReadVolatileData(module.Location, MemoryType.DDR5);
            reader.ReadVolatileData(module.Location, MemoryType.DDR5);
            reader.ReadVolatileData(module.Location, MemoryType.DDR5);

            Assert.AreEqual(PMICTypeReadsAfterDiscovery            , access.GetPMICRegisterReadCount(0x3B)  );
            Assert.AreEqual(ADCConfigurationReadsAfterDiscovery + 3, access.GetPMICRegisterReadCount(0x30)  );
            Assert.AreEqual(ADCValueReadsAfterDiscovery + 3        , access.GetPMICRegisterReadCount(0x31)  );
            Assert.AreEqual(powerModeReadsAfterDiscovery + 3       , access.GetPMICRegisterReadCount(0x1B)  );
            Assert.AreEqual(powerSelectReadsAfterDiscovery + 3     , access.GetPMICRegisterReadCount(0x1A)  );
            Assert.AreEqual(totalPowerReadsAfterDiscovery + 3      , access.GetPMICRegisterReadCount(0x0C)  );
            Assert.AreEqual(0                                      , access.GetTotalPMICRegisterWriteCount());
        }

        /// <summary>
        /// Verifies that DDR5 reader reads all active PMIC voltage channels when configured.
        /// </summary>
        [TestMethod]
        public void ReadModules_DDR5ReaderReadsAllActivePMICVoltageChannelsWhenConfigured()
        {
            // Arrange
            var SPD    = CreateDDR5SPDWithPMIC("PMIC-ACTIVE");
            var access = new TestSMBusAccess(MemoryType.DDR5, SPD, true);

            access.SetPMICRegister(0x30, 0x05);
            access.SetPMICRegister(0x1B, 0x00);
            access.SetPMICRegister(0x1A, 0x00);

            var reader = new MemoryReader(access, new MemoryReaderOptions { MaximumSlotCount = 1, IOReadDelayMilliseconds = 0, PMICProbeRetries = 1, PMICTelemetryRetries = 1, PMICADCSelectionDelayMilliseconds = 0, PMICTotalPowerSelectionDelayMilliseconds = 0, PMICVoltageRefreshMode = MemoryPMICVoltageRefreshMode.AllChannels, });

            // Act
            var module = reader.ReadModules().Single();

            // Assert
            Assert.AreEqual(1, module.Location.PMICLocations.Count    );
            Assert.AreEqual(7, module.VolatileData.PMICTelemetry.Count);

            AssertPMICTelemetry(module.VolatileData.PMICTelemetry, "VDD (SWA) Voltage" , SensorType.Voltage, 1.2  );
            AssertPMICTelemetry(module.VolatileData.PMICTelemetry, "VDDQ (SWB) Voltage", SensorType.Voltage, 1.125);
            AssertPMICTelemetry(module.VolatileData.PMICTelemetry, "VPP (SWC) Voltage" , SensorType.Voltage, 1.8  );
            AssertPMICTelemetry(module.VolatileData.PMICTelemetry, "VIN Voltage"       , SensorType.Voltage, 11.97);
            AssertPMICTelemetry(module.VolatileData.PMICTelemetry, "1.8V VOUT Voltage" , SensorType.Voltage, 1.8  );
            AssertPMICTelemetry(module.VolatileData.PMICTelemetry, "1.0V VOUT Voltage" , SensorType.Voltage, 1.005);
            AssertPMICTelemetry(module.VolatileData.PMICTelemetry, "Total Power"       , SensorType.Power  , 4.5  );

            Assert.AreEqual(6   , access.GetPMICRegisterWriteCount(0x30));
            Assert.AreEqual(1   , access.GetPMICRegisterWriteCount(0x1B));
            Assert.AreEqual(1   , access.GetPMICRegisterWriteCount(0x1A));
            Assert.AreEqual(0xCD, access.GetPMICRegisterValue(0x30)     );
            Assert.AreEqual(0x40, access.GetPMICRegisterValue(0x1B)     );
            Assert.AreEqual(0x02, access.GetPMICRegisterValue(0x1A)     );
        }

        /// <summary>
        /// Verifies that DDR5 reader refreshes active PMIC voltages round robin by default.
        /// </summary>
        [TestMethod]
        public void ReadModules_DDR5ReaderRefreshesActivePMICVoltagesRoundRobinByDefault()
        {
            // Arrange
            var SPD    = CreateDDR5SPDWithPMIC("PMIC-RR");
            var access = new TestSMBusAccess(MemoryType.DDR5, SPD, true);

            var reader = new MemoryReader(access, new MemoryReaderOptions { MaximumSlotCount = 1, IOReadDelayMilliseconds = 0, PMICProbeRetries = 1, PMICTelemetryRetries = 1, PMICADCSelectionDelayMilliseconds = 0, PMICTotalPowerSelectionDelayMilliseconds = 0, });

            // Act
            var module = reader.ReadModules().Single();

            // Assert
            Assert.AreEqual(2, module.VolatileData.PMICTelemetry.Count);

            AssertPMICTelemetry(module.VolatileData.PMICTelemetry, "VDD (SWA) Voltage", SensorType.Voltage, 1.2);
            AssertPMICTelemetry(module.VolatileData.PMICTelemetry, "Total Power"      , SensorType.Power  , 4.5);

            var volatileData = module.VolatileData;

            for (int i = 0; i < 5; ++i)
            {
                volatileData = reader.ReadVolatileData(module.Location, MemoryType.DDR5);
            }

            Assert.AreEqual(7, volatileData.PMICTelemetry.Count);

            AssertPMICTelemetry(volatileData.PMICTelemetry, "VDD (SWA) Voltage" , SensorType.Voltage, 1.2  );
            AssertPMICTelemetry(volatileData.PMICTelemetry, "VDDQ (SWB) Voltage", SensorType.Voltage, 1.125);
            AssertPMICTelemetry(volatileData.PMICTelemetry, "VPP (SWC) Voltage" , SensorType.Voltage, 1.8  );
            AssertPMICTelemetry(volatileData.PMICTelemetry, "VIN Voltage"       , SensorType.Voltage, 11.97);
            AssertPMICTelemetry(volatileData.PMICTelemetry, "1.8V VOUT Voltage" , SensorType.Voltage, 1.8  );
            AssertPMICTelemetry(volatileData.PMICTelemetry, "1.0V VOUT Voltage" , SensorType.Voltage, 1.005);
            AssertPMICTelemetry(volatileData.PMICTelemetry, "Total Power"       , SensorType.Power  , 4.5  );

            Assert.AreEqual(6, access.GetPMICRegisterWriteCount(0x30));
            Assert.AreEqual(0, access.GetPMICRegisterWriteCount(0x1B));
            Assert.AreEqual(0, access.GetPMICRegisterWriteCount(0x1A));
            Assert.AreEqual(6, access.GetPMICRegisterReadCount(0x31) );
        }

        /// <summary>
        /// Verifies that SPD decoders expose static voltages.
        /// </summary>
        [TestMethod]
        public void Decode_StaticVoltages()
        {
            // Arrange
            var DDR5SPD = CreateDDR5SPD("VOLT-DDR5");

            DDR5SPD[334] = 0x91;

            UpdateDDR5BaseCRC(DDR5SPD);

            // Act
            var DDR3 = DDR3SPDDecoder.Decode(CreateDDR3SPD("VOLT-DDR3"));
            var DDR4 = DDR4SPDDecoder.Decode(CreateDDR4SPD("VOLT-DDR4"));
            var DDR5 = DDR5SPDDecoder.Decode(DDR5SPD);

            // Assert
            AssertVoltage(DDR3.Voltages, MemoryVoltageRail.VDD , 1.5, MemoryVoltageCapability.Operable);
            AssertVoltage(DDR4.Voltages, MemoryVoltageRail.VDD , 1.2, MemoryVoltageCapability.Operable);
            AssertVoltage(DDR5.Voltages, MemoryVoltageRail.VDD , 1.1, MemoryVoltageCapability.Nominal );
            AssertVoltage(DDR5.Voltages, MemoryVoltageRail.VDDQ, 1.1, MemoryVoltageCapability.Nominal );
            AssertVoltage(DDR5.Voltages, MemoryVoltageRail.VPP , 1.8, MemoryVoltageCapability.Nominal );
            Assert.IsTrue(
                DDR5.Voltages.Any(
                    voltage =>
                        voltage.DataKind == MemoryVoltageDataKind.RegulatorSourcing
                     && voltage.RegulatorIndex == 0
                     && voltage.SuppliedRails.Contains(MemoryVoltageRail.VDD1)
                     && voltage.SuppliedRails.Contains(MemoryVoltageRail.VDDQ)));
        }

        /// <summary>
        /// Verifies that DDR5 decoder decodes XMP and EXPO profile voltages.
        /// </summary>
        [TestMethod]
        public void Decode_DDR5ProfileVoltages()
        {
            // Arrange
            var SPD = CreateDDR5SPD("PROFILE-DDR5");

            AddDDR5XMPProfile(SPD);

            AddDDR5EXPOProfile(SPD);

            // Act
            var data = DDR5SPDDecoder.Decode(SPD);

            var XMPProfile = data.ExtensionProfiles.Single(
                profile => profile.ProfileKind == MemoryExtensionProfileKind.XMP);
            var EXPOProfile = data.ExtensionProfiles.Single(
                profile => profile.ProfileKind == MemoryExtensionProfileKind.EXPO);

            // Assert
            AssertVoltage(XMPProfile.Voltages, MemoryVoltageRail.VDD , 1.35, MemoryVoltageCapability.Nominal);
            AssertVoltage(XMPProfile.Voltages, MemoryVoltageRail.VDDQ, 1.25, MemoryVoltageCapability.Nominal);
            AssertVoltage(XMPProfile.Voltages, MemoryVoltageRail.VPP , 1.8 , MemoryVoltageCapability.Nominal);
            Assert.AreEqual(10, XMPProfile.PMICVoltageStepMillivolts);

            AssertVoltage(EXPOProfile.Voltages, MemoryVoltageRail.VDD , 1.1 , MemoryVoltageCapability.Nominal);
            AssertVoltage(EXPOProfile.Voltages, MemoryVoltageRail.VDDQ, 1.25, MemoryVoltageCapability.Nominal);
            AssertVoltage(EXPOProfile.Voltages, MemoryVoltageRail.VPP , 1.8 , MemoryVoltageCapability.Nominal);
            AssertVoltage(EXPOProfile.Voltages, MemoryVoltageRail.VDDP, 0.95, MemoryVoltageCapability.Nominal);

            Assert.AreEqual(10, EXPOProfile.PMICVoltageStepMillivolts);
        }

        /// <summary>
        /// Verifies that DDR3 absent thermal sensor stops probe after no such device and skips refresh.
        /// </summary>
        [TestMethod]
        public void ReadModules_DDR3StopsAfterMissingThermalSensor()
        {
            // Arrange
            var SPD    = CreateDDR3SPD("NO-TSOD");
            var access = new MissingThermalSensorAccess(MemoryType.DDR3, SPD);

            var reader = new MemoryReader(access, new MemoryReaderOptions { MaximumSlotCount = 1, IOReadDelayMilliseconds = 0, SPDConfigurationRetries = 50, SPDThermalSensorRetries = 12, });

            // Act
            var modules = reader.ReadModules();

            // Assert
            Assert.AreEqual(1, modules.Count                );
            Assert.AreEqual(1, access.ThermalSensorReadCount);

            Assert.IsFalse(modules[0].Location.HasThermalSensor.GetValueOrDefault());

            Assert.IsNull(modules[0].Location.ThermalSensorAddress);

            reader.ReadVolatileData(modules[0].Location, MemoryType.DDR3);
            reader.ReadVolatileData(modules[0].Location, MemoryType.DDR3);
            reader.ReadVolatileData(modules[0].Location, MemoryType.DDR3);

            Assert.AreEqual(1, access.ThermalSensorReadCount);
        }

        /// <summary>
        /// Verifies that DDR4 absent thermal sensor stops probe after no such device and skips refresh.
        /// </summary>
        [TestMethod]
        public void ReadModules_DDR4StopsAfterMissingThermalSensor()
        {
            // Arrange
            var SPD    = CreateDDR4SPD("NO-TSOD4");
            var access = new MissingThermalSensorAccess(MemoryType.DDR4, SPD);

            var reader = new MemoryReader(access, new MemoryReaderOptions { MaximumSlotCount = 1, IOReadDelayMilliseconds = 0, SPDConfigurationRetries = 50, SPDThermalSensorRetries = 12, });

            // Act
            var modules = reader.ReadModules();

            // Assert
            Assert.AreEqual(1, modules.Count                );
            Assert.AreEqual(1, access.ThermalSensorReadCount);

            Assert.IsFalse(modules[0].Location.HasThermalSensor.GetValueOrDefault());

            Assert.IsNull(modules[0].Location.ThermalSensorAddress);

            reader.ReadVolatileData(modules[0].Location, MemoryType.DDR4);
            reader.ReadVolatileData(modules[0].Location, MemoryType.DDR4);
            reader.ReadVolatileData(modules[0].Location, MemoryType.DDR4);

            Assert.AreEqual(1, access.ThermalSensorReadCount);
        }

        /// <summary>
        /// Verifies that DDR5 refresh reads only temperature after thermal sensor probe.
        /// </summary>
        [TestMethod]
        public void ReadVolatileData_DDR5ReadsTemperatureAfterProbe()
        {
            // Arrange
            var SPD    = CreateDDR5SPD("FAST-DDR5");
            var access = new TestSMBusAccess(MemoryType.DDR5, SPD);

            var reader = new MemoryReader(access, new MemoryReaderOptions { MaximumSlotCount = 1, IOReadDelayMilliseconds = 0, });

            var module                         = reader.ReadModules().Single();
            var capabilityReadsAfterDiscovery  = access.GetSPDHubRegisterReadCount(0x05);
            var enabledReadsAfterDiscovery     = access.GetSPDHubRegisterReadCount(0x1A);
            var highLimitReadsAfterDiscovery   = access.GetSPDHubRegisterReadCount(0x1C);
            var statusReadsAfterDiscovery      = access.GetSPDHubRegisterReadCount(0x33);
            var temperatureReadsAfterDiscovery = access.GetSPDHubRegisterReadCount(0x31);

            reader.ReadVolatileData(module.Location, MemoryType.DDR5);
            reader.ReadVolatileData(module.Location, MemoryType.DDR5);

            // Act
            reader.ReadVolatileData(module.Location, MemoryType.DDR5);

            // Assert
            Assert.AreEqual(capabilityReadsAfterDiscovery     , access.GetSPDHubRegisterReadCount(0x05));
            Assert.AreEqual(enabledReadsAfterDiscovery        , access.GetSPDHubRegisterReadCount(0x1A));
            Assert.AreEqual(highLimitReadsAfterDiscovery      , access.GetSPDHubRegisterReadCount(0x1C));
            Assert.AreEqual(statusReadsAfterDiscovery         , access.GetSPDHubRegisterReadCount(0x33));
            Assert.AreEqual(temperatureReadsAfterDiscovery + 3, access.GetSPDHubRegisterReadCount(0x31));
        }

        /// <summary>
        /// Verifies that DDR5 failed thermal sensor probe stops after no such device and skips refresh.
        /// </summary>
        [TestMethod]
        public void ReadModules_DDR5StopsAfterMissingThermalSensor()
        {
            // Arrange
            var SPD    = CreateDDR5SPD("NO-SPD-HUB-TS");
            var access = new MissingThermalSensorAccess(MemoryType.DDR5, SPD);

            var reader = new MemoryReader(access, new MemoryReaderOptions { MaximumSlotCount = 1, IOReadDelayMilliseconds = 0, SPDConfigurationRetries = 50, SPDThermalSensorRetries = 12, });

            // Act
            var modules = reader.ReadModules();

            // Assert
            Assert.AreEqual(1, modules.Count                );
            Assert.AreEqual(1, access.ThermalSensorReadCount);

            Assert.IsFalse(modules[0].Location.HasThermalSensor.GetValueOrDefault());

            Assert.IsNotNull(modules[0].Location.SPDHubAddress);

            reader.ReadVolatileData(modules[0].Location, MemoryType.DDR5);
            reader.ReadVolatileData(modules[0].Location, MemoryType.DDR5);
            reader.ReadVolatileData(modules[0].Location, MemoryType.DDR5);

            Assert.AreEqual(1, access.ThermalSensorReadCount);
        }

        #endregion

        #region Private

        /// <summary>
        /// Verifies that create DDR3 SPD.
        /// </summary>
        /// <param name="partNumber">The part number used by the operation.</param>
        /// <returns>The newly created DDR3 SPD entries.</returns>
        private static byte[] CreateDDR3SPD(string partNumber)
        {
            var SPD = new byte[256];

            SPD[0]   = 0x92;
            SPD[1]   = 0x11;
            SPD[2]   = 0x0B;
            SPD[3]   = 0x02;
            SPD[4]   = 0x03;
            SPD[6]   = 0x02;
            SPD[7]   = 0x01;
            SPD[8]   = 0x03;
            SPD[32]  = 0x80;
            SPD[117] = 0x00;
            SPD[118] = 0x2C;
            SPD[120] = 0x26;
            SPD[121] = 0x07;
            SPD[122] = 0x12;
            SPD[123] = 0x34;
            SPD[124] = 0x56;
            SPD[125] = 0x78;
            SPD[148] = 0x00;
            SPD[149] = 0xAD;

            var partNumberBytes = Encoding.ASCII.GetBytes(partNumber);

            Array.Copy(partNumberBytes, 0, SPD, 128, partNumberBytes.Length);

            return SPD;
        }

        /// <summary>
        /// Verifies that create DDR4 SPD.
        /// </summary>
        /// <param name="partNumber">The part number used by the operation.</param>
        /// <returns>The newly created DDR4 SPD entries.</returns>
        private static byte[] CreateDDR4SPD(string partNumber)
        {
            var SPD = new byte[512];

            SPD[0]   = 0x23;
            SPD[1]   = 0x12;
            SPD[2]   = 0x0C;
            SPD[3]   = 0x02;
            SPD[4]   = 0x03;
            SPD[11]  = 0x03;
            SPD[12]  = 0x01;
            SPD[13]  = 0x03;
            SPD[14]  = 0x80;
            SPD[320] = 0x00;
            SPD[321] = 0x2C;
            SPD[323] = 0x26;
            SPD[324] = 0x07;
            SPD[325] = 0x12;
            SPD[326] = 0x34;
            SPD[327] = 0x56;
            SPD[328] = 0x78;
            SPD[350] = 0x00;
            SPD[351] = 0xAD;

            var partNumberBytes = Encoding.ASCII.GetBytes(partNumber);

            Array.Copy(partNumberBytes, 0, SPD, 329, partNumberBytes.Length);

            return SPD;
        }

        /// <summary>
        /// Verifies that clear DDR4 module serial number.
        /// </summary>
        /// <param name="SPD">The SPD used by the operation.</param>
        private static void ClearDDR4ModuleSerialNumber(byte[] SPD)
        {
            SPD[325] = 0x00;
            SPD[326] = 0x00;
            SPD[327] = 0x00;
            SPD[328] = 0x00;
        }

        /// <summary>
        /// Verifies that create DDR5 SPD.
        /// </summary>
        /// <param name="partNumber">The part number used by the operation.</param>
        /// <returns>The newly created DDR5 SPD entries.</returns>
        private static byte[] CreateDDR5SPD(string partNumber)
        {
            var SPD = new byte[1024];

            SPD[0]   = 0x30;
            SPD[1]   = 0x12;
            SPD[2]   = 0x12;
            SPD[3]   = 0x02;
            SPD[4]   = 0x04;
            SPD[233] = 0x02;
            SPD[234] = 0x00;
            SPD[512] = 0x00;
            SPD[513] = 0x2C;
            SPD[514] = 0x01;
            SPD[515] = 0x26;
            SPD[516] = 0x07;
            SPD[517] = 0x12;
            SPD[518] = 0x34;
            SPD[519] = 0x56;
            SPD[520] = 0x78;
            SPD[551] = 0x01;
            SPD[552] = 0x00;
            SPD[553] = 0xAD;

            var partNumberBytes = Encoding.ASCII.GetBytes(partNumber);

            Array.Copy(partNumberBytes, 0, SPD, 521, partNumberBytes.Length);

            UpdateDDR5BaseCRC(SPD);

            return SPD;
        }

        /// <summary>
        /// Creates a DDR5 SPD image with one PMIC5100 descriptor.
        /// </summary>
        /// <param name="partNumber">The module part number stored in the SPD.</param>
        /// <param name="PMICOffset">The first byte of the PMIC descriptor.</param>
        /// <returns>The SPD image with a valid base CRC.</returns>
        private static byte[] CreateDDR5SPDWithPMIC(string partNumber, int PMICOffset = 0xC6)
        {
            var SPD = CreateDDR5SPD(partNumber);

            // The installed PMIC5100 has vendor bytes 8A/8C and the SPD revision 1.3.
            SPD[PMICOffset    ] = 0x8A;
            SPD[PMICOffset + 1] = 0x8C;
            SPD[PMICOffset + 2] = 0x82;
            SPD[PMICOffset + 3] = 0x13;

            UpdateDDR5BaseCRC(SPD);

            return SPD;
        }

        /// <summary>
        /// Verifies that update DDR5 base CRC.
        /// </summary>
        /// <param name="SPD">The SPD used by the operation.</param>
        private static void UpdateDDR5BaseCRC(byte[] SPD)
        {
            var crc = CalculateCRC16(SPD, 0, 510);

            SPD[510] = (byte)(crc & 0xFF);
            SPD[511] = (byte)((crc >> 8) & 0xFF);
        }

        /// <summary>
        /// Verifies that calculate CRC-16.
        /// </summary>
        /// <param name="data">The raw data to process.</param>
        /// <param name="offset">The zero-based byte offset at which processing begins.</param>
        /// <param name="length">The number of bytes or entries to process.</param>
        /// <returns>The calculated CRC-16 value.</returns>
        private static ushort CalculateCRC16(byte[] data, int offset, int length)
        {
            int crc = 0;

            // Feed every selected byte through the JEDEC CRC-16 polynomial used by the test fixture.
            for (int i = 0; i < length; ++i)
            {
                crc ^= data[offset + i] << 8;

                for (int bit = 0; bit < 8; ++bit)
                {
                    crc = (crc & 0x8000) != 0
                        ? ((crc << 1) ^ 0x1021)
                        : (crc << 1);
                }
            }

            return (ushort)(crc & 0xFFFF);
        }

        /// <summary>
        /// Verifies that add DDR5 XMP profile.
        /// </summary>
        /// <param name="SPD">The SPD used by the operation.</param>
        private static void AddDDR5XMPProfile(byte[] SPD)
        {
            const int headerOffset  = 0x2DC;
            const int profileOffset = 0x31C;

            SPD[headerOffset]      = 0x0C;
            SPD[headerOffset + 1]  = 0x4A;
            SPD[headerOffset + 2]  = 0x13;
            SPD[headerOffset + 7]  = 0x02;
            SPD[headerOffset + 8]  = 0x04;
            SPD[profileOffset]     = EncodeDDR5ProfileVoltage(1.8);
            SPD[profileOffset + 1] = EncodeDDR5ProfileVoltage(1.35);
            SPD[profileOffset + 2] = EncodeDDR5ProfileVoltage(1.25);
            SPD[profileOffset + 4] = EncodeDDR5ProfileVoltage(1.2);
            SPD[profileOffset + 5] = 0x0A;
            SPD[profileOffset + 6] = 0x00;
        }

        /// <summary>
        /// Verifies that add DDR5 EXPO profile.
        /// </summary>
        /// <param name="SPD">The SPD used by the operation.</param>
        private static void AddDDR5EXPOProfile(byte[] SPD)
        {
            const int signatureOffset = 0x39C;
            const int voltageOffset   = signatureOffset + 10;

            var signature = Encoding.ASCII.GetBytes("EXPO");

            Array.Copy(signature, 0, SPD, signatureOffset, signature.Length);

            SPD[signatureOffset + 4] = 0x12;
            SPD[signatureOffset + 5] = 0x01;
            SPD[signatureOffset + 6] = 0x03;
            SPD[signatureOffset + 7] = 0x01;
            SPD[voltageOffset]       = EncodeDDR5ProfileVoltage(1.1);
            SPD[voltageOffset + 1]   = EncodeDDR5ProfileVoltage(1.25);
            SPD[voltageOffset + 2]   = EncodeDDR5ProfileVoltage(1.8);
            SPD[voltageOffset + 3]   = EncodeDDR5ProfileVoltage(0.95);
        }

        /// <summary>
        /// Verifies that encode DDR5 profile voltage.
        /// </summary>
        /// <param name="voltage">The voltage used by the operation.</param>
        /// <returns>The encoded DDR5 profile voltage byte.</returns>
        private static byte EncodeDDR5ProfileVoltage(double voltage)
        {
            var wholeVolts      = (int)Math.Floor(voltage);
            var fractionalSteps = (int)Math.Round((voltage - wholeVolts) / 0.05);

            return (byte)((wholeVolts << 5) | (fractionalSteps & 0x1F));
        }

        /// <summary>
        /// Asserts the decoded memory voltage.
        /// </summary>
        /// <param name="voltages">The voltages used by the operation.</param>
        /// <param name="rail">The rail used by the operation.</param>
        /// <param name="voltage">The voltage used by the operation.</param>
        /// <param name="capability">The capability used by the operation.</param>
        private static void AssertVoltage(
            IReadOnlyList<MemoryVoltageData> voltages,
            MemoryVoltageRail rail,
            double voltage,
            MemoryVoltageCapability capability)
        {
            var match = voltages.Single(
                item =>
                    item.Rail == rail
                 && Math.Abs(item.VoltageVolts.GetValueOrDefault() - voltage) < 0.000001);

            Assert.AreEqual(voltage, match.VoltageVolts.GetValueOrDefault(), 0.000001);

            Assert.IsTrue((match.Capabilities & capability) != 0);
        }

        /// <summary>
        /// Asserts the decoded PMIC telemetry.
        /// </summary>
        /// <param name="telemetry">The telemetry used by the operation.</param>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <param name="sensorType">The sensor type used by the operation.</param>
        /// <param name="value">The expected PMIC telemetry value.</param>
        private static void AssertPMICTelemetry(
            IReadOnlyList<MemoryPMICTelemetryData> telemetry,
            string name,
            SensorType sensorType,
            double value)
        {
            var match = telemetry.Single(item => item.Name == name);

            Assert.AreEqual(sensorType, match.SensorType);
            Assert.AreEqual(value, match.Value, 0.000001);
        }

        /// <summary>
        /// Asserts a decoded memory sensor.
        /// </summary>
        /// <param name="sensors">The sensors used by the operation.</param>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <param name="sensorType">The sensor type used by the operation.</param>
        /// <param name="value">The value to use for assert sensor.</param>
        private static void AssertSensor(IReadOnlyList<ISensor> sensors, string name, SensorType sensorType, double value)
        {
            var match = sensors.Single(item => item.Name == name);

            Assert.AreEqual(sensorType, match.SensorType);
            Assert.AreEqual(value, match.Value.GetValueOrDefault(), 0.000001);
        }

        #endregion

        #region Nested Types

        /// <summary>
        /// Supplies SPD pages and hub registers for DIMMA1 through the IPMI packet ABI.
        /// </summary>
        private sealed class H13SRABmcBackend : NativeHardwareBackend
        {
            #region Constructor

            /// <summary>
            /// Creates a backend that returns pages from the supplied SPD image.
            /// </summary>
            /// <param name="SPD">The image used for successful page responses.</param>
            internal H13SRABmcBackend(byte[] SPD)
            {
                _SPD = SPD;
            }

            #endregion

            #region Fields

            /// <summary>
            /// Identifies the H13SRA SPD page IOCTL.
            /// </summary>
            private static readonly uint s_readPage = Kernel32.CtlCode(InteropConstants.HAWK_DEVICE_TYPE,
                InteropConstants.HAWK_IOCTL_EMBEDDED_CONTROLLER_BASE + 0x06, IoControlMethod.Buffered, IoControlAccess.Read);

            /// <summary>
            /// Identifies the H13SRA thermal register IOCTL.
            /// </summary>
            private static readonly uint s_readThermalRegister = Kernel32.CtlCode(InteropConstants.HAWK_DEVICE_TYPE,
                InteropConstants.HAWK_IOCTL_EMBEDDED_CONTROLLER_BASE + 0x07, IoControlMethod.Buffered, IoControlAccess.Read);

            /// <summary>
            /// Locates the IPMI packet request buffer after the fixed header.
            /// </summary>
            private const int RequestOffset = 24;

            /// <summary>
            /// Identifies an unsupported hub response in the Windows driver.
            /// </summary>
            private const int UnsupportedHubWin32Error = 50;

            /// <summary>
            /// Identifies an unsupported hub response in the Linux backend.
            /// </summary>
            private const int UnsupportedHubLinuxError = 61;

            /// <summary>
            /// Stores the SPD image used for successful page responses.
            /// </summary>
            private readonly byte[] _SPD;

            #endregion

            #region Properties

            /// <inheritdoc/>
            public override bool IsAvailable => true;

            /// <inheritdoc/>
            public override string ExtractedFilePath => string.Empty;

            /// <inheritdoc/>
            protected override bool RequiresHardwareSynchronization => false;

            /// <summary>
            /// Gets the DIMM slot indexes that received page requests.
            /// </summary>
            internal HashSet<byte> ProbedSlots { get; } = new();

            /// <summary>
            /// Gets the number of SPD page requests.
            /// </summary>
            internal int PageReads { get; private set; }

            /// <summary>
            /// Gets or sets the SPD hub temperature word. Null simulates a BMC rejection.
            /// </summary>
            internal ushort? RawTemperature { get; set; } = 0x02A4;

            /// <summary>
            /// Gets or sets whether DIMME1 can return SPD pages.
            /// </summary>
            internal bool SecondSlotSPDReadable { get; set; }

            /// <summary>
            /// Gets or sets whether the driver rejects the board.
            /// </summary>
            internal bool RejectBoard { get; set; }

            #endregion

            #region Public

            /// <inheritdoc/>
            public override bool TryControl(uint controlCode, IntPtr inputBuffer, uint inputBufferSize,
                IntPtr outputBuffer, uint outputBufferSize, out uint bytesReturned, out int errorCode)
            {
                Assert.AreEqual(inputBufferSize, outputBufferSize);

                Assert.IsTrue(controlCode == s_readPage || controlCode == s_readThermalRegister);

                Assert.AreEqual(2, Marshal.ReadInt32(inputBuffer, 12));

                var slot     = Marshal.ReadByte(inputBuffer, RequestOffset);
                var selector = Marshal.ReadByte(inputBuffer, RequestOffset + 1);
                var packet   = new byte[inputBufferSize];

                Marshal.Copy(inputBuffer, packet, 0, packet.Length);

                byte[] response;

                if (controlCode == s_readPage)
                {
                    ++PageReads;

                    ProbedSlots.Add(slot);

                    if (RejectBoard)
                    {
                        bytesReturned = 0;
                        errorCode     = NativeNoSuchDeviceErrorCode;
                        return false;
                    }

                    // A wrong hub on this slot leaves the other slots available.
                    if (slot == 1)
                    {
                        bytesReturned = 0;
                        errorCode     = PlatformOperatingSystem.IsLinux() ? UnsupportedHubLinuxError : UnsupportedHubWin32Error;
                        return false;
                    }

                    response = slot == 0 || (slot == 2 && SecondSlotSPDReadable)
                        ? _SPD.Skip(selector * 128).Take(128).ToArray()
                        : Array.Empty<byte>();
                }
                else if (slot == 0 || slot == 2)
                {
                    switch (selector)
                    {
                        case 0x05:
                        {
                            response = new byte[] { 0x02 };
                        } break;
                        case 0x1A:
                        case 0x33:
                        {
                            response = new byte[] { 0x00 };
                        } break;
                        case 0x1C:
                        case 0x1E:
                        case 0x20:
                        case 0x22:
                        {
                            response = new byte[] { 0x20, 0x04 };
                        } break;
                        case 0x31:
                        {
                            if (RawTemperature is ushort sample)
                            {
                                byte lowByte  = (byte)sample;
                                byte highByte = (byte)(sample >> 8);

                                response = new byte[] { lowByte, highByte };
                            }
                            else
                            {
                                response = Array.Empty<byte>();
                            }
                        } break;
                        default:
                        {
                            throw new AssertFailedException($"Unexpected SPD hub register 0x{selector:X2}.");
                        }
                    }
                }
                else
                {
                    response = Array.Empty<byte>();
                }

                // Echo the input header and request, then supply the response count, completion code and payload.
                Marshal.Copy(packet, 0, outputBuffer, packet.Length);

                Marshal.WriteInt32(outputBuffer, 16, response.Length);
                Marshal.WriteByte(outputBuffer, 23, response.Length == 0 ? (byte)0x83 : (byte)0);

                Marshal.Copy(response, 0, IntPtr.Add(outputBuffer, RequestOffset + IPMIConstants.MaximumRequestLength), response.Length);

                bytesReturned = outputBufferSize;
                errorCode = 0;

                return true;
            }

            /// <inheritdoc/>
            public override void Dispose()
            {
            }

            #endregion
        }

        /// <summary>
        /// Provides the mutable multi controller SMBus access implementation used by the hardware monitoring system.
        /// </summary>
        sealed class MutableMultiControllerSMBusAccess : IMemorySMBusAccess
        {
            #region Constructor

            /// <summary>
            /// Initializes a new instance of the <see cref="MutableMultiControllerSMBusAccess"/> class.
            /// </summary>
            /// <param name="memoryType">The memory type used by the operation.</param>
            /// <param name="controllerIndices">The controller indices used by the operation.</param>
            /// <param name="memoryTypeFailures">The memory type failures used by the operation.</param>
            public MutableMultiControllerSMBusAccess(
                MemoryType memoryType,
                IReadOnlyList<uint> controllerIndices,
                int memoryTypeFailures = 0)
            {
                _memoryType         = memoryType;
                _controllerIndices  = controllerIndices?.ToArray() ?? Array.Empty<uint>();
                _memoryTypeFailures = memoryTypeFailures;
            }

            #endregion

            #region Fields

            /// <summary>
            /// Defines the fixed SPD address begin value used by this component.
            /// </summary>
            private const ushort SPDAddressBegin = 0x50;

            /// <summary>
            /// Defines the fixed SPD address end value used by this component.
            /// </summary>
            private const ushort SPDAddressEnd   = 0x57;

            /// <summary>
            /// Stores the memory type state associated with this instance.
            /// </summary>
            private readonly MemoryType                         _memoryType;

            /// <summary>
            /// Stores the known controller indices entries used by this component.
            /// </summary>
            private readonly uint[]                             _controllerIndices;

            /// <summary>
            /// Stores the memory type failures state associated with this instance.
            /// </summary>
            private readonly int                                _memoryTypeFailures;

            /// <summary>
            /// Stores the known SP ds entries used by this component.
            /// </summary>
            private readonly Dictionary<(uint, byte), byte[]>   _SPDs = new();

            #endregion

            #region Properties

            /// <summary>
            /// Gets or sets the fail reads.
            /// </summary>
            public bool FailReads { get; set; }

            /// <summary>
            /// Gets or sets the SMBus read count.
            /// </summary>
            public int SMBusReadCount { get; private set; }

            /// <summary>
            /// Gets or sets the system memory type read count.
            /// </summary>
            public int SystemMemoryTypeReadCount { get; private set; }

            #endregion

            #region Public

            /// <inheritdoc/>
            public MemoryType GetSystemMemoryType()
            {
                ++SystemMemoryTypeReadCount;

                return SystemMemoryTypeReadCount <= _memoryTypeFailures
                    ? MemoryType.Other
                    : _memoryType;
            }

            /// <inheritdoc/>
            public bool TryGetSMBusControllers(out IReadOnlyList<MemorySMBusController> controllers, out DriverIoctlFailure? failure)
            {
                failure = null;

                controllers = _controllerIndices
                    .Select(
                        controllerIndex => new MemorySMBusController
                        {
                            Type      = MemorySMBusControllerType.IntelI801,
                            IsEnabled = true,
                            Index     = controllerIndex,
                        })
                    .ToArray();

                return true;
            }

            /// <summary>
            /// Verifies that remove module.
            /// </summary>
            /// <param name="controllerIndex">The controller index used by the operation.</param>
            /// <param name="slotIndex">The slot index used by the operation.</param>
            public void RemoveModule(uint controllerIndex, byte slotIndex)
            {
                _SPDs.Remove((controllerIndex, slotIndex));
            }

            /// <summary>
            /// Verifies that set module.
            /// </summary>
            /// <param name="controllerIndex">The controller index used by the operation.</param>
            /// <param name="slotIndex">The slot index used by the operation.</param>
            /// <param name="SPD">The SPD used by the operation.</param>
            public void SetModule(uint controllerIndex, byte slotIndex, byte[] SPD)
            {
                _SPDs[(controllerIndex, slotIndex)] = SPD;
            }

            /// <inheritdoc/>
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
                data      = Array.Empty<byte>();
                error = MemoryAccessError.None;

                ++SMBusReadCount;

                if (FailReads)
                {
                    error = new MemoryAccessError(MemoryAccessErrorKind.TransportFailure, 5);

                    return false;
                }

                if (!_controllerIndices.Contains(controllerIndex)
                 || accessKind != MemorySMBusAccessKind.Default
                 || flags != MemorySMBusTransferFlags.None
                 || address < SPDAddressBegin
                 || address > SPDAddressEnd)
                {
                    return false;
                }

                var slotIndex = (byte)(address - SPDAddressBegin);

                if (!_SPDs.TryGetValue((controllerIndex, slotIndex), out var SPD))
                {
                    error = new MemoryAccessError(MemoryAccessErrorKind.DeviceMissing, NativeNoSuchDeviceErrorCode);

                    return false;
                }

                if (command + length > SPD.Length)
                {
                    return false;
                }

                data = new byte[length];

                Array.Copy(SPD, command, data, 0, length);

                return true;
            }

            #endregion
        }

        /// <summary>
        /// Provides the multi slot SMBus access implementation used by the hardware monitoring system.
        /// </summary>
        sealed class MultiSlotSMBusAccess : IMemorySMBusAccess
        {
            #region Constructor

            /// <summary>
            /// Initializes a new instance of the <see cref="MultiSlotSMBusAccess"/> class.
            /// </summary>
            /// <param name="memoryType">The memory type used by the operation.</param>
            /// <param name="SPDs">The SP ds used by the operation.</param>
            /// <param name="controllerType">The controller type used by the operation.</param>
            /// <param name="isIOEnabled">The is I/O enabled used by the operation.</param>
            /// <param name="transientZeroMemoryTypeReads">
            /// The transient zero memory type reads used by the operation.
            /// </param>
            public MultiSlotSMBusAccess(
                MemoryType memoryType,
                IReadOnlyDictionary<byte, byte[]> SPDs,
                MemorySMBusControllerType controllerType,
                bool isIOEnabled,
                int transientZeroMemoryTypeReads = 0)
            {
                _memoryType     = memoryType;
                _SPDs           = SPDs.ToDictionary(item => item.Key, item => item.Value);
                _controllerType = controllerType;
                _isIOEnabled    = isIOEnabled;
                _zeroMemoryTypeReadsRemaining = _SPDs.Keys.ToDictionary(
                    slot => slot,
                    _ => Math.Max(0, transientZeroMemoryTypeReads));
            }

            #endregion

            #region Fields

            /// <summary>
            /// Defines the fixed SPD address begin value used by this component.
            /// </summary>
            private const ushort SPDAddressBegin = 0x50;

            /// <summary>
            /// Defines the fixed SPD address end value used by this component.
            /// </summary>
            private const ushort SPDAddressEnd   = 0x57;

            /// <summary>
            /// Stores the memory type state associated with this instance.
            /// </summary>
            private readonly MemoryType                _memoryType;

            /// <summary>
            /// Stores the known memory type read counts entries used by this component.
            /// </summary>
            private readonly Dictionary<byte, int>     _memoryTypeReadCounts = new();

            /// <summary>
            /// Stores the known SP ds entries used by this component.
            /// </summary>
            private readonly Dictionary<byte, byte[]>  _SPDs;

            /// <summary>
            /// Stores the controller type state associated with this instance.
            /// </summary>
            private readonly MemorySMBusControllerType _controllerType;

            /// <summary>
            /// Stores the is I/O enabled state associated with this instance.
            /// </summary>
            private readonly bool                      _isIOEnabled;

            /// <summary>
            /// Stores the known zero memory type reads remaining entries used by this component.
            /// </summary>
            private readonly Dictionary<byte, int>     _zeroMemoryTypeReadsRemaining;

            #endregion

            #region Public

            /// <inheritdoc/>
            public MemoryType GetSystemMemoryType()
            {
                return _memoryType;
            }

            /// <inheritdoc/>
            public bool TryGetSMBusControllers(out IReadOnlyList<MemorySMBusController> controllers, out DriverIoctlFailure? failure)
            {
                failure = null;

                controllers = new[]
                {
                    new MemorySMBusController
                    {
                        Type      = _controllerType,
                        IsEnabled = _isIOEnabled,
                        Index     = 0,
                    },
                };

                return true;
            }

            /// <summary>
            /// Verifies that get memory type read count.
            /// </summary>
            /// <param name="slot">The slot used by the operation.</param>
            /// <returns>The requested memory type read count.</returns>
            public int GetMemoryTypeReadCount(byte slot)
            {
                return _memoryTypeReadCounts.TryGetValue(slot, out var count)
                     ? count
                     : 0;
            }

            /// <inheritdoc/>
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
                data  = Array.Empty<byte>();
                error = MemoryAccessError.None;

                if (controllerIndex != 0
                 || accessKind != MemorySMBusAccessKind.Default
                 || address < SPDAddressBegin
                 || address > SPDAddressEnd)
                {
                    return false;
                }

                var slot = (byte)(address - SPDAddressBegin);

                if (!_SPDs.TryGetValue(slot, out var SPD)
                 || command + length > SPD.Length)
                {
                    return false;
                }

                if (command == 2 && length == sizeof(byte))
                {
                    _memoryTypeReadCounts[slot] = GetMemoryTypeReadCount(slot) + 1;

                    if (_zeroMemoryTypeReadsRemaining[slot] > 0)
                    {
                        --_zeroMemoryTypeReadsRemaining[slot];

                        data = new byte[length];

                        return true;
                    }
                }

                data = new byte[length];

                Array.Copy(SPD, command, data, 0, length);

                return true;
            }

            #endregion
        }

        /// <summary>
        /// Provides the test SMBus access implementation used by the hardware monitoring system.
        /// </summary>
        sealed class TestSMBusAccess : IMemorySMBusWriteAccess
        {
            #region Constructor

            /// <summary>
            /// Initializes a new instance of the <see cref="TestSMBusAccess"/> class.
            /// </summary>
            /// <param name="memoryType">The memory type used by the operation.</param>
            /// <param name="SPD">The SPD used by the operation.</param>
            /// <param name="enablePMIC">The enable PMIC used by the operation.</param>
            /// <param name="controllerType">The controller type used by the operation.</param>
            /// <param name="isIOEnabled">The is I/O enabled used by the operation.</param>
            /// <param name="maximumReadableSPDBytes">The maximum readable SPD bytes used by the operation.</param>
            /// <param name="PMICAddress">The SMBus address of the simulated PMIC.</param>
            public TestSMBusAccess(
                MemoryType memoryType,
                byte[] SPD,
                bool enablePMIC = false,
                MemorySMBusControllerType controllerType = MemorySMBusControllerType.IntelI801,
                bool isIOEnabled = true,
                int maximumReadableSPDBytes = int.MaxValue,
                ushort PMICAddress = 0x48)
            {
                _memoryType              = memoryType;
                _SPD                     = SPD;
                _enablePMIC              = enablePMIC;
                _controllerType          = controllerType;
                _isIOEnabled             = isIOEnabled;
                _maximumReadableSPDBytes = maximumReadableSPDBytes;
                _PMICAddress             = PMICAddress;

                if (enablePMIC)
                {
                    _PMICRegisters[0x3B] = 0x12;
                    _PMICRegisters[0x3C] = 0x8A;
                    _PMICRegisters[0x3D] = 0x8C;
                    _PMICRegisters[0x30] = 0x80;
                    _PMICRegisters[0x31] = 80;
                    _PMICRegisters[0x1B] = 0x40;
                    _PMICRegisters[0x1A] = 0x02;
                    _PMICRegisters[0x32] = 0x00;
                    _PMICRegisters[0x4F] = 0x00;
                    _PMICRegisters[0x0C] = 0x24;
                }
            }

            #endregion

            #region Fields

            /// <summary>
            /// Stores the memory type state associated with this instance.
            /// </summary>
            private readonly MemoryType               _memoryType;

            /// <summary>
            /// Stores the known SPD entries used by this component.
            /// </summary>
            private readonly byte[]                   _SPD;

            /// <summary>
            /// Stores the enable PMIC state associated with this instance.
            /// </summary>
            private readonly bool                     _enablePMIC;

            /// <summary>
            /// Stores the controller type state associated with this instance.
            /// </summary>
            private readonly MemorySMBusControllerType _controllerType;

            /// <summary>
            /// Stores the is I/O enabled state associated with this instance.
            /// </summary>
            private readonly bool                     _isIOEnabled;

            /// <summary>
            /// Stores the maximum readable SPD bytes state associated with this instance.
            /// </summary>
            private readonly int                      _maximumReadableSPDBytes;

            /// <summary>
            /// Stores the SMBus address of the simulated PMIC.
            /// </summary>
            private readonly ushort                   _PMICAddress;

            /// <summary>
            /// Stores the known SPD hub register read counts entries used by this component.
            /// </summary>
            private readonly Dictionary<ushort, int>  _SPDHubRegisterReadCounts = new();

            /// <summary>
            /// Stores the known PMIC registers entries used by this component.
            /// </summary>
            private readonly Dictionary<ushort, byte> _PMICRegisters            = new();

            /// <summary>
            /// Stores the known PMIC register read counts entries used by this component.
            /// </summary>
            private readonly Dictionary<ushort, int>  _PMICRegisterReadCounts   = new();

            /// <summary>
            /// Stores the known PMIC register write counts entries used by this component.
            /// </summary>
            private readonly Dictionary<ushort, int>  _PMICRegisterWriteCounts  = new();

            #endregion

            #region Properties

            /// <summary>
            /// Gets or sets the maximum SPD read end.
            /// </summary>
            public int MaximumSPDReadEnd { get; private set; }

            /// <summary>
            /// Gets the SMBus addresses probed through the PMIC identification register.
            /// </summary>
            public List<ushort> PMICProbeAddresses { get; } = new();

            #endregion

            #region Public

            /// <inheritdoc/>
            public MemoryType GetSystemMemoryType()
            {
                return _memoryType;
            }

            /// <inheritdoc/>
            public bool TryGetSMBusControllers(out IReadOnlyList<MemorySMBusController> controllers, out DriverIoctlFailure? failure)
            {
                failure = null;

                controllers = new[]
                {
                    new MemorySMBusController
                    {
                        Type      = _controllerType,
                        IsEnabled = _isIOEnabled,
                        Index     = 0,
                    },
                };

                return true;
            }

            /// <inheritdoc/>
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
                data  = Array.Empty<byte>();
                error = MemoryAccessError.None;

                if (controllerIndex != 0)
                {
                    return false;
                }

                if (address != 0x50)
                {
                    if (accessKind == MemorySMBusAccessKind.Default && command == 0x3B && address is 0x48 or 0x40 or 0x60)
                    {
                        PMICProbeAddresses.Add(address);
                    }

                    if (_enablePMIC && address == _PMICAddress && accessKind == MemorySMBusAccessKind.Default)
                    {
                        return TryReadPMICRegister(command, length, out data);
                    }

                    return false;
                }

                if (accessKind == MemorySMBusAccessKind.SPDHubRegister)
                {
                    return TryReadDDR5SPDHubRegister(command, length, out data);
                }

                if (command + length > _SPD.Length
                 || command + length > _maximumReadableSPDBytes)
                {
                    return false;
                }

                MaximumSPDReadEnd = Math.Max(MaximumSPDReadEnd, command + length);
                data              = new byte[length];

                Array.Copy(_SPD, command, data, 0, length);

                return true;
            }

            /// <inheritdoc/>
            public bool TryWriteSMBus(
                uint controllerIndex,
                ushort address,
                ushort command,
                byte[] data,
                MemorySMBusAccessKind accessKind,
                MemorySMBusTransferFlags flags,
                out MemoryAccessError error)
            {
                error = MemoryAccessError.None;

                if (!_enablePMIC
                 || controllerIndex != 0
                 || address != _PMICAddress
                 || data == null
                 || data.Length != sizeof(byte)
                 || accessKind != MemorySMBusAccessKind.Default
                 || flags != MemorySMBusTransferFlags.None)
                {
                    return false;
                }

                Increment(_PMICRegisterWriteCounts, command);

                if (command != 0x30 && command != 0x1B && command != 0x1A)
                {
                    return false;
                }

                _PMICRegisters[command] = data[0];

                if (command == 0x30)
                {
                    var selector = (byte)((data[0] & 0x78) >> 3);

                    _PMICRegisters[0x31] = GetPMICADCReadout(selector);
                }

                return true;
            }

            /// <summary>
            /// Verifies that get SPD hub register read count.
            /// </summary>
            /// <param name="register">The hardware register addressed by the operation.</param>
            /// <returns>The requested SPD hub register read count.</returns>
            public int GetSPDHubRegisterReadCount(ushort register)
            {
                return _SPDHubRegisterReadCounts.TryGetValue(register, out var count)
                     ? count
                     : 0;
            }

            /// <summary>
            /// Verifies that get PMIC register read count.
            /// </summary>
            /// <param name="register">The hardware register addressed by the operation.</param>
            /// <returns>The requested PMIC register read count.</returns>
            public int GetPMICRegisterReadCount(ushort register)
            {
                return _PMICRegisterReadCounts.TryGetValue(register, out var count)
                     ? count
                     : 0;
            }

            /// <summary>
            /// Verifies that get PMIC register write count.
            /// </summary>
            /// <param name="register">The hardware register addressed by the operation.</param>
            /// <returns>The requested PMIC register write count.</returns>
            public int GetPMICRegisterWriteCount(ushort register)
            {
                return _PMICRegisterWriteCounts.TryGetValue(register, out var count)
                     ? count
                     : 0;
            }

            /// <summary>
            /// Verifies that get total PMIC register write count.
            /// </summary>
            /// <returns>The requested total PMIC register write count.</returns>
            public int GetTotalPMICRegisterWriteCount()
            {
                return _PMICRegisterWriteCounts.Values.Sum();
            }

            /// <summary>
            /// Verifies that get PMIC register value.
            /// </summary>
            /// <param name="register">The hardware register addressed by the operation.</param>
            /// <returns>The requested PMIC register value.</returns>
            public byte GetPMICRegisterValue(ushort register)
            {
                return _PMICRegisters[register];
            }

            /// <summary>
            /// Verifies that set PMIC register.
            /// </summary>
            /// <param name="register">The hardware register addressed by the operation.</param>
            /// <param name="value">The value to use for set PMIC register.</param>
            public void SetPMICRegister(ushort register, byte value)
            {
                _PMICRegisters[register] = value;
            }

            #endregion

            #region Private

            /// <summary>
            /// Verifies that try read DDR5 SPD hub register.
            /// </summary>
            /// <param name="command">The command used by the operation.</param>
            /// <param name="length">The number of bytes or entries to process.</param>
            /// <param name="data">When this method returns, contains the data result.</param>
            /// <returns>
            /// <see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.
            /// </returns>
            private bool TryReadDDR5SPDHubRegister(ushort command, ushort length, out byte[] data)
            {
                data = Array.Empty<byte>();

                if (_SPDHubRegisterReadCounts.ContainsKey(command))
                {
                    ++_SPDHubRegisterReadCounts[command];
                }
                else
                {
                    _SPDHubRegisterReadCounts.Add(command, 1);
                }

                if (length == sizeof(byte))
                {
                    byte value;

                    // fallback path.
                    switch (command)
                    {
                        case 0x00:
                        {
                            value = 0x51;
                        } break;
                        case 0x01:
                        {
                            value = 0x18;
                        } break;
                        case 0x05:
                        {
                            value = 0x02;
                        } break;
                        case 0x1A:
                        {
                            value = 0x00;
                        } break;
                        case 0x33:
                        {
                            value = 0x00;
                        } break;
                        default:
                            return false;
                    }

                    data = new[] { value };

                    return true;
                }

                if (length == sizeof(ushort))
                {
                    ushort value;

                    // fallback path.
                    switch (command)
                    {
                        case 0x1C:
                        {
                            value = 0x0500;
                        } break;
                        case 0x1E:
                        {
                            value = 0x0000;
                        } break;
                        case 0x20:
                        {
                            value = 0x0600;
                        } break;
                        case 0x22:
                        {
                            value = 0x0000;
                        } break;
                        case 0x31:
                        {
                            value = 0x0190;
                        } break;
                        default:
                            return false;
                    }

                    data = BitConverter.GetBytes(value);

                    return true;
                }

                return false;
            }

            /// <summary>
            /// Verifies that try read PMIC register.
            /// </summary>
            /// <param name="command">The command used by the operation.</param>
            /// <param name="length">The number of bytes or entries to process.</param>
            /// <param name="data">When this method returns, contains the data result.</param>
            /// <returns>
            /// <see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.
            /// </returns>
            private bool TryReadPMICRegister(ushort command, ushort length, out byte[] data)
            {
                data = Array.Empty<byte>();

                if (length != sizeof(byte))
                {
                    return false;
                }

                Increment(_PMICRegisterReadCounts, command);

                if (!_PMICRegisters.TryGetValue(command, out var value))
                {
                    return false;
                }

                data = new[] { value };

                return true;
            }

            /// <summary>
            /// Verifies that increment.
            /// </summary>
            /// <param name="counts">The counts used by the operation.</param>
            /// <param name="register">The hardware register addressed by the operation.</param>
            private static void Increment(Dictionary<ushort, int> counts, ushort register)
            {
                if (counts.ContainsKey(register))
                {
                    ++counts[register];
                }
                else
                {
                    counts.Add(register, 1);
                }
            }

            /// <summary>
            /// Verifies that get PMICADC readout.
            /// </summary>
            /// <param name="selector">The selector used by the operation.</param>
            /// <returns>The requested PMICADC readout.</returns>
            private static byte GetPMICADCReadout(byte selector)
            {
                switch (selector)
                {
                    case 0x00:
                        return 80;
                    case 0x02:
                        return 75;
                    case 0x03:
                        return 120;
                    case 0x05:
                        return 171;
                    case 0x08:
                        return 120;
                    case 0x09:
                        return 67;
                    default:
                        return 0;
                }
            }

            #endregion
        }

        /// <summary>
        /// Provides the thermal sensor fallback access implementation used by the hardware monitoring system.
        /// </summary>
        sealed class ThermalSensorFallbackAccess : IMemorySMBusAccess
        {
            #region Constructor

            /// <summary>
            /// Initializes a new instance of the <see cref="ThermalSensorFallbackAccess"/> class.
            /// </summary>
            /// <param name="memoryType">The memory type used by the operation.</param>
            /// <param name="SPD">The SPD used by the operation.</param>
            /// <param name="controllerType">The controller type used by the operation.</param>
            /// <param name="isIOEnabled">The is I/O enabled used by the operation.</param>
            public ThermalSensorFallbackAccess(
                MemoryType memoryType,
                byte[] SPD,
                MemorySMBusControllerType controllerType = MemorySMBusControllerType.IntelI801,
                bool isIOEnabled = true)
            {
                _memoryType     = memoryType;
                _SPD            = SPD;
                _controllerType = controllerType;
                _isIOEnabled    = isIOEnabled;
            }

            #endregion

            #region Fields

            /// <summary>
            /// Stores the known SPD entries used by this component.
            /// </summary>
            private readonly byte[]                  _SPD;

            /// <summary>
            /// Stores the memory type state associated with this instance.
            /// </summary>
            private readonly MemoryType              _memoryType;

            /// <summary>
            /// Stores the controller type state associated with this instance.
            /// </summary>
            private readonly MemorySMBusControllerType _controllerType;

            /// <summary>
            /// Stores the is I/O enabled state associated with this instance.
            /// </summary>
            private readonly bool                    _isIOEnabled;

            /// <summary>
            /// Stores the known thermal register read counts entries used by this component.
            /// </summary>
            private readonly Dictionary<ushort, int> _thermalRegisterReadCounts = new();

            #endregion

            #region Properties

            /// <summary>
            /// Gets or sets the 16-bit TSOD temperature register returned by the simulated DIMM.
            /// </summary>
            public ushort TemperatureRegister { get; set; } = 0x0190;

            #endregion

            #region Public

            /// <inheritdoc/>
            public MemoryType GetSystemMemoryType()
            {
                return _memoryType;
            }

            /// <inheritdoc/>
            public bool TryGetSMBusControllers(out IReadOnlyList<MemorySMBusController> controllers, out DriverIoctlFailure? failure)
            {
                failure = null;

                controllers = new[]
                {
                    new MemorySMBusController
                    {
                        Type      = _controllerType,
                        IsEnabled = _isIOEnabled,
                        Index     = 0,
                    },
                };

                return true;
            }

            /// <inheritdoc/>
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
                data  = Array.Empty<byte>();
                error = MemoryAccessError.None;

                if (controllerIndex != 0 || accessKind != MemorySMBusAccessKind.Default)
                {
                    error = new MemoryAccessError(MemoryAccessErrorKind.DeviceMissing, NativeNoSuchDeviceErrorCode);

                    return false;
                }

                if (address == 0x18)
                {
                    return TryReadThermalSensorRegister(command, length, out data, out error);
                }

                if (address != 0x50 || command + length > _SPD.Length)
                {
                    error = new MemoryAccessError(MemoryAccessErrorKind.DeviceMissing, NativeNoSuchDeviceErrorCode);

                    return false;
                }

                data = new byte[length];

                Array.Copy(_SPD, command, data, 0, length);

                return true;
            }

            /// <summary>
            /// Verifies that get thermal register read count.
            /// </summary>
            /// <param name="register">The hardware register addressed by the operation.</param>
            /// <returns>The requested thermal register read count.</returns>
            public int GetThermalRegisterReadCount(ushort register)
            {
                return _thermalRegisterReadCounts.TryGetValue(register, out var count)
                     ? count
                     : 0;
            }

            #endregion

            #region Private

            /// <summary>
            /// Verifies that try read thermal sensor register.
            /// </summary>
            /// <param name="command">The command used by the operation.</param>
            /// <param name="length">The number of bytes or entries to process.</param>
            /// <param name="data">When this method returns, contains the data result.</param>
            /// <param name="error">When this method returns, contains the error code result.</param>
            /// <returns>
            /// <see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.
            /// </returns>
            private bool TryReadThermalSensorRegister(ushort command, ushort length, out byte[] data, out MemoryAccessError error)
            {
                data      = Array.Empty<byte>();
                error = MemoryAccessError.None;

                if (length != sizeof(ushort))
                {
                    error = new MemoryAccessError(MemoryAccessErrorKind.DeviceMissing, NativeNoSuchDeviceErrorCode);

                    return false;
                }

                Increment(_thermalRegisterReadCounts, command);

                ushort value;

                switch (command)
                {
                    case 0x00:
                    case 0x01:
                    case 0x03:
                    {
                        value = 0x0000;
                    } break;
                    case 0x02:
                    {
                        value = 0x0500;
                    } break;
                    case 0x04:
                    {
                        value = 0x0600;
                    } break;
                    case 0x05:
                    {
                        value = TemperatureRegister;
                    } break;
                    case 0x06:
                    {
                        value = 0x1234;
                    } break;
                    case 0x07:
                    {
                        value = 0x5678;
                    } break;
                    default:
                    {
                        error = new MemoryAccessError(MemoryAccessErrorKind.DeviceMissing, NativeNoSuchDeviceErrorCode);

                        return false;
                    }
                }

                data = BitConverter.GetBytes(value);

                return true;
            }

            /// <summary>
            /// Verifies that increment.
            /// </summary>
            /// <param name="counts">The counts used by the operation.</param>
            /// <param name="register">The hardware register addressed by the operation.</param>
            private static void Increment(Dictionary<ushort, int> counts, ushort register)
            {
                if (counts.ContainsKey(register))
                {
                    ++counts[register];
                }
                else
                {
                    counts.Add(register, 1);
                }
            }

            #endregion
        }

        /// <summary>
        /// Provides the missing thermal sensor access implementation used by the hardware monitoring system.
        /// </summary>
        sealed class MissingThermalSensorAccess : IMemorySMBusAccess
        {
            #region Constructor

            /// <summary>
            /// Initializes a new instance of the <see cref="MissingThermalSensorAccess"/> class.
            /// </summary>
            /// <param name="memoryType">The memory type used by the operation.</param>
            /// <param name="SPD">The SPD used by the operation.</param>
            public MissingThermalSensorAccess(MemoryType memoryType, byte[] SPD)
            {
                _memoryType = memoryType;
                _SPD        = SPD;
            }

            #endregion

            #region Fields

            /// <summary>
            /// Stores the known SPD entries used by this component.
            /// </summary>
            private readonly byte[]     _SPD;

            /// <summary>
            /// Stores the memory type state associated with this instance.
            /// </summary>
            private readonly MemoryType _memoryType;

            #endregion

            #region Properties

            /// <summary>
            /// Gets or sets the thermal sensor read count.
            /// </summary>
            public int ThermalSensorReadCount { get; private set; }

            #endregion

            #region Public

            /// <inheritdoc/>
            public MemoryType GetSystemMemoryType()
            {
                return _memoryType;
            }

            /// <inheritdoc/>
            public bool TryGetSMBusControllers(out IReadOnlyList<MemorySMBusController> controllers, out DriverIoctlFailure? failure)
            {
                failure = null;

                controllers = new[]
                {
                    new MemorySMBusController
                    {
                        Type      = MemorySMBusControllerType.IntelI801,
                        IsEnabled = true,
                        Index     = 0,
                    },
                };

                return true;
            }

            /// <inheritdoc/>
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
                data  = Array.Empty<byte>();
                error = MemoryAccessError.None;

                if (controllerIndex != 0)
                {
                    error = new MemoryAccessError(MemoryAccessErrorKind.DeviceMissing, NativeNoSuchDeviceErrorCode);

                    return false;
                }

                if (_memoryType == MemoryType.DDR5
                 && accessKind == MemorySMBusAccessKind.SPDHubRegister)
                {
                    return TryReadDDR5SPDHubRegister(address, command, length, out data, out error);
                }

                if (address == 0x18)
                {
                    ++ThermalSensorReadCount;

                    error = new MemoryAccessError(MemoryAccessErrorKind.DeviceMissing, NativeNoSuchDeviceErrorCode);

                    return false;
                }

                if (address != 0x50 || command + length > _SPD.Length)
                {
                    error = new MemoryAccessError(MemoryAccessErrorKind.DeviceMissing, NativeNoSuchDeviceErrorCode);

                    return false;
                }

                data = new byte[length];

                Array.Copy(_SPD, command, data, 0, length);

                return true;
            }

            #endregion

            #region Private

            /// <summary>
            /// Verifies that try read DDR5 SPD hub register.
            /// </summary>
            /// <param name="address">The address used by the operation.</param>
            /// <param name="command">The command used by the operation.</param>
            /// <param name="length">The number of bytes or entries to process.</param>
            /// <param name="data">When this method returns, contains the data result.</param>
            /// <param name="error">When this method returns, contains the error code result.</param>
            /// <returns>
            /// <see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.
            /// </returns>
            private bool TryReadDDR5SPDHubRegister(
                ushort address,
                ushort command,
                ushort length,
                out byte[] data,
                out MemoryAccessError error)
            {
                data  = Array.Empty<byte>();
                error = MemoryAccessError.None;

                if (address != 0x50)
                {
                    error = new MemoryAccessError(MemoryAccessErrorKind.DeviceMissing, NativeNoSuchDeviceErrorCode);

                    return false;
                }

                if (length == sizeof(byte) && command == 0x00)
                {
                    data = new[] { (byte)0x51 };

                    return true;
                }

                if (length == sizeof(byte) && command == 0x01)
                {
                    data = new[] { (byte)0x18 };

                    return true;
                }

                if (command == 0x05)
                {
                    ++ThermalSensorReadCount;
                }

                error = new MemoryAccessError(MemoryAccessErrorKind.DeviceMissing, NativeNoSuchDeviceErrorCode);

                return false;
            }

            #endregion
        }

        #endregion
    }
}
