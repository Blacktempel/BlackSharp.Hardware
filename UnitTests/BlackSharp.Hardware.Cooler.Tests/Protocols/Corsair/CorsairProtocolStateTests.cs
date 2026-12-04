// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Extensions;
using BlackSharp.Hardware.Cooler.Protocols.Corsair;
using BlackSharp.Hardware.Cooler.Provider;
using BlackSharp.Hardware.Cooler.Tests.TestInfrastructure;

namespace BlackSharp.Hardware.Cooler.Tests.Protocols.Corsair
{
    /// <summary>
    /// Verifies Corsair protocol state application through simulated HID reports.
    /// </summary>
    [TestClass]
    public sealed class CorsairProtocolStateTests
    {
        #region Public

        /// <summary>
        /// Verifies that both Commander Core channel layouts report readings only from valid status blocks.
        /// </summary>
        [TestMethod]
        public void CommanderCore_InitializesAndUpdatesEveryChannelLayout()
        {
            // Arrange
            var options = new CoolerHardwareProviderOptions();
            var identities = new[] { 0x0C1C, 0x0C2A };

            // Act and assert
            foreach (var productID in identities)
            {
                using var device = new CorsairCommanderCoreDevice(
                    HIDDeviceTestFactory.Create("commander-core", 0x1B1C, productID),
                    options);
                var modes        = CreateBlock(9, 32);
                var fans         = CreateBlock(6, 32);
                var temperatures = CreateBlock(16, 32);

                for (int index = 0; index < 7; ++index)
                {
                    modes[7 + index] = 7;
                    fans.WriteUInt16LittleEndian(7 + index * 2, (ushort)(1000 + index * 100));
                }

                temperatures.WriteUInt16LittleEndian(8 , 2550);
                temperatures.WriteUInt16LittleEndian(11, 2650);

                device.InitializeSensorModel(modes, fans, temperatures);

                Assert.AreEqual(productID == 0x0C1C, device.HasPumpChannel);
                Assert.IsTrue(device.Sensors.All(sensor => sensor.Value.HasValue));

                modes[4] = 0;
                fans[4] = 0;
                temperatures[4] = 0;

                device.Update(modes, fans, temperatures);

                Assert.IsTrue(device.Sensors.All(sensor => !sensor.Value.HasValue));
                Assert.IsFalse(device.Initialize());
                Assert.IsFalse(device.Refresh());
            }
        }

        /// <summary>
        /// Verifies Commander Pro presence, telemetry, sentinel and failed-read handling.
        /// </summary>
        [TestMethod]
        public void CommanderPro_InitializesAndUpdatesTelemetry()
        {
            // Arrange
            using var device = new CorsairCommanderProDevice(
                HIDDeviceTestFactory.Create("commander-pro", 0x1B1C, 0x0C10),
                new CoolerHardwareProviderOptions());

            var response = new byte[17];

            device.InitializeSensorModel(
                Enumerable.Repeat(true, 4).ToArray(),
                Enumerable.Repeat(true, 6).ToArray());

            // Act
            for (int index = 0; index < 4; ++index)
            {
                response.WriteUInt16BigEndian(2, (ushort)(2500 + index * 100));
                device.UpdateTemperature(index, response);
            }

            for (int index = 0; index < 6; ++index)
            {
                response.WriteUInt16BigEndian(2, (ushort)(1000 + index * 100));
                device.UpdateFan(index, response);
            }

            for (int index = 0; index < 3; ++index)
            {
                response.WriteUInt16BigEndian(2, (ushort)(3300 + index * 1000));
                device.UpdateVoltage(index, response);
            }

            // Assert
            Assert.IsTrue(device.Sensors.All(sensor => sensor.Value.HasValue));

            response.WriteUInt16BigEndian(2, ushort.MaxValue);

            device.UpdateFan(0, response);
            device.UpdateTemperature(0, null);
            device.UpdateVoltage(0, null);

            Assert.IsTrue(device.Sensors.Count(sensor => !sensor.Value.HasValue) >= 3);
            Assert.IsFalse(device.Refresh());
            Assert.ThrowsExactly<ArgumentException>(() => device.InitializeSensorModel(null, new bool[6]));
            Assert.ThrowsExactly<ArgumentException>(() => device.InitializeSensorModel(new bool[4], null));
        }

        #endregion

        #region Private

        /// <summary>
        /// Creates a valid Commander Core status block.
        /// </summary>
        /// <param name="type">The block type.</param>
        /// <param name="length">The block length.</param>
        /// <returns>The created block.</returns>
        private static byte[] CreateBlock(byte type, int length)
        {
            var block = new byte[length];

            block[4] = type;
            block[5] = 0;

            return block;
        }

        #endregion
    }
}
