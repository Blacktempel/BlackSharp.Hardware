// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Cooler.Devices;
using BlackSharp.Hardware.Cooler.Protocols.MSI;
using BlackSharp.Hardware.Cooler.Provider;
using BlackSharp.Hardware.Cooler.Tests.TestInfrastructure;

namespace BlackSharp.Hardware.Cooler.Tests.Protocols.MSI
{
    /// <summary>
    /// Verifies MSI CoreLiquid status decoding and profile-specific topology.
    /// </summary>
    [TestClass]
    public sealed class MSICoreLiquidDeviceTests
    {
        #region Public

        /// <summary>
        /// Verifies both MSI topology variants and all decoded status fields.
        /// </summary>
        [TestMethod]
        public void ApplyStatus_UpdatesEveryProfileTopology()
        {
            // Arrange
            var productIDs = new[] { 0x6A04, 0x6A05 };

            // Verify the sensor model exposed by each MSI controller product ID.
            foreach (var productID in productIDs)
            {
                // Arrange
                var connection = new ScriptedCoolerHIDConnection();

                Assert.IsTrue(MSICoreLiquidDevice.TryCreate(
                    HIDDeviceTestFactory.Create("msi", 0x0DB0, productID),
                    new CoolerHardwareProviderOptions { EnableFanControlWrites = true },
                    out var device,
                    connection));

                using (device)
                {
                    var status        = CreateStatusResponse();
                    var configuration = CreateConfigurationResponse();

                    device.InitializeSensorModel();

                    // Act and assert
                    Assert.IsTrue(device.ApplyStatus(status, configuration));
                    Assert.IsTrue(device.Sensors.All(sensor => sensor.Value.HasValue));
                    Assert.IsTrue(device.FanControls.All(control => control.CurrentDutyPercent.HasValue));

                    Assert.AreEqual(40D, device.FanControls[0].CurrentDutyPercent);

                    if (productID == 0x6A05)
                    {
                        Assert.AreEqual(FanControlMode.Unknown, device.FanControls[0].CurrentMode);
                        Assert.AreEqual(43D, device.FanControls[1].CurrentDutyPercent);
                        Assert.AreEqual(44D, device.FanControls[2].CurrentDutyPercent);
                    }

                    Assert.IsTrue(device.ApplyStatus(status, null));

                    Assert.AreEqual(40D, device.FanControls[0].CurrentDutyPercent);

                    Assert.IsFalse(device.ApplyStatus(null, configuration));
                    Assert.IsFalse(device.ApplyStatus(new byte[64], configuration));

                    connection.Enqueue(null);
                    Assert.IsFalse(device.Refresh());

                    // Verify how each exposed channel handles unavailable transport and control transactions.
                    foreach (var control in device.FanControls)
                    {
                        connection.Enqueue(null);
                        connection.Enqueue(null);

                        Assert.IsFalse(device.TrySetAutomaticFanControl(control));
                        Assert.IsFalse(device.TrySetFanControlMode(control, FanControlMode.Automatic));
                        Assert.IsFalse(device.TrySetFanControlMode(control, FanControlMode.ManualDuty));
                        Assert.IsFalse(device.TrySetManualFanDutyPercent(control, 50));
                        Assert.IsFalse(device.TrySetAutomaticFanControlCore(control, null));
                        Assert.IsFalse(device.TrySetAutomaticFanControlCore(control, _ => null));

                        Assert.IsTrue(device.TrySetAutomaticFanControlCore(control, _ => 44));

                        Assert.IsFalse(device.TrySetManualFanDutyPercentCore(control, 50, null));
                        Assert.IsFalse(device.TrySetManualFanDutyPercentCore(control, 50, (_, _) => false));

                        Assert.IsTrue(device.TrySetManualFanDutyPercentCore(control, 150, (_, value) => value == 100));
                    }

                    Assert.AreEqual(0, connection.RemainingSessions);
                }
            }
        }

        /// <summary>
        /// Verifies MSI device-identity rejection.
        /// </summary>
        [TestMethod]
        public void TryCreate_RejectsMissingAndUnsupportedDevices()
        {
            // Act and assert
            Assert.IsFalse(MSICoreLiquidDevice.TryCreate(null, new CoolerHardwareProviderOptions(), out _));
            Assert.IsFalse(MSICoreLiquidDevice.TryCreate(
                HIDDeviceTestFactory.Create("unsupported-msi", 0x0DB0, 0xFFFF),
                new CoolerHardwareProviderOptions(),
                out _));
        }

        /// <summary>
        /// Verifies that MSI commands retain their protocol length even when HID metadata advertises larger reports.
        /// </summary>
        [TestMethod]
        public void TryWriteCommandCore_UsesFixedMSIReportLength()
        {
            // Arrange
            var command = new byte[64];
            command[0] = 0xD0;
            command[1] = 0x40;
            byte[] written = null;

            // Act
            var succeeded = MSICoreLiquidDevice.TryWriteCommandCore(report => written = report, command);

            // Assert
            Assert.IsTrue(succeeded);

            Assert.IsNotNull(written);

            Assert.AreEqual(64, written.Length);
            Assert.AreEqual(0xD0, written[0]);
            Assert.AreEqual(0x40, written[1]);
        }

        /// <summary>
        /// Verifies that firmware must confirm a manual duty curve or the previous configuration is restored.
        /// </summary>
        /// <param name="firmwareAcceptedCurve">Whether the simulated device returns the requested duty curve.</param>
        [TestMethod]
        [DataRow(true)]
        [DataRow(false)]
        public void ManualDutyIsPublishedOnlyAfterFirmwareReadback(bool firmwareAcceptedCurve)
        {
            // Arrange
            const int channelOffset         = 2;
            const int adjacentChannelOffset = 10;
            const int recordLength          = 8;

            var connection    = new ScriptedCoolerHIDConnection();
            var originalDuty  = CreateConfigurationResponse();
            var originalTemps = CreateConfigurationResponse();

            originalDuty[channelOffset + 1]  = 45;
            originalTemps[1]                = 0x33;
            originalTemps[channelOffset + 1] = 33;

            var customMode    = (byte[])originalDuty.Clone();
            var readBackDuty  = (byte[])originalDuty.Clone();
            var readBackTemps = (byte[])originalTemps.Clone();

            customMode[channelOffset]   = 3;
            readBackDuty[channelOffset] = 3;

            new byte[] { 0, 0, 100, 100 }.CopyTo(readBackDuty, channelOffset + 1);
            new byte[] { 0, 90, 91, 95 }.CopyTo(readBackTemps, channelOffset + 1);

            if (!firmwareAcceptedCurve)
            {
                readBackDuty[channelOffset + 1] = 44;
            }

            var latestDuty  = (byte[])readBackDuty.Clone();
            var latestTemps = (byte[])readBackTemps.Clone();

            latestDuty[adjacentChannelOffset + 1]  = 52;
            latestTemps[adjacentChannelOffset + 1] = 39;

            connection.Enqueue(originalDuty, CreateStatusResponse());
            connection.Enqueue(originalDuty);

            QueueConfiguration(connection, originalDuty, originalTemps);
            QueueConfiguration(connection, originalDuty, originalTemps);

            connection.Enqueue();
            QueueConfiguration(connection, customMode, originalTemps);

            connection.Enqueue();
            connection.Enqueue();

            QueueConfiguration(connection, readBackDuty, readBackTemps);
            QueueConfiguration(connection, latestDuty, latestTemps);

            connection.Enqueue();
            connection.Enqueue();

            Assert.IsTrue(MSICoreLiquidDevice.TryCreate(
                HIDDeviceTestFactory.Create("simulated-msi", 0x0DB0, 0x6A05),
                new CoolerHardwareProviderOptions { EnableFanControlWrites = true },
                out var device,
                connection));

            using (device)
            {
                Assert.IsTrue(device.Initialize());
                Assert.IsTrue(device.Refresh());

                var control = device.FanControls[0];
                var state   = (ICoolerDeviceFanControlState)device;

                Assert.IsTrue(state.TryCaptureFanControlState(control));

                // Act
                var changed      = device.TrySetManualFanDutyPercent(control, 0);
                var reportedDuty = control.CurrentDutyPercent;
                var restored     = state.TryRestoreFanControlState();

                // Assert
                Assert.AreEqual(firmwareAcceptedCurve, changed);
                Assert.AreEqual(firmwareAcceptedCurve ? 0D : 40D, reportedDuty);

                Assert.IsTrue(restored);

                Assert.AreEqual(0, connection.RemainingSessions);

                var dutyWrites        = connection.Writes.Where(report => report[1] == 0x40).ToArray();
                var temperatureWrites = connection.Writes.Where(report => report[1] == 0x41).ToArray();

                Assert.HasCount(3, dutyWrites);
                Assert.HasCount(2, temperatureWrites);
                Assert.AreEqual((byte)3, dutyWrites[0][channelOffset]);

                CollectionAssert.AreEqual(new byte[] { 0, 0, 100, 100 }, dutyWrites[1].Skip(channelOffset + 1).Take(4).ToArray());
                CollectionAssert.AreEqual(new byte[] { 0, 90, 91, 95 }, temperatureWrites[0].Skip(channelOffset + 1).Take(4).ToArray());

                CollectionAssert.AreEqual(
                    originalDuty.Skip(channelOffset).Take(recordLength).ToArray(),
                    dutyWrites[2].Skip(channelOffset).Take(recordLength).ToArray());

                CollectionAssert.AreEqual(
                    originalTemps.Skip(channelOffset).Take(recordLength).ToArray(),
                    temperatureWrites[1].Skip(channelOffset).Take(recordLength).ToArray());

                Assert.AreEqual((byte)52, dutyWrites[2][adjacentChannelOffset + 1]);
                Assert.AreEqual((byte)39, temperatureWrites[1][adjacentChannelOffset + 1]);
            }
        }

        /// <summary>
        /// Verifies that switching to automatic mode requires firmware confirmation. The live duty is read separately from the fan curve.
        /// </summary>
        /// <param name="accepted">Whether the firmware read-back confirms automatic mode.</param>
        [TestMethod]
        [DataRow(true)]
        [DataRow(false)]
        public void AutomaticModeKeepsLiveDutyAndRollsBackWhenTheFirmwareIgnoresIt(bool accepted)
        {
            // Arrange
            const int channelOffset = 2;
            var connection = new ScriptedCoolerHIDConnection();
            var original = CreateConfigurationResponse();
            var temperatures = CreateConfigurationResponse();

            original[channelOffset] = 3;
            temperatures[1] = 0x33;

            var readBack = (byte[])original.Clone();
            readBack[channelOffset] = accepted ? (byte)1 : (byte)3;

            connection.Enqueue(CreateStatusResponse());
            connection.Enqueue(original);

            QueueConfiguration(connection, original, temperatures);
            QueueConfiguration(connection, original, temperatures);

            connection.Enqueue();
            connection.Enqueue(readBack);

            QueueConfiguration(connection, readBack, temperatures);
            connection.Enqueue();
            connection.Enqueue();

            Assert.IsTrue(MSICoreLiquidDevice.TryCreate(
                HIDDeviceTestFactory.Create("fixture-msi", 0x0DB0, 0x6A05),
                new CoolerHardwareProviderOptions { EnableFanControlWrites = true }, out var device, connection));

            using (device)
            {
                Assert.IsTrue(device.Initialize());
                Assert.IsTrue(device.Refresh());

                var control = device.FanControls[0];
                var state = (ICoolerDeviceFanControlState)device;

                Assert.IsTrue(state.TryCaptureFanControlState(control));
                var previousMode = control.CurrentMode;

                // Act
                var changed = device.TrySetFanControlMode(control, FanControlMode.Automatic);
                var resultingMode = control.CurrentMode;
                var duty          = control.CurrentDutyPercent;
                var restored = state.TryRestoreFanControlState();

                // Assert
                Assert.AreEqual(accepted, changed);
                Assert.AreEqual(accepted ? FanControlMode.Automatic : previousMode, resultingMode);
                Assert.AreEqual(40D, duty);

                Assert.IsTrue(restored);
                Assert.AreEqual(0, connection.RemainingSessions);

                var writes = connection.Writes.Where(report => report[1] == 0x40).ToArray();
                Assert.HasCount(2, writes);

                Assert.AreEqual((byte)1, writes[0][channelOffset]);
                Assert.AreEqual((byte)3, writes[1][channelOffset]);
            }
        }

        #endregion

        #region Private

        /// <summary>
        /// Queues both replies returned when the device reads a fan configuration.
        /// </summary>
        /// <param name="connection">The simulated HID connection.</param>
        /// <param name="duty">The fan duty response.</param>
        /// <param name="temperature">The fan temperature response.</param>
        private static void QueueConfiguration(ScriptedCoolerHIDConnection connection, byte[] duty, byte[] temperature)
        {
            connection.Enqueue(duty);
            connection.Enqueue(temperature);
        }

        /// <summary>
        /// Creates a complete MSI status response.
        /// </summary>
        /// <returns>The created response.</returns>
        private static byte[] CreateStatusResponse()
        {
            var data = new byte[64];

            data[1] = 0x31;

            // Add a distinct measured speed and duty for each fan slot.
            for (int index = 0; index < 5; ++index)
            {
                WriteUInt16LittleEndian(data, 2 + index * 2, (ushort)(1000 + index * 100));
                WriteUInt16LittleEndian(data, 22 + index * 2, (ushort)(40 + index));
            }

            data[12] = 25;
            data[14] = 30;

            WriteUInt16LittleEndian(data, 16, 35);
            WriteUInt16LittleEndian(data, 18, 40);

            return data;
        }

        /// <summary>
        /// Creates five MSI fan-duty configuration records.
        /// </summary>
        /// <returns>The created response.</returns>
        private static byte[] CreateConfigurationResponse()
        {
            var data = new byte[64];

            data[1] = 0x32;

            // Give the fan slots distinct firmware modes for topology checks.
            for (int index = 0; index < 5; ++index)
            {
                var offset = 2 + index * 8;

                data[offset]     = (byte)(index == 0 ? 5 : index % 3 == 1 ? 1 : 3);
                data[offset + 1] = 0;
            }

            return data;
        }

        /// <summary>
        /// Writes an unsigned little-endian value.
        /// </summary>
        private static void WriteUInt16LittleEndian(byte[] data, int offset, ushort value)
        {
            data[offset]     = (byte)value;
            data[offset + 1] = (byte)(value >> 8);
        }

        #endregion
    }
}
