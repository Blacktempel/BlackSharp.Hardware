// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Extensions;
using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Cooler.Protocols.EK;
using BlackSharp.Hardware.Cooler.Provider;
using BlackSharp.Hardware.Cooler.Tests.TestInfrastructure;
using BlackSharp.IO.Ports.Models;
using System.Text;
using Exchange = BlackSharp.Hardware.Cooler.Tests.TestInfrastructure.ScriptedCoolerSerialPort.Exchange;
using Session = BlackSharp.Hardware.Cooler.Tests.TestInfrastructure.ScriptedCoolerSerialPort.Session;

namespace BlackSharp.Hardware.Cooler.Tests.Protocols.EK
{
    /// <summary>
    /// Verifies the behavior of EK loop control decoder.
    /// </summary>
    [TestClass]
    public sealed class EKLoopControlDeviceTests
    {
        #region Public

        /// <summary>
        /// Verifies that decode status uses the expected block offsets.
        /// </summary>
        [TestMethod]
        public void DecodeStatus_UsesExpectedBlockOffsets()
        {
            // Arrange
            var data = new byte[40];

            data.WriteInt16LittleEndian(0, 255);
            data.WriteInt16LittleEndian(2, 42 );

            data.WriteUInt16LittleEndian(4 , 5120);
            data.WriteUInt16LittleEndian(8 , 1000);
            data.WriteUInt16LittleEndian(12, 1100);
            data.WriteUInt16LittleEndian(16, 1200);
            data.WriteUInt16LittleEndian(20, 1300);
            data.WriteUInt16LittleEndian(24, 2400);
            data.WriteUInt16LittleEndian(28, 2500);

            data.WriteUInt32LittleEndian(32, (1u << 0) | (1u << 11));
            data.WriteUInt32LittleEndian(36, 1u << 16              );

            // Act
            var status = EKLoopControlDevice.DecodeStatus(data);

            // Assert
            Assert.AreEqual(25.5, status.TemperatureSensor1Celsius.Value, 0.001);
            Assert.AreEqual(42  , status.ChipTemperatureCelsius.Value   , 0.001);
            Assert.AreEqual(5.12, status.SupplyVoltage.Value            , 0.001);
            CollectionAssert.AreEqual(new[] { 1000, 1100, 1200, 1300 }, status.FansRpm );
            CollectionAssert.AreEqual(new[] { 2400, 2500 }            , status.PumpsRpm);
            Assert.AreEqual((1u << 0) | (1u << 11), status.FaultStatusMask);
            Assert.AreEqual(1u << 16              , status.FaultLogMask   );
        }

        /// <summary>
        /// Verifies that decode status treats invalid EK values as unavailable.
        /// </summary>
        [TestMethod]
        public void DecodeStatus_TreatsInvalidEKValuesAsUnavailable()
        {
            // Arrange
            var data = new byte[40];

            data.WriteInt16LittleEndian(0, short.MaxValue);

            // Act
            var status = EKLoopControlDevice.DecodeStatus(data);

            // Assert
            Assert.IsFalse(status.TemperatureSensor1Celsius.HasValue);
            Assert.IsFalse(status.ChipTemperatureCelsius.HasValue);
            Assert.IsFalse(status.SupplyVoltage.HasValue);
        }

        /// <summary>
        /// Verifies that a decoded EK snapshot updates the complete registered sensor topology.
        /// </summary>
        [TestMethod]
        public void Update_AppliesTelemetryAndFaultMasks()
        {
            // Arrange
            using var device = new EKLoopControlDevice(
                new SerialDeviceInfo
                {
                    HardwareID   = "USB\\VID_0483&PID_5740",
                    PortName     = "COM_DOES_NOT_EXIST",
                    FriendlyName = "EK Loop Control",
                    Manufacturer = "EK",
                },
                new CoolerHardwareProviderOptions());

            var data = new byte[40];

            data.WriteInt16LittleEndian(0, 255);
            data.WriteInt16LittleEndian(2, 42 );
            data.WriteUInt16LittleEndian(4, 5120);

            for (int index = 0; index < 4; ++index)
            {
                data.WriteUInt16LittleEndian(8 + index * 4, (ushort)(1000 + index * 100));
            }

            data.WriteUInt16LittleEndian(24, 2400);
            data.WriteUInt16LittleEndian(28, 2500);
            data.WriteUInt32LittleEndian(32, (1u << 0) | (1u << 11));
            data.WriteUInt32LittleEndian(36, 1u << 16);

            device.InitializeSensorModel();

            // Act
            device.Update(EKLoopControlDevice.DecodeStatus(data));

            // Assert
            Assert.IsTrue(device.Sensors.All(sensor => sensor.Value.HasValue));
            Assert.IsTrue(device.FanControls.All(control => control.CurrentMode == FanControlMode.Unknown));

            device.Update(null);

            Assert.IsTrue(device.Sensors.All(sensor => !sensor.Value.HasValue));
        }

        /// <summary>
        /// Verifies that EK identity and telemetry use distinct port settings. A short status frame clears the readings.
        /// </summary>
        [TestMethod]
        public void SerialDiscoveryAndStatusUseTheirConfiguredConnections()
        {
            // Arrange
            var status = new byte[40];

            status.WriteInt16LittleEndian(0, 255);
            status.WriteUInt16LittleEndian(8, 1050);

            var port = new ScriptedCoolerSerialPort(
                new Session(true, Encoding.ASCII.GetBytes("EK-Loop Control")),
                new Session(false, Array.Empty<byte>(), new Exchange(new byte[] { 6 }, status)),
                new Session(false, Array.Empty<byte>(), new Exchange(new byte[] { 6 }, new byte[10])));

            using var device = new EKLoopControlDevice(
                new SerialDeviceInfo { PortName = "test-serial" },
                new CoolerHardwareProviderOptions { IOTimeoutMilliseconds = 10_000 },
                port);

            // Act
            var initialized    = device.Initialize();
            var hadTemperature = device.Sensors.Any(sensor => sensor.SensorType == SensorType.Temperature && sensor.Value == 25.5D);
            var hadFanSpeed    = device.Sensors.Any(sensor => sensor.SensorType == SensorType.Fan && sensor.Value == 1050D);
            var refreshed      = device.Refresh();

            // Assert
            Assert.IsTrue(initialized);
            Assert.IsTrue(hadTemperature);
            Assert.IsTrue(hadFanSpeed);
            Assert.IsFalse(refreshed);
            Assert.IsTrue(device.Sensors.All(sensor => sensor.Value == null));

            Assert.AreEqual(0, port.RemainingSessions);
        }

        #endregion
    }
}
