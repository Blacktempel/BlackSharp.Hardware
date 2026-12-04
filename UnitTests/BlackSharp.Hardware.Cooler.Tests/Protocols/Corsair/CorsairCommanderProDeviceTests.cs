// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Cooler.Protocols.Corsair;
using BlackSharp.Hardware.Cooler.Provider;
using BlackSharp.Hardware.Cooler.Tests.TestInfrastructure;

namespace BlackSharp.Hardware.Cooler.Tests.Protocols.Corsair
{
    /// <summary>
    /// Verifies Commander Pro discovery and sparse-channel telemetry through simulated HID reports.
    /// </summary>
    [TestClass]
    public sealed class CorsairCommanderProDeviceTests
    {
        #region Public

        /// <summary>
        /// Verifies that discovery polls only connected probes and fans. A bad reply clears the reading for that channel alone.
        /// </summary>
        [TestMethod]
        public void DiscoverySkipsAbsentSlotsAndRefreshRecoversIndividualReadings()
        {
            // Arrange
            var connection = new ScriptedCoolerHIDConnection(17, 65);
            var presentTemperatures = new byte[17];
            var presentFans = new byte[17];

            presentTemperatures[4] = 1;
            presentFans[5] = 1;

            connection.Enqueue(presentTemperatures);
            connection.Enqueue(presentFans);
            connection.Enqueue(CreateResponse(3210));
            connection.Enqueue(CreateResponse(1100));
            connection.Enqueue(CreateResponse(12010));
            connection.Enqueue(CreateResponse(5020));
            connection.Enqueue(CreateResponse(3300));

            connection.Enqueue(new byte[4]);
            connection.Enqueue(CreateResponse(ushort.MaxValue));
            connection.Enqueue(null);
            connection.Enqueue(CreateResponse(5040));
            connection.Enqueue(CreateResponse(3305));

            var descriptor = HIDDeviceTestFactory.Create("fixture-commander", 0x1B1C, 0x0C10, 17, 65);
            using var device = new CorsairCommanderProDevice(descriptor, new CoolerHardwareProviderOptions(), connection);

            // Act
            var initialized = device.Initialize();
            var temperature = device.Sensors.Single(sensor => sensor.SensorType == SensorType.Temperature);
            var fan = device.Sensors.Single(sensor => sensor.SensorType == SensorType.Fan);

            var firstTemperature = temperature.Value;
            var firstRPM = fan.Value;
            var refreshed = device.Refresh();

            // Assert
            Assert.IsTrue(initialized);

            Assert.AreEqual(32.1D, firstTemperature);
            Assert.AreEqual(1100D, firstRPM);

            Assert.IsTrue(refreshed);

            Assert.IsNull(temperature.Value);
            Assert.IsNull(fan.Value);
            Assert.IsNull(device.Sensors.Single(sensor => sensor.ID.EndsWith("/Voltage/12V", StringComparison.Ordinal)).Value);

            Assert.AreEqual(5.04D, device.Sensors.Single(sensor => sensor.ID.EndsWith("/Voltage/5V", StringComparison.Ordinal)).Value);
            Assert.HasCount(1, device.FanControls);

            CollectionAssert.AreEqual(
                new byte[] { 0x10, 0x20, 0x11, 0x21, 0x12, 0x12, 0x12, 0x11, 0x21, 0x12, 0x12 },
                connection.Writes.Select(report => report[1]).ToArray());

            CollectionAssert.AreEqual(
                new byte[] { 0, 0, 2, 3, 0, 1, 2, 2, 3, 1, 2 }, connection.Writes.Select(report => report[2]).ToArray());

            Assert.AreEqual(0, connection.RemainingSessions);
        }

        /// <summary>
        /// Verifies that an outage clears the channel readings and that they return when the transport recovers.
        /// </summary>
        [TestMethod]
        public void RefreshRecoversAfterAllChannelReadsFail()
        {
            // Arrange
            var connection = new ScriptedCoolerHIDConnection(17, 65);

            var temperatures = new byte[17];
            temperatures[2] = 1;

            connection.Enqueue(temperatures);
            connection.Enqueue(new byte[17]);
            connection.Enqueue(CreateResponse(3000));
            connection.Enqueue(CreateResponse(12000));
            connection.Enqueue(CreateResponse(5000));
            connection.Enqueue(CreateResponse(3300));

            connection.EnqueueReadFailure(new IOException("The probe read failed."));
            connection.EnqueueReadFailure(new TimeoutException("The controller did not reply."));
            connection.EnqueueReadFailure(new UnauthorizedAccessException("The controller became unavailable."));
            connection.EnqueueReadFailure(new ObjectDisposedException("Controller"));

            connection.Enqueue(CreateResponse(3100));
            connection.Enqueue(CreateResponse(12000));
            connection.Enqueue(CreateResponse(5000));
            connection.Enqueue(CreateResponse(3300));

            var descriptor = HIDDeviceTestFactory.Create("fixture-commander", 0x1B1C, 0x0C10, 17, 65);
            using var device = new CorsairCommanderProDevice(descriptor, new CoolerHardwareProviderOptions(), connection);

            Assert.IsTrue(device.Initialize());

            // Act
            var failed        = device.Refresh();
            var valuesCleared = device.Sensors.All(sensor => sensor.Value == null);
            var recovered     = device.Refresh();

            // Assert
            Assert.IsFalse(failed);
            Assert.IsTrue(valuesCleared);
            Assert.IsTrue(recovered);

            Assert.AreEqual(31D, device.Sensors.Single(sensor => sensor.SensorType == SensorType.Temperature).Value);

            Assert.IsTrue(device.Sensors.All(sensor => sensor.Value.HasValue));

            Assert.AreEqual(0, connection.RemainingSessions);
        }

        #endregion

        #region Private

        /// <summary>
        /// Creates a successful command reply with one big-endian reading.
        /// </summary>
        /// <param name="reading">The two-byte measured value.</param>
        /// <returns>The simulated command response.</returns>
        private static byte[] CreateResponse(ushort reading)
        {
            var response = new byte[17];
            response[2] = (byte)(reading >> 8);
            response[3] = (byte)reading;

            return response;
        }

        #endregion
    }
}
