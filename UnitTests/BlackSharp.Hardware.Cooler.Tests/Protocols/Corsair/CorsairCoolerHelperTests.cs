// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Extensions;
using BlackSharp.Hardware.Cooler.Protocols.Corsair;

namespace BlackSharp.Hardware.Cooler.Tests.Protocols.Corsair
{
    /// <summary>
    /// Verifies the behavior of Corsair cooler helper.
    /// </summary>
    [TestClass]
    public sealed class CorsairCoolerHelperTests
    {
        #region Public

        /// <summary>
        /// Verifies that commander core block validation matches known block header.
        /// </summary>
        [TestMethod]
        public void CommanderCoreBlockValidationMatchesKnownBlockHeader()
        {
            // Act and assert
            Assert.IsFalse(CorsairCommanderCoreDevice.IsBlockValid(null, 6));
            Assert.IsFalse(CorsairCommanderCoreDevice.IsBlockValid(new byte[] { 0, 1, 2, 3, 6 }, 6));
            Assert.IsFalse(CorsairCommanderCoreDevice.IsBlockValid(new byte[] { 0, 0, 0, 0, 7, 0 }, 6));
            Assert.IsFalse(CorsairCommanderCoreDevice.IsBlockValid(new byte[] { 0, 0, 0, 0, 6, 1 }, 6));

            Assert.IsTrue(CorsairCommanderCoreDevice.IsBlockValid(new byte[] { 0, 0, 0, 0, 6, 0 }, 6));
        }

        /// <summary>
        /// Verifies that platinum read temperature rejects sentinel and unreasonable values.
        /// </summary>
        [TestMethod]
        public void ReadTemperature_RejectsInvalidValues()
        {
            // Arrange
            var status = new byte[16];

            // Act
            status.WriteUInt16LittleEndian(2, (ushort)(25.5 * 256));

            // Assert
            Assert.AreEqual(25.5, CorsairPlatinumDevice.ReadTemperature(status, 2).GetValueOrDefault(), 0.0001);

            status.WriteUInt16LittleEndian(2, ushort.MaxValue);

            Assert.IsFalse(CorsairPlatinumDevice.ReadTemperature(status, 2).HasValue);

            status.WriteUInt16LittleEndian(2, (ushort)(130 * 256));

            Assert.IsFalse(CorsairPlatinumDevice.ReadTemperature(status, 2).HasValue);
        }

        /// <summary>
        /// Verifies that platinum crc 8 matches known SMBus polynomial vector.
        /// </summary>
        [TestMethod]
        public void PlatinumCrc8MatchesKnownSmbusPolynomialVector()
        {
            // Arrange
            byte[] data = { 0x00, 0x3F, 0x08, 0xFF, 0x55 };

            // Act
            var crc = CorsairPlatinumDevice.CalculateCrc8(data, 1, 4);

            // Assert
            Assert.AreEqual((byte)0x51, crc);
        }

        /// <summary>
        /// Verifies that commander pro voltage IDs map Corsair channels.
        /// </summary>
        [TestMethod]
        public void CommanderProVoltageIdsMapCorsairChannels()
        {
            // Act and assert
            Assert.AreEqual("Voltage/12V", CorsairCommanderProDevice.GetVoltageID(0) );
            Assert.AreEqual("Voltage/5V" , CorsairCommanderProDevice.GetVoltageID(1) );
            Assert.AreEqual("Voltage/3V3", CorsairCommanderProDevice.GetVoltageID(2) );
            Assert.AreEqual("Voltage/3V3", CorsairCommanderProDevice.GetVoltageID(99));
        }

        #endregion
    }
}
