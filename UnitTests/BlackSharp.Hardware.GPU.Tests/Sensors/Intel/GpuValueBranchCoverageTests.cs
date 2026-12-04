// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.GPU.Interop.Intel.Enums;
using BlackSharp.Hardware.GPU.Interop.Intel.Structures;
using BlackSharp.Hardware.GPU.Models;
using BlackSharp.Hardware.GPU.Sensors.Intel;

namespace BlackSharp.Hardware.GPU.Tests.Sensors.Intel
{
    /// <summary>
    /// Verifies tagged Intel values, counter rejection, and sparse snapshot merges.
    /// </summary>
    [TestClass]
    public sealed class GpuValueBranchCoverageTests
    {
        #region Public

        /// <summary>
        /// Verifies every Intel Control tagged-union discriminator.
        /// </summary>
        [TestMethod]
        public void IntelControlDecoderReadsEveryNativeDataType()
        {
            // Act and assert
            Assert.AreEqual(-1.0, Decode(IntelControlDataType.Int8, new IntelControlTelemetryValue { Int8 = -1 })      );
            Assert.AreEqual(2.0 , Decode(IntelControlDataType.UInt8, new IntelControlTelemetryValue { UInt8 = 2 })     );
            Assert.AreEqual(-3.0, Decode(IntelControlDataType.Int16, new IntelControlTelemetryValue { Int16 = -3 })    );
            Assert.AreEqual(4.0 , Decode(IntelControlDataType.UInt16, new IntelControlTelemetryValue { UInt16 = 4 })   );
            Assert.AreEqual(-5.0, Decode(IntelControlDataType.Int32, new IntelControlTelemetryValue { Int32 = -5 })    );
            Assert.AreEqual(6.0 , Decode(IntelControlDataType.UInt32, new IntelControlTelemetryValue { UInt32 = 6 })   );
            Assert.AreEqual(-7.0, Decode(IntelControlDataType.Int64, new IntelControlTelemetryValue { Int64 = -7 })    );
            Assert.AreEqual(8.0 , Decode(IntelControlDataType.UInt64, new IntelControlTelemetryValue { UInt64 = 8 })   );
            Assert.AreEqual(9.5 , Decode(IntelControlDataType.Float, new IntelControlTelemetryValue { Float = 9.5F })  );
            Assert.AreEqual(10.5, Decode(IntelControlDataType.Double, new IntelControlTelemetryValue { Double = 10.5 }));

            Assert.IsTrue(double.IsNaN(Decode(IntelControlDataType.Unknown, new IntelControlTelemetryValue())));
        }

        /// <summary>
        /// Verifies invalid, reset, and normal Intel counter deltas.
        /// </summary>
        [TestMethod]
        public void IntelCounterDecodersRejectInvalidDeltas()
        {
            // Act and assert
            Assert.IsNull(IntelGPUSensorReader.ReadCounterPower(null, 1, 2, 3));
            Assert.IsNull(IntelGPUSensorReader.ReadCounterPower(1, null, 2, 3));
            Assert.IsNull(IntelGPUSensorReader.ReadCounterPower(1, 3, 2, 3));
            Assert.IsNull(IntelGPUSensorReader.ReadCounterPower(3, 1, 2, 3));

            Assert.AreEqual(2.0, IntelGPUSensorReader.ReadCounterPower(1, 1, 5, 3));

            Assert.IsNull(IntelGPUSensorReader.ReadCounterUsage(null, 1, 2, 3));
            Assert.IsNull(IntelGPUSensorReader.ReadCounterUsage(1, null, 2, 3));
            Assert.IsNull(IntelGPUSensorReader.ReadCounterUsage(1, 3, 2, 3));
            Assert.IsNull(IntelGPUSensorReader.ReadCounterUsage(3, 1, 2, 3));

            Assert.AreEqual(50.0, IntelGPUSensorReader.ReadCounterUsage(1, 1, 2, 3));

            Assert.IsNull(IntelGpuSystemManagementSensorReader.CalculateCounterRatio(1, 2, 3, 2));
            Assert.IsNull(IntelGpuSystemManagementSensorReader.CalculateCounterRatio(3, 1, 2, 3));

            Assert.AreEqual(2.0, IntelGpuSystemManagementSensorReader.CalculateCounterRatio(1, 1, 5, 3));

            Assert.IsNull(IntelGpuSystemManagementSensorReader.CalculateMemoryBandwidthMBPerSecond(1, 2, 3, 2));
            Assert.IsNull(IntelGpuSystemManagementSensorReader.CalculateMemoryBandwidthMBPerSecond(3, 1, 2, 3));

            Assert.IsTrue(IntelGpuSystemManagementSensorReader.CalculateMemoryBandwidthMBPerSecond(1, 1, 5, 1_000_001) > 0);
        }

        /// <summary>
        /// Verifies sparse snapshot updates and merge edge cases.
        /// </summary>
        [TestMethod]
        public void SnapshotHandlesSparseAndDuplicateValues()
        {
            // Arrange
            var snapshot = new GPULiveSensorSnapshot();

            // Act and assert
            Assert.ThrowsExactly<ArgumentException>(() => snapshot.SetMemoryTemperatureSensor(" ", "Memory", 60));

            snapshot.SetMemoryTemperatureSensor("memory/a0", "A0", 65);
            snapshot.SetMemoryTemperatureSensor("memory/a0", "GPU Memory A0 Temperature", null);
            snapshot.SetMemoryTemperatureSensor("memory/a0", null, 67);
            snapshot.SetPowerConnectorPin(0, null, 2, null);
            snapshot.SetPowerConnectorPin(0, 12, null, 24);
            snapshot.FanRpm = 1000;
            snapshot.NormalizeFanSlots();

            Assert.AreEqual(67.0                       , snapshot.MemoryTemperatureSensors[0].Temperature);
            Assert.AreEqual("GPU Memory A0 Temperature", snapshot.MemoryTemperatureSensors[0].Name.Text  );
            Assert.AreEqual(1000.0                     , snapshot.Fans[0].Rpm                            );

            var other = new GPULiveSensorSnapshot { DeviceName = "A" };

            other.Fans.Add(null);
            other.HotSpotTemperatureSensors.Add(null);
            other.MemoryTemperatureSensors.Add(null);
            other.PowerConnectorPinVoltages.Add(null);
            other.PowerConnectorPinCurrents.Add(3);
            other.PowerConnectorPinPowers.Add(null);
            other.SetMemoryTemperatureSensor("memory/a0", "A0", 99);

            snapshot.FillMissingFrom(other);

            Assert.AreEqual(2.0 , snapshot.PowerConnectorPinCurrents[0]           );
            Assert.AreEqual(67.0, snapshot.MemoryTemperatureSensors[0].Temperature);
        }

        #endregion

        #region Private

        private static double Decode(IntelControlDataType type, IntelControlTelemetryValue value)
        {
            return IntelGPUSensorReader.GetTelemetryRawValue(new IntelControlTelemetryItem { Type = type, Value = value });
        }

        #endregion
    }
}
