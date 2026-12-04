// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Cooler.Protocols.Razer;
using BlackSharp.Hardware.Cooler.Provider;
using BlackSharp.Hardware.Cooler.Tests.TestInfrastructure;
using DeviceStatus = BlackSharp.Hardware.Cooler.Protocols.Razer.RazerPWMFanControllerDevice.DeviceStatus;
using Packet = BlackSharp.Hardware.Cooler.Protocols.Razer.RazerPWMFanControllerDevice.Packet;

namespace BlackSharp.Hardware.Cooler.Tests.Protocols.Razer
{
    /// <summary>
    /// Verifies Razer controller state application through simulated HID reports.
    /// </summary>
    [TestClass]
    public sealed class RazerProtocolStateTests
    {
        #region Public

        /// <summary>
        /// Verifies all fan channels, duty state and channel validation.
        /// </summary>
        [TestMethod]
        public void UpdateChannel_AppliesFanAndDutyState()
        {
            // Arrange
            using var device = CreateDevice(new ScriptedCoolerHIDConnection(91, 91));

            device.InitializeSensorModel();

            // Act
            // Give each fan model distinct speed and duty readings.
            for (int channel = 0; channel < device.FanControls.Count; ++channel)
            {
                device.UpdateChannel(channel, 1000 + channel * 100, 40 + channel);
            }

            // Assert
            Assert.IsTrue(device.Sensors.All(sensor => sensor.Value.HasValue));
            Assert.IsTrue(device.FanControls.All(control => control.CurrentMode == FanControlMode.ManualDuty));

            device.UpdateChannel(0, null, null);

            Assert.IsFalse(device.TrySetManualFanDutyPercent(null, 50));
            Assert.IsFalse(device.TrySetManualFanDutyPercentCore(device.FanControls[0], 50, null));
            Assert.IsFalse(device.TrySetManualFanDutyPercentCore(device.FanControls[0], 50, (_, _) => false));

            Assert.IsTrue(device.TrySetManualFanDutyPercentCore(device.FanControls[0], 150, (_, duty) => duty == 100));

            Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => device.UpdateChannel(-1, 0, 0));
            Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => device.UpdateChannel(8, 0, 0));
        }

        /// <summary>
        /// Verifies firmware polling, valid RPM decoding and rejection of a channel with a corrupt checksum.
        /// </summary>
        [TestMethod]
        public void FeatureReadsKeepValidChannelsWhenAnAdjacentReportIsCorrupt()
        {
            // Arrange
            var connection = new ScriptedCoolerHIDConnection(91, 91);

            connection.Enqueue(
                CreateResponse(2, 0, 0x87, DeviceStatus.Busy),
                CreateResponse(2, 0, 0x87, DeviceStatus.Success, 1, 2, 3));

            var corruptResponse = CreateResponse(4, 0x0D, 0x81, DeviceStatus.Success, 1, 5, 0, 0, 0x04, 0xB0);
            corruptResponse[89] ^= 1;

            connection.Enqueue(corruptResponse);
            connection.Enqueue(CreateResponse(6, 0x0D, 0x81, DeviceStatus.Success, 1, 6, 0, 0, 0x05, 0xDC));

            // Report the remaining channels as missing. Keep the valid channel response.
            for (int channel = 2; channel < 8; ++channel)
            {
                connection.Enqueue(CreateResponse((byte)(4 + channel * 2), 0x0D, 0x81, DeviceStatus.Error));
            }

            using var device = CreateDevice(connection);

            // Act
            var initialized = device.Initialize();
            var fans = device.Sensors.Where(sensor => sensor.SensorType == SensorType.Fan).ToArray();

            // Assert
            Assert.IsTrue(initialized);
            Assert.AreEqual("1.02.03", device.FirmwareVersion);

            Assert.HasCount(8, fans);
            Assert.IsNull(fans[0].Value);

            Assert.AreEqual(1500D, fans[1].Value);
            Assert.AreEqual(1, fans.Count(sensor => sensor.Value.HasValue));

            Assert.HasCount(9, connection.Writes);
            Assert.AreEqual(0, connection.RemainingSessions);

            var secondChannelRequest = connection.Writes[2];
            CollectionAssert.AreEqual(
                new byte[] { 0x06, 0x00, 0x00, 0x00, 0x06, 0x0D, 0x81, 0x01, 0x06 },
                secondChannelRequest.Skip(2).Take(9).ToArray());
        }

        /// <summary>
        /// Verifies that a rejected mode request suppresses the duty report. Valid requests publish clamped duty.
        /// </summary>
        [TestMethod]
        public void ManualDutyRequiresBothModeAndDutyResponses()
        {
            // Arrange
            var connection = new ScriptedCoolerHIDConnection(91, 91);
            connection.Enqueue(CreateResponse(2, 0x0D, 0x02, DeviceStatus.Invalid));
            connection.Enqueue(CreateResponse(4, 0x0D, 0x02, DeviceStatus.Success));

            var corruptDuty = CreateResponse(6, 0x0D, 0x0D, DeviceStatus.Success);
            corruptDuty[89] ^= 1;
            connection.Enqueue(corruptDuty);

            connection.Enqueue(CreateResponse(8, 0x0D, 0x02, DeviceStatus.Success));
            connection.Enqueue(CreateResponse(10, 0x0D, 0x0D, DeviceStatus.Success));

            using var device = CreateDevice(connection);
            device.InitializeSensorModel();
            var control = device.FanControls[3];

            // Act
            var rejectedMode = device.TrySetManualFanDutyPercent(control, 50);
            var modeWrites   = connection.Writes.Count;
            var rejectedDuty = device.TrySetManualFanDutyPercent(control, 50);
            var previousMode = control.CurrentMode;
            var previousDuty = control.CurrentDutyPercent;
            var applied      = device.TrySetManualFanDutyPercent(control, 150);

            // Assert
            Assert.IsFalse(rejectedMode);
            Assert.AreEqual(1, modeWrites);

            Assert.IsFalse(rejectedDuty);
            Assert.AreEqual(FanControlMode.Unknown, previousMode);

            Assert.IsNull(previousDuty);
            Assert.IsTrue(applied);

            Assert.AreEqual(FanControlMode.ManualDuty, control.CurrentMode);
            Assert.AreEqual(100D, control.CurrentDutyPercent);

            Assert.IsFalse(control.CanSetAutomaticMode);
            Assert.HasCount(5, connection.Writes);
            Assert.AreEqual(0, connection.RemainingSessions);

            CollectionAssert.AreEqual(
                new byte[] { 0x03, 0x0D, 0x02, 0x01, 0x08, 0x04 },
                connection.Writes[3].Skip(6).Take(6).ToArray());

            CollectionAssert.AreEqual(
                new byte[] { 0x03, 0x0D, 0x0D, 0x01, 0x08, 100 },
                connection.Writes[4].Skip(6).Take(6).ToArray());

            Assert.AreEqual((byte)0x6E, connection.Writes[4][89]);
        }

        /// <summary>
        /// Verifies that failure to open a report stream clears stale readings and prevents control requests.
        /// </summary>
        [TestMethod]
        public void UnavailableFeatureStreamClearsTelemetryAndRejectsManualRequests()
        {
            // Arrange
            var connection = new ScriptedCoolerHIDConnection(91, 91);

            // Fail the firmware query, all eight RPM queries, then the manual mode command.
            for (int attempt = 0; attempt < 10; ++attempt)
            {
                connection.Enqueue(null);
            }

            using var device = CreateDevice(connection);
            device.InitializeSensorModel();
            device.UpdateChannel(0, 1000, 50);

            // Act
            var initialized = device.Initialize();
            var refreshed   = device.Refresh();
            var applied     = device.TrySetManualFanDutyPercent(device.FanControls[0], 75);

            // Assert
            Assert.IsFalse(initialized);
            Assert.IsFalse(refreshed);
            Assert.IsFalse(applied);
            Assert.IsTrue(device.Sensors.All(sensor => sensor.Value == null));

            Assert.IsEmpty(connection.Writes);
            Assert.AreEqual(0, connection.RemainingSessions);
        }

        #endregion

        #region Private

        /// <summary>
        /// Creates a PWM fan controller whose feature requests use the scripted connection.
        /// </summary>
        /// <param name="connection">The simulated feature report connection.</param>
        /// <returns>A PWM fan controller with writes enabled.</returns>
        private static RazerPWMFanControllerDevice CreateDevice(ScriptedCoolerHIDConnection connection)
        {
            return new RazerPWMFanControllerDevice(
                HIDDeviceTestFactory.Create("razer", 0x1532, 0x0F3C, 91, 91),
                new CoolerHardwareProviderOptions { EnableFanControlWrites = true },
                connection);
        }

        /// <summary>
        /// Encodes a synthetic Razer response with a configurable status and payload.
        /// </summary>
        /// <param name="sequence">The corresponding request sequence.</param>
        /// <param name="commandClass">The command class identifier.</param>
        /// <param name="command">The reply's command identifier.</param>
        /// <param name="status">The device status for the command.</param>
        /// <param name="payload">The bytes returned by the command.</param>
        /// <returns>The complete feature report.</returns>
        private static byte[] CreateResponse(byte sequence, byte commandClass, byte command, DeviceStatus status, params byte[] payload)
        {
            var packet = new Packet(sequence, commandClass, command, (byte)payload.Length) { Status = status };
            payload.CopyTo(packet.Data, 0);

            return packet.ToBuffer();
        }

        #endregion
    }
}
