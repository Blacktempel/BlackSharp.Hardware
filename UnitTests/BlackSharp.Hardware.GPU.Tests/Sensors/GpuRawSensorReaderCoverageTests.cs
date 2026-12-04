// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.GPU.Models;
using BlackSharp.Hardware.GPU.Models.Nvidia;
using BlackSharp.Hardware.GPU.Sensors.AMD;
using BlackSharp.Hardware.GPU.Sensors.Nvidia;

namespace BlackSharp.Hardware.GPU.Tests.Sensors
{
    /// <summary>
    /// Verifies raw AMD/NVIDIA temperature readers with their value containers.
    /// </summary>
    [TestClass]
    public sealed class GpuRawSensorReaderCoverageTests
    {
        #region Public

        /// <summary>
        /// Verifies valid AMD memory temperatures plus rejection of invalid indices.
        /// Checks failed access plus null reader arguments.
        /// </summary>
        [TestMethod]
        public void AmdReaderPublishesValidMemorySensors()
        {
            // Arrange
            uint valid = BitConverter.ToUInt32(BitConverter.GetBytes(71.5f), 0);
            var values = new AmdGpuMemoryTemperatureValues(2, 7, 3, new[] { valid, 0U, valid });
            var access = new AmdAccess { Values = values };
            var reader = new AmdGpuMemoryTemperatureReader(CreateIdentity(0x1002), access);

            // Act
            var snapshot = reader.Read(0);

            // Assert
            Assert.HasCount(2, snapshot.MemoryTemperatureSensors);

            Assert.AreEqual(2U   , values.TableVersion             );
            Assert.AreEqual(7U   , values.Family                   );
            Assert.AreEqual(3    , values.SensorCount              );
            Assert.AreEqual(valid, values.GetTemperatureRawValue(0));

            Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => values.GetTemperatureRawValue(-1));
            Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => values.GetTemperatureRawValue(3));

            // Arrange
            access.Available = false;

            // Act and assert
            Assert.IsFalse(reader.Read(0).HasAnyValue);

            Assert.ThrowsExactly<ArgumentNullException>(() => new AmdGpuMemoryTemperatureReader(null, access));
            Assert.ThrowsExactly<ArgumentNullException>(() => new AmdGpuMemoryTemperatureReader(CreateIdentity(0x1002), null));
        }

        /// <summary>
        /// Verifies front/back memory temperatures with invalid samples excluded.
        /// Checks failed access, invalid indices and null reader arguments.
        /// </summary>
        [TestMethod]
        public void NvidiaReaderPublishesValidFrontAndBackMemorySensors()
        {
            // Arrange
            var values = new NvidiaGpuMemoryTemperatureValues(0x00400000, 4, new[] { 65, 66, -500, 400 });
            var access = new NvidiaMemoryAccess { Values = values };
            var reader = new NvidiaGpuMemoryTemperatureReader(CreateIdentity(0x10DE), access);

            // Act
            var snapshot = reader.Read(0);

            // Assert
            Assert.HasCount(2, snapshot.MemoryTemperatureSensors);

            Assert.AreEqual(66.0, snapshot.MemoryTemperature);

            Assert.AreEqual(0x00400000U, values.Topology         );
            Assert.AreEqual(4          , values.SensorCount      );
            Assert.AreEqual(65         , values.GetTemperature(0));

            Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => values.GetTemperature(-1));
            Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => values.GetTemperature(4));

            // Arrange
            access.Available = false;

            // Act and assert
            Assert.IsFalse(reader.Read(0).HasAnyValue);

            Assert.ThrowsExactly<ArgumentNullException>(() => new NvidiaGpuMemoryTemperatureReader(null, access));
            Assert.ThrowsExactly<ArgumentNullException>(() => new NvidiaGpuMemoryTemperatureReader(CreateIdentity(0x10DE), null));
        }

        /// <summary>
        /// Verifies thermal-register decoding plus hot-spot publication.
        /// Checks failed access, invalid indices and null reader arguments.
        /// </summary>
        [TestMethod]
        public void NvidiaThermalReaderPublishesValidHotSpotSensors()
        {
            // Arrange
            var values = new NvidiaGpuThermalRegisterValues(0x40004680, 0U, 0x40005000, 0x40005100, 0x40005200, 0x40005300, 0x40005400);
            var access = new NvidiaThermalAccess { Values = values };
            var reader = new NvidiaGpuThermalRegisterReader(CreateIdentity(0x10DE), access);

            // Act
            var snapshot = reader.Read(0);

            // Assert
            Assert.AreEqual(6   , values.HotSpotRawValueCount                                         );
            Assert.AreEqual(70.5, NvidiaGpuThermalRegisterReader.DecodeRegisterTemperature(0x40004680));

            Assert.IsNull(NvidiaGpuThermalRegisterReader.DecodeRegisterTemperature(0x00004680));

            Assert.AreEqual(0U, values.GetHotSpotRawValue(-1));
            Assert.AreEqual(0U, values.GetHotSpotRawValue(6) );

            Assert.IsNotEmpty(snapshot.HotSpotTemperatureSensors);

            // Arrange
            access.Available = false;

            // Act and assert
            Assert.IsFalse(reader.Read(0).HasAnyValue);

            Assert.ThrowsExactly<ArgumentNullException>(() => new NvidiaGpuThermalRegisterReader(null, access));
            Assert.ThrowsExactly<ArgumentNullException>(() => new NvidiaGpuThermalRegisterReader(CreateIdentity(0x10DE), null));
        }

        #endregion

        #region Private

        /// <summary>
        /// Creates a GPU identity with the supplied vendor ID.
        /// </summary>
        /// <param name="vendorID">The PCI vendor identifier.</param>
        /// <returns>A GPU identity with a fixed PCI address.</returns>
        private static GPUDeviceIdentity CreateIdentity(ushort vendorID)
        {
            return new GPUDeviceIdentity(
                0,
                vendorID,
                1,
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
        /// Supplies configurable AMD memory-temperature values with a configurable read result.
        /// </summary>
        sealed class AmdAccess : IAmdGpuMemoryTemperatureAccess
        {
            #region Properties

            /// <summary>
            /// Gets or sets the return value of the simulated read.
            /// </summary>
            public bool Available { get; set; } = true;

            /// <summary>
            /// Gets or sets the values assigned to the read's output parameter.
            /// </summary>
            public AmdGpuMemoryTemperatureValues Values { get; set; }

            #endregion

            #region Public

            /// <summary>
            /// Assigns the configured AMD values to the output parameter.
            /// </summary>
            /// <param name="pciAddress">The requested PCI address, which this fake ignores.</param>
            /// <param name="values">Receives <see cref="Values"/>, including null.</param>
            /// <returns>The current value of <see cref="Available"/>.</returns>
            public bool TryReadMemoryTemperatures(GPUPciAddress pciAddress, out AmdGpuMemoryTemperatureValues values)
            {
                values = Values;

                return Available;
            }

            #endregion
        }

        /// <summary>
        /// Supplies configurable NVIDIA memory temperatures with a configurable read result.
        /// </summary>
        sealed class NvidiaMemoryAccess : INvidiaGpuMemoryTemperatureAccess
        {
            #region Properties

            /// <summary>
            /// Gets or sets the return value of the simulated read.
            /// </summary>
            public bool Available { get; set; } = true;

            /// <summary>
            /// Gets or sets the values assigned to the read's output parameter.
            /// </summary>
            public NvidiaGpuMemoryTemperatureValues Values { get; set; }

            #endregion

            #region Public

            /// <summary>
            /// Assigns the configured NVIDIA memory values to the output parameter.
            /// </summary>
            /// <param name="pciAddress">The requested PCI address, which this fake ignores.</param>
            /// <param name="values">Receives <see cref="Values"/>, including null.</param>
            /// <returns>The current value of <see cref="Available"/>.</returns>
            public NvidiaGpuTemperatureReadResult ReadMemoryTemperatures(GPUPciAddress pciAddress, out NvidiaGpuMemoryTemperatureValues values)
            {
                values = Values;

                return Available ? NvidiaGpuTemperatureReadResult.Success : NvidiaGpuTemperatureReadResult.Unavailable;
            }

            #endregion
        }

        /// <summary>
        /// Supplies configurable NVIDIA thermal-register values with a configurable read result.
        /// </summary>
        sealed class NvidiaThermalAccess : INvidiaGpuThermalRegisterAccess
        {
            #region Properties

            /// <summary>
            /// Gets or sets the return value of the simulated read.
            /// </summary>
            public bool Available { get; set; } = true;

            /// <summary>
            /// Gets or sets the values assigned to the read's output parameter.
            /// </summary>
            public NvidiaGpuThermalRegisterValues Values { get; set; }

            #endregion

            #region Public

            /// <summary>
            /// Assigns the configured NVIDIA thermal-register values to the output parameter.
            /// </summary>
            /// <param name="pciAddress">The requested PCI address, which this fake ignores.</param>
            /// <param name="values">Receives <see cref="Values"/>, including null.</param>
            /// <returns>The current value of <see cref="Available"/>.</returns>
            public NvidiaGpuTemperatureReadResult ReadThermalRegisters(GPUPciAddress pciAddress, out NvidiaGpuThermalRegisterValues values)
            {
                values = Values;

                return Available ? NvidiaGpuTemperatureReadResult.Success : NvidiaGpuTemperatureReadResult.Unavailable;
            }

            #endregion
        }

        #endregion
    }
}
