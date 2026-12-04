// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.GPU.Sensors.AMD;
using BlackSharp.Hardware.GPU.Sensors.Nvidia;

namespace BlackSharp.Hardware.GPU.Tests.Sensors
{
    /// <summary>
    /// Verifies the behavior of GPU memory temperature reader.
    /// </summary>
    [TestClass]
    public sealed class GpuMemoryTemperatureReaderTests
    {
        #region Public

        /// <summary>
        /// Verifies that NVIDIA topology decodes front and back memory positions.
        /// </summary>
        [TestMethod]
        public void NvidiaTopologyDecodesFrontAndBackMemoryPositions()
        {
            // Act
            NvidiaGpuMemoryTemperatureReader.GetSensorPosition(0, 47, out int group, out int chip, out bool backSide);

            // Assert
            Assert.AreEqual(23, group);
            Assert.AreEqual(1 , chip );

            Assert.IsFalse(backSide);

            NvidiaGpuMemoryTemperatureReader.GetSensorPosition(0x00400000, 47, out group, out chip, out backSide);

            Assert.AreEqual(11, group);
            Assert.AreEqual(1 , chip );

            Assert.IsTrue(backSide);
        }

        /// <summary>
        /// Verifies that AMD memory positions follow family specific channel order.
        /// </summary>
        [TestMethod]
        public void AmdMemoryPositionsFollowFamilySpecificChannelOrder()
        {
            // Act and assert
            Assert.AreEqual("GPU Memory A0/1 Temperature", AmdGpuMemoryTemperatureReader.GetSensorName(7,  0).Text);
            Assert.AreEqual("GPU Memory A2/3 Temperature", AmdGpuMemoryTemperatureReader.GetSensorName(7,  1).Text);
            Assert.AreEqual("GPU Memory L2/3 Temperature", AmdGpuMemoryTemperatureReader.GetSensorName(7, 23).Text);
            Assert.AreEqual("GPU Memory C0/1 Temperature", AmdGpuMemoryTemperatureReader.GetSensorName(8,  0).Text);
            Assert.AreEqual("GPU Memory A0/1 Temperature", AmdGpuMemoryTemperatureReader.GetSensorName(8,  6).Text);
            Assert.AreEqual("GPU Memory Temperature 3"   , AmdGpuMemoryTemperatureReader.GetSensorName(6,  3).Text);
        }

        /// <summary>
        /// Verifies that AMD memory temperature decoder rejects missing and invalid values.
        /// </summary>
        [TestMethod]
        public void AmdMemoryTemperatureDecoderRejectsMissingAndInvalidValues()
        {
            // Arrange
            uint validRaw = BitConverter.ToUInt32(BitConverter.GetBytes(73.5f), 0);

            // Act
            uint invalidRaw = BitConverter.ToUInt32(BitConverter.GetBytes(300.0f), 0);

            // Assert
            Assert.AreEqual(73.5, AmdGpuMemoryTemperatureReader.DecodeTemperature(validRaw).GetValueOrDefault(), 0.0001);

            Assert.IsFalse(AmdGpuMemoryTemperatureReader.DecodeTemperature(0).HasValue);
            Assert.IsFalse(AmdGpuMemoryTemperatureReader.DecodeTemperature(invalidRaw).HasValue);
        }

        #endregion
    }
}
