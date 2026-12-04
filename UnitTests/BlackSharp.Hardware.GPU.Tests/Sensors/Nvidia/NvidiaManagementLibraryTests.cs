// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.GPU.Models;
using BlackSharp.Hardware.GPU.Models.Nvidia;
using BlackSharp.Hardware.GPU.Interop.Nvidia.Structures;
using BlackSharp.Hardware.GPU.Sensors;
using BlackSharp.Hardware.GPU.Sensors.Nvidia;
using System.Runtime.InteropServices;

using PlatformOperatingSystem = BlackSharp.Core.Platform.OperatingSystem;

namespace BlackSharp.Hardware.GPU.Tests.Sensors.Nvidia
{
    /// <summary>
    /// Verifies the behavior of NVIDIA management library.
    /// </summary>
    [TestClass]
    public sealed class NvidiaManagementLibraryTests
    {
        #region Public

        /// <summary>
        /// Keeps the optional NVML fan-RPM packet compatible with its version-one native layout.
        /// </summary>
        [TestMethod]
        public void FanSpeedInfoMatchesNativeVersionOneLayout()
        {
            // Act
            int size = Marshal.SizeOf(typeof(NvidiaManagementLibraryFanSpeedInfo));

            // Assert
            Assert.AreEqual(12, size);
            Assert.AreEqual(NvidiaManagementLibraryFanSpeedInfo.Version1, (uint)(size | (1 << 24)));
        }

        /// <summary>
        /// Verifies that loader uses platform specific library names.
        /// </summary>
        [TestMethod]
        public void LoaderUsesPlatformSpecificLibraryNames()
        {
            // Arrange
            var expectedLinuxCandidates = new[]
            {
                "libnvidia-ml.so.1",
                "libnvidia-ml.so",
            };

            // Act
            var linuxCandidates       = NvidiaManagementLibraryLoader.GetLibraryCandidates(OSPlatform.Linux).ToArray();
            var windowsCandidates     = NvidiaManagementLibraryLoader.GetLibraryCandidates(OSPlatform.Windows);
            var unsupportedCandidates = NvidiaManagementLibraryLoader.GetLibraryCandidates(OSPlatform.Create("TEST"));

            // Assert
            CollectionAssert.AreEqual(expectedLinuxCandidates, linuxCandidates);

            if (PlatformOperatingSystem.IsWindows())
            {
                Assert.AreEqual(1, windowsCandidates.Count);
                Assert.AreEqual(
                    Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "nvml.dll"),
                    windowsCandidates[0]);

                Assert.IsTrue(windowsCandidates.All(Path.IsPathRooted));
            }
            else
            {
                Assert.AreEqual(0, windowsCandidates.Count);
            }

            Assert.AreEqual(0, unsupportedCandidates.Count);
        }

        /// <summary>
        /// Verifies that Linux NVIDIA reader selection uses nvml then hwmon fallback.
        /// </summary>
        [TestMethod]
        public void LinuxNvidiaReaderSelectionUsesNvmlThenHwmonFallback()
        {
            // Arrange
            var identity = CreateIdentity(0x10DE, 0x2684);
            var platform = new TestGPUPlatformReaderFactory();

            // Act
            var readers = GPUSensorReaderFactory.CreateReaders(identity, null, null, OSPlatform.Linux, platform);

            // Assert
            Assert.AreEqual(2, readers.Count);

            CollectionAssert.AreEqual(
                new[] { GPUPlatformReaderKind.NvidiaManagement, GPUPlatformReaderKind.Hwmon },
                readers.OfType<TestGPUPlatformReaderFactory.Reader>().Select(reader => reader.Kind).ToArray());
        }

        /// <summary>
        /// Verifies that Linux AMD and Intel reader selection uses hwmon.
        /// </summary>
        [TestMethod]
        public void LinuxAmdAndIntelReaderSelectionUsesHwmon()
        {
            // Arrange
            var platform = new TestGPUPlatformReaderFactory();

            // Act
            var amdReaders   = GPUSensorReaderFactory.CreateReaders(CreateIdentity(0x1002, 0x744C), null, null, OSPlatform.Linux, platform);
            var intelReaders = GPUSensorReaderFactory.CreateReaders(CreateIdentity(0x8086, 0x56A0), null, null, OSPlatform.Linux, platform);

            // Assert
            Assert.AreEqual(1, amdReaders.Count);
            Assert.AreEqual(GPUPlatformReaderKind.Hwmon, ((TestGPUPlatformReaderFactory.Reader)amdReaders[0]).Kind);
            Assert.AreEqual(1, intelReaders.Count);
            Assert.AreEqual(GPUPlatformReaderKind.Hwmon, ((TestGPUPlatformReaderFactory.Reader)intelReaders[0]).Kind);
        }

        /// <summary>
        /// Verifies that Linux NVIDIA reader selection includes raw native fallbacks.
        /// </summary>
        [TestMethod]
        public void LinuxNvidiaReaderSelectionIncludesRawNativeFallbacks()
        {
            // Arrange
            var identity = CreateIdentity(0x10DE, 0x2684);
            var platform = new TestGPUPlatformReaderFactory();

            // Act
            var readers = GPUSensorReaderFactory.CreateReaders(
                identity,
                new EmptyThermalRegisterAccess(),
                new EmptyI2CAccess(),
                OSPlatform.Linux,
                platform);

            // Assert
            Assert.AreEqual(4, readers.Count);

            Assert.AreEqual(GPUPlatformReaderKind.Nvidia, ((TestGPUPlatformReaderFactory.Reader)readers[0]).Kind);

            Assert.IsInstanceOfType(readers[1], typeof(NvidiaGpuThermalRegisterReader));

            Assert.AreEqual(GPUPlatformReaderKind.NvidiaManagement, ((TestGPUPlatformReaderFactory.Reader)readers[2]).Kind);
            Assert.AreEqual(GPUPlatformReaderKind.Hwmon, ((TestGPUPlatformReaderFactory.Reader)readers[3]).Kind);
        }

        #endregion

        #region Private

        /// <summary>
        /// Verifies that create identity.
        /// </summary>
        /// <param name="vendorID">The vendor identifier.</param>
        /// <param name="deviceID">The device identifier.</param>
        /// <returns>A new identity instance.</returns>
        private static GPUDeviceIdentity CreateIdentity(ushort vendorID, ushort deviceID)
        {
            return new GPUDeviceIdentity(
                0,
                vendorID,
                deviceID,
                null,
                null,
                null,
                new GPUPciAddress(0, 1, 0, 0),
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
        /// Provides the empty I2C access implementation used by the hardware monitoring system.
        /// </summary>
        sealed class EmptyI2CAccess : INvidiaGpuI2CAccess
        {
            #region Public

            /// <inheritdoc/>
            public bool TryReadByte(
                GPUPciAddress pciAddress,
                byte route,
                byte deviceAddress,
                byte registerAddress,
                out byte value)
            {
                value = 0;

                return false;
            }

            #endregion
        }

        /// <summary>
        /// Provides the empty thermal register access implementation used by the hardware monitoring system.
        /// </summary>
        sealed class EmptyThermalRegisterAccess :
            INvidiaGpuThermalRegisterAccess
        {
            #region Public

            /// <inheritdoc/>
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
