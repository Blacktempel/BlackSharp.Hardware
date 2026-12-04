// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Battery.Devices;
using BlackSharp.Hardware.Battery.Devices.Linux;
using BlackSharp.Hardware.Battery.Devices.Logitech;
using BlackSharp.Hardware.Battery.Hardware;
using BlackSharp.Hardware.Battery.Interop;
using BlackSharp.Hardware.Battery.Provider;
using BlackSharp.IO.HID;

namespace BlackSharp.Hardware.Battery.Tests.Devices.Logitech
{
    /// <summary>
    /// Verifies HID++ battery replies independently of a connected Logitech device.
    /// </summary>
    [TestClass]
    public sealed class LogitechHidBatteryDeviceTests
    {
        #region Public

        /// <summary>
        /// Accepts a matching voltage report and decodes its charging status.
        /// </summary>
        [TestMethod]
        public void VoltageReplyDecodesMillivoltsAndCharging()
        {
            // Arrange
            var report = new byte[] { 0x11, 0x01, 0x06, 0x08, 0x10, 0x37, 0x80 };

            // Act
            var succeeded = LogitechHidBatteryDevice.TryParseVoltage(report, report.Length, 0x01, 0x06, out var millivolts, out var charging);

            // Assert
            Assert.IsTrue(succeeded);

            Assert.AreEqual(4151u, millivolts);

            Assert.IsTrue(charging);
        }

        /// <summary>
        /// Verifies receiver-report filtering by paired device identity.
        /// </summary>
        [TestMethod]
        public void VoltageReplyRejectsAnotherReceiverSlot()
        {
            // Arrange
            var report = new byte[] { 0x11, 0x02, 0x06, 0x08, 0x10, 0x37, 0x00 };

            // Act
            var succeeded = LogitechHidBatteryDevice.TryParseVoltage(report, report.Length, 0x01, 0x06, out _, out _);

            // Assert
            Assert.IsFalse(succeeded);
        }

        /// <summary>
        /// Copies the device-name payload from a long HID++ response.
        /// </summary>
        [TestMethod]
        public void DeviceNameChunkCopiesOnlyRequestedBytes()
        {
            // Arrange
            var report = new byte[] { 0x11, 0x01, 0x04, 0x18, (byte)'G', (byte)'9', (byte)'0', (byte)'3' };
            var name   = new byte[4];

            // Act
            bool succeeded = LogitechHidBatteryDevice.TryCopyDeviceNameChunk(report, report.Length, name, 0, out int copied);

            // Assert
            Assert.IsTrue(succeeded);

            Assert.AreEqual(4, copied);

            CollectionAssert.AreEqual(new byte[] { (byte)'G', (byte)'9', (byte)'0', (byte)'3' }, name);
        }

        /// <summary>
        /// Verifies identity selection from the paired device's serial bytes.
        /// </summary>
        [TestMethod]
        public void DeviceInformationReplyFormatsPairedDeviceSerial()
        {
            // Arrange
            var report = new byte[] { 0x11, 0x01, 0x03, 0x08, 0x00, 0x24, 0xEA, 0x42, 0xEA };

            // Act
            bool succeeded = LogitechHidBatteryDevice.TryParseDeviceSerialNumber(report, report.Length, out string serialNumber);

            // Assert
            Assert.IsTrue(succeeded);

            Assert.AreEqual("24-ea-42-ea", serialNumber);
        }

        /// <summary>
        /// Verifies Unified Battery discovery, receiver addressing, empty batteries and optional voltage failures.
        /// </summary>
        /// <param name="slot">The direct-device or receiver-slot address.</param>
        [TestMethod]
        [DataRow(255)]
        [DataRow(1)]
        [DataRow(6)]
        public void UnifiedBatteryReportsPercentagesWithoutPhysicalCapacity(int slot)
        {
            // Arrange
            using var stream = new ScriptedLogitechStream();
            var deviceIndex = (byte)slot;

            QueueDiscovery(stream, deviceIndex, unified: true, reportsPercentage: true, hasVoltage: true,
                new byte[] { 0, 1, 0, 0 });

            using var battery = CreateBattery(stream, deviceIndex);

            // Assert
            Assert.AreEqual(0.0, battery.ChargeLevel);
            Assert.AreEqual(BatteryNativeMethods.BatteryUnknownCapacity, battery.Information.FullChargedCapacity);

            // Arrange
            using var hardware = new BatteryHardware(battery);

            // Select this device's battery reply among unsolicited reports for other addresses.
            stream.QueueReply(CreateReply((byte)(deviceIndex ^ 1), 6, 0x18, 99, 4, 0, 0));
            stream.QueueReply(CreateReply(deviceIndex, 6, 0x18, 63, 4, 0, 0));
            stream.QueueReply(new byte[] { 0x10, deviceIndex, 0xFF, 7, 0x08, 8, 0 });

            // Act
            hardware.Refresh();

            // Assert
            Assert.IsTrue(hardware.LastRefreshSucceeded);

            Assert.AreEqual(63.0, hardware.ChargeLevel);

            Assert.IsFalse(hardware.RemainingCapacity.HasValue);
            Assert.IsFalse(hardware.FullChargedCapacity.HasValue);
            Assert.IsFalse(hardware.Voltage.HasValue);

            StringAssert.Contains(hardware.GetReport(), "Charge Level: 63");

            Assert.IsTrue(stream.WrittenReports.Any(report => report[2] == 6 && report[3] == 0x18));
        }

        /// <summary>
        /// Verifies that receiver slots expose separate charge levels and share the receiver connection.
        /// Discovery discards a direct interface that duplicates a receiver slot's serial number.
        /// </summary>
        [TestMethod]
        public void DiscoverConnectedBatteries_DeduplicatesInterfacesAndKeepsReceiverAlive()
        {
            // Arrange
            using var receiver = new ScriptedLogitechStream();
            using var alias    = new ScriptedLogitechStream();

            // The receiver has no direct-address battery; its first two slots respond independently.
            receiver.QueueReply(CreateReply(0xFF, 0xFF, 0, 0x18, 0));

            QueueDiscovery(receiver, 1, true, true, false, new byte[] { 63, 4, 0, 0 }, 0x4053);
            QueueDiscovery(receiver, 2, true, true, false, new byte[] { 41, 4, 0, 0 }, 0x4054, 5);

            // The directly exposed interface reports the first receiver slot's serial number.
            QueueDiscovery(alias, 0xFF, true, true, false, new byte[] { 62, 4, 0, 0 }, 0x4053);

            var batteries = new List<IBatteryDevice>();

            // Act
            LogitechHidBatteryDevice.DiscoverConnectedBatteries(
                new HIDDevice("fixture-receiver", 20, 20), new LogitechHidConnection(receiver, 20, 20), batteries);

            LogitechHidBatteryDevice.DiscoverConnectedBatteries(
                new HIDDevice("fixture-direct", 20, 20), new LogitechHidConnection(alias, 20, 20), batteries);

            using var first  = batteries[0];
            using var second = batteries[1];

            var initiallyOpen = !receiver.Disposed;

            first.Dispose();
            var openWithOneOwner = !receiver.Disposed;

            second.Dispose();

            // Assert
            Assert.HasCount(2, batteries);

            Assert.AreEqual(63.0, first.ChargeLevel );
            Assert.AreEqual(41.0, second.ChargeLevel);
            Assert.AreNotEqual(first.SerialNumber, second.SerialNumber);

            Assert.IsTrue(alias.Disposed);
            Assert.IsTrue(initiallyOpen);
            Assert.IsTrue(openWithOneOwner);
            Assert.IsTrue(receiver.Disposed);
        }

        /// <summary>
        /// Verifies discovery releases an unusable connection.
        /// </summary>
        /// <param name="failure">Identifies the failure reported by the simulated connection.</param>
        [TestMethod]
        [DataRow(0)]
        [DataRow(1)]
        [DataRow(2)]
        public void DiscoverConnectedBatteries_ReleasesConnectionWhenTimeoutCannotBeConfigured(int failure)
        {
            // Arrange
            using var stream = new ScriptedLogitechStream
            {
                TimeoutConfigurationFailure = failure switch
                {
                    0 => new IOException("Device removed."),
                    1 => new UnauthorizedAccessException("Cannot configure the descriptor."),
                    _ => new NotSupportedException("This descriptor does not support read timeouts."),
                },
            };

            var batteries = new List<IBatteryDevice>();

            // Act
            LogitechHidBatteryDevice.DiscoverConnectedBatteries(
                new HIDDevice("fixture-receiver", 20, 20), new LogitechHidConnection(stream, 20, 20), batteries);

            // Assert
            Assert.IsTrue(stream.Disposed);

            Assert.IsEmpty(stream.WrittenReports);
            Assert.IsEmpty(batteries);
        }

        /// <summary>
        /// Verifies a failed HID write invalidates the prior battery percentage until a fresh reply is received.
        /// </summary>
        /// <param name="timedOut">Whether the report write times out or fails with an I/O error.</param>
        [TestMethod]
        [DataRow(false)]
        [DataRow(true)]
        public void BatteryStatusRecoversAfterFailedReportWrite(bool timedOut)
        {
            // Arrange
            using var stream = new ScriptedLogitechStream();
            QueueDiscovery(stream, 1, true, true, false, new byte[] { 63, 4, 0, 0 });

            using var battery = CreateBattery(stream, 1);
            Assert.AreEqual(63D, battery.ChargeLevel);

            stream.WriteFailure = timedOut ? new TimeoutException("Write timed out.") : new IOException("Write failed.");
            stream.QueueReply(CreateReply(1, 6, 0x18, 59, 4, 0, 0));

            // Act
            var failed      = battery.TryReadStatus(out _);
            var staleCharge = battery.ChargeLevel;

            stream.WriteFailure = null;
            var recovered = battery.TryReadStatus(out _);

            // Assert
            Assert.IsFalse(failed);
            Assert.IsNull(staleCharge);

            Assert.IsTrue(recovered);
            Assert.AreEqual(59D, battery.ChargeLevel);
        }

        /// <summary>
        /// Verifies assembly of UTF-8 name fragments plus fallback to a generic identity when a fragment is missing.
        /// </summary>
        /// <param name="complete">Whether the peripheral returns both fragments.</param>
        /// <param name="expectedName">The device name shown by the battery wrapper.</param>
        [TestMethod]
        [DataRow(true,  "AB\u00e9C!")]
        [DataRow(false, "Logitech HID++ 0000")]
        public void TryCreateBattery_AssemblesUtf8NameAcrossReports(bool complete, string expectedName)
        {
            // Arrange
            const byte slot = 1;
            const byte nameFeatureIndex = 4;

            using var stream = new ScriptedLogitechStream();
            stream.QueueReply(CreateReply(slot, 0, 0x18, 2, 0, 0xA5));
            stream.QueueReply(CreateReply(slot, 0, 0x08, 0));
            stream.QueueReply(CreateReply(slot, 0, 0x08, 6));
            stream.QueueReply(CreateReply(slot, 0, 0x08, 0));
            stream.QueueReply(CreateReply(slot, 0, 0x08, nameFeatureIndex));
            stream.QueueReply(CreateReply(slot, nameFeatureIndex, 0x08, 6));

            // Split the two-byte UTF-8 sequence between the two short reports.
            stream.QueueReply(new byte[] { 0x10, slot, nameFeatureIndex, 0x18, (byte)'A', (byte)'B', 0xC3 });
            stream.QueueReply(complete
                ? new byte[] { 0x10, slot, nameFeatureIndex, 0x18, 0xA9, (byte)'C', (byte)'!' }
                : new byte[] { 0x10, slot, 0xFF, nameFeatureIndex, 0x18, 8, 0 });

            stream.QueueReply(CreateReply(slot, 0, 0x08, 0));
            stream.QueueReply(CreateReply(slot, 6, 0x08, 45, 4, 0, 0));

            // Act
            using var battery = CreateBattery(stream, slot);

            // Assert
            Assert.AreEqual(expectedName, battery.Name);
            Assert.AreEqual(45.0, battery.ChargeLevel);

            CollectionAssert.AreEqual(
                new byte[] { 0, 3 },
                stream.WrittenReports.Where(report => report[2] == nameFeatureIndex && report[3] == 0x18)
                    .Select(report => report[4]).ToArray());
        }

        /// <summary>
        /// Verifies the older battery-level feature reports percentages and clears stale values after a timeout.
        /// </summary>
        [TestMethod]
        public void LegacyBatteryLevelIsReadAndClearedAfterFailedRefresh()
        {
            // Arrange
            using var stream = new ScriptedLogitechStream();

            QueueDiscovery(stream, 1, unified: false, reportsPercentage: true, hasVoltage: false,
                new byte[] { 72, 50, 0 });

            using var battery = CreateBattery(stream, 1);

            Assert.AreEqual(72.0, battery.ChargeLevel);

            // Act
            var succeeded = battery.TryReadStatus(out _);

            // Assert
            Assert.IsFalse(succeeded);

            Assert.IsNull(battery.ChargeLevel);
        }

        /// <summary>
        /// Verifies coarse battery levels leave the percentage unavailable.
        /// </summary>
        [TestMethod]
        public void CoarseUnifiedBatteryLevelsDoNotBecomePercentages()
        {
            // Arrange
            using var stream = new ScriptedLogitechStream();

            QueueDiscovery(stream, 1, unified: true, reportsPercentage: false, hasVoltage: false,
                new byte[] { 0, 1, 0, 0 });

            using var battery = CreateBattery(stream, 1);

            stream.QueueReply(CreateReply(1, 6, 0x18, 0, 1, 0, 0));

            // Act
            var succeeded = battery.TryReadStatus(out var status);

            // Assert
            Assert.IsTrue(succeeded);

            Assert.IsNull(battery.ChargeLevel);

            Assert.AreNotEqual(0u, status.PowerState & BatteryNativeMethods.BatteryPowerCritical);
        }

        /// <summary>
        /// Verifies a coarse-level-only battery exposes its voltage and power state.
        /// </summary>
        [TestMethod]
        public void VoltageOnlyBatteryRemainsSupported()
        {
            // Arrange
            using var stream = new ScriptedLogitechStream();

            stream.QueueReply(CreateReply(1, 0, 0x18, 2, 0, 0xA5));
            stream.QueueReply(CreateReply(1, 0, 0x08, 0));
            stream.QueueReply(CreateReply(1, 0, 0x08, 0));
            stream.QueueReply(CreateReply(1, 0, 0x08, 7));
            stream.QueueReply(CreateReply(1, 0, 0x08, 0));
            stream.QueueReply(CreateReply(1, 0, 0x08, 0));
            stream.QueueReply(CreateReply(1, 7, 0x08, 0x10, 0x37, 0));

            using var battery = CreateBattery(stream, 1);

            stream.QueueReply(CreateReply(1, 7, 0x08, 0x10, 0x37, 0));

            // Act
            var succeeded = battery.TryReadStatus(out var status);

            // Assert
            Assert.IsTrue(succeeded);

            Assert.AreEqual(4151u, status.Voltage);

            Assert.IsNull(battery.ChargeLevel);
        }

        /// <summary>
        /// Verifies paired-device model IDs enable calibrated percentages through a shared receiver.
        /// </summary>
        /// <param name="wirelessID">The paired peripheral's wireless product identifier.</param>
        /// <param name="usbID">The same peripheral's wired identifier.</param>
        [TestMethod]
        [DataRow(0x407C, 0xC33E)]
        [DataRow(0x4087, 0xC091)]
        public void VoltageOnlyPairedDeviceUsesItsOwnCalibration(int wirelessID, int usbID)
        {
            // Arrange
            using var stream = new ScriptedLogitechStream();

            QueueVoltageDiscovery(stream, (ushort)wirelessID, (ushort)usbID, false, 0);

            using var battery = CreateBattery(stream, 1);
            using var hardware = new BatteryHardware(battery);

            stream.QueueReply(CreateReply(1, 7, 0x08, 0x0E, 0xD8, 0));

            // Act
            hardware.Refresh();

            // Assert
            Assert.IsTrue(hardware.LastRefreshSucceeded);
            Assert.IsTrue(hardware.ChargeLevel is > 0 and < 100);
            Assert.IsTrue(hardware.IsChargeLevelEstimated);

            Assert.IsNull(hardware.FullChargedCapacity);
            Assert.IsNull(hardware.RemainingCapacity);

            StringAssert.Contains(hardware.GetReport(), "Charge Level (Estimated)");

            // Arrange
            stream.QueueReply(CreateReply(1, 7, 0x08, 0x10, 0x37, 0x81));

            // Act
            var succeeded = battery.TryReadStatus(out var status);

            // Assert
            Assert.IsTrue(succeeded);

            Assert.AreEqual(100.0, battery.ChargeLevel);
            Assert.AreEqual(0u, status.PowerState & BatteryNativeMethods.BatteryPowerCharging);

            // Act
            succeeded = battery.TryReadStatus(out _);

            // Assert
            Assert.IsFalse(succeeded);

            Assert.IsNull(battery.ChargeLevel);

            Assert.IsFalse(battery.IsChargeLevelEstimated);
        }

        /// <summary>
        /// Verifies headset ADC discovery and charge-state decoding use the headset's own calibration.
        /// </summary>
        [TestMethod]
        public void HeadsetAdcFeatureProvidesEstimatedChargeAndRejectsSleepingBattery()
        {
            // Arrange
            using var stream = new ScriptedLogitechStream();

            QueueVoltageDiscovery(stream, 0x0A5B, 0x0A5B, true, 1);

            using var battery = CreateBattery(stream, 1);

            // Assert
            Assert.IsTrue(battery.ChargeLevel is > 0 and < 100);
            Assert.IsTrue(battery.IsChargeLevelEstimated);

            // Arrange
            stream.QueueReply(CreateReply(1, 9, 0x08, 0x0E, 0xD8, 0));

            // Act
            var succeeded = battery.TryReadStatus(out _);

            // Assert
            Assert.IsFalse(succeeded);

            Assert.IsNull(battery.ChargeLevel);

            Assert.IsFalse(battery.IsChargeLevelEstimated);
            Assert.IsTrue(stream.WrittenReports.Any(report => report[2] == 0 && report[4] == 0x1F && report[5] == 0x20));
        }

        /// <summary>
        /// Verifies advertised transport slots supply model IDs and malformed masks are rejected.
        /// </summary>
        [TestMethod]
        public void DeviceInformationParsesTransportMaskWithoutReceiverIDs()
        {
            // Arrange
            var report = CreateReply(1, 3, 0x08, 1, 1, 2, 3, 4, 0, 0x0D, 0xB3, 0x54, 0x40, 0x7C, 0xC3, 0x3E);

            // Act
            var productIDs = LogitechHidBatteryDevice.ParseDeviceProductIDs(report, report.Length);

            // Assert
            CollectionAssert.AreEqual(new ushort[] { 0xB354, 0x407C, 0xC33E }, productIDs);

            Assert.IsEmpty(LogitechHidBatteryDevice.ParseDeviceProductIDs(report, 16));
            Assert.IsEmpty(LogitechHidBatteryDevice.ParseDeviceProductIDs(null, 20));

            // Arrange
            report[10] = 0x0F;

            // Act
            productIDs = LogitechHidBatteryDevice.ParseDeviceProductIDs(report, report.Length);

            // Assert
            Assert.IsEmpty(productIDs);
        }

        /// <summary>
        /// Verifies detected HID++ 1.0 devices read their percentage register.
        /// </summary>
        /// <param name="percentage">The peripheral's reported percentage.</param>
        /// <param name="state">The register's charging status byte.</param>
        /// <param name="powerState">The corresponding power flags.</param>
        [TestMethod]
        [DataRow(0, 0x30, 2u)]
        [DataRow(63, 0x50, 5u)]
        [DataRow(100, 0x90, 1u)]
        public void Hid10PercentageRegisterIsReadAfterExplicitProtocolIdentification(int percentage, int state, uint powerState)
        {
            // Arrange
            using var stream = new ScriptedLogitechStream();

            stream.QueueReply(new byte[] { 0x10, 1, 0x8F, 0, 0x18, 1, 0 });
            stream.QueueReply(CreateReply(1, 0x81, 0x0D, (byte)percentage, 0, (byte)state));

            using var battery = CreateBattery(stream, 1);

            stream.QueueReply(CreateReply(1, 0x81, 0x0D, (byte)percentage, 0, (byte)state));

            // Act
            var succeeded = battery.TryReadStatus(out var status);

            // Assert
            Assert.IsTrue(succeeded);

            Assert.AreEqual((double)percentage, battery.ChargeLevel);
            Assert.AreEqual(powerState, status.PowerState);

            Assert.IsFalse(battery.IsChargeLevelEstimated);
            Assert.IsTrue(stream.WrittenReports.Skip(1).All(report => report[2] == 0x81 && report[3] == 0x0D));

            // Act
            succeeded = battery.TryReadStatus(out _);

            // Assert
            Assert.IsFalse(succeeded);

            Assert.IsNull(battery.ChargeLevel);
        }

        /// <summary>
        /// Verifies discovery discards HID++ 1.0 candidates with invalid initial status and releases their stream.
        /// </summary>
        /// <param name="percentage">The reported battery percentage.</param>
        /// <param name="state">The reported charge state.</param>
        /// <param name="unsupportedRegister">Whether the device rejects the battery register.</param>
        [TestMethod]
        [DataRow(101, 0x30, false)]
        [DataRow(50,  0x20, false)]
        [DataRow(50,  0x30, true)]
        public void Hid10DiscoveryRejectsInvalidInitialStatus(int percentage, int state, bool unsupportedRegister)
        {
            // Arrange
            const byte slot = 1;
            using var stream = new ScriptedLogitechStream();
            stream.QueueReply(new byte[] { 0x10, slot, 0x8F, 0, 0x18, 1, 0 });

            // Ignore interleaved reports for a different receiver slot or register.
            stream.QueueReply(CreateReply(2, 0x81, 0x0D, 100, 0, 0x30));
            stream.QueueReply(CreateReply(slot, 0x81, 0x0E, 100, 0, 0x30));

            stream.QueueReply(unsupportedRegister
                ? new byte[] { 0x10, slot, 0x8F, 0x81, 0x0D, 1, 0 }
                : CreateReply(slot, 0x81, 0x0D, (byte)percentage, 0, (byte)state));

            var connection = new LogitechHidConnection(stream, 20, 20);

            // Act
            bool identified;
            LogitechHidBatteryDevice device;

            try
            {
                identified = LogitechHidBatteryDevice.TryCreateBattery(
                    new HIDDevice("fixture-hid10", 20, 20), connection, slot, out device);
            }
            finally
            {
                connection.ReleaseReference();
            }

            // Assert
            Assert.IsFalse(identified);
            Assert.IsNull(device);
            Assert.IsTrue(stream.Disposed);
        }

        /// <summary>
        /// Verifies a genuine percentage takes precedence even when the peripheral has a voltage calibration.
        /// </summary>
        [TestMethod]
        public void ReportedPercentageTakesPrecedenceOverVoltageCalibration()
        {
            // Arrange
            using var stream = new ScriptedLogitechStream();

            QueueDiscovery(stream, 1, true, true, true, new byte[] { 63, 4, 0, 0 }, 0x407C);

            // Act
            using var battery = CreateBattery(stream, 1);

            // Assert
            Assert.AreEqual("g915", battery.BatteryProfileName);
            Assert.AreEqual(63.0, battery.ChargeLevel);

            Assert.IsFalse(battery.IsChargeLevelEstimated);
        }

        /// <summary>
        /// Verifies discovery requires a matching protocol ping before querying features.
        /// </summary>
        [TestMethod]
        public void DiscoveryRejectsIncorrectPingCookie()
        {
            // Arrange
            using var stream = new ScriptedLogitechStream();
            var connection = new LogitechHidConnection(stream, 20, 20);

            stream.QueueReply(CreateReply(1, 0, 0x18, 2, 0, 0x5A));

            try
            {
                // Act
                var succeeded = LogitechHidBatteryDevice.TryCreateBattery(new HIDDevice("test-device", 20, 20),
                    connection, 1, out var battery);

                // Assert
                Assert.IsFalse(succeeded);

                Assert.IsNull(battery);

                Assert.HasCount(1, stream.WrittenReports);
            }
            finally
            {
                connection.ReleaseReference();
            }
        }

        /// <summary>
        /// Verifies Linux keeps direct or calibrated percentages and otherwise uses the kernel's available percentage.
        /// </summary>
        /// <param name="reportsPercentage">Whether the direct HID++ device already supplies a percentage.</param>
        /// <param name="estimated">Whether the direct reader supplies a voltage-based estimate.</param>
        [TestMethod]
        [DataRow(false, false)]
        [DataRow(true, false)]
        [DataRow(false, true)]
        public void LinuxMergePrefersAvailablePercentagesWithoutDuplicateDevices(bool reportsPercentage, bool estimated)
        {
            // Arrange
            using var stream = new ScriptedLogitechStream();

            if (estimated)
            {
                QueueVoltageDiscovery(stream, 0x407C, 0xC33E, false, 0);
            }
            else
            {
                QueueDiscovery(stream, 1, unified: true, reportsPercentage, hasVoltage: false,
                    new byte[] { 63, 4, 0, 0 });
            }

            using var battery = CreateBattery(stream, 1);

            var root = Path.Combine(Path.GetTempPath(), "BlackSharp.Battery.Logitech.Tests", Guid.NewGuid().ToString("N"));
            var path = Path.Combine(root, "hidpp_battery_0");

            Directory.CreateDirectory(path);

            try
            {
                File.WriteAllText(Path.Combine(path, "type"), "Battery");
                File.WriteAllText(Path.Combine(path, "model_name"), battery.Name);
                File.WriteAllText(Path.Combine(path, "capacity"), "85");

                using var systemBattery = new LinuxBatteryDevice(path);
                var batteries = new List<IBatteryDevice> { battery };

                // Act
                BatteryHardwareProvider.MergeLinuxSystemBatteries(batteries, new[] { systemBattery });

                // Assert
                Assert.HasCount(1, batteries);

                if (reportsPercentage || estimated)
                {
                    Assert.AreSame(battery, batteries[0]);

                    if (estimated)
                    {
                        Assert.IsTrue(battery.ChargeLevel is > 0 and < 100);
                        Assert.IsTrue(battery.IsChargeLevelEstimated);
                    }
                    else
                    {
                        Assert.AreEqual(63.0, battery.ChargeLevel);
                    }

                    Assert.IsFalse(systemBattery.IsAttached);
                }
                else
                {
                    Assert.AreSame(systemBattery, batteries[0]);

                    Assert.AreEqual(85.0, systemBattery.ChargeLevel);

                    Assert.IsFalse(battery.IsAttached);
                    Assert.IsTrue(stream.Disposed);
                }
            }
            finally
            {
                Directory.Delete(root, true);
            }
        }

        #endregion

        #region Private

        /// <summary>
        /// Queues voltage-based discovery with a paired identity and an unavailable optional device name.
        /// </summary>
        /// <param name="stream">The scripted report stream.</param>
        /// <param name="wirelessID">The peripheral's wireless identifier.</param>
        /// <param name="usbID">The peripheral's USB identifier.</param>
        /// <param name="adc">Whether the battery implements headset ADC Measurement.</param>
        /// <param name="flags">The initial charge-state flags.</param>
        private static void QueueVoltageDiscovery(ScriptedLogitechStream stream, ushort wirelessID, ushort usbID, bool adc, byte flags)
        {
            stream.QueueReply(CreateReply(1, 0, 0x18, 2, 0, 0xA5));
            stream.QueueReply(CreateReply(1, 0, 0x08, 0));
            stream.QueueReply(CreateReply(1, 0, 0x08, 0));
            stream.QueueReply(CreateReply(1, 0, 0x08, adc ? (byte)0 : (byte)7));

            if (adc)
            {
                stream.QueueReply(CreateReply(1, 0, 0x08, 9));
            }

            stream.QueueReply(CreateReply(1, 0, 0x08, 0));
            stream.QueueReply(CreateReply(1, 0, 0x08, 3));
            stream.QueueReply(CreateReply(1, 3, 0x08, 1, 0x24, 0xEA, 0x42, 0xEA, 0, 0x0C,
                (byte)(wirelessID >> 8), (byte)wirelessID, (byte)(usbID >> 8), (byte)usbID, 0, 0));

            stream.QueueReply(CreateReply(1, adc ? (byte)9 : (byte)7, 0x08, 0x0E, 0xD8, flags));
        }

        /// <summary>
        /// Discovers one scripted battery. Transfers the connection to its device wrapper.
        /// </summary>
        /// <param name="stream">The scripted report transport.</param>
        /// <param name="deviceIndex">The addressed receiver slot.</param>
        /// <returns>The successfully discovered battery.</returns>
        private static LogitechHidBatteryDevice CreateBattery(ScriptedLogitechStream stream, byte deviceIndex)
        {
            var connection = new LogitechHidConnection(stream, 20, 20);

            try
            {
                var succeeded = LogitechHidBatteryDevice.TryCreateBattery(new HIDDevice("test-device", 20, 20),
                    connection, deviceIndex, out var battery);

                Assert.IsTrue(succeeded);

                return battery;
            }
            finally
            {
                connection.ReleaseReference();
            }
        }

        /// <summary>
        /// Queues feature discovery followed by the first battery reading in wire order.
        /// </summary>
        /// <param name="stream">The scripted report transport.</param>
        /// <param name="deviceIndex">The receiver slot or direct-device index.</param>
        /// <param name="unified">Whether the Unified Battery feature is available.</param>
        /// <param name="reportsPercentage">Whether Unified Battery advertises state-of-charge reporting.</param>
        /// <param name="hasVoltage">Whether the separate voltage feature is available.</param>
        /// <param name="levelPayload">The payload returned by the initial battery-level read.</param>
        /// <param name="modelID">An optional paired-device identifier returned by Device Information.</param>
        /// <param name="unitIDSuffix">The last byte of the scripted serial number.</param>
        private static void QueueDiscovery(ScriptedLogitechStream stream, byte deviceIndex, bool unified,
            bool reportsPercentage, bool hasVoltage, byte[] levelPayload, ushort? modelID = null, byte unitIDSuffix = 4)
        {
            stream.QueueReply(CreateReply(deviceIndex, 0, 0x18, 2, 0, 0xA5));
            stream.QueueReply(CreateReply(deviceIndex, 0, 0x08, unified ? (byte)6 : (byte)0));

            if (unified)
            {
                stream.QueueReply(CreateReply(deviceIndex, 6, 0x08, 15, reportsPercentage ? (byte)2 : (byte)0));
            }

            if (!unified || !reportsPercentage)
            {
                stream.QueueReply(CreateReply(deviceIndex, 0, 0x08, unified ? (byte)0 : (byte)6));
            }

            stream.QueueReply(CreateReply(deviceIndex, 0, 0x08, hasVoltage ? (byte)7 : (byte)0));
            stream.QueueReply(CreateReply(deviceIndex, 0, 0x08, 0));
            stream.QueueReply(CreateReply(deviceIndex, 0, 0x08, modelID.HasValue ? (byte)3 : (byte)0));

            if (modelID.HasValue)
            {
                stream.QueueReply(CreateReply(deviceIndex, 3, 0x08, 1, 1, 2, 3, unitIDSuffix, 0, 4,
                    (byte)(modelID.Value >> 8), (byte)modelID.Value, 0, 0, 0, 0));
            }

            stream.QueueReply(CreateReply(deviceIndex, 6, unified ? (byte)0x18 : (byte)0x08, levelPayload));

            if (hasVoltage)
            {
                stream.QueueReply(CreateReply(deviceIndex, 7, 0x08, 0x10, 0x37, 0));
            }
        }

        /// <summary>
        /// Creates a padded long HID++ response with the requested feature and software identifiers.
        /// </summary>
        /// <param name="deviceIndex">The addressed receiver slot.</param>
        /// <param name="featureIndex">The resolved feature index.</param>
        /// <param name="function">The function and software identifier.</param>
        /// <param name="payload">The feature-specific response bytes.</param>
        /// <returns>The complete long HID++ input report.</returns>
        private static byte[] CreateReply(byte deviceIndex, byte featureIndex, byte function, params byte[] payload)
        {
            var report = new byte[20];

            report[0] = 0x11;
            report[1] = deviceIndex;
            report[2] = featureIndex;
            report[3] = function;

            Array.Copy(payload, 0, report, 4, payload.Length);

            return report;
        }

        #endregion
    }
}
