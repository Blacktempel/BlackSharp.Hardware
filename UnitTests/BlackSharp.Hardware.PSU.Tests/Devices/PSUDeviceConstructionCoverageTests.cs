// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.PSU.Devices;
using BlackSharp.Hardware.PSU.Enums;
using BlackSharp.Hardware.PSU.Models;
using BlackSharp.Hardware.PSU.Protocols;
using BlackSharp.Hardware.PSU.Provider;
using BlackSharp.IO.HID;
using BlackSharp.IO.Ports.Models;

namespace BlackSharp.Hardware.PSU.Tests.Devices
{
    /// <summary>
    /// Verifies protocol model construction and safe behavior when a physical transport is unavailable.
    /// </summary>
    [TestClass]
    [DoNotParallelize]
    public sealed class PSUDeviceConstructionCoverageTests
    {
        #region Public

        /// <summary>
        /// Verifies every HID protocol registers its identity and exposes a sensor collection during construction.
        /// </summary>
        [TestMethod]
        public void HIDProtocols_ConstructionRegistersIdentityAndSensorCollection()
        {
            // Arrange
            var options = new PSUHardwareProviderOptions
            {
                IOTimeoutMilliseconds = 1,
            };
            var hid = new HIDDevice("missing-psu-device", 0x2000, 0x2000, 0x2000);
            IPSUDevice[] devices =
            {
                new ThermaltakeDPSPSUDevice(hid, options),
                new EnermaxPSUDevice(hid, options),
                new GigabytePSUDevice(hid, options),
                new CorsairRMiPSUDevice(hid, options),
                new MSIPSUDevice(hid, options),
                new CoolerMasterPSUDevice(hid, options),
                new CoolerMasterXPSUDevice(hid, options),
            };

            // Act and assert
            foreach (var device in devices)
            {
                Assert.IsFalse(string.IsNullOrWhiteSpace(device.ID));
                Assert.IsFalse(string.IsNullOrWhiteSpace(device.Name));

                Assert.IsNotNull(device.Sensors);
                Assert.IsFalse(device.TrySetManualFanDutyPercent(null, 50));
                Assert.IsFalse(device.TrySetFanControlMode(null, Abstractions.Enums.FanControlMode.Automatic));
                Assert.IsFalse(device.TrySetAutomaticFanControl(null));

                device.Dispose();
            }
        }

        /// <summary>
        /// Verifies the high-speed serial model's fixed channel layout at construction.
        /// </summary>
        [TestMethod]
        public void HighSpeedSerial_Construction_RegistersAllChannels()
        {
            // Arrange
            var info = new SerialDeviceInfo
            {
                PortName     = "missing-serial-port",
                HardwareID   = "VID_04D8&PID_000A",
                FriendlyName = "Test PSU",
                Manufacturer = "Test",
            };

            // Act
            using var device = new HighSpeedSerialPSUDevice(info, new PSUHardwareProviderOptions
            {
                IOTimeoutMilliseconds = 1,
            });

            // Assert
            Assert.AreEqual(45        , device.Sensors.Count);
            Assert.AreEqual("Test PSU", device.Name         );

            Assert.IsFalse(device.Refresh());
        }

        /// <summary>
        /// Verifies that a complete high-speed response is decoded into rail and aggregate power sensors.
        /// </summary>
        [TestMethod]
        public void HighSpeedSerial_Refresh_DecodesCompleteFrame()
        {
            // Arrange
            var transport       = new ScriptedSerialPSUStream(CreateHighSpeedFrame());

            // Act and assert
            using var device = new HighSpeedSerialPSUDevice(
                new SerialDeviceInfo
                {
                    PortName     = "test",
                    FriendlyName = "High-speed PSU",
                    Manufacturer = "Test",
                },
                new PSUHardwareProviderOptions
                {
                    IOTimeoutMilliseconds = 1,
                    SerialStreamFactory = transport
                });

            Assert.IsTrue(device.Initialize());
            Assert.IsTrue(device.Refresh());

            Assert.AreEqual(3.3, device.Sensors.Single(sensor => sensor.ID.EndsWith("Channel1Voltage", StringComparison.Ordinal)).Value.Value, 0.000001);
            Assert.AreEqual(3.3, device.Sensors.Single(sensor => sensor.ID.EndsWith("Channel1Power", StringComparison.Ordinal)).Value.Value  , 0.000001);

            Assert.IsTrue(device.Sensors.Single(sensor => sensor.ID.EndsWith("SystemPower", StringComparison.Ordinal)).Value > 0.0);
        }

        /// <summary>
        /// Verifies rejection of incomplete high-speed protocol responses and missing frame markers.
        /// </summary>
        [TestMethod]
        public void HighSpeedSerial_Refresh_RejectsInvalidTransportResponses()
        {
            // Arrange

            // Act and assert
            var transport = new ScriptedSerialPSUStream(new byte[69]);
            using var device = new HighSpeedSerialPSUDevice(
                new SerialDeviceInfo { PortName = "test" },
                new PSUHardwareProviderOptions
                {
                    IOTimeoutMilliseconds = 1,
                    SerialStreamFactory = transport
                });

            transport.PurgeResult = false;

            Assert.IsFalse(device.Refresh());

            transport.PurgeResult = true;
            transport.WriteResult = false;

            Assert.IsFalse(device.Refresh());

            transport.WriteResult = true;
            transport.ReadResult  = false;

            Assert.IsFalse(device.Refresh());

            transport.ReadResult = true;

            Assert.IsFalse(device.Refresh());
        }

        /// <summary>
        /// Verifies common device helpers through a controllable in-memory implementation.
        /// </summary>
        [TestMethod]
        public void DeviceBase_SensorAndFanHelpers_UpdateRegisteredModels()
        {
            // Arrange
            using var device = new TestPSUDevice();

            var hardware = new PSUHardware(device);

            // Act and assert
            device.SetValues();
            hardware.Refresh();

            Assert.AreEqual(device.ID             , hardware.ID             );
            Assert.AreEqual(device.Name           , hardware.Name           );
            Assert.AreEqual(device.HardwareType   , hardware.HardwareType   );
            Assert.AreEqual(device.Manufacturer   , hardware.Manufacturer   );
            Assert.AreEqual(device.Model          , hardware.Model          );
            Assert.AreEqual(device.SerialNumber   , hardware.SerialNumber   );
            Assert.AreEqual(device.HardwareVersion, hardware.HardwareVersion);
            Assert.AreEqual(device.FirmwareVersion, hardware.FirmwareVersion);
            Assert.AreEqual(device.Protocol       , hardware.Protocol       );

            Assert.IsEmpty(hardware.Information);
            Assert.IsEmpty(hardware.SubHardware);

            Assert.AreEqual(4   , hardware.Sensors.Count   );
            Assert.AreEqual(12.0, hardware.Sensors[0].Value);
            Assert.AreEqual(2.0 , hardware.Sensors[1].Value);
            Assert.AreEqual(24.0, hardware.Sensors[2].Value);

            Assert.IsNull(hardware.Sensors[3].Value);

            Assert.IsTrue(hardware.LastRefreshSucceeded);
            Assert.IsTrue(hardware.LastRefreshUtc.HasValue);

            Assert.HasCount(1, hardware.FanControls);

            Assert.IsFalse(hardware.TrySetManualFanDutyPercent(hardware.FanControls[0], 50));
            Assert.IsFalse(hardware.TrySetFanControlMode(hardware.FanControls[0], Abstractions.Enums.FanControlMode.ManualDuty));
            Assert.IsFalse(hardware.TrySetAutomaticFanControl(hardware.FanControls[0]));

            var controller = (Abstractions.Interfaces.IFanControlController)hardware;

            Assert.IsFalse(controller.TrySetManualFanDutyPercent(hardware.FanControls[0], 50));
            Assert.IsFalse(controller.TrySetFanControlMode(hardware.FanControls[0], Abstractions.Enums.FanControlMode.ManualDuty));
            Assert.IsFalse(controller.TrySetAutomaticFanControl(hardware.FanControls[0]));
            Assert.IsFalse(controller.TrySetManualFanDutyPercent(null, 50));
            Assert.IsFalse(controller.TrySetFanControlMode(null, Abstractions.Enums.FanControlMode.ManualDuty));
            Assert.IsFalse(controller.TrySetAutomaticFanControl(null));

            hardware.Dispose();

            Assert.ThrowsExactly<ArgumentNullException>(() => new PSUHardware(null));
        }

        #endregion

        #region Nested Types

        private static byte[] CreateHighSpeedFrame()
        {
            const int frameOffset = 2;
            var data              = new byte[69 + frameOffset];

            data[frameOffset]     = 0xCA;
            data[frameOffset + 1] = 0xAC;

            for (int channel = 0; channel < 13; ++channel)
            {
                int offset = frameOffset + 4 + channel * 5;

                WriteUInt16BigEndian(data, offset, channel == 0 ? (ushort)3300 : (ushort)12000);
                data[offset + 2] = 0;
                data[offset + 3] = 3;
                data[offset + 4] = 0xE8;
            }

            return data;
        }

        private static void WriteUInt16BigEndian(byte[] data, int offset, ushort value)
        {
            data[offset]     = (byte)(value >> 8);
            data[offset + 1] = (byte)value;
        }

        private sealed class TestPSUDevice : PSUDeviceBase
        {
            #region Constructor

            internal TestPSUDevice()
                : base("psu/test", "Test", "Test", "Test", "1", PSUProtocol.Unknown)
            {
                AddRailSensors("Rail", "Rail");
                AddSensor("Invalid", "Invalid", Abstractions.Enums.SensorType.Level, "%");
                AddFanControl("Fan", "Fan", Sensors[0].ID, false, 10, "Experimental.");
            }

            #endregion

            #region Public

            public override bool Refresh()
            {
                return true;
            }

            #endregion

            #region Internal

            internal void SetValues()
            {
                SetRailSensorValues("Rail", 12, 2);
                SetSensorValue("Invalid", double.NaN);
                UpdateSensorMetadata("Invalid", null, Abstractions.Enums.SensorType.Power, null);
                UpdateSensorMetadata("Missing", "Missing", Abstractions.Enums.SensorType.Power, "W");
                SetSensorValue("Missing", 1);
                ClearSensorValues();
                SetRailSensorValues("Rail", 12, 2);
                SetSensorValue("Invalid", double.PositiveInfinity);
            }

            #endregion
        }

        sealed class ScriptedSerialPSUStream : ISerialPSUStream, ISerialPSUStreamFactory
        {
            #region Constructor

            public ScriptedSerialPSUStream(byte[] data)
            {
                _data = data;
            }

            #endregion

            #region Fields

            readonly byte[] _data;

            #endregion

            #region Properties

            public bool PurgeResult { get; set; } = true;

            public bool ReadResult { get; set; } = true;

            public bool WriteResult { get; set; } = true;

            #endregion

            #region Public

            public void Dispose()
            {
            }

            public bool Purge()
            {
                return PurgeResult;
            }

            public bool ReadAtLeast(int minimumLength, int maximumLength, int timeoutMilliseconds, out byte[] data)
            {
                data = _data;

                return ReadResult;
            }

            public bool Write(byte[] data, int timeoutMilliseconds, out int bytesWritten)
            {
                bytesWritten = WriteResult ? data.Length : 0;

                return WriteResult;
            }

            #endregion

            #region Private

            /// <inheritdoc/>
            ISerialPSUStream ISerialPSUStreamFactory.Open(SerialDeviceInfo device, uint baudRate, int timeoutMilliseconds, bool enableRTS)
            {
                return this;
            }

            #endregion
        }

        #endregion
    }
}
