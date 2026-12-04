// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.GPU.Hardware;
using BlackSharp.Hardware.GPU.Models;
using BlackSharp.Hardware.GPU.Models.Nvidia;
using BlackSharp.Hardware.GPU.Sensors;
using BlackSharp.Hardware.GPU.Sensors.AMD;
using BlackSharp.Hardware.GPU.Sensors.Nvidia;
using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.GPU.Tests.Sensors
{
    /// <summary>
    /// Verifies reader composition for every supported vendor and platform.
    /// </summary>
    [TestClass]
    [DoNotParallelize]
    public sealed class GPUSensorReaderFactoryTests
    {
        #region Public

        /// <summary>
        /// Verifies that Linux combines hwmon with the optional driver-backed AMD memory-chip reader.
        /// </summary>
        [TestMethod]
        public void FactoryCreatesAmdMemoryTemperatureReaderOnLinuxWhenAccessIsAvailable()
        {
            // Arrange
            var identity  = CreateIdentity(0x1002);
            var amdMemory = new EmptyAmdMemoryAccess();
            var platform  = new TestGPUPlatformReaderFactory();

            // Act
            var readers       = GPUSensorReaderFactory.CreateReaders(identity, null, null, null, amdMemory, null, OSPlatform.Linux         , null, platform);
            var withoutAccess = GPUSensorReaderFactory.CreateReaders(identity, null, null, null, null     , null, OSPlatform.Linux         , null, platform);
            var unsupported   = GPUSensorReaderFactory.CreateReaders(identity, null, null, null, amdMemory, null, OSPlatform.Create("TEST"), null, platform);

            // Assert
            Assert.HasCount(2, readers);

            Assert.AreEqual(GPUPlatformReaderKind.Hwmon, readers.OfType<TestGPUPlatformReaderFactory.Reader>().Single().Kind);

            Assert.IsTrue(readers.Any(reader => reader is AmdGpuMemoryTemperatureReader));

            Assert.HasCount(1, withoutAccess);

            Assert.IsFalse(withoutAccess.Any(reader => reader is AmdGpuMemoryTemperatureReader));

            Assert.IsEmpty(unsupported);
        }

        /// <summary>
        /// Verifies Windows vendor-specific readers and optional raw sources.
        /// </summary>
        [TestMethod]
        public void FactoryCreatesWindowsReadersForAllVendors()
        {
            // Arrange
            var thermal      = new EmptyThermalAccess();
            var i2C          = new EmptyI2CAccess();
            var nvidiaMemory = new EmptyNvidiaMemoryAccess();
            var amdMemory    = new EmptyAmdMemoryAccess();
            var platform     = new TestGPUPlatformReaderFactory();

            // Act
            var nvidia  = GPUSensorReaderFactory.CreateReaders(CreateIdentity(0x10DE), thermal, i2C, nvidiaMemory, amdMemory, null, OSPlatform.Windows, null, platform);
            var amd     = GPUSensorReaderFactory.CreateReaders(CreateIdentity(0x1002), thermal, i2C, nvidiaMemory, amdMemory, null, OSPlatform.Windows, null, platform);
            var intel   = GPUSensorReaderFactory.CreateReaders(CreateIdentity(0x8086), thermal, i2C, nvidiaMemory, amdMemory, null, OSPlatform.Windows, null, platform);
            var unknown = GPUSensorReaderFactory.CreateReaders(CreateIdentity(0x1234), thermal, i2C, nvidiaMemory, amdMemory, null, OSPlatform.Windows, null, platform);

            // Assert
            CollectionAssert.AreEqual(
                new[] { GPUPlatformReaderKind.Nvidia, GPUPlatformReaderKind.NvidiaManagement, GPUPlatformReaderKind.Windows },
                nvidia.OfType<TestGPUPlatformReaderFactory.Reader>().Select(reader => reader.Kind).ToArray());

            Assert.IsTrue(nvidia.Any(reader => reader is NvidiaGpuThermalRegisterReader));
            Assert.IsTrue(nvidia.Any(reader => reader is NvidiaGpuMemoryTemperatureReader));

            CollectionAssert.AreEqual(
                new[] { GPUPlatformReaderKind.Amd, GPUPlatformReaderKind.Windows },
                amd.OfType<TestGPUPlatformReaderFactory.Reader>().Select(reader => reader.Kind).ToArray());

            Assert.IsTrue(amd.Any(reader => reader is AmdGpuMemoryTemperatureReader));

            CollectionAssert.AreEqual(
                new[] { GPUPlatformReaderKind.Intel, GPUPlatformReaderKind.IntelSystemManagement, GPUPlatformReaderKind.Windows },
                intel.OfType<TestGPUPlatformReaderFactory.Reader>().Select(reader => reader.Kind).ToArray());

            Assert.HasCount(1, unknown);

            Assert.AreEqual(GPUPlatformReaderKind.Windows, ((TestGPUPlatformReaderFactory.Reader)unknown[0]).Kind);
        }

        /// <summary>
        /// Verifies composite reader creation plus the empty selection on an unsupported platform.
        /// </summary>
        [TestMethod]
        public void FactoryCreatesCompositeReaderWithSimulatedPlatformSources()
        {
            // Arrange
            var identity = CreateIdentity(0x10DE);
            var thermal  = new EmptyThermalAccess();
            var i2C      = new EmptyI2CAccess();
            var platform = new TestGPUPlatformReaderFactory();

            // Act
            using var reader = (IDisposable)GPUSensorReaderFactory.Create(
                identity,
                thermal,
                i2C,
                new EmptyNvidiaMemoryAccess(),
                new EmptyAmdMemoryAccess(),
                null,
                null,
                platform);

            var unsupported = GPUSensorReaderFactory.CreateReaders(identity, thermal, i2C, OSPlatform.Create("TEST"), platform);

            // Assert
            Assert.IsInstanceOfType<CompositeGPUSensorReader>(reader);

            Assert.IsEmpty(unsupported);
        }

        /// <summary>
        /// Verifies that the factory selects the Cedar register reader for the supported adapter with PCI identity and driver access.
        /// </summary>
        [TestMethod]
        public void FactoryAddsCedarTelemetryReaderOnlyForSupportedAMDAdapter()
        {
            // Arrange
            const ushort cedarDeviceID = AmdCedarGpuTelemetryReader.CedarRadeonDeviceID;

            var cedar    = CreateIdentity(0x1002, cedarDeviceID);
            var other    = CreateIdentity(0x1002);
            var noPci    = CreateIdentity(0x1002, cedarDeviceID, false);
            var unknown  = CreateIdentity(0x1234, cedarDeviceID);

            var access   = new ScriptedAmdCedarTelemetryAccess(null);
            var platform = new TestGPUPlatformReaderFactory();

            // Act
            var cedarReaders    = GPUSensorReaderFactory.CreateReaders(cedar  , null, null, null, null, access, OSPlatform.Linux, null, platform);
            var otherReaders    = GPUSensorReaderFactory.CreateReaders(other  , null, null, null, null, access, OSPlatform.Linux, null, platform);
            var noPciReaders    = GPUSensorReaderFactory.CreateReaders(noPci  , null, null, null, null, access, OSPlatform.Linux, null, platform);
            var unknownReaders  = GPUSensorReaderFactory.CreateReaders(unknown, null, null, null, null, access, OSPlatform.Linux, null, platform);
            var noAccessReaders = GPUSensorReaderFactory.CreateReaders(cedar  , null, null, null, null, null  , OSPlatform.Linux, null, platform);

            // Assert
            Assert.AreEqual(1, cedarReaders.OfType<AmdCedarGpuTelemetryReader>().Count());

            Assert.IsEmpty(otherReaders   .OfType<AmdCedarGpuTelemetryReader>());
            Assert.IsEmpty(noPciReaders   .OfType<AmdCedarGpuTelemetryReader>());
            Assert.IsEmpty(unknownReaders .OfType<AmdCedarGpuTelemetryReader>());
            Assert.IsEmpty(noAccessReaders.OfType<AmdCedarGpuTelemetryReader>());
        }

        /// <summary>
        /// Verifies that Cedar exposes the DispIO temperature as its own sensor when reported. Core and memory clocks use hertz.
        /// </summary>
        /// <param name="temperatureCelsius">The simulated DispIO temperature, or null when it is unavailable.</param>
        [TestMethod]
        [DataRow(50.5)]
        [DataRow(null)]
        public void CedarReadingsFlowToSeparateHardwareSensors(double? temperatureCelsius)
        {
            // Arrange
            var identity = CreateIdentity(0x1002, AmdCedarGpuTelemetryReader.CedarRadeonDeviceID);
            var access   = new ScriptedAmdCedarTelemetryAccess(temperatureCelsius);
            var reader   = new AmdCedarGpuTelemetryReader(identity.PciAddress, access);

            // Act
            using var hardware = new GPUHardware(identity, null, new CompositeGPUSensorReader(reader));
            var sensor = hardware.Sensors.SingleOrDefault(item => item.ID.EndsWith("/DispIOTemperature", StringComparison.Ordinal));

            // Assert
            Assert.AreSame(identity.PciAddress, access.LastAddress);

            Assert.AreEqual(53.0, hardware.Sensors.Single(item => item.ID.EndsWith("/ThermalDiodeTemperature", StringComparison.Ordinal)).Value);
            Assert.AreEqual(37.5, hardware.Sensors.Single(item => item.ID.EndsWith("/FanDuty"                , StringComparison.Ordinal)).Value);

            var coreClock   = hardware.Sensors.Single(item => item.ID.EndsWith("/CoreClock"  , StringComparison.Ordinal));
            var memoryClock = hardware.Sensors.Single(item => item.ID.EndsWith("/MemoryClock", StringComparison.Ordinal));

            Assert.AreEqual(650_000_000.0, coreClock.Value  );
            Assert.AreEqual(800_000_000.0, memoryClock.Value);
            Assert.AreEqual("Hz"         , coreClock.Unit   );
            Assert.AreEqual("Hz"         , memoryClock.Unit );

            Assert.IsFalse(hardware.Sensors.Any(item => item.ID.EndsWith("/FanRpm", StringComparison.Ordinal)));

            if (temperatureCelsius.HasValue)
            {
                Assert.IsNotNull(sensor);

                Assert.AreEqual("GPU TS0 (DispIO)", sensor.Name);
                Assert.AreEqual(temperatureCelsius, sensor.Value);
            }
            else
            {
                Assert.IsNull(sensor);
            }

            Assert.IsFalse(hardware.Sensors.Any(item => item.ID.EndsWith("/CoreTemperature", StringComparison.Ordinal)));
        }

        #endregion

        #region Private

        /// <summary>
        /// Creates a GPU identity for reader selection tests.
        /// </summary>
        /// <param name="vendorID">The PCI vendor ID.</param>
        /// <param name="deviceID">The PCI device ID.</param>
        /// <param name="hasPciAddress">Whether to include a PCI address.</param>
        /// <returns>The test identity.</returns>
        private static GPUDeviceIdentity CreateIdentity(ushort vendorID, ushort deviceID = 1, bool hasPciAddress = true)
        {
            return new GPUDeviceIdentity(
                0,
                vendorID,
                deviceID,
                null,
                null,
                null,
                hasPciAddress ? new GPUPciAddress(0, 1, 0, 0) : null,
                string.Empty,
                string.Empty,
                string.Empty,
                string.Empty,
                string.Empty,
                string.Empty,
                string.Empty,
                string.Empty,
                string.Empty,
                new GPURegistryData());
        }

        #endregion

        #region Nested Types

        /// <summary>
        /// Supplies temperatures, clocks and PWM.
        /// </summary>
        private sealed class ScriptedAmdCedarTelemetryAccess : IAmdCedarGpuTelemetryAccess
        {
            #region Constructor

            /// <summary>
            /// Initializes the scripted temperature source.
            /// </summary>
            /// <param name="temperatureCelsius">The reading to return, or null to report an unavailable reading.</param>
            public ScriptedAmdCedarTelemetryAccess(double? temperatureCelsius)
            {
                _temperatureCelsius = temperatureCelsius;
            }

            #endregion

            #region Fields

            /// <summary>
            /// Stores the reading returned by the scripted source.
            /// </summary>
            private readonly double? _temperatureCelsius;

            #endregion

            #region Properties

            /// <summary>
            /// Gets the PCI address passed to the most recent read.
            /// </summary>
            public GPUPciAddress LastAddress { get; private set; }

            #endregion

            #region Public

            /// <inheritdoc/>
            public void ReadTelemetry(GPUPciAddress pciAddress, GPULiveSensorSnapshot snapshot)
            {
                LastAddress = pciAddress;

                snapshot.DispIOTemperature       = _temperatureCelsius;
                snapshot.ThermalDiodeTemperature = 53.0;
                snapshot.CoreClock               = 650.0;
                snapshot.MemoryClock             = 800.0;

                snapshot.SetFan(0, null, 37.5);
            }

            #endregion
        }

        sealed class EmptyAmdMemoryAccess : IAmdGpuMemoryTemperatureAccess
        {
            #region Public

            public bool TryReadMemoryTemperatures(GPUPciAddress pciAddress, out AmdGpuMemoryTemperatureValues values)
            {
                values = null;

                return false;
            }

            #endregion
        }

        sealed class EmptyI2CAccess : INvidiaGpuI2CAccess
        {
            #region Public

            public bool TryReadByte(GPUPciAddress pciAddress, byte route, byte deviceAddress, byte registerAddress, out byte value)
            {
                value = 0;

                return false;
            }

            #endregion
        }

        sealed class EmptyNvidiaMemoryAccess : INvidiaGpuMemoryTemperatureAccess
        {
            #region Public

            public NvidiaGpuTemperatureReadResult ReadMemoryTemperatures(GPUPciAddress pciAddress, out NvidiaGpuMemoryTemperatureValues values)
            {
                values = null;

                return NvidiaGpuTemperatureReadResult.Unavailable;
            }

            #endregion
        }

        sealed class EmptyThermalAccess : INvidiaGpuThermalRegisterAccess
        {
            #region Public

            public NvidiaGpuTemperatureReadResult ReadThermalRegisters(GPUPciAddress pciAddress, out NvidiaGpuThermalRegisterValues values)
            {
                values = default;

                return NvidiaGpuTemperatureReadResult.Unavailable;
            }

            #endregion
        }

        #endregion
    }
}
