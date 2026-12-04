// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Battery.Devices.Logitech;
using BlackSharp.Hardware.Battery.Interop;
using BlackSharp.IO.HID;

namespace BlackSharp.Hardware.Battery.Tests.Devices.Logitech
{
    /// <summary>
    /// Verifies Centurion discovery, framing and battery reads with scripted HID reports.
    /// </summary>
    [TestClass]
    public sealed class LogitechCenturionBatteryReaderTests
    {
        #region Public

        /// <summary>
        /// Verifies protocol probing targets catalogued headset transports.
        /// </summary>
        /// <param name="productID">The enumerated USB product identifier.</param>
        /// <param name="expected">Whether optional Centurion probing is permitted.</param>
        [TestMethod]
        [DataRow(0x0AF7, true)]
        [DataRow(0x0B09, true)]
        [DataRow(0x0B0B, true)]
        [DataRow(0x0B18, true)]
        [DataRow(0x0B19, true)]
        [DataRow(0x0B1A, true)]
        [DataRow(0x0B1C, true)]
        [DataRow(0x0B21, true)]
        [DataRow(0x0B2E, true)]
        [DataRow(0x0B35, true)]
        [DataRow(0x0B45, true)]
        [DataRow(0xC33E, false)]
        [DataRow(0xC219, false)]
        [DataRow(0xFFFF, false)]
        public void CandidateProductsExcludeUnrelatedHardware(int productID, bool expected)
        {
            // Arrange
            int identifier = productID;

            // Act
            var candidate = LogitechCenturionBatteryReader.IsCandidateProduct(identifier);

            // Assert
            Assert.AreEqual(expected, candidate);
        }

        /// <summary>
        /// Verifies firmware resolves state of charge through its feature-set directory.
        /// </summary>
        [TestMethod]
        public void FeatureDirectoryResolvesBatteryWhenDirectLookupIsUnsupported()
        {
            // Arrange
            using var stream = new ScriptedLogitechStream();
            var connection = new LogitechHidConnection(stream, 64, 64);

            stream.QueueReply(Reply(0x51, 0, 0, 0x08, 0));
            stream.QueueReply(Reply(0x51, 0, 0, 0x08, 1));
            stream.QueueReply(Reply(0x51, 0, 1, 0x08, 3));
            stream.QueueReply(Reply(0x51, 0, 1, 0x18, 1, 0, 1));
            stream.QueueReply(Reply(0x51, 0, 1, 0x18, 2, 1, 4));

            try
            {
                // Act
                var created = LogitechCenturionBatteryReader.TryCreate(connection, out var reader);

                // Assert
                Assert.IsTrue(created);

                // Arrange
                stream.QueueReply(Reply(0x51, 0, 2, 0x08, 73, 100, 0));

                // Act
                var succeeded = reader.TryRead(out var percentage, out _);

                // Assert
                Assert.IsTrue(succeeded);

                Assert.AreEqual(73.0, percentage);
            }
            finally
            {
                connection.ReleaseReference();
            }
        }

        /// <summary>
        /// Verifies direct Centurion percentage readings use normal battery hardware integration.
        /// </summary>
        /// <param name="percentage">The state of charge reported by the headset.</param>
        /// <param name="state">The protocol charging state.</param>
        /// <param name="expectedPowerState">The corresponding native power flags.</param>
        [TestMethod]
        [DataRow(0, 0, 2u)]
        [DataRow(63, 1, 5u)]
        [DataRow(80, 2, 5u)]
        [DataRow(100, 3, 1u)]
        public void DirectReportsExposeDevicePercentages(int percentage, int state, uint expectedPowerState)
        {
            // Arrange
            using var stream = new ScriptedLogitechStream();
            var connection = new LogitechHidConnection(stream, 64, 64);

            stream.QueueReply(new byte[] { 0x10, 0xFF, 0x8F, 0, 0x18, 1, 0 });
            stream.QueueReply(Reply(0x51, 0, 0, 0x08, 6));
            stream.QueueReply(Reply(0x51, 0, 6, 0x08, (byte)percentage, 100, (byte)state));

            try
            {
                // Act
                var succeeded = LogitechHidBatteryDevice.TryCreateBattery(new HIDDevice("centurion-test", 64, 64),
                    connection, 0xFF, out var battery, true);

                // Assert
                Assert.IsTrue(succeeded);

                using (battery)
                {
                    Assert.AreEqual((double)percentage, battery.ChargeLevel);

                    Assert.IsFalse(battery.IsChargeLevelEstimated);

                    // Arrange
                    stream.QueueReply(Reply(0x51, 0, 6, 0x08, (byte)percentage, 100, (byte)state));

                    // Act
                    succeeded = battery.TryReadStatus(out var status);

                    // Assert
                    Assert.IsTrue(succeeded);

                    Assert.AreEqual(expectedPowerState, status.PowerState);

                    // Act
                    succeeded = battery.TryReadStatus(out _);

                    // Assert
                    Assert.IsFalse(succeeded);

                    Assert.IsNull(battery.ChargeLevel);
                }
            }
            finally
            {
                connection.ReleaseReference();
            }
        }

        /// <summary>
        /// Verifies battery reads select the matched headset response after bridge ACKs and unrelated replies.
        /// </summary>
        [TestMethod]
        public void BridgedReportsRequireTheMatchedSubDeviceMessage()
        {
            // Arrange
            using var stream = new ScriptedLogitechStream();
            var connection = new LogitechHidConnection(stream, 64, 64);

            stream.QueueReply(Reply(0x51, 0, 0, 0x08, 0));
            stream.QueueReply(Reply(0x51, 0, 0, 0x08, 0));
            stream.QueueReply(Reply(0x51, 0, 0, 0x08, 4));
            stream.QueueReply(BridgeReply(0, 0x08, 7));

            try
            {
                // Act
                var created = LogitechCenturionBatteryReader.TryCreate(connection, out var reader);

                // Assert
                Assert.IsTrue(created);

                // Arrange
                stream.QueueReply(Reply(0x51, 0, 4, 0x18));
                stream.QueueReply(BridgeReply(7, 0x09, 99, 100, 0));
                stream.QueueReply(BridgeReply(7, 0x08, 42, 100, 2));

                // Act
                var succeeded = reader.TryRead(out var percentage, out var powerState);

                // Assert
                Assert.IsTrue(succeeded);

                Assert.AreEqual(42.0, percentage);
                Assert.AreEqual(BatteryNativeMethods.BatteryPowerOnLine | BatteryNativeMethods.BatteryPowerCharging, powerState);

                Assert.IsTrue(stream.WrittenReports.Any(report => report[3] == 4 && report[4] == 0x18 && report[8] == 7));
            }
            finally
            {
                connection.ReleaseReference();
            }
        }

        /// <summary>
        /// Verifies addressed reports select the discovered receiver endpoint.
        /// </summary>
        [TestMethod]
        public void AddressedReportsAreDiscoveredWithoutHardcodedDeviceAddresses()
        {
            // Arrange
            using var stream = new ScriptedLogitechStream();
            var connection = new LogitechHidConnection(stream, 64, 64);

            // The direct transport has neither a battery nor a bridge; the addressed endpoint answers its protocol probe.
            for (int index = 0; index < 4; ++index)
            {
                stream.QueueReply(Reply(0x51, 0, 0, 0x08, 0));
            }

            stream.QueueReply(Reply(0x50, 0, 0, 0x18, 2, 0, 0xA5));
            stream.QueueReply(Reply(0x50, 0, 0, 0x08, 6));

            try
            {
                // Act
                var created = LogitechCenturionBatteryReader.TryCreate(connection, out var reader);

                // Assert
                Assert.IsTrue(created);

                // Arrange
                stream.QueueReply(Reply(0x50, 1, 6, 0x08, 99, 100, 0));
                stream.QueueReply(Reply(0x50, 0, 6, 0x08, 60, 100, 0));

                // Act
                var succeeded = reader.TryRead(out var percentage, out _);

                // Assert
                Assert.IsTrue(succeeded);

                Assert.AreEqual(60.0, percentage);
            }
            finally
            {
                connection.ReleaseReference();
            }
        }

        /// <summary>
        /// Verifies malformed percentages and fragmented reports are rejected as battery readings.
        /// </summary>
        [TestMethod]
        public void MalformedReadingsAreRejected()
        {
            // Arrange
            using var stream = new ScriptedLogitechStream();
            var connection = new LogitechHidConnection(stream, 64, 64);

            stream.QueueReply(Reply(0x51, 0, 0, 0x08, 6));

            try
            {
                Assert.IsTrue(LogitechCenturionBatteryReader.TryCreate(connection, out var reader));

                // Arrange
                stream.QueueReply(Reply(0x51, 0, 6, 0x08, 101, 100, 0));

                // Act
                var succeeded = reader.TryRead(out var percentage, out _);

                // Assert
                Assert.IsFalse(succeeded);

                Assert.IsNull(percentage);

                // Arrange
                var fragmented = Reply(0x51, 0, 6, 0x08, 50, 100, 0);
                fragmented[2] = 1;

                stream.QueueReply(fragmented);

                // Act
                succeeded = reader.TryRead(out percentage, out _);

                // Assert
                Assert.IsFalse(succeeded);

                Assert.IsNull(percentage);
            }
            finally
            {
                connection.ReleaseReference();
            }
        }

        #endregion

        #region Private

        /// <summary>
        /// Builds a synthetic direct or addressed Centurion response.
        /// </summary>
        /// <param name="reportID">The Centurion report identifier.</param>
        /// <param name="address">The optional endpoint address.</param>
        /// <param name="feature">The echoed feature index.</param>
        /// <param name="function">The echoed function and software ID.</param>
        /// <param name="payload">The response data.</param>
        /// <returns>A complete 64-byte input report.</returns>
        private static byte[] Reply(byte reportID, byte address, byte feature, byte function, params byte[] payload)
        {
            var report = new byte[64];
            int shift = reportID == 0x50 ? 1 : 0;

            report[0] = reportID;

            if (shift != 0)
            {
                report[1] = address;
            }

            report[1 + shift] = (byte)(3 + payload.Length);
            report[3 + shift] = feature;
            report[4 + shift] = function;

            Array.Copy(payload, 0, report, 5 + shift, payload.Length);

            return report;
        }

        /// <summary>
        /// Builds a headset message event inside receiver bridge feature four.
        /// </summary>
        /// <param name="feature">The headset's echoed feature index.</param>
        /// <param name="function">The headset's echoed function and software ID.</param>
        /// <param name="payload">The headset response data.</param>
        /// <returns>A bridge event containing the complete sub-device response.</returns>
        private static byte[] BridgeReply(byte feature, byte function, params byte[] payload)
        {
            var inner = new byte[payload.Length + 5];

            inner[1] = (byte)(payload.Length + 3);
            inner[3] = feature;
            inner[4] = function;

            Array.Copy(payload, 0, inner, 5, payload.Length);

            return Reply(0x51, 0, 4, 0x10, inner);
        }

        #endregion
    }
}
