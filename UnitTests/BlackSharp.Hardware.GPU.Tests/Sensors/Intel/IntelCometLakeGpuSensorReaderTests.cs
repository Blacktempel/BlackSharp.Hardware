// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.GPU.Models;
using BlackSharp.Hardware.GPU.Sensors.Intel;

namespace BlackSharp.Hardware.GPU.Tests.Sensors.Intel
{
    /// <summary>
    /// Verifies Comet Lake graphics telemetry with scripted register values and timestamps.
    /// </summary>
    [TestClass]
    public sealed class IntelCometLakeGpuSensorReaderTests
    {
        #region Public

        /// <summary>
        /// Verifies clock, temperature, and VID decoding from a Comet Lake register sample.
        /// A second sample supplies the deltas used for power and engine utilization.
        /// </summary>
        [TestMethod]
        public void ReadDecodesRegisterValuesAndCounterDeltas()
        {
            // Arrange
            var access = new ScriptedAccess();
            var reader = IntelCometLakeGpuSensorReader.Create(CreateIdentity(0x8086, new GPUPciAddress(0, 0, 2, 0)), access);

            Assert.IsNotNull(reader);

            access.Timestamp = 1;

            access.Mchbar[new MchbarRegister(0x5848, 8)] = 4_000_000_000;
            access.Mchbar[new MchbarRegister(0x5858, 8)] = 1_000_000;
            access.Mchbar[new MchbarRegister(0x5918, 4)] = 22;
            access.Mchbar[new MchbarRegister(0x5948, 4)] = 21u << 17 | 27u << 8 | 106u;
            access.Mchbar[new MchbarRegister(0x5980, 4)] = 39;

            access.Msr[0x606] = 16u << 8;
            access.Msr[0x641] = uint.MaxValue - 65_535;

            // Act
            var first = reader.Read(0);

            access.Timestamp = 2;

            access.Mchbar[new MchbarRegister(0x5848, 8)] += 6_000_000;
            access.Mchbar[new MchbarRegister(0x5858, 8)] += 6_000_000;

            access.Msr[0x641] = 65_536;

            var second = reader.Read(0);

            // Assert
            Assert.AreEqual(350.0, second.CoreClock.GetValueOrDefault(), 0.001);
            Assert.AreEqual(1_466.666, second.MemoryClock.GetValueOrDefault(), 0.001);
            Assert.AreEqual(39.0, second.CoreTemperature);
            Assert.AreEqual(0.775, second.CoreVID.GetValueOrDefault(), 0.000001);

            Assert.IsNull(second.CoreVoltage);

            Assert.IsNull(first.CorePower);
            Assert.IsNull(first.GTLoad);
            Assert.IsNull(first.MediaLoad);

            Assert.AreEqual(2.0, second.CorePower);
            Assert.AreEqual(25.0, second.GTLoad);
            Assert.AreEqual(25.0, second.MediaLoad);
        }

        /// <summary>
        /// Verifies live unslice clock samples and a zero clock when both ratios are zero.
        /// </summary>
        [TestMethod]
        public void ReadUpdatesUnsliceClockWhenSlicesAreOff()
        {
            // Arrange
            var access = new ScriptedAccess();
            var reader = IntelCometLakeGpuSensorReader.Create(CreateIdentity(0x8086, new GPUPciAddress(0, 0, 2, 0)), access);

            access.Mchbar[new MchbarRegister(0x5948, 4)] = 18u << 8;

            // Act
            var first = reader.Read(0);

            access.Mchbar[new MchbarRegister(0x5948, 4)] = 54u << 8;

            var second = reader.Read(0);

            access.Mchbar[new MchbarRegister(0x5948, 4)] = 0;

            var idle = reader.Read(0);

            // Assert
            Assert.AreEqual(300.0, first.CoreClock .GetValueOrDefault(), 0.001);
            Assert.AreEqual(900.0, second.CoreClock.GetValueOrDefault(), 0.001);
            Assert.AreEqual(0.0  , idle.CoreClock  );
        }

        /// <summary>
        /// Verifies counter reads reestablish their baselines after failures and register resets.
        /// </summary>
        [TestMethod]
        public void MissingAndResetCountersRequireAnotherSample()
        {
            // Arrange
            var access = new ScriptedAccess();
            var reader = IntelCometLakeGpuSensorReader.Create(CreateIdentity(0x8086, new GPUPciAddress(0, 0, 2, 0)), access);

            Assert.IsNotNull(reader);

            access.Timestamp = 1;

            access.Mchbar[new MchbarRegister(0x5848, 8)] = 400;
            access.Mchbar[new MchbarRegister(0x5858, 8)] = 300;
            access.Mchbar[new MchbarRegister(0x5948, 4)] = 0;
            access.Mchbar[new MchbarRegister(0x5980, 4)] = 0xFF;

            access.Msr[0x606] = 16u << 8;
            access.Msr[0x641] = 1;

            reader.Read(0);

            // Act
            access.Timestamp = 2;

            access.Mchbar[new MchbarRegister(0x5848, 8)] = 200;
            access.Mchbar.Remove(new MchbarRegister(0x5858, 8));

            access.Msr.Remove(0x641);

            var failed = reader.Read(0);

            access.Timestamp = 3;

            access.Mchbar[new MchbarRegister(0x5848, 8)] = 200;
            access.Mchbar[new MchbarRegister(0x5858, 8)] = 300;

            access.Msr[0x641] = 1;

            var baseline = reader.Read(0);

            // Assert
            Assert.AreEqual(0.0, failed.CoreClock);
            Assert.AreEqual(0.0, failed.CoreVID);

            Assert.IsNull(failed.CoreTemperature);
            Assert.IsNull(failed.GTLoad);
            Assert.IsNull(failed.MediaLoad);
            Assert.IsNull(failed.CorePower);

            Assert.AreEqual(0.0, baseline.GTLoad);

            Assert.IsNull(baseline.MediaLoad);
            Assert.IsNull(baseline.CorePower);
        }

        /// <summary>
        /// Verifies that the processor is checked only for the Intel integrated PCI adapter.
        /// </summary>
        [TestMethod]
        public void CreateChecksIntegratedAdapterAndProcessor()
        {
            // Arrange
            var integrated = new GPUPciAddress(0, 0, 2, 0);
            var access = new ScriptedAccess { ProcessorSupported = false };

            // Act
            var missingAddress = IntelCometLakeGpuSensorReader.Create(CreateIdentity(0x8086, null), access);
            var otherVendor    = IntelCometLakeGpuSensorReader.Create(CreateIdentity(0x10DE, integrated), access);
            var discrete       = IntelCometLakeGpuSensorReader.Create(CreateIdentity(0x8086, new GPUPciAddress(0, 1, 0, 0)), access);
            var otherCPU       = IntelCometLakeGpuSensorReader.Create(CreateIdentity(0x8086, integrated), access);

            // Assert
            Assert.IsNull(missingAddress);
            Assert.IsNull(otherVendor);
            Assert.IsNull(discrete);
            Assert.IsNull(otherCPU);

            Assert.AreEqual(1, access.ProcessorChecks);
        }

        /// <summary>
        /// Verifies that a merge retains distinct core load, GT utilization, measured voltage, and VID readings.
        /// </summary>
        [TestMethod]
        public void FillMissingPreservesDistinctTelemetry()
        {
            // Arrange
            var primary = new GPULiveSensorSnapshot { CoreLoad = 38.0, CoreVoltage = 0.8 };

            var integrated = new GPULiveSensorSnapshot
            {
                GTLoad    = 25.0,
                CoreVID   = 0.775,
                MediaLoad = 0.0,
            };

            // Act
            primary.FillMissingFrom(integrated);

            // Assert
            Assert.AreEqual(38.0 , primary.CoreLoad);
            Assert.AreEqual(25.0 , primary.GTLoad);
            Assert.AreEqual(0.8  , primary.CoreVoltage);
            Assert.AreEqual(0.775, primary.CoreVID);
            Assert.AreEqual(0.0  , primary.MediaLoad);
        }

        #endregion

        #region Private

        /// <summary>
        /// Creates an adapter identity with the supplied vendor and PCI address.
        /// </summary>
        /// <param name="vendorID">The PCI vendor identifier.</param>
        /// <param name="address">The adapter's PCI address, or null when unknown.</param>
        /// <returns>An adapter identity used by the sensor reader.</returns>
        private static GPUDeviceIdentity CreateIdentity(ushort vendorID, GPUPciAddress address)
        {
            return new GPUDeviceIdentity(0, vendorID, 0x9BC5, null, null, null, address, null,
                null, null, null, null, null, null, null, null, null);
        }

        #endregion

        #region Nested Types

        /// <summary>
        /// Identifies a fixture memory-controller register.
        /// </summary>
        private readonly record struct MchbarRegister
        {
            #region Constructor

            /// <summary>
            /// Creates a value that identifies a fixture memory-controller register.
            /// </summary>
            /// <param name="offset">The register offset.</param>
            /// <param name="width">The access width in bytes.</param>
            public MchbarRegister(uint offset, byte width)
            {
                Offset = offset;
                Width  = width;
            }

            #endregion

            #region Properties

            /// <summary>
            /// Gets the register offset.
            /// </summary>
            public uint Offset { get; }

            /// <summary>
            /// Gets the access width in bytes.
            /// </summary>
            public byte Width { get; }

            #endregion
        }

        /// <summary>
        /// Supplies configurable register values and timestamps to the reader.
        /// </summary>
        private sealed class ScriptedAccess : IIntelCometLakeGpuAccess
        {
            #region Properties

            /// <summary>
            /// Gets the MCHBAR values indexed by byte offset and read width.
            /// </summary>
            public Dictionary<MchbarRegister, ulong> Mchbar { get; } = new();

            /// <summary>
            /// Gets the model-specific register values indexed by register number.
            /// </summary>
            public Dictionary<uint, ulong> Msr { get; } = new();

            /// <summary>
            /// Gets the number of processor probes.
            /// </summary>
            public int ProcessorChecks { get; private set; }

            /// <summary>
            /// Gets or sets whether the fake represents a supported processor.
            /// </summary>
            public bool ProcessorSupported { get; set; } = true;

            /// <summary>
            /// Gets or sets the sampling timestamp in seconds.
            /// </summary>
            public double Timestamp { get; set; }

            #endregion

            #region Public

            /// <inheritdoc/>
            public bool IsCometLake()
            {
                ProcessorChecks++;

                return ProcessorSupported;
            }

            /// <inheritdoc/>
            public bool TryReadMCHBAR(uint offset, byte width, out ulong value)
            {
                return Mchbar.TryGetValue(new MchbarRegister(offset, width), out value);
            }

            /// <inheritdoc/>
            public bool TryReadMSR(uint register, out ulong value)
            {
                return Msr.TryGetValue(register, out value);
            }

            /// <inheritdoc/>
            public double GetTimestampSeconds()
            {
                return Timestamp;
            }

            #endregion
        }

        #endregion
    }
}
