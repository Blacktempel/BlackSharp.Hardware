// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions;
using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Abstractions.Interfaces;
using BlackSharp.Hardware.Abstractions.Units;
using BlackSharp.Hardware.Localization;
using BlackSharp.Hardware.PSU.Protocols;
using BlackSharp.Hardware.PSU.Provider;
using BlackSharp.Hardware.PSU.Tests.TestInfrastructure;
using BlackSharp.IO.HID;
using System.Text;

namespace BlackSharp.Hardware.PSU.Tests.Devices
{
    /// <summary>
    /// Verifies MSI TS telemetry using recorded reports and simulated device responses.
    /// </summary>
    [TestClass]
    public sealed class MSIPSUDeviceTests
    {
        #region Public

        /// <summary>
        /// Verifies that known TS product IDs select the TS layout.
        /// </summary>
        /// <param name="productID">A confirmed TS USB product ID.</param>
        /// <param name="model">The optional model descriptor to pass to the parser.</param>
        [TestMethod]
        [DataRow(0xAA6F, null)]
        [DataRow(0x808C, "MSI Power Supply")]
        public void KnownTSProductIDsSelectTheTSLayout(int productID, string model)
        {
            // Act
            var variant = MSIPSUDevice.ResolveVariant(productID, model);

            // Assert
            Assert.AreEqual(MSIPSUDevice.MSIPSUVariant.AI1600TS, variant);
        }

        /// <summary>
        /// Verifies the TS rail readings and fan telemetry against reports from both captures.
        /// </summary>
        /// <param name="spinning">Whether to replay the capture with the fan running.</param>
        /// <param name="power">The expected output in watts.</param>
        /// <param name="efficiency">The expected efficiency in percent.</param>
        /// <param name="temperature">The expected temperature in degrees Celsius.</param>
        /// <param name="rpm">The expected fan speed in revolutions per minute.</param>
        /// <param name="duty">The expected fan duty in percent.</param>
        [TestMethod]
        [DataRow(false, 204.0, 85.875, 56,   0,  0)]
        [DataRow(true , 250.0, 90.0  , 50, 396, 13)]
        public void CapturedTSReportsDecodeRailAndFanTelemetry(
            bool spinning, double power, double efficiency, int temperature, int rpm, int duty)
        {
            // Arrange
            var connection = CreateTSConnection();
            connection.SetReply(0x51, 0xE0, CreateCapturedTelemetry(spinning));
            connection.SetReply(0x51, 0x42, new byte[] { (byte)duty, (byte)duty, 0, 1 });

            using var device = CreateDevice(connection);

            // Act
            var initialized = device.Initialize();
            var refreshed   = device.Refresh();

            // Assert
            Assert.IsTrue(initialized);
            Assert.IsTrue(refreshed);

            AssertSensor(device, "12VVoltage" , 12.09375   , SensorType.Voltage    , HardwareUnits.Volts               );
            AssertSensor(device, "5VVoltage"  , 5.03125    , SensorType.Voltage    , HardwareUnits.Volts               );
            AssertSensor(device, "3V3Voltage" , 3.328125   , SensorType.Voltage    , HardwareUnits.Volts               );
            AssertSensor(device, "OutputPower", power      , SensorType.Power      , HardwareUnits.Watts               );
            AssertSensor(device, "Efficiency" , efficiency , SensorType.Level      , HardwareUnits.Percent             );
            AssertSensor(device, "Temperature", temperature, SensorType.Temperature, HardwareUnits.Celsius             );
            AssertSensor(device, "Fan"        , rpm        , SensorType.Fan        , HardwareUnits.RevolutionsPerMinute);

            AssertSensor(device, "Runtime"       , 172272 / 3600.0, SensorType.Time, HardwareUnits.Hours);
            AssertSensor(device, "SessionRuntime",  48972 / 3600.0, SensorType.Time, HardwareUnits.Hours);

            AssertSensor(device, "FanDuty"          , duty, SensorType.Level, HardwareUnits.Percent);
            AssertSensor(device, "FanCalculatedDuty", duty, SensorType.Level, HardwareUnits.Percent);
            AssertSensor(device, "FanRequestedDuty" ,    0, SensorType.Level, HardwareUnits.Percent);
            AssertSensor(device, "FanModeCode"      ,    1, SensorType.Level, HardwareUnits.None   );

            AssertBooleanSensor(device, "ZeroFanMode", true);

            Assert.IsEmpty(device.FanControls);
            AssertRequests(connection, 0xFA51, 0x5120, 0x51D1, 0x51E0, 0x51D0, 0x5142, 0x5141, 0x51C1, 0x51E1);
        }

        /// <summary>
        /// Verifies that Safeguard status codes stay distinct from the individual protection flags.
        /// </summary>
        [TestMethod]
        public void SafeguardStatusAndProtectionFlagsMapToIndependentChannels()
        {
            // Arrange
            var connection = CreateTSConnection();
            var statuses   = new byte[42];
            statuses[ 0]   = 2;
            statuses[21]   = 3;

            var flags = new byte[]
            {
                3, 0, 4,
                0, 0, 5, 0, 0, 6,
                7, 0, 0, 8, 0, 0,
                2, 0, 1
            };

            connection.SetReply(0x51, 0xC1, statuses);
            connection.SetReply(0x51, 0xE1, flags);

            using var device = CreateDevice(connection);
            device.Initialize();

            // Act
            var refreshed = device.Refresh();

            // Assert
            Assert.IsTrue(refreshed);
            AssertSensor(device, "Connector1SafeguardStatus", 2, SensorType.Level, HardwareUnits.None);
            AssertSensor(device, "Connector2SafeguardStatus", 3, SensorType.Level, HardwareUnits.None);

            AssertBooleanSensor(device, "12VOvercurrent", true );
            AssertBooleanSensor(device, "5VOvercurrent" , false);
            AssertBooleanSensor(device, "3V3Overcurrent", true );

            // Check the protection flag for every pin on both connectors.
            for (int pin = 0; pin < 6; ++pin)
            {
                AssertBooleanSensor(device, $"Connector1Pin{pin + 1}Overcurrent", flags[3 + pin] != 0);
                AssertBooleanSensor(device, $"Connector2Pin{pin + 1}Overcurrent", flags[9 + pin] != 0);
            }

            AssertBooleanSensor(device, "OverPower"      , true );
            AssertBooleanSensor(device, "OverTemperature", false);
            AssertBooleanSensor(device, "FanFailure"     , true );
        }

        /// <summary>
        /// Verifies that incomplete reports leave their sensors unset. Valid fields still update independently.
        /// </summary>
        [TestMethod]
        public void InvalidOptionalTelemetryDoesNotKeepOrInventSensorValues()
        {
            // Arrange
            var connection = CreateTSConnection();
            using var device = CreateDevice(connection);

            device.Initialize();
            Assert.IsTrue(device.Refresh());

            connection.SetReply(0x51, 0xD0, new byte[] { 0xFE });
            connection.SetReply(0x51, 0xD1, new byte[] { 0xFE, 0x01, 0, 0 });
            connection.SetReply(0x51, 0x42, new byte[] { 101, 12, 255, 2 });
            connection.SetReply(0x51, 0xC1, new byte[41], false);
            connection.SetReply(0x51, 0xE1, new byte[] { 0xFE });

            connection.RemoveReply(0x51, 0x41);
            connection.RemoveReply(0x51, 0xE0);

            // Act
            var refreshed = device.Refresh();

            // Assert
            Assert.IsTrue(refreshed);

            AssertSensor(device, "Runtime"          , 510 / 3600.0, SensorType.Time , HardwareUnits.Hours  );
            AssertSensor(device, "FanCalculatedDuty",           12, SensorType.Level, HardwareUnits.Percent);

            Assert.IsNull(GetSensor(device, "OutputPower"              ).Value);
            Assert.IsNull(GetSensor(device, "SessionRuntime"           ).Value);
            Assert.IsNull(GetSensor(device, "FanDuty"                  ).Value);
            Assert.IsNull(GetSensor(device, "FanRequestedDuty"         ).Value);
            Assert.IsNull(GetSensor(device, "FanModeCode"              ).Value);
            Assert.IsNull(GetSensor(device, "ZeroFanMode"              ).Value);
            Assert.IsNull(GetSensor(device, "Connector1SafeguardStatus").Value);
            Assert.IsNull(GetSensor(device, "Connector2SafeguardStatus").Value);
            Assert.IsNull(GetSensor(device, "12VOvercurrent"           ).Value);
            Assert.IsNull(GetSensor(device, "FanFailure"               ).Value);
        }

        /// <summary>
        /// Verifies that a valid session counter can update even when the main telemetry registers fail.
        /// </summary>
        [TestMethod]
        public void SessionCounterCanUpdateOnItsOwn()
        {
            // Arrange
            var connection = new MSIPSUTestConnection();
            connection.SetReply(0xFA, 0x51, Encoding.ASCII.GetBytes("MPG Ai1300TS"));
            connection.SetReply(0x51, 0xD0, new byte[] { 0xFE, 0x01, 0, 0 });

            using var device = CreateDevice(connection);
            device.Initialize();

            // Act
            var refreshed = device.Refresh();

            // Assert
            Assert.IsTrue(refreshed);
            AssertSensor(device, "SessionRuntime", 510 / 3600.0, SensorType.Time, HardwareUnits.Hours);

            Assert.IsNull(GetSensor(device, "Runtime"    ).Value);
            Assert.IsNull(GetSensor(device, "OutputPower").Value);
        }

        /// <summary>
        /// Verifies that legacy layouts keep their original report requests.
        /// </summary>
        /// <param name="model">The legacy model text returned during initialization.</param>
        [TestMethod]
        [DataRow("MEG Ai1300P")]
        [DataRow("MEG Ai1600T")]
        public void LegacyLayoutsDoNotRequestTSTelemetry(string model)
        {
            // Arrange
            var connection = CreateTSConnection();
            connection.SetReply(0xFA, 0x51, Encoding.ASCII.GetBytes(model));
            connection.SetReply(0x51, 0xE0, new byte[40]);

            using var device = CreateDevice(connection);
            device.Initialize();

            // Act
            var refreshed = device.Refresh();

            // Assert
            Assert.IsTrue(refreshed);

            AssertRequests(connection, 0xFA51, 0x5120, 0x51D1, 0x51E0);
            Assert.IsFalse(device.Sensors.Any(sensor => sensor.ID.EndsWith("/SessionRuntime", StringComparison.Ordinal)));
        }

        #endregion

        #region Private

        /// <summary>
        /// Creates a TS response table with captured counters and an idle fan.
        /// </summary>
        /// <returns>The connection that replays the report data.</returns>
        private static MSIPSUTestConnection CreateTSConnection()
        {
            var connection = new MSIPSUTestConnection();
            connection.SetReply(0xFA, 0x51, Encoding.ASCII.GetBytes("MPG Ai1300TS"));
            connection.SetReply(0x51, 0x20, new byte[] { 0xE6, 0 });
            connection.SetReply(0x51, 0xD1, new byte[] { 0xF0, 0xA0, 2, 0 });
            connection.SetReply(0x51, 0xE0, CreateCapturedTelemetry(false));
            connection.SetReply(0x51, 0xD0, new byte[] { 0x4C, 0xBF, 0, 0 });
            connection.SetReply(0x51, 0x42, new byte[] { 0, 0, 0, 1 });
            connection.SetReply(0x51, 0x41, new byte[] { 1 });
            connection.SetReply(0x51, 0xC1, new byte[42]);
            connection.SetReply(0x51, 0xE1, new byte[18]);

            return connection;
        }

        /// <summary>
        /// Returns the 44 telemetry bytes from an observed <c>51 E0</c> response.
        /// </summary>
        /// <param name="spinning">Whether to return the response from the second capture.</param>
        /// <returns>The report payload starting after the two echoed bytes.</returns>
        private static byte[] CreateCapturedTelemetry(bool spinning)
        {
            if (spinning)
            {
                // Capture 2.
                return new byte[]
                {
                    0x48, 0xF0, 0x61, 0xE0, 0x13, 0xE0,
                    0x00, 0xE0, 0x00, 0xE0, 0x00, 0xE0, 0x00, 0xE0, 0x00, 0xE0, 0x00, 0xE0,
                    0x00, 0xE0, 0x00, 0xE0, 0x00, 0xE0, 0x00, 0xE0, 0x00, 0xE0, 0x00, 0xE0,
                    0x7D, 0x08, 0xD0, 0xEA, 0x32, 0x00, 0x63, 0x10,
                    0x06, 0xD3, 0x84, 0xCA, 0xAA, 0xC9
                };
            }

            // Capture 1.
            return new byte[]
            {
                0x38, 0xF0, 0x66, 0xE0, 0x10, 0xE0,
                0x00, 0xE0, 0x00, 0xE0, 0x00, 0xE0, 0x00, 0xE0, 0x00, 0xE0, 0x00, 0xE0,
                0x00, 0xE0, 0x00, 0xE0, 0x00, 0xE0, 0x00, 0xE0, 0x00, 0xE0, 0x00, 0xE0,
                0x66, 0x08, 0xAF, 0xEA, 0x38, 0x00, 0x00, 0x10,
                0x06, 0xD3, 0x84, 0xCA, 0xAA, 0xC9
            };
        }

        /// <summary>
        /// Creates an MSI device that reads reports from a synthetic connection.
        /// </summary>
        /// <param name="connection">The synthetic report connection.</param>
        /// <returns>The parser using the supplied connection.</returns>
        private static MSIPSUDevice CreateDevice(MSIPSUTestConnection connection)
        {
            return new MSIPSUDevice(
                new HIDDevice("msi-ts-fixture", connection.InputReportLength, connection.OutputReportLength),
                new PSUHardwareProviderOptions
                {
                    EnableFanControlWrites = true,
                    HIDConnectionFactory   = new FixedPSUHIDConnectionFactory(connection),
                });
        }

        /// <summary>
        /// Finds a sensor by its exact device-scoped ID.
        /// </summary>
        /// <param name="device">The device exposing the sensors.</param>
        /// <param name="localID">The local sensor ID segment.</param>
        /// <returns>The matching sensor.</returns>
        private static ISensor GetSensor(MSIPSUDevice device, string localID)
        {
            var sensorID = HardwareIDUtilities.CombineSegments(device.ID, localID);
            return device.Sensors.Single(sensor => sensor.ID == sensorID);
        }

        /// <summary>
        /// Checks the sensor value, type and unit.
        /// </summary>
        /// <param name="device">The device exposing the sensor.</param>
        /// <param name="localID">The local sensor ID segment.</param>
        /// <param name="expected">The expected numeric sensor value.</param>
        /// <param name="type">The expected sensor type.</param>
        /// <param name="unit">The expected measurement unit.</param>
        private static void AssertSensor(MSIPSUDevice device, string localID, double expected, SensorType type, string unit)
        {
            var sensor = GetSensor(device, localID);
            Assert.AreEqual((double?)expected, sensor.Value, localID);
            Assert.AreEqual(type, sensor.SensorType, localID);
            Assert.AreEqual(unit, sensor.Unit, localID);
        }

        /// <summary>
        /// Checks a numeric boolean sensor and its localized unit.
        /// </summary>
        /// <param name="device">The device exposing the sensor.</param>
        /// <param name="localID">The local sensor ID segment.</param>
        /// <param name="expected">The expected state of the sensor.</param>
        private static void AssertBooleanSensor(MSIPSUDevice device, string localID, bool expected)
        {
            AssertSensor(
                device, localID, expected ? 1 : 0, SensorType.Level,
                HardwareTextTranslation.GetText(HardwareTextKey.BooleanUnit));
        }

        /// <summary>
        /// Checks the request sequence and the report padding.
        /// </summary>
        /// <param name="connection">The connection containing recorded requests.</param>
        /// <param name="expected">The command and register pairs in sending order.</param>
        private static void AssertRequests(MSIPSUTestConnection connection, params int[] expected)
        {
            CollectionAssert.AreEqual(expected, connection.Requests.Select(report => (report[1] << 8) | report[2]).ToArray());

            Assert.IsTrue(connection.Requests.All(report =>
                report.Length == connection.OutputReportLength && report[0] == 0 && report.Skip(3).All(value => value == 0)));
        }

        #endregion
    }
}
