// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Cooler.Protocols.Nzxt;
using BlackSharp.Hardware.Cooler.Provider;
using BlackSharp.Hardware.Cooler.Tests.TestInfrastructure;

namespace BlackSharp.Hardware.Cooler.Tests.Protocols.Nzxt
{
    /// <summary>
    /// Verifies the behavior of NZXT cooler helper.
    /// </summary>
    [TestClass]
    public sealed class NZXTCoolerHelperTests
    {
        #region Public

        /// <summary>
        /// Verifies that kraken V 3 create target preserves prefix and fills duty array.
        /// </summary>
        [TestMethod]
        public void CreateTarget_PreservesPrefixAndFillsDutyArray()
        {
            // Act
            var target = NZXTKrakenV3Device.CreateTarget(
                new byte[] { 0x72, 0x02, 0x01, 0x01 },
                40);

            // Assert
            Assert.AreEqual(64, target.Length);
            CollectionAssert.AreEqual(
                new byte[] { 0x72, 0x02, 0x01, 0x01 },
                target.Take(4).ToArray());

            Assert.IsTrue(target.Skip(4).All(value => value == 40));
        }

        /// <summary>
        /// Verifies that kraken V 3 fill target array ignores null target.
        /// </summary>
        [TestMethod]
        public void FillTargetArray_NullTarget()
        {
            // Act and assert
            NZXTKrakenV3Device.FillTargetArray(null, 55);
        }

        /// <summary>
        /// Verifies that kraken V 3 get model name provides null fallback.
        /// </summary>
        [TestMethod]
        public void GetModelName_NullFallback()
        {
            // Act and assert
            Assert.AreEqual("NZXT Kraken", NZXTKrakenV3Device.GetModelName(null));
        }

        /// <summary>
        /// Verifies that kraken V 2 is supported rejects null device.
        /// </summary>
        [TestMethod]
        public void IsSupported_NullDevice()
        {
            // Act and assert
            Assert.IsFalse(NZXTKrakenV2Device.IsSupported(null));
        }

        /// <summary>
        /// Verifies Kraken V2 topology, telemetry and automatic control.
        /// </summary>
        [TestMethod]
        public void KrakenV2_AppliesTelemetryAndAutomaticControl()
        {
            // Arrange
            using var device = new NZXTKrakenV2Device(
                HIDDeviceTestFactory.Create("kraken-v2", 0x1E71, 0x170E),
                new CoolerHardwareProviderOptions { EnableFanControlWrites = true });
            var data = new byte[64];

            data[1] = 25;
            data[2] = 5;
            data[3] = 0x04;
            data[4] = 0xB0;
            data[5] = 0x07;
            data[6] = 0xD0;

            device.InitializeSensorModel();

            // Act
            device.UpdateTelemetry(data);

            // Assert
            Assert.IsTrue(device.Sensors.All(sensor => sensor.Value.HasValue));
            Assert.IsTrue(device.FanControls.All(device.TrySetAutomaticFanControl));
            Assert.IsFalse(device.TrySetManualFanDutyPercent(device.FanControls[0], 50));
        }

        /// <summary>
        /// Verifies Kraken V3 products across both fan-control channel configurations.
        /// </summary>
        [TestMethod]
        public void KrakenV3_AppliesProductSpecificTopologyAndTelemetry()
        {
            // Arrange
            var productIDs = new[] { 0x2007, 0x3008 };

            // Act and assert
            foreach (var productID in productIDs)
            {
                using var device = new NZXTKrakenV3Device(
                    HIDDeviceTestFactory.Create("kraken-v3", 0x1E71, productID),
                    new CoolerHardwareProviderOptions { EnableFanControlWrites = true });
                var data = new byte[64];

                data[15] = 26;
                data[16] = 5;
                data[17] = 0xD0;
                data[18] = 0x07;
                data[23] = 0xB0;
                data[24] = 0x04;

                device.InitializeSensorModel();
                device.UpdateTelemetry(data);

                Assert.IsTrue(device.Sensors.All(sensor => sensor.Value.HasValue));
                Assert.AreEqual(productID == 0x3008 ? 2 : 1, device.FanControls.Count);
                Assert.IsFalse(device.TrySetManualFanDutyPercent(device.FanControls[0], 50));
            }
        }

        /// <summary>
        /// Verifies all GRID fan reports, noise telemetry and cached duty values.
        /// </summary>
        [TestMethod]
        public void GridV3_AppliesEveryFanReport()
        {
            // Arrange
            var connection = new ScriptedCoolerHIDConnection(21, 65);
            connection.Enqueue(null);

            using var device = new NZXTGridV3Device(
                HIDDeviceTestFactory.Create("grid-v3", 0x1E71, 0x1711),
                new CoolerHardwareProviderOptions { EnableFanControlWrites = true },
                connection);

            device.InitializeSensorModel();

            // Act
            for (int channel = 0; channel < 6; ++channel)
            {
                var data = new byte[21];

                data[1]  = 35;
                data[3]  = 0x04;
                data[4]  = (byte)(0xB0 + channel);
                data[7]  = 12;
                data[8]  = 25;
                data[9]  = 1;
                data[10] = 50;
                data[15] = (byte)(channel << 4);

                device.UpdateFanData(data);
            }

            device.UpdateDutySensors();
            device.UpdateFanData(new byte[] { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0xF0 });

            // Assert
            Assert.IsTrue(device.Sensors.All(sensor => sensor.Value.HasValue));
            Assert.IsTrue(device.FanControls.All(control => control.CurrentDutyPercent == 40));
            Assert.IsFalse(device.TrySetManualFanDutyPercent(device.FanControls[0], 50));
        }

        #endregion
    }
}
