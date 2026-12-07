// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Interop.Windows.Mutexes;
using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.PSU.Devices;
using BlackSharp.Hardware.PSU.Interop;
using BlackSharp.Hardware.PSU.Protocols;
using BlackSharp.Hardware.PSU.Provider;
using BlackSharp.Hardware.PSU.Tests.Interop;
using BlackSharp.Hardware.PSU.Tests.TestInfrastructure;
using BlackSharp.IO.HID;
using BlackSharp.IO.Ports.Models;
using System.Reflection;
using System.Text;
using PSUEnums = BlackSharp.Hardware.PSU.Enums;

namespace BlackSharp.Hardware.PSU.Tests.Devices
{
    /// <summary>
    /// Verifies complete PSU protocol exchanges through a deterministic HID transport.
    /// </summary>
    [TestClass]
    public sealed class PSUHIDTransportCoverageTests
    {
        #region Public

        /// <summary>
        /// Exercises successful initialization, telemetry, and fan-control paths for every HID protocol.
        /// </summary>
        [TestMethod]
        public void HIDProtocolsProcessSuccessfulScriptedReports()
        {
            // Arrange
            using var accessMutex = CreateAccessMutex();
            var options = new PSUHardwareProviderOptions
            {
                HIDConnectionFactory   = new ScriptedConnectionFactory(),
                EnableFanControlWrites = true,
                IOTimeoutMilliseconds  = 1,
                CorsairLinkAccessMutex = accessMutex,
            };

            var devices = new IPSUDevice[]
            {
                new ThermaltakeDPSPSUDevice(CreateDevice("thermaltake"    ), options),
                new EnermaxPSUDevice       (CreateDevice("enermax"        ), options),
                new GigabytePSUDevice      (CreateDevice("gigabyte"       ), options),
                new CorsairRMiPSUDevice    (CreateDevice("corsair-rmi"    ), options),
                new MSIPSUDevice           (CreateDevice("msi-standard"   ), options),
                new MSIPSUDevice           (CreateDevice("msi-ai1600t"    ), options),
                new MSIPSUDevice           (CreateDevice("msi-ai1600ts"   ), options),
                new CoolerMasterPSUDevice  (CreateDevice("cooler-master"  ), options),
                new CoolerMasterXPSUDevice (CreateDevice("cooler-master-x"), options)
            };

            // Act and assert
            // Verify that each protocol opens the scripted transport and reads its telemetry.
            foreach (var device in devices)
            {
                Assert.IsTrue(device.Initialize(), device.Name);
                Assert.IsTrue(device.Refresh(), device.GetType().Name);

                // Verify manual duty and mode changes for every available fan control.
                foreach (var control in device.FanControls)
                {
                    Assert.IsTrue(device.TrySetManualFanDutyPercent(control, 50));
                    Assert.IsTrue(device.TrySetFanControlMode(control, FanControlMode.ManualDuty));
                    Assert.IsTrue(device.TrySetAutomaticFanControl(control));
                }

                device.Dispose();
            }

            // Packet types three through six are delivered in two batches by this protocol.
            var coolerMasterX = devices.OfType<CoolerMasterXPSUDevice>().Single();

            Assert.IsTrue(coolerMasterX.Refresh());
        }

        /// <summary>
        /// Verifies Cooler Master fan RPM decoding. Frames for invalid rails or power values are ignored.
        /// </summary>
        [TestMethod]
        public void CoolerMasterFanFramesDoNotAcceptUnrelatedMalformedTelemetry()
        {
            // Arrange
            var connection = new ScriptedPSUHIDConnection("cooler-master")
            {
                Telemetry = new[] { "0R01234", "0[V9NaN]", "0[P2900]", "0[R01234]", "0[R21300]" },
            };

            using var device = new CoolerMasterPSUDevice(CreateDevice("cooler-master"), new PSUHardwareProviderOptions
            {
                HIDConnectionFactory  = new FixedPSUHIDConnectionFactory(connection),
                IOTimeoutMilliseconds = 10,
            });

            // Act
            var refreshed = device.Refresh();

            // Assert
            Assert.IsTrue(refreshed);
            Assert.AreEqual(1234D, device.Sensors.Single(sensor => sensor.SensorType == SensorType.Fan).Value);
            Assert.IsTrue(device.Sensors.Where(sensor => sensor.SensorType != SensorType.Fan).All(sensor => sensor.Value == null));
        }

        /// <summary>
        /// Verifies that Corsair RMi disposal restores an initially manual mode and duty.
        /// </summary>
        [TestMethod]
        public void CorsairRMiPSURestoresInitialManualFanControlState()
        {
            // Arrange
            var connection = new ScriptedPSUHIDConnection("corsair-rmi");

            connection.SetRegister(0xF0, 1);
            connection.SetRegister(0x3B, 37);

            using var accessMutex = CreateAccessMutex();

            using var device      = new CorsairRMiPSUDevice(
                CreateDevice("corsair-rmi"),
                new PSUHardwareProviderOptions
                {
                    HIDConnectionFactory   = new FixedPSUHIDConnectionFactory(connection),
                    EnableFanControlWrites = true,
                    IOTimeoutMilliseconds  = 1,
                    CorsairLinkAccessMutex = accessMutex,
                });

            Assert.IsTrue(device.Initialize());

            var control = device.FanControls.Single();

            Assert.AreEqual(FanControlMode.ManualDuty, control.CurrentMode);
            Assert.AreEqual(37.0, control.CurrentDutyPercent);

            // Act
            Assert.IsTrue(device.TrySetAutomaticFanControl(control));

            device.Dispose();

            // Assert
            Assert.AreEqual( 1, connection.GetRegister(0xF0));
            Assert.AreEqual(37, connection.GetRegister(0x3B));
        }

        /// <summary>
        /// Verifies failure to capture the initial fan state prevents writes until a valid state is available.
        /// </summary>
        [TestMethod]
        public void CorsairRMiPSURejectsControlsUntilItCanCaptureTheInitialMode()
        {
            // Arrange
            var connection = new ScriptedPSUHIDConnection("corsair-rmi");
            connection.SetRegister(0xF0, 0xFF);
            connection.SetRegister(0x3B, 37);

            using var accessMutex = CreateAccessMutex();

            using var device      = new CorsairRMiPSUDevice(CreateDevice("corsair-rmi"), new PSUHardwareProviderOptions
            {
                HIDConnectionFactory   = new FixedPSUHIDConnectionFactory(connection),
                EnableFanControlWrites = true,
                IOTimeoutMilliseconds  = 1,
                CorsairLinkAccessMutex = accessMutex,
            });

            Assert.IsTrue(device.Initialize());

            var control = device.FanControls.Single();

            // Act
            var manualRejected = device.TrySetManualFanDutyPercent(control, 80);
            var modeRejected   = device.TrySetFanControlMode(control, FanControlMode.ManualDuty);
            var autoRejected   = device.TrySetAutomaticFanControl(control);
            var retainedMode   = connection.GetRegister(0xF0);
            var retainedDuty   = connection.GetRegister(0x3B);

            connection.SetRegister(0xF0, 1);

            var recover = device.TrySetFanControlMode(control, FanControlMode.Automatic);

            // Assert
            Assert.IsFalse(manualRejected);
            Assert.IsFalse(modeRejected);
            Assert.IsFalse(autoRejected);
            Assert.AreEqual((byte)0xFF, retainedMode);
            Assert.AreEqual((byte)37  , retainedDuty);
            Assert.IsTrue(recover);
            Assert.AreEqual(FanControlMode.Automatic, control.CurrentMode);
            Assert.AreEqual((byte)0, connection.GetRegister(0xF0));
        }

        /// <summary>
        /// Verifies that a failed mode switch does not publish the partially written fan duty.
        /// Disposal restores the captured duty once writes are available again.
        /// </summary>
        [TestMethod]
        public void CorsairRMiPSURestoresCapturedDutyAfterPartialControlWrite()
        {
            // Arrange
            var connection = new ScriptedPSUHIDConnection("corsair-rmi")
            {
                ModelName             = "RM850i",
                RejectedWriteRegister = 0xF0,
            };

            connection.SetRegister(0xF0, 1);
            connection.SetRegister(0x3B, 37);

            using var accessMutex = CreateAccessMutex();

            using var device      = new CorsairRMiPSUDevice(CreateDevice("corsair-rmi"), new PSUHardwareProviderOptions
            {
                HIDConnectionFactory   = new FixedPSUHIDConnectionFactory(connection),
                EnableFanControlWrites = true,
                IOTimeoutMilliseconds  = 10,
                CorsairLinkAccessMutex = accessMutex,
            });

            Assert.IsTrue(device.Initialize());
            var control = device.FanControls.Single();

            // Act
            var written       = device.TrySetManualFanDutyPercent(control, 80);
            var displayedDuty = control.CurrentDutyPercent;
            var programmed    = connection.GetRegister(0x3B);

            connection.RejectedWriteRegister = null;
            device.Dispose();

            // Assert
            Assert.AreEqual("RM850i", device.Model);
            Assert.IsFalse(written);
            Assert.AreEqual(37D, displayedDuty);
            Assert.AreEqual((byte)80, programmed);
            Assert.AreEqual((byte)37, connection.GetRegister(0x3B));
            Assert.AreEqual((byte)1 , connection.GetRegister(0xF0));
        }

        /// <summary>
        /// Verifies Corsair Link controller discovery and its channel protocol over the shared test transport.
        /// </summary>
        [TestMethod]
        public void CorsairLinkControllerDiscoversAndRefreshesPSUChannel()
        {
            // Arrange

            // Act and assert
            var options = new PSUHardwareProviderOptions
            {
                IOTimeoutMilliseconds = 1,
                HIDConnectionFactory = new ScriptedConnectionFactory()
            };

            var hid     = CreateDevice(
                "corsair-link",
                PSUUSBVendorIDs.Corsair,
                PSUUSBProductIDs.CorsairLinkHIDController);
            var controller = new CorsairLinkController(hid, options, false, _ => { });

            Assert.IsTrue(controller.ReadChannelTypes(out var channelTypes));
            Assert.AreEqual((byte)1, channelTypes[0]);

            Assert.IsTrue(controller.ReadModel(0, out var model));
            Assert.AreEqual("TEST", model);

            Assert.IsTrue(controller.ReadWord(0, 0, 0x8B, out var value));
            Assert.AreEqual((ushort)0x1234, value);

            var devices = CorsairLinkPSUDevice.Discover(hid, options, _ => { });

            Assert.HasCount(1, devices);

            Assert.IsTrue(devices[0].Initialize());
            Assert.IsTrue(devices[0].Refresh());

            devices[0].Dispose();
        }

        /// <summary>
        /// Verifies that every supported HID, USBXpress, and serial identifier selects its protocol implementation.
        /// </summary>
        [TestMethod]
        public void DeviceFactorySelectsEverySupportedProtocolFamily()
        {
            // Arrange
            var options = new PSUHardwareProviderOptions();
            var cases = new[]
            {
                new HidProtocolCase(PSUUSBVendorIDs.ThermaltakeDPSController, PSUUSBProductIDs.ThermaltakeDPSPSUController, typeof(ThermaltakeDPSPSUDevice)),
                new HidProtocolCase(PSUUSBVendorIDs.MicrochipTechnology, PSUUSBProductIDs.EnermaxHIDPSUController, typeof(EnermaxPSUDevice)),
                new HidProtocolCase(PSUUSBVendorIDs.Gigabyte, PSUUSBProductIDs.GigabyteHIDPSUController, typeof(GigabytePSUDevice)),
                new HidProtocolCase(PSUUSBVendorIDs.Corsair, PSUUSBProductIDs.CorsairHX550i, typeof(CorsairRMiPSUDevice)),
                new HidProtocolCase(PSUUSBVendorIDs.MSI, PSUUSBProductIDs.MSIMEGAI1300P, typeof(MSIPSUDevice)),
                new HidProtocolCase(PSUUSBVendorIDs.CoolerMaster, PSUUSBProductIDs.CoolerMasterMasterWatt1200, typeof(CoolerMasterPSUDevice)),
                new HidProtocolCase(PSUUSBVendorIDs.CoolerMaster, PSUUSBProductIDs.CoolerMasterXSilent1100, typeof(CoolerMasterXPSUDevice))
            };

            // Act and assert
            foreach (var item in cases)
            {
                using var device = PSUDeviceFactory.Create(CreateDevice("factory", item.VendorID, item.ProductID), options);

                Assert.IsInstanceOfType(device, item.DeviceType);
            }

            Assert.IsNull(PSUDeviceFactory.Create((HIDDevice)null, options));
            Assert.IsNull(PSUDeviceFactory.Create(CreateDevice("unknown", 1, 2), options));

            var usb = new USBXpressDeviceInfo("usb", PSUUSBVendorIDs.Corsair, PSUUSBProductIDs.CorsairAX1600i);

            Assert.IsInstanceOfType<CorsairLinkUSBXpressPSUDevice>(PSUDeviceFactory.Create(usb, options));

            Assert.IsNull(PSUDeviceFactory.Create(new USBXpressDeviceInfo("usb", 1, 2), options));

            var serial = new SerialDeviceInfo { HardwareID = "VID_04D8&PID_000A", PortName = "COM1" };

            Assert.IsInstanceOfType<HighSpeedSerialPSUDevice>(PSUDeviceFactory.Create(serial, options));

            Assert.IsNull(PSUDeviceFactory.Create((SerialDeviceInfo)null, options));
            Assert.IsNull(PSUDeviceFactory.Create(new SerialDeviceInfo { HardwareID = "unknown" }, options));
        }

        /// <summary>
        /// Verifies legacy and modern Corsair USBXpress framing against a scripted byte transport.
        /// </summary>
        [TestMethod]
        public void CorsairUSBXpressControllerProcessesLegacyAndModernTransactions()
        {
            // Arrange
            var options = new PSUHardwareProviderOptions { IOTimeoutMilliseconds = 1 };
            var products = new[]
            {
                PSUUSBProductIDs.CorsairLinkUSBComDongleRevision1,
                PSUUSBProductIDs.CorsairAX850i
            };

            using var accessMutex = CreateAccessMutex();
            options.CorsairLinkAccessMutex = accessMutex;

            // Act and assert
            foreach (var productID in products)
            {
                var info      = new USBXpressDeviceInfo("scripted", PSUUSBVendorIDs.Corsair, productID);
                var transport = new ScriptedCorsairUSBXpressTransport();

                using var controller = new CorsairLinkUSBXpressController(info, options, transport, _ => { });

                Assert.IsTrue(controller.Initialize());
                Assert.IsTrue(controller.Initialize());
                Assert.IsTrue(controller.ReadModel(out var model));
                Assert.AreEqual("TESTPSU", model);

                Assert.IsTrue(controller.ReadWord(0, 0x8B, out var value));
                Assert.AreEqual((ushort)0x1234, value);

                Assert.IsTrue(controller.WriteByte(0x3B, 50));
            }
        }

        /// <summary>
        /// Verifies repeated BUSY replies are polled before issuing the next bridge command.
        /// </summary>
        [TestMethod]
        public void CorsairUSBXpressModernControllerWaitsForBusyBridge()
        {
            // Arrange
            var info      = new USBXpressDeviceInfo("fixture", PSUUSBVendorIDs.Corsair, PSUUSBProductIDs.CorsairAX850i);
            var options   = new PSUHardwareProviderOptions();
            var transport = new ScriptedCorsairUSBXpressTransport();

            // Respond BUSY twice, then return the header-only success response from older firmware.
            transport.BridgeStatuses.Enqueue(new byte[] { 0xA8, 0x55, 0x95 });
            transport.BridgeStatuses.Enqueue(new byte[] { 0xA8, 0x55, 0x95 });
            transport.BridgeStatuses.Enqueue(new byte[] { 0xA8 });

            using var accessMutex = CreateAccessMutex();
            options.CorsairLinkAccessMutex = accessMutex;

            using var controller = new CorsairLinkUSBXpressController(info, options, transport, _ => { });

            // Act
            var wrote = controller.WriteByte(0x3B, 60);

            // Assert
            Assert.IsTrue(wrote);
            Assert.AreEqual(3       , transport.BridgeStatusReads);
            Assert.AreEqual((byte)60, transport.GetRegister(0x3B));
            Assert.IsEmpty(transport.BridgeStatuses);
        }

        /// <summary>
        /// Verifies malformed, failed or perpetually busy bridge replies cannot report a successful write.
        /// </summary>
        /// <param name="statusKind">The bridge status fixture selected for each read.</param>
        /// <param name="expectedStatusReads">The number of status reads across the write retries.</param>
        [TestMethod]
        [DataRow(0, 6)]
        [DataRow(1, 6)]
        [DataRow(2, 6)]
        [DataRow(3, 600)]
        public void CorsairUSBXpressModernControllerRejectsFailedBridgeStatus(int statusKind, int expectedStatusReads)
        {
            // Arrange
            var info    = new USBXpressDeviceInfo("fixture", PSUUSBVendorIDs.Corsair, PSUUSBProductIDs.CorsairAX850i);
            var options = new PSUHardwareProviderOptions();
            var status  = statusKind switch
            {
                0 => new byte[] { 0 },
                1 => new byte[] { 0xA8, 0x55 },
                2 => new byte[] { 0xA8, 0x56, 0x55 },
                _ => new byte[] { 0xA8, 0x55, 0x95 },
            };

            var transport = new ScriptedCorsairUSBXpressTransport { DefaultBridgeStatus = status };

            using var accessMutex = CreateAccessMutex();
            options.CorsairLinkAccessMutex = accessMutex;

            using var controller = new CorsairLinkUSBXpressController(info, options, transport, _ => { });

            // Act
            var wrote = controller.WriteByte(0x3B, 60);

            // Assert
            Assert.IsFalse(wrote);
            Assert.AreEqual(expectedStatusReads, transport.BridgeStatusReads);
        }

        /// <summary>
        /// Verifies USBXpress controller validation and transport initialization failures.
        /// </summary>
        [TestMethod]
        public void CorsairUSBXpressControllerRejectsInvalidTransportResponses()
        {
            // Arrange
            var options = new PSUHardwareProviderOptions { IOTimeoutMilliseconds = 1 };
            var info    = new USBXpressDeviceInfo(
                "scripted-errors",
                PSUUSBVendorIDs.Corsair,
                PSUUSBProductIDs.CorsairLinkUSBComDongleRevision1);

            using var accessMutex = CreateAccessMutex();
            options.CorsairLinkAccessMutex = accessMutex;

            // Act and assert
            Assert.ThrowsExactly<ArgumentNullException>(() => new CorsairLinkUSBXpressController(null, options, null));
            Assert.ThrowsExactly<ArgumentNullException>(() => new CorsairLinkUSBXpressController(info, null, null));

            Assert.IsTrue(CorsairLinkUSBXpressController.IsResponseHeader(0xA8));
            Assert.IsTrue(CorsairLinkUSBXpressController.IsResponseHeader(0xA9));
            Assert.IsTrue(CorsairLinkUSBXpressController.IsResponseHeader(0xAA));

            Assert.IsFalse(CorsairLinkUSBXpressController.IsResponseHeader(0));

            foreach (var configure in new Action<ScriptedCorsairUSBXpressTransport>[]
            {
                transport => transport.OpenResult      = false,
                transport => transport.FlushResult     = false,
                transport => transport.ConfigureResult = false,
                transport => transport.WriteResult     = false,
                transport => transport.WrittenLengthAdjustment = -1,
                transport => transport.ReadResult      = false,
                transport => transport.RawReadResponse = new byte[] { 0xA8 },
                transport => transport.RawReadResponse = new byte[] { 0, 0x55, 0x55, 0x55, 0x55 },
                transport => transport.RawReadResponse = new byte[] { 0xA8, 0, 0, 0, 0 },
                transport => transport.RawReadResponse = new byte[] { 0xA8, 0x56, 0x55, 0x55, 0x55 },
            })
            {
                var transport = new ScriptedCorsairUSBXpressTransport();
                configure(transport);

                using var controller = new CorsairLinkUSBXpressController(info, options, transport, _ => { });

                Assert.IsFalse(controller.Initialize());
                Assert.IsFalse(controller.ReadModel(out _));
                Assert.IsFalse(controller.ReadWord(0, 0, out _));
                Assert.IsFalse(controller.WriteByte(0, 0));
            }

            using var unsupportedController = new CorsairLinkUSBXpressController(
                new USBXpressDeviceInfo("unsupported", 0, 0, (USBXpressTransportKind)byte.MaxValue, 0, 0),
                options);

            Assert.IsFalse(unsupportedController.Initialize());
        }

        /// <summary>
        /// Verifies that a failed bridge exchange yields no model or register value. A later read on the same connection can still succeed.
        /// </summary>
        [TestMethod]
        public void CorsairUSBXpressBridgeDoesNotPublishValuesAfterFailedReads()
        {
            // Arrange
            var info      = new USBXpressDeviceInfo("fixture", PSUUSBVendorIDs.Corsair, PSUUSBProductIDs.CorsairAX850i);
            var options   = new PSUHardwareProviderOptions { IOTimeoutMilliseconds = 1 };
            var transport = new ScriptedCorsairUSBXpressTransport();

            using var accessMutex = CreateAccessMutex();
            options.CorsairLinkAccessMutex = accessMutex;

            using var controller = new CorsairLinkUSBXpressController(info, options, transport, _ => { });

            Assert.IsTrue(controller.Initialize());

            transport.DefaultBridgeStatus = new byte[] { 0xFE };

            // Act
            var failedModel = controller.ReadModel(out var unavailableModel);
            var failedWord  = controller.ReadWord(0, 0x8B, out var unavailableWord);
            var failedByte  = controller.ReadByte(0, 0x3B, out var unavailableByte);

            transport.DefaultBridgeStatus = null;
            transport.SetRegister(0x3B, 47);

            var modelRead = controller.ReadModel(out var model);
            var wordRead  = controller.ReadWord(0, 0x8B, out var word);
            var byteRead  = controller.ReadByte(0, 0x3B, out var value);

            // Assert
            Assert.IsFalse(failedModel);
            Assert.AreEqual(string.Empty, unavailableModel);
            Assert.IsFalse(failedWord);
            Assert.AreEqual((ushort)0, unavailableWord);
            Assert.IsFalse(failedByte);
            Assert.AreEqual((byte)0, unavailableByte);
            Assert.IsTrue(modelRead);
            Assert.AreEqual("TESTPSU", model);
            Assert.IsTrue(wordRead);
            Assert.AreEqual((ushort)0x1234, word);
            Assert.IsTrue(byteRead);
            Assert.AreEqual((byte)47, value);
        }

        /// <summary>
        /// Verifies the Corsair USBXpress PSU publishes telemetry and applies each fan-control mode.
        /// </summary>
        [TestMethod]
        public void CorsairUSBXpressPSUProcessesTelemetryAndFanControl()
        {
            // Arrange
            using var accessMutex = CreateAccessMutex();

            var options = new PSUHardwareProviderOptions
            {
                EnableFanControlWrites = true,
                IOTimeoutMilliseconds  = 1,
                CorsairLinkAccessMutex = accessMutex,
            };

            var info = new USBXpressDeviceInfo(
                "scripted-psu",
                PSUUSBVendorIDs.Corsair,
                PSUUSBProductIDs.CorsairAX850i);

            using var device = new CorsairLinkUSBXpressPSUDevice(
                info,
                options,
                new ScriptedCorsairUSBXpressTransport(),
                _ => { });

            // Act and assert
            Assert.IsTrue(device.Initialize());
            Assert.IsTrue(device.Refresh());

            Assert.IsNotEmpty(device.Sensors);

            Assert.HasCount(1, device.FanControls);

            var control = device.FanControls[0];

            Assert.IsTrue(device.TrySetManualFanDutyPercent(control, 50));
            Assert.IsTrue(device.TrySetFanControlMode(control, FanControlMode.ManualDuty));
            Assert.IsTrue(device.TrySetAutomaticFanControl(control));
            Assert.IsTrue(device.TrySetManualFanDutyPercent(control, 0));

            Assert.IsFalse(device.TrySetManualFanDutyPercent(null, 50));
            Assert.IsFalse(device.TrySetFanControlMode(null, FanControlMode.Automatic));
            Assert.IsFalse(device.TrySetFanControlMode(control, FanControlMode.Curve));
            Assert.IsFalse(device.TrySetAutomaticFanControl(null));
        }

        /// <summary>
        /// Verifies that USBXpress fan control refuses writes until the initial mode and duty can be captured for restoration.
        /// </summary>
        [TestMethod]
        public void CorsairUSBXpressPSUFanWritesRequireRecoverableManualState()
        {
            // Arrange
            var info      = new USBXpressDeviceInfo("fixture", PSUUSBVendorIDs.Corsair, PSUUSBProductIDs.CorsairAX850i);
            var options   = new PSUHardwareProviderOptions { EnableFanControlWrites = true, IOTimeoutMilliseconds = 10 };
            var transport = new ScriptedCorsairUSBXpressTransport();

            transport.SetRegister(0xF0, 1);
            transport.SetRegister(0x3B, byte.MaxValue);

            using var accessMutex = CreateAccessMutex();
            options.CorsairLinkAccessMutex = accessMutex;

            using var device = new CorsairLinkUSBXpressPSUDevice(info, options, transport, _ => { });

            Assert.IsTrue(device.Initialize());
            var fan = device.FanControls.Single();

            // Act
            var rejectedDuty = device.TrySetManualFanDutyPercent(fan, 80);
            var rejectedMode = device.TrySetFanControlMode(fan, FanControlMode.Automatic);
            var rejectedAuto = device.TrySetAutomaticFanControl(fan);
            var retainedMode = transport.GetRegister(0xF0);
            var retainedDuty = transport.GetRegister(0x3B);

            transport.SetRegister(0x3B, 42);

            var recovered = device.TrySetFanControlMode(fan, FanControlMode.Automatic);

            // Assert
            Assert.IsFalse(rejectedDuty);
            Assert.IsFalse(rejectedMode);
            Assert.IsFalse(rejectedAuto);
            Assert.AreEqual((byte)1, retainedMode);
            Assert.AreEqual(byte.MaxValue, retainedDuty);
            Assert.IsTrue(recovered);
            Assert.AreEqual(FanControlMode.Automatic, fan.CurrentMode);
        }

        /// <summary>
        /// Verifies that Corsair USBXpress disposal restores an initially manual mode and duty.
        /// </summary>
        [TestMethod]
        public void CorsairUSBXpressPSURestoresInitialManualFanControlState()
        {
            // Arrange
            using var accessMutex = CreateAccessMutex();

            var options = new PSUHardwareProviderOptions
            {
                EnableFanControlWrites = true,
                IOTimeoutMilliseconds  = 1,
                CorsairLinkAccessMutex = accessMutex,
            };

            var info = new USBXpressDeviceInfo(
                "scripted-psu-restore",
                PSUUSBVendorIDs.Corsair,
                PSUUSBProductIDs.CorsairAX850i);

            var transport = new ScriptedCorsairUSBXpressTransport();

            transport.SetRegister(0xF0, 1);
            transport.SetRegister(0x3B, 37);

            using var device = new CorsairLinkUSBXpressPSUDevice(info, options, transport, _ => { });

            Assert.IsTrue(device.Initialize());

            var control = device.FanControls.Single();

            Assert.AreEqual(FanControlMode.ManualDuty, control.CurrentMode);
            Assert.AreEqual(37.0, control.CurrentDutyPercent);

            // Act
            Assert.IsTrue(device.TrySetAutomaticFanControl(control));

            device.Dispose();

            // Assert
            Assert.AreEqual(1, transport.GetRegister(0xF0));
            Assert.AreEqual(37, transport.GetRegister(0x3B));
        }

        /// <summary>
        /// Verifies that unchanged enumeration reuses the refreshed PSU without raising a hardware change.
        /// </summary>
        [TestMethod]
        public void PSUProviderDiscoversAndReusesDevicesFromInjectedEnumerators()
        {
            // Arrange
            var hid = CreateDevice(
                "corsair-rmi",
                PSUUSBVendorIDs.Corsair,
                PSUUSBProductIDs.CorsairHX550i);

            var usb = new USBXpressDeviceInfo(
                "missing-usb",
                PSUUSBVendorIDs.Corsair,
                0);

            var serial = new SerialDeviceInfo
            {
                HardwareID = "VID_04D8&PID_000A",
                PortName   = string.Empty
            };

            var enumerator = new ScriptedPSUDeviceEnumerator
            {
                HIDDevices       = new[] { hid },
                USBXpressDevices = new[] { usb },
                SerialDevices    = new[] { serial },
            };

            using var accessMutex = CreateAccessMutex();

            using var provider    = new PSUHardwareProvider(
                new PSUHardwareProviderOptions
                {
                    IOTimeoutMilliseconds  = 1,
                    HIDConnectionFactory   = new ScriptedConnectionFactory(),
                    CorsairLinkAccessMutex = accessMutex,
                },
                enumerator,
                enumerator,
                enumerator);

            int changeCount = 0;

            provider.HardwareChanged += (_, _) => changeCount++;

            // Act
            var first  = provider.DiscoverPSUHardware();
            var second = provider.DiscoverPSUHardware();
            var common = provider.DiscoverHardware();

            // Assert
            Assert.HasCount(1, first);
            Assert.IsTrue(first[0].LastRefreshSucceeded);

            Assert.HasCount(1, second);
            Assert.AreSame(first[0], second[0]);

            Assert.AreEqual(second.Count, common.Count);
            Assert.AreEqual(0, changeCount);
            Assert.AreEqual(second.Count, provider.Hardware.Count);

            provider.Dispose();
            provider.Dispose();
        }

        /// <summary>
        /// Verifies USBXpress identity parsing and Linux transport validation using synthetic devices.
        /// </summary>
        [TestMethod]
        public void USBXpressMetadataAndLinuxTransportValidateAllBoundaryInputs()
        {
            // Arrange
            var supportedProducts = new[]
            {
                PSUUSBProductIDs.CorsairLinkUSBComDongleRevision1,
                PSUUSBProductIDs.CorsairLinkUSBComDongleRevision2,
                PSUUSBProductIDs.CorsairAX1500iOrLinkUSBComDongleRevision3,
                PSUUSBProductIDs.CorsairAX850i,
                PSUUSBProductIDs.CorsairAX1000i,
                PSUUSBProductIDs.CorsairAX1300i,
                PSUUSBProductIDs.CorsairAX1600i
            };

            // Act and assert
            foreach (var productID in supportedProducts)
            {
                Assert.IsTrue(USBXpressDeviceInfo.IsSupported(PSUUSBVendorIDs.Corsair, productID));
            }

            Assert.IsFalse(USBXpressDeviceInfo.IsSupported(1, supportedProducts[0]));
            Assert.IsFalse(USBXpressDeviceInfo.IsSupported(PSUUSBVendorIDs.Corsair, 1));

            Assert.ThrowsExactly<ArgumentNullException>(() => new USBXpressDeviceInfo(null, 1, 1));

            var info = new USBXpressDeviceInfo("usb:001:002", PSUUSBVendorIDs.Corsair, supportedProducts[0], USBXpressTransportKind.LibUsb, 1, 2);

            Assert.AreEqual((byte)1            , info.BusNumber    );
            Assert.AreEqual((byte)2            , info.DeviceAddress);
            Assert.AreEqual("VID_1B1C&PID_1C00", info.HardwareID   );

            Assert.IsNull(LinuxUSBXpressDevice.Open(null, 1));
            Assert.IsNull(LinuxUSBXpressDevice.Open(new USBXpressDeviceInfo("invalid", 1, 1), 1));
            Assert.IsNull(LinuxUSBXpressDevice.Open(info, 0));

            var linuxDevice = new LinuxUSBXpressDevice(new TestLibUsbApi(), IntPtr.Zero, IntPtr.Zero, false);

            Assert.IsFalse(linuxDevice.IsOpen);
            Assert.IsFalse(linuxDevice.Flush(1));
            Assert.IsFalse(linuxDevice.ReadAtLeast(new byte[4], 1, 1, out _));
            Assert.IsFalse(linuxDevice.Write(new byte[4], 1, out _));

            linuxDevice.Dispose();

            foreach (var path in new[] { null, string.Empty, "VID_", "VID_ZZZZ", "VID_1B1C&PID_1C00" })
            {
                var parsed = USBXpressDeviceEnumerator.TryParseDeviceID(path, "VID_", out _);

                Assert.AreEqual(path == "VID_1B1C&PID_1C00", parsed);
            }
        }

        /// <summary>
        /// Verifies that the matching Linux TTY takes precedence. Other USB products remain discoverable.
        /// </summary>
        [TestMethod]
        public void USBXpressLinuxDiscovery_PrefersMatchingSerialTransport()
        {
            // Arrange
            const int serialProductID = PSUUSBProductIDs.CorsairAX850i;
            var serialDevices = new[]
            {
                new SerialDeviceInfo { PortName = "fixture-tty", HardwareID = $"VID_{PSUUSBVendorIDs.Corsair:X4}&PID_{serialProductID:X4}" },
                new SerialDeviceInfo { PortName = "invalid-tty", HardwareID = $"VID_{PSUUSBVendorIDs.Corsair:X4}&PID_BAD" },
            };
            var unusedUSB = new USBXpressDeviceInfo("fixture-duplicate", PSUUSBVendorIDs.Corsair, serialProductID, USBXpressTransportKind.LibUsb, 1, 2);
            var otherUSB  = new USBXpressDeviceInfo("fixture-usb", PSUUSBVendorIDs.Corsair, PSUUSBProductIDs.CorsairAX1600i, USBXpressTransportKind.LibUsb, 1, 3);

            // Act
            var devices = USBXpressDeviceEnumerator.MergeLinuxDevices(serialDevices, new[] { unusedUSB, otherUSB });

            // Assert
            Assert.HasCount(2, devices);
            Assert.AreEqual("fixture-tty"                   , devices[0].DevicePath   );
            Assert.AreEqual(USBXpressTransportKind.SerialPort, devices[0].TransportKind);
            Assert.AreEqual(serialProductID                  , devices[0].ProductID    );
            Assert.AreSame(otherUSB, devices[1]);
        }

        /// <summary>
        /// Verifies Linux USB enumeration, opening, configuration, bulk I/O, and disposal with a scripted libusb API.
        /// </summary>
        [TestMethod]
        public void LinuxUSBXpressDeviceProcessesSuccessfulNativeLifecycle()
        {
            // Act and assert
            var api     = new TestLibUsbApi();
            var devices = LinuxUSBXpressDevice.EnumerateDevices(api);
            var info    = devices.Single();

            Assert.AreEqual("usb:001:002", info.DevicePath);

            using var device = LinuxUSBXpressDevice.Open(info, 100, api);

            Assert.IsNotNull(device);

            Assert.IsTrue(device.IsOpen);
            Assert.IsTrue(device.Flush(100));

            var buffer        = new byte[4];
            var bulkTransfers = api.BulkTransferCallCount;

            Assert.IsTrue(device.ReadAtLeast(buffer, buffer.Length, int.MaxValue, out var bytesRead));
            Assert.AreEqual(buffer.Length, bytesRead);
            Assert.AreEqual(bulkTransfers + 1, api.BulkTransferCallCount);

            Assert.IsTrue(device.Write(new byte[] { 1, 2, 3 }, 100, out var bytesWritten));
            Assert.AreEqual(3, bytesWritten);
            Assert.AreEqual(bulkTransfers + 2, api.BulkTransferCallCount);
        }

        /// <summary>
        /// Verifies that libusb enumeration and opening cleanly handle every native failure stage.
        /// </summary>
        [TestMethod]
        public void LinuxUSBXpressDeviceHandlesNativeFailureStages()
        {
            // Arrange
            var info = CreateLinuxUSBXpressInfo();

            // Act and assert
            foreach (var exception in new Exception[]
            {
                new DllNotFoundException(),
                new EntryPointNotFoundException(),
                new BadImageFormatException(),
            })
            {
                var api = new TestLibUsbApi { InitializationException = exception };

                Assert.IsEmpty(LinuxUSBXpressDevice.EnumerateDevices(api));

                Assert.IsNull(LinuxUSBXpressDevice.Open(info, 1, api));
            }

            var initializationFailure = new TestLibUsbApi { InitializeResult = -1 };

            Assert.IsEmpty(LinuxUSBXpressDevice.EnumerateDevices(initializationFailure));

            Assert.IsNull(LinuxUSBXpressDevice.Open(info, 1, initializationFailure));

            var listFailure = new TestLibUsbApi { DeviceCount = -1 };

            Assert.IsEmpty(LinuxUSBXpressDevice.EnumerateDevices(listFailure));

            Assert.IsNull(LinuxUSBXpressDevice.Open(info, 1, listFailure));

            Assert.IsNull(LinuxUSBXpressDevice.Open(info, 1, new TestLibUsbApi { BusNumber = 9 }));
            Assert.IsNull(LinuxUSBXpressDevice.Open(info, 1, new TestLibUsbApi { OpenDeviceResult = -1 }));
            Assert.IsNull(LinuxUSBXpressDevice.Open(info, 1, new TestLibUsbApi { DetachKernelDriverResult = -1 }));
            Assert.IsNull(LinuxUSBXpressDevice.Open(info, 1, new TestLibUsbApi { ClaimInterfaceResult = -1 }));
            Assert.IsNull(LinuxUSBXpressDevice.Open(info, 1, new TestLibUsbApi { ControlTransferResult = -1 }));
            Assert.IsNull(LinuxUSBXpressDevice.Open(info, 1, new TestLibUsbApi { FailingControlRequest = 0x12 }));

            var bulkFailure = new TestLibUsbApi();

            using var device = LinuxUSBXpressDevice.Open(info, 1, bulkFailure);

            Assert.IsNotNull(device);

            var bulkTransfers = bulkFailure.BulkTransferCallCount;

            bulkFailure.TransferBulkResult = -1;

            Assert.IsFalse(device.ReadAtLeast(new byte[2], 2, int.MaxValue, out _));
            Assert.AreEqual(bulkTransfers + 1, bulkFailure.BulkTransferCallCount);

            bulkFailure.TransferBulkResult = -7;

            Assert.IsFalse(device.ReadAtLeast(new byte[2], 2, int.MaxValue, out _));
            Assert.AreEqual(bulkTransfers + 2, bulkFailure.BulkTransferCallCount);

            Assert.IsFalse(device.Write(new byte[2], 10, out _));
            Assert.AreEqual(bulkTransfers + 3, bulkFailure.BulkTransferCallCount);
        }

        /// <summary>
        /// Verifies provider option validation rejects unusable timeout and fan thresholds.
        /// </summary>
        [TestMethod]
        public void PSUProviderValidatesEveryOptionBoundary()
        {
            // Arrange
            var enumerator = new ScriptedPSUDeviceEnumerator();

            // Act / Assert
            Assert.ThrowsExactly<ArgumentNullException>(() => new PSUHardwareProvider(null));
            Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => new PSUHardwareProvider(
                new PSUHardwareProviderOptions { IOTimeoutMilliseconds = 0 }));

            // Verify that both fan control options reject the duty cycle endpoints.
            foreach (var threshold in new[] { 0, 100 })
            {
                Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => new PSUHardwareProvider(
                    new PSUHardwareProviderOptions { CorsairHIDZeroRPMDutyThresholdPercent = threshold }));
                Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => new PSUHardwareProvider(
                    new PSUHardwareProviderOptions { CorsairUSBXpressZeroRPMDutyThresholdPercent = threshold }));
            }

            using var provider = new PSUHardwareProvider(
                new PSUHardwareProviderOptions
                {
                    IncludeHIDDevices       = false,
                    IncludeSerialDevices    = false,
                    IncludeUSBXpressDevices = false,
                    IOTimeoutMilliseconds   = 1,
                },
                enumerator,
                enumerator,
                enumerator);

            Assert.IsEmpty(provider.DiscoverPSUHardware());
        }

        /// <summary>
        /// Verifies the shared HID exchange helpers across success, validation, and transport-failure paths.
        /// </summary>
        [TestMethod]
        public void HIDDeviceBaseCoversExchangeReadWriteAndValidationPaths()
        {
            // Arrange
            var connection      = new SwitchablePSUHIDConnection(() => new ScriptedPSUStream("accessor", 0));

            // Act and assert
            using var device = new HIDPSUDeviceBaseAccessor(CreateDevice("accessor"), connection);

            Assert.IsTrue(device.ExchangeCommandPair(0x31, 0x33, out var payload));
            Assert.IsNotNull(payload);

            Assert.IsTrue(device.Exchange(new byte[] { 0, 1, 2 }, 3, value => value[1] == 1, 1, out _));

            Assert.IsFalse(device.Exchange(new byte[9000], 1, null, 1, out _));
            Assert.IsFalse(device.Exchange(new byte[] { 0, 1, 2 }, 3, _ => false, 1, out _));

            using var stream = new ScriptedPSUStream("accessor", 0);

            Assert.IsTrue(device.ExchangeWithPreamble(
                stream,
                new byte[] { 0, 1, 2 },
                new byte[] { 0, 3, 4 },
                out _));

            Assert.ThrowsExactly<ArgumentNullException>(() => device.ExchangeWithPreamble(
                null,
                new byte[] { 0 },
                new byte[] { 0 },
                out _));

            connection.CreateStream = () => new ScriptedPSUStream("cooler-master", 0);

            Assert.IsTrue(device.Read(5, out _));
            Assert.IsTrue(device.ReadReports(2, 17, 5, (_, _) => true));

            Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => device.ReadReports(-1, 1, 1, (_, _) => true));
            Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => device.ReadReports(1, 1, 2, (_, _) => true));
            Assert.ThrowsExactly<ArgumentNullException>(() => device.ReadReports(1, 1, 1, null));

            connection.CreateStream = () => new ScriptedPSUStream("accessor", 0);

            Assert.IsTrue(device.Write(new byte[] { 1, 2, 3 }));

            Assert.ThrowsExactly<ArgumentNullException>(() => device.Write(null));

            foreach (var exception in new Exception[]
            {
                new IOException(),
                new TimeoutException(),
                new UnauthorizedAccessException()
            })
            {
                connection.CreateStream = () => new ThrowingPSUStream(exception);

                using var failingStream = new ThrowingPSUStream(exception);

                Assert.IsFalse(device.Exchange(new byte[] { 0 }, 1, null, 1, out _));
                Assert.IsFalse(device.ExchangeWithPreamble(out _));
                Assert.IsFalse(device.ExchangeWithPreamble(
                    failingStream,
                    new byte[] { 0 },
                    new byte[] { 0 },
                    out _));
                Assert.IsFalse(device.Read(1, out _));
                Assert.IsFalse(device.ReadReports(1, 1, 1, (_, _) => true));
                Assert.IsFalse(device.Write(new byte[] { 0 }));
            }

            connection.CanOpen = false;

            Assert.IsFalse(device.Exchange(new byte[] { 0 }, 1, null, 1, out _));
            Assert.IsFalse(device.Read(1, out _));
            Assert.IsFalse(device.ReadReports(1, 1, 1, (_, _) => true));
            Assert.IsFalse(device.Write(new byte[] { 0 }));
        }

        /// <summary>
        /// Verifies Corsair Link validation and transport failure handling using a simulated controller.
        /// </summary>
        [TestMethod]
        public void CorsairLinkControllerRejectsInvalidAndFailedExchanges()
        {
            // Arrange
            var device          = CreateDevice("corsair-link-errors");
            var options         = new PSUHardwareProviderOptions { IOTimeoutMilliseconds = 1 };

            // Act and assert
            Assert.ThrowsExactly<ArgumentNullException>(() => new CorsairLinkController(null, options, false));
            Assert.ThrowsExactly<ArgumentNullException>(() => new CorsairLinkController(device, null, false));

            var connection = new SwitchablePSUHIDConnection(() => new MemoryStream())
            {
                InputReportLength  = 1,
                OutputReportLength = 1,
            };

            options.HIDConnectionFactory = new FixedPSUHIDConnectionFactory(connection);

            var controller = new CorsairLinkController(device, options, true, _ => { });

            Assert.AreSame(device, controller.Device);

            Assert.IsFalse(controller.ReadChannelTypes(out _));
            Assert.IsFalse(controller.ReadModel(8, out _));
            Assert.IsFalse(controller.ReadWord(8, 0, 0, out _));

            connection.InputReportLength  = 65;
            connection.OutputReportLength = 65;
            connection.CanOpen            = false;
            controller                    = new CorsairLinkController(device, options, false, _ => { });

            Assert.IsFalse(controller.ReadChannelTypes(out _));
            Assert.IsFalse(controller.ReadModel(0, out _));
            Assert.IsFalse(controller.ReadWord(0, 0, 0, out _));

            connection.CanOpen = true;

            foreach (var exception in new Exception[]
            {
                new IOException(),
                new TimeoutException(),
                new UnauthorizedAccessException(),
            })
            {
                connection.CreateStream = () => new ThrowingPSUStream(exception);
                controller              = new CorsairLinkController(device, options, false, _ => { });

                Assert.IsFalse(controller.ReadChannelTypes(out _));
            }

            connection.CreateStream = () => new MemoryStream();
            controller              = new CorsairLinkController(device, options, false, _ => { });

            Assert.IsFalse(controller.ReadChannelTypes(out _));
        }

        /// <summary>
        /// Verifies continued PSU discovery through remaining transports after one fails.
        /// </summary>
        [TestMethod]
        public void PSUProviderIsolatesEnumeratorFailures()
        {
            // Arrange
            var enumerator = new ScriptedPSUDeviceEnumerator { FailEnumeration = true };

            using var provider = new PSUHardwareProvider(
                new PSUHardwareProviderOptions { IOTimeoutMilliseconds = 1 },
                enumerator,
                enumerator,
                enumerator);

            // Act
            var hardware = provider.DiscoverPSUHardware();

            // Assert
            Assert.IsEmpty(hardware);
        }

        #endregion

        #region Private

        /// <summary>
        /// Creates a Corsair Link access mutex unique to one test case.
        /// </summary>
        /// <returns>The mutex used by the scripted device.</returns>
        private static WorldMutex CreateAccessMutex()
        {
            return new WorldMutex($"BlackSharp.PSU.Tests.{Guid.NewGuid():N}");
        }

        private static HIDDevice CreateDevice(string path)
        {
            return new HIDDevice(path, 8192, 8192, 8192);
        }

        private static USBXpressDeviceInfo CreateLinuxUSBXpressInfo()
        {
            return new USBXpressDeviceInfo(
                "usb:001:002",
                PSUUSBVendorIDs.Corsair,
                PSUUSBProductIDs.CorsairAX1600i,
                USBXpressTransportKind.LibUsb,
                1,
                2);
        }

        private static HIDDevice CreateDevice(string path, int vendorID, int productID)
        {
            return (HIDDevice)Activator.CreateInstance(
                typeof(HIDDevice),
                BindingFlags.Instance | BindingFlags.NonPublic,
                null,
                new object[]
                {
                    path,
                    path,
                    vendorID,
                    productID,
                    0,
                    null,
                    "Test",
                    "Test PSU",
                    "TEST-SERIAL",
                    8192,
                    8192,
                    8192,
                    true
                },
                null);
        }

        #endregion

        #region Nested Types

        /// <summary>
        /// Associates a HID identity with its expected PSU type.
        /// </summary>
        private readonly struct HidProtocolCase
        {
            #region Constructor

            /// <summary>
            /// Creates a value that associates a HID identity with its expected PSU type.
            /// </summary>
            /// <param name="vendorID">The USB vendor identifier.</param>
            /// <param name="productID">The USB product identifier.</param>
            /// <param name="deviceType">The expected PSU device type.</param>
            public HidProtocolCase(int vendorID, int productID, Type deviceType)
            {
                VendorID   = vendorID;
                ProductID  = productID;
                DeviceType = deviceType;
            }

            #endregion

            #region Properties

            /// <summary>
            /// Gets the USB vendor identifier.
            /// </summary>
            public int VendorID { get; }

            /// <summary>
            /// Gets the USB product identifier.
            /// </summary>
            public int ProductID { get; }

            /// <summary>
            /// Gets the expected PSU device type.
            /// </summary>
            public Type DeviceType { get; }

            #endregion
        }

        /// <summary>
        /// Creates a new scripted report connection for each HID path.
        /// </summary>
        private sealed class ScriptedConnectionFactory : IPSUHIDConnectionFactory
        {
            #region Public

            /// <inheritdoc/>
            public IHIDReportConnection Create(HIDDevice device, int timeoutMilliseconds)
            {
                return new ScriptedPSUHIDConnection(device.DevicePath);
            }

            #endregion
        }

        sealed class ScriptedPSUHIDConnection : IHIDReportConnection
        {
            #region Constructor

            public ScriptedPSUHIDConnection(string devicePath)
            {
                _devicePath = devicePath;
            }

            #endregion

            #region Fields

            readonly string _devicePath;

            readonly Dictionary<byte, byte> _registers = new();

            int             _openCount;

            #endregion

            #region Properties

            public int InputReportLength { get; set; } = 8192;

            public int OutputReportLength { get; set; } = 8192;

            /// <summary>
            /// Gets or sets the model text returned with the RMi handshake.
            /// </summary>
            public string ModelName { get; set; }

            /// <summary>
            /// Gets or sets the command register whose writes the simulated device rejects.
            /// </summary>
            public byte? RejectedWriteRegister { get; set; }

            /// <summary>
            /// Gets or sets the unsolicited Cooler Master ASCII telemetry frames.
            /// </summary>
            public string[] Telemetry { get; set; }

            #endregion

            #region Public

            public bool TryOpenStream(out Stream stream)
            {
                stream = new ScriptedPSUStream(_devicePath, _openCount++, _registers)
                {
                    ModelName             = ModelName,
                    RejectedWriteRegister = RejectedWriteRegister,
                    Telemetry             = Telemetry,
                };

                return true;
            }

            public byte GetRegister(byte register)
            {
                return _registers.TryGetValue(register, out var value) ? value : (byte)0;
            }

            public void SetRegister(byte register, byte value)
            {
                _registers[register] = value;
            }

            #endregion
        }

        sealed class ScriptedPSUStream : Stream
        {
            #region Constructor

            public ScriptedPSUStream(string devicePath, int batch)
                : this(devicePath, batch, new Dictionary<byte, byte>())
            {
            }

            public ScriptedPSUStream(string devicePath, int batch, Dictionary<byte, byte> registers)
            {
                _devicePath = devicePath;
                _batch      = batch;
                _registers  = registers;
            }

            #endregion

            #region Fields

            readonly string _devicePath;

            readonly int    _batch;

            readonly Dictionary<byte, byte> _registers;

            byte[]          _lastWrite;

            int             _readCount;

            #endregion

            #region Properties

            public override bool CanRead => true;

            public override bool CanSeek => false;

            public override bool CanWrite => true;

            public override long Length => throw new NotSupportedException();

            /// <summary>
            /// Gets or sets the model text supplied in the RMi handshake response.
            /// </summary>
            public string ModelName { get; set; }

            /// <summary>
            /// Gets or sets the register that must return a rejected write response.
            /// </summary>
            public byte? RejectedWriteRegister { get; set; }

            /// <summary>
            /// Gets or sets the unsolicited Cooler Master ASCII telemetry frames.
            /// </summary>
            public string[] Telemetry { get; set; }

            public override long Position
            {
                get => throw new NotSupportedException();
                set => throw new NotSupportedException();
            }

            #endregion

            #region Public

            public override void Flush()
            {
            }

            public override int Read(byte[] buffer, int offset, int count)
            {
                var response = _lastWrite == null
                    ? CreateUnsolicitedReport()
                    : CreateCommandResponse();

                _readCount++;

                if (response.Length == 0)
                {
                    return 0;
                }

                var copyLength = Math.Min(count, response.Length);

                Buffer.BlockCopy(response, 0, buffer, offset, copyLength);

                return copyLength;
            }

            public override long Seek(long offset, SeekOrigin origin)
            {
                throw new NotSupportedException();
            }

            public override void SetLength(long value)
            {
                throw new NotSupportedException();
            }

            public override void Write(byte[] buffer, int offset, int count)
            {
                _lastWrite = new byte[count];

                Buffer.BlockCopy(buffer, offset, _lastWrite, 0, count);

                if (_devicePath == "corsair-rmi"
                 && _lastWrite.Length >= 4
                 && _lastWrite[1] == 0x02
                 && _lastWrite[2] != RejectedWriteRegister)
                {
                    _registers[_lastWrite[2]] = _lastWrite[3];
                }
            }

            #endregion

            #region Private

            private byte[] CreateCommandResponse()
            {
                var response = new byte[8192];

                Buffer.BlockCopy(_lastWrite, 0, response, 0, Math.Min(_lastWrite.Length, response.Length));

                if (_devicePath.StartsWith("msi-", StringComparison.Ordinal)
                 && _lastWrite.Length >= 3
                 && _lastWrite[1] == 0xFA
                 && _lastWrite[2] == 0x51)
                {
                    var model = _devicePath switch
                    {
                        "msi-ai1600t"  => "MEG Ai1600T PCIE5",
                        "msi-ai1600ts" => "MEG AI1600TS",
                        _              => "MEG Ai1300P PCIE5"
                    };

                    Encoding.ASCII.GetBytes(model).CopyTo(response, 3);
                }

                if (_devicePath == "corsair-rmi"
                 && _lastWrite.Length >= 4
                 && _lastWrite[1] == 0x03)
                {
                    response[3] = _registers.TryGetValue(_lastWrite[2], out var value) ? value : (byte)0;
                }

                if (_devicePath == "corsair-rmi" && _lastWrite[1] == 0xFE && ModelName != null)
                {
                    Encoding.ASCII.GetBytes(ModelName).CopyTo(response, 3);
                }

                if (_devicePath == "corsair-rmi" && _lastWrite[1] == 0x02 && _lastWrite[2] == RejectedWriteRegister)
                {
                    response[2] = 0xFE;
                }

                if (_devicePath == "corsair-link" && _lastWrite.Length >= 4)
                {
                    var command = _lastWrite[2] & 0x0F;

                    if (command == 0x0F)
                    {
                        response[3] = 1;
                    }
                    else if (command == 0x0B)
                    {
                        response[3] = 4;
                        Encoding.ASCII.GetBytes("TEST").CopyTo(response, 4);
                    }
                    else if (command == 0x07)
                    {
                        response[3] = 0;
                    }
                    else if (command == 0x09)
                    {
                        response[3] = 0x34;
                        response[4] = 0x12;
                    }
                }

                return response;
            }

            private byte[] CreateUnsolicitedReport()
            {
                if (Telemetry != null)
                {
                    return _readCount < Telemetry.Length ? Encoding.ASCII.GetBytes(Telemetry[_readCount]) : Array.Empty<byte>();
                }

                if (_devicePath == "cooler-master")
                {
                    var reports = new[]
                    {
                        Encoding.ASCII.GetBytes("0[V112.0]"),
                        Encoding.ASCII.GetBytes("0[I12.0]"),
                        Encoding.ASCII.GetBytes("0[T140.0]"),
                        Encoding.ASCII.GetBytes("0[P2100/90]")
                    };

                    return _readCount < reports.Length ? reports[_readCount] : Array.Empty<byte>();
                }

                if (_devicePath == "cooler-master-x")
                {
                    var packetType = 3 + ((_batch * 2 + _readCount) % 4);
                    var report     = new byte[packetType == 3 ? 23 : 3];

                    report[0] = checked((byte)packetType);

                    return report;
                }

                return Array.Empty<byte>();
            }

            #endregion
        }

        sealed class ScriptedCorsairUSBXpressTransport : ICorsairLinkUSBXpressTransport
        {
            #region Fields

            static readonly byte[] s_encodeTable =
            {
                0x55, 0x56, 0x59, 0x5A, 0x65, 0x66, 0x69, 0x6A,
                0x95, 0x96, 0x99, 0x9A, 0xA5, 0xA6, 0xA9, 0xAA
            };

            byte[] _lastPacket = Array.Empty<byte>();

            byte   _stagedRegister;

            readonly Dictionary<byte, byte> _registers = new();

            #endregion

            #region Properties

            public bool ConfigureResult { get; set; } = true;

            public bool FlushResult { get; set; } = true;

            public bool OpenResult { get; set; } = true;

            public byte[] RawReadResponse { get; set; }

            public bool ReadResult { get; set; } = true;

            public int WrittenLengthAdjustment { get; set; }

            public bool WriteResult { get; set; } = true;

            public bool IsOpen { get; private set; }

            /// <summary>
            /// Gets the bridge status responses returned before the default response.
            /// </summary>
            public Queue<byte[]> BridgeStatuses { get; } = new();

            /// <summary>
            /// Gets or sets the bridge response used after the scripted status queue is exhausted.
            /// </summary>
            public byte[] DefaultBridgeStatus { get; set; }

            /// <summary>
            /// Gets the number of replies requested for the bridge status command.
            /// </summary>
            public int BridgeStatusReads { get; private set; }

            #endregion

            #region Public

            public void Dispose()
            {
                IsOpen = false;
            }

            public bool Open()
            {
                IsOpen = OpenResult;

                return OpenResult;
            }

            public byte GetRegister(byte register)
            {
                return _registers.TryGetValue(register, out var value) ? value : (byte)0;
            }

            public void SetRegister(byte register, byte value)
            {
                _registers[register] = value;
            }

            public bool Flush()
            {
                return FlushResult;
            }

            public bool Configure()
            {
                return ConfigureResult;
            }

            public bool Read(byte[] buffer, int minimumLength, out int bytesReturned)
            {
                if (!ReadResult)
                {
                    bytesReturned = 0;

                    return false;
                }

                if (RawReadResponse != null)
                {
                    bytesReturned = Math.Min(buffer.Length, RawReadResponse.Length);

                    Buffer.BlockCopy(RawReadResponse, 0, buffer, 0, bytesReturned);

                    return bytesReturned >= minimumLength;
                }

                byte[] payload;

                if (_lastPacket.Length > 0 && _lastPacket[0] == 0x11)
                {
                    payload = new byte[] { 0, 0 };
                }
                else if (_lastPacket.Length > 0 && _lastPacket[0] == 0x12)
                {
                    ++BridgeStatusReads;

                    var bridgeStatus = BridgeStatuses.Count > 0 ? BridgeStatuses.Dequeue() : DefaultBridgeStatus;

                    if (bridgeStatus != null)
                    {
                        bytesReturned = Math.Min(buffer.Length, bridgeStatus.Length);

                        Buffer.BlockCopy(bridgeStatus, 0, buffer, 0, bytesReturned);
                        return bytesReturned >= minimumLength;
                    }

                    payload = new byte[] { 0 };
                }
                else if (_lastPacket.Length >= 3 && _lastPacket[0] == 0x08 && _lastPacket[1] == 0x07)
                {
                    var length = _lastPacket[2];

                    payload = new byte[length];

                    if (_stagedRegister == 0x9A)
                    {
                        Encoding.ASCII.GetBytes("TESTPSU").CopyTo(payload, 0);
                    }
                    else if (payload.Length == 1)
                    {
                        payload[0] = GetRegister(_stagedRegister);
                    }
                    else if (payload.Length >= 2)
                    {
                        payload[0] = 0x34;
                        payload[1] = 0x12;
                    }
                }
                else
                {
                    payload = Array.Empty<byte>();
                }

                var response = EncodeResponse(payload);

                bytesReturned = Math.Min(buffer.Length, response.Length);

                Buffer.BlockCopy(response, 0, buffer, 0, bytesReturned);

                return bytesReturned >= minimumLength;
            }

            public bool Write(byte[] data, out int bytesWritten)
            {
                if (!WriteResult)
                {
                    bytesWritten = 0;

                    return false;
                }

                _lastPacket = DecodePacket(data);

                if (_lastPacket.Length >= 7 && _lastPacket[0] == 0x13 && _lastPacket[1] == 0x03)
                {
                    _stagedRegister = _lastPacket[6];
                }

                if (_lastPacket.Length >= 6 && _lastPacket[0] == 0x13 && _lastPacket[1] == 0x01)
                {
                    _registers[_lastPacket[4]] = _lastPacket[5];
                }

                bytesWritten = data.Length + WrittenLengthAdjustment;

                return true;
            }

            #endregion

            #region Private

            private static byte[] DecodePacket(byte[] encoded)
            {
                if (encoded == null || encoded.Length < 4)
                {
                    return Array.Empty<byte>();
                }

                var result = new byte[(encoded.Length - 2) / 2];

                for (int index = 0; index < result.Length; ++index)
                {
                    var low  = Array.IndexOf(s_encodeTable, encoded[1 + index * 2]);
                    var high = Array.IndexOf(s_encodeTable, encoded[2 + index * 2]);

                    if (low < 0 || high < 0)
                    {
                        return Array.Empty<byte>();
                    }

                    result[index] = (byte)(low | high << 4);
                }

                return result;
            }

            private static byte[] EncodeResponse(byte[] payload)
            {
                var response = new byte[payload.Length * 2 + 1];

                response[0] = 0xA8;

                for (int index = 0; index < payload.Length; ++index)
                {
                    response[1 + index * 2] = s_encodeTable[payload[index] & 0x0F];
                    response[2 + index * 2] = s_encodeTable[payload[index] >> 4];
                }

                return response;
            }

            #endregion
        }

        sealed class HIDPSUDeviceBaseAccessor : HIDPSUDeviceBase
        {
            #region Constructor

            public HIDPSUDeviceBaseAccessor(HIDDevice device, IHIDReportConnection connection)
                : base(device,
                      new PSUHardwareProviderOptions
                      {
                          IOTimeoutMilliseconds = 1,
                          HIDConnectionFactory  = new FixedPSUHIDConnectionFactory(connection)
                      }, "Test", "Test", PSUEnums.PSUProtocol.Unknown)
            {
            }

            #endregion

            #region Public

            public override bool Refresh()
            {
                return true;
            }

            public bool ExchangeCommandPair(byte command, byte subcommand, out byte[] payload)
            {
                return TryExchangeCommandPair(command, subcommand, 0, out payload);
            }

            public bool Exchange(byte[] request, int minimumLength, Func<byte[], bool> validator, int retries, out byte[] response)
            {
                return TryExchange(request, minimumLength, validator, retries, 0, out response);
            }

            public bool ExchangeWithPreamble(Stream stream, byte[] preamble, byte[] request, out byte[] response)
            {
                return TryExchangeWithPreamble(stream, preamble, 3, null, request, 3, null, 1, 1, out response);
            }

            public bool ExchangeWithPreamble(out byte[] response)
            {
                return TryExchangeWithPreamble(
                    new byte[] { 0 },
                    1,
                    null,
                    new byte[] { 0 },
                    1,
                    null,
                    1,
                    1,
                    out response);
            }

            public bool Read(int minimumLength, out byte[] response)
            {
                return TryRead(minimumLength, out response);
            }

            public bool ReadReports(int maximumCount, int bufferLength, int minimumLength, Func<byte[], int, bool> parser)
            {
                return ReadAvailableReports(maximumCount, bufferLength, minimumLength, parser);
            }

            public bool Write(byte[] request)
            {
                return TryWrite(request);
            }

            #endregion
        }

        sealed class SwitchablePSUHIDConnection : IHIDReportConnection
        {
            #region Constructor

            public SwitchablePSUHIDConnection(Func<Stream> createStream)
            {
                CreateStream = createStream;
            }

            #endregion

            #region Properties

            public bool CanOpen { get; set; } = true;

            public Func<Stream> CreateStream { get; set; }

            public int InputReportLength { get; set; } = 8192;

            public int OutputReportLength { get; set; } = 8192;

            #endregion

            #region Public

            public bool TryOpenStream(out Stream stream)
            {
                stream = CanOpen ? CreateStream() : null;

                return CanOpen;
            }

            #endregion
        }

        sealed class ThrowingPSUStream : Stream
        {
            #region Constructor

            public ThrowingPSUStream(Exception exception)
            {
                _exception = exception;
            }

            #endregion

            #region Fields

            readonly Exception _exception;

            #endregion

            #region Properties

            public override bool CanRead => true;

            public override bool CanSeek => false;

            public override bool CanWrite => true;

            public override long Length => 0;

            public override long Position { get; set; }

            #endregion

            #region Public

            public override void Flush() { }

            public override int Read(byte[] buffer, int offset, int count) => throw _exception;

            public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();

            public override void SetLength(long value) => throw new NotSupportedException();

            public override void Write(byte[] buffer, int offset, int count) => throw _exception;

            #endregion
        }

        #endregion
    }
}
