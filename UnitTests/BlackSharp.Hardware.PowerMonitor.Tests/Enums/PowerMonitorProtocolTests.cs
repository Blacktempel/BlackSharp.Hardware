// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Extensions;
using BlackSharp.Hardware.Abstractions;
using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Abstractions.Interfaces;
using BlackSharp.Hardware.Abstractions.Units;
using BlackSharp.Hardware.PowerMonitor.Devices;
using BlackSharp.Hardware.PowerMonitor.Interop;
using BlackSharp.Hardware.PowerMonitor.Protocols.AquaComputer;
using BlackSharp.Hardware.PowerMonitor.Protocols.AquaComputer.Enums;
using BlackSharp.Hardware.PowerMonitor.Protocols.ThermalGrizzly;
using BlackSharp.Hardware.PowerMonitor.Protocols.ThermalGrizzly.Enums;
using BlackSharp.Hardware.PowerMonitor.Protocols.ThermalGrizzly.Structures;
using BlackSharp.Hardware.PowerMonitor.Provider;
using BlackSharp.IO.Ports.Models;

namespace BlackSharp.Hardware.PowerMonitor.Tests.Enums
{
    /// <summary>
    /// Verifies the behavior of power monitor protocol.
    /// </summary>
    [TestClass]
    public sealed class PowerMonitorProtocolTests
    {
        #region Public

        /// <summary>
        /// Verifies that ampinel input report parser decodes verified layout.
        /// </summary>
        [TestMethod]
        public void AmpinelInputReportParserDecodesVerifiedLayout()
        {
            // Arrange
            var report = CreateAmpinelInputReport();

            // Act
            var success = AmpinelProtocol.TryParseInputReport(report, null, out var snapshot, out var reason);

            // Assert
            Assert.IsTrue(success, reason);

            Assert.AreEqual((ushort)101   , snapshot.DeviceInfo.StructureID    );
            Assert.AreEqual((uint)65104691, snapshot.DeviceInfo.SerialNumber   );
            Assert.AreEqual((ushort)1001  , snapshot.DeviceInfo.HardwareVersion);
            Assert.AreEqual((ushort)1003  , snapshot.DeviceInfo.FirmwareVersion);
            Assert.AreEqual((byte)2       , snapshot.ProfileID                 );
            Assert.AreEqual((byte)21      , snapshot.Sensors[0].UnitCode       );
            Assert.AreEqual((short)1234   , snapshot.Sensors[0].RawValue       );
            Assert.AreEqual((short)1500   , snapshot.CurrentLowPass[0]         );
            Assert.AreEqual((short)12000  , snapshot.VoltageInLowPass[0]       );
            Assert.AreEqual((short)2500   , snapshot.PowerTotalLowPass         );
            Assert.AreEqual((short)18000  , snapshot.CurrentTotalLowPass       );
        }

        /// <summary>
        /// Verifies that ampinel input report parser rejects unknown structure.
        /// </summary>
        [TestMethod]
        public void AmpinelInputReportParserRejectsUnknownStructure()
        {
            // Arrange
            var report = CreateAmpinelInputReport();

            report.WriteUInt16BigEndian(1, 102);

            // Act
            var success = AmpinelProtocol.TryParseInputReport(report, null, out var snapshot, out var reason);

            // Assert
            Assert.IsFalse(success);

            Assert.IsNull(snapshot);

            StringAssert.Contains(reason, "structure ID");
        }

        /// <summary>
        /// Verifies that ampinel interface detection matches reference composite interface.
        /// </summary>
        [TestMethod]
        public void AmpinelInterfaceDetectionMatchesReferenceCompositeInterface()
        {
            // Act and assert
            Assert.IsTrue(AquaComputerAmpinelDevice.IsAmpinelInterface(@"\\?\hid#vid_0c70&pid_f015&mi_01#7&123"));

            Assert.IsFalse(AquaComputerAmpinelDevice.IsAmpinelInterface(@"\\?\hid#vid_0c70&pid_f015&mi_00#7&123"));
            Assert.IsFalse(AquaComputerAmpinelDevice.IsAmpinelInterface(@"\\?\hid#vid_0c70&pid_f014&mi_01#7&123"));
            Assert.IsFalse(AquaComputerAmpinelDevice.IsAmpinelInterface(string.Empty));
            Assert.IsFalse(AquaComputerAmpinelDevice.IsAmpinelInterface(null));
        }

        /// <summary>
        /// Verifies that ampinel scaling uses verified engineering units.
        /// </summary>
        [TestMethod]
        public void AmpinelScalingUsesVerifiedEngineeringUnits()
        {
            // Arrange
            var sensorValue = AmpinelScaling.DecodeSensor(1234, (byte)AmpinelUnitCode.WattsTenths, out var sensorType, out var unit).Value;

            // Act
            var currentValue = AmpinelScaling.DecodeCurrent(1500).Value;

            // Assert
            Assert.AreEqual(123.4, sensorValue, 0.0001);
            Assert.AreEqual(SensorType.Power   , sensorType);
            Assert.AreEqual(HardwareUnits.Watts, unit      );
            Assert.AreEqual(1.5, currentValue, 0.0001);
        }

        /// <summary>
        /// Verifies that wire view frame parser decodes detailed layout.
        /// </summary>
        [TestMethod]
        public void WireViewFrameParserDecodesDetailedLayout()
        {
            // Arrange
            var serialInfo = new SerialDeviceInfo
            {
                HardwareID   = "VID_0483&PID_5740",
                PortName     = "COM42",
                FriendlyName = "WireView Pro II",
                Manufacturer = "Thermal Grizzly",
            };

            var device = new ThermalGrizzlyWireViewPro2Device(serialInfo, new PowerMonitorHardwareProviderOptions());

            var powerReadings = new WireViewPowerReading[6];

            powerReadings[0] = new WireViewPowerReading
            {
                Voltage = 12000,
                Current = 3000000000,
                Power   = 3600000000,
            };

            var frame = WireViewStructureMarshal.Write(
                new WireViewPro2SensorFrame
                {
                    Temperatures          = new short[] { 315, 0, 0, 0 },
                    InternalSupplyVoltage = 3300,
                    FanDuty               = 42,
                    PowerReadings         = powerReadings,
                    TotalPower            = 4200000,
                    TotalCurrent          = 350000,
                    AverageVoltage        = 11980,
                    PowerCapability       = WireViewPowerCapability.Watts450,
                    FaultStatus           = 1 << 4,
                    FaultLog              = 1 << 5,
                });

            // Act
            var success = device.ParseFrame(frame);

            // Assert
            Assert.IsTrue(success);

            Assert.AreEqual(31.5, GetSensorValue(device, "InputTemperature"), 0.0001);
            Assert.AreEqual("Temperature In" , GetSensorName(device, "InputTemperature")    );
            Assert.AreEqual("Temperature Out", GetSensorName(device, "OutputTemperature")   );
            Assert.AreEqual("Ext1"           , GetSensorName(device, "ExternalTemperature1"));
            Assert.AreEqual("Ext2"           , GetSensorName(device, "ExternalTemperature2"));
            Assert.AreEqual(3.3      , GetSensorValue(device, "InternalSupplyVoltage"), 0.0001);
            Assert.AreEqual(42.0     , GetSensorValue(device, "FanDuty")              , 0.0001);
            Assert.AreEqual(3000000.0, GetSensorValue(device, "Pin1Current")          , 0.0001);
            Assert.AreEqual(3600000.0, GetSensorValue(device, "Pin1Power")            , 0.0001);
            Assert.AreEqual(450.0    , GetSensorValue(device, "PowerCapability")      , 0.0001);
            Assert.AreEqual(1.0      , GetSensorValue(device, "Status4")              , 0.0001);
            Assert.AreEqual(1.0      , GetSensorValue(device, "Fault5")               , 0.0001);
            Assert.AreEqual("Faults (Status) - Power Limit Exceeded", GetSensorName(device, "Status4"));
            Assert.AreEqual("Faults (Log) - Current Imbalance"      , GetSensorName(device, "Fault5") );
            Assert.AreEqual("Yes/No"                                , GetSensorUnit(device, "Status4"));
            Assert.AreEqual("Yes/No"                                , GetSensorUnit(device, "Fault5") );
        }

        /// <summary>
        /// Verifies that wire view fan configuration uses versioned layouts and reference defaults.
        /// </summary>
        [TestMethod]
        public void WireViewFanConfigurationUsesVersionedLayoutsAndReferenceDefaults()
        {
            // Arrange
            var version1 = WireViewStructureMarshal.Write(
                new WireViewPro2ConfigurationV1
                {
                    Version      = (byte)WireViewConfigurationVersion.Version1,
                    FriendlyName = new byte[32],
                    FanConfiguration = new WireViewFanConfiguration
                    {
                        TemperatureSource = WireViewTemperatureSource.Output,
                    },
                });

            var version2 = WireViewStructureMarshal.Write(
                new WireViewPro2ConfigurationV2
                {
                    Version      = (byte)WireViewConfigurationVersion.Version2,
                    FriendlyName = new byte[32],
                    FanConfiguration = new WireViewFanConfiguration
                    {
                        TemperatureSource = WireViewTemperatureSource.Input,
                    },
                });

            var version3 = WireViewStructureMarshal.Write(
                new WireViewPro2ConfigurationV3
                {
                    Version      = (byte)WireViewConfigurationVersion.Version3,
                    FriendlyName = new byte[32],
                    FanConfiguration = new WireViewFanConfiguration
                    {
                        TemperatureSource = WireViewTemperatureSource.External1,
                    },
                });

            // Act
            var automaticVersion1 = WireViewPro2Configuration.TryApplyAutomaticDefaults(version1);
            var automaticVersion2 = WireViewPro2Configuration.TryApplyAutomaticDefaults(version2);
            var manualVersion3    = WireViewPro2Configuration.TryApplyManualDuty(version3, 37);

            // Assert
            Assert.AreEqual(72, WireViewPro2Configuration.GetLength(0));
            Assert.AreEqual(74, WireViewPro2Configuration.GetLength(1));
            Assert.AreEqual(96, WireViewPro2Configuration.GetLength(2));
            Assert.AreEqual(0 , WireViewPro2Configuration.GetLength(3));

            Assert.IsTrue(automaticVersion1);
            Assert.IsTrue(automaticVersion2);
            Assert.IsTrue(manualVersion3   );

            Assert.IsTrue(WireViewPro2Configuration.TryReadFanConfiguration(version1, out var fanVersion1));
            Assert.IsTrue(WireViewPro2Configuration.TryReadFanConfiguration(version2, out var fanVersion2));
            Assert.IsTrue(WireViewPro2Configuration.TryReadFanConfiguration(version3, out var fanVersion3));

            Assert.AreEqual(WireViewFanMode.Curve              , fanVersion1.Mode              );
            Assert.AreEqual(WireViewTemperatureSource.Maximum  , fanVersion1.TemperatureSource );
            Assert.AreEqual((byte)0                            , fanVersion1.MinimumDuty       );
            Assert.AreEqual((byte)100                          , fanVersion1.MaximumDuty       );
            Assert.AreEqual((short)500                         , fanVersion1.MinimumTemperature);
            Assert.AreEqual((short)800                         , fanVersion1.MaximumTemperature);
            Assert.AreEqual(WireViewFanMode.Curve              , fanVersion2.Mode              );
            Assert.AreEqual(WireViewTemperatureSource.Maximum  , fanVersion2.TemperatureSource );
            Assert.AreEqual(WireViewFanMode.Fixed              , fanVersion3.Mode              );
            Assert.AreEqual(WireViewTemperatureSource.External1, fanVersion3.TemperatureSource );
            Assert.AreEqual((byte)37                           , fanVersion3.MinimumDuty       );
            Assert.AreEqual((byte)37                           , fanVersion3.MaximumDuty       );
            Assert.AreEqual((short)0                           , fanVersion3.MinimumTemperature);
            Assert.AreEqual((short)800                         , fanVersion3.MaximumTemperature);

            Assert.IsFalse(WireViewPro2Configuration.TryApplyManualDuty(version3, -1));
            Assert.IsFalse(WireViewPro2Configuration.TryApplyManualDuty(version3, 101));
            Assert.IsFalse(WireViewPro2Configuration.TryApplyAutomaticDefaults(new byte[43]));
        }

        /// <summary>
        /// Verifies that the official WireView structures retain their packed firmware sizes.
        /// </summary>
        [TestMethod]
        public void WireViewStructuresUseOfficialPackedSizes()
        {
            // Act and assert
            Assert.AreEqual(3  , WireViewStructureMarshal.SizeOf<WireViewVendorData>()         );
            Assert.AreEqual(12 , WireViewStructureMarshal.SizeOf<WireViewPowerReading>()       );
            Assert.AreEqual(100, WireViewStructureMarshal.SizeOf<WireViewPro2SensorFrame>()    );
            Assert.AreEqual(96 , WireViewStructureMarshal.SizeOf<WireView2SensorFrame>()       );
            Assert.AreEqual(72 , WireViewStructureMarshal.SizeOf<WireViewPro2ConfigurationV1>());
            Assert.AreEqual(74 , WireViewStructureMarshal.SizeOf<WireViewPro2ConfigurationV2>());
            Assert.AreEqual(96 , WireViewStructureMarshal.SizeOf<WireViewPro2ConfigurationV3>());
            Assert.AreEqual(52 , WireViewStructureMarshal.SizeOf<WireView2ConfigurationV0>()   );
        }

        /// <summary>
        /// Verifies that WireView II telemetry and both new edition profiles are supported.
        /// </summary>
        [TestMethod]
        public void WireView2FrameAndEditionProfilesAreSupported()
        {
            // Arrange
            var serialInfo = new SerialDeviceInfo
            {
                HardwareID   = "VID_0483&PID_5740",
                PortName     = "COM42",
                FriendlyName = "WireView II",
                Manufacturer = "Thermal Grizzly",
            };

            var device = new ThermalGrizzlyWireView2Device(
                serialInfo,
                new PowerMonitorHardwareProviderOptions(),
                WireViewProduct.WireView2);

            var powerReadings = new WireViewPowerReading[6];

            powerReadings[5] = new WireViewPowerReading
            {
                Voltage = 12100,
                Current = 8500,
                Power   = 102850,
            };

            var frame = WireViewStructureMarshal.Write(
                new WireView2SensorFrame
                {
                    Temperatures          = new short[] { 401, 387 },
                    InternalSupplyVoltage = 3290,
                    PowerReadings         = powerReadings,
                    TotalPower            = 525000,
                    TotalCurrent          = 43750,
                    AverageVoltage        = 12000,
                    PowerCapability       = WireViewPowerCapability.Watts600,
                    FaultStatus           = 1 << 2,
                    FaultLog              = 1 << 3,
                });

            // Act
            var success = device.ParseFrame(frame);

            var noctua = new ThermalGrizzlyWireViewPro2Device(
                serialInfo,
                new PowerMonitorHardwareProviderOptions(),
                WireViewProduct.Pro2Noctua);

            var phanteks = new ThermalGrizzlyWireView2Device(
                serialInfo,
                new PowerMonitorHardwareProviderOptions(),
                WireViewProduct.WireView2Phanteks);

            // Assert
            Assert.IsTrue(success);

            Assert.AreEqual(40.1  , GetSensorValue(device, "InputTemperature"), 0.0001);
            Assert.AreEqual(12.1  , GetSensorValue(device, "Pin6Voltage"     ), 0.0001);
            Assert.AreEqual(8.5   , GetSensorValue(device, "Pin6Current"     ), 0.0001);
            Assert.AreEqual(102.85, GetSensorValue(device, "Pin6Power"       ), 0.0001);
            Assert.AreEqual(600.0 , GetSensorValue(device, "PowerCapability" ), 0.0001);
            Assert.AreEqual(1.0   , GetSensorValue(device, "Status2"         ), 0.0001);
            Assert.AreEqual(1.0   , GetSensorValue(device, "Fault3"          ), 0.0001);
            Assert.AreEqual("WireView Pro II Noctua Edition", noctua.Model  );
            Assert.AreEqual("WireView II Phanteks Edition"  , phanteks.Model);
        }

        /// <summary>
        /// Verifies that wire view serial hardware ID detection is strict and case insensitive.
        /// </summary>
        [TestMethod]
        public void WireViewSerialHardwareIDDetectionIsStrictAndCaseInsensitive()
        {
            // Act and assert
            Assert.IsTrue(PowerMonitorSerialHardwareIDs.IsThermalGrizzlyWireView("VID_0483&PID_5740"));
            Assert.IsTrue(PowerMonitorSerialHardwareIDs.IsThermalGrizzlyWireView(@"usb\vid_0483&pid_5740"));

            Assert.IsFalse(PowerMonitorSerialHardwareIDs.IsThermalGrizzlyWireView("VID_0483&PID_5741"));
            Assert.IsFalse(PowerMonitorSerialHardwareIDs.IsThermalGrizzlyWireView(string.Empty));
            Assert.IsFalse(PowerMonitorSerialHardwareIDs.IsThermalGrizzlyWireView(null));
        }

        #endregion

        #region Internal

        /// <summary>
        /// Verifies that create ampinel input report.
        /// </summary>
        /// <returns>The newly created ampinel input report entries.</returns>
        internal static byte[] CreateAmpinelInputReport()
        {
            var report = new byte[544];

            report[0] = 0x01;

            report.WriteUInt16BigEndian(1, 101);

            report.WriteUInt32BigEndian(3, 65104691);

            report.WriteUInt16BigEndian(7 , 1001);
            report.WriteUInt16BigEndian(9 , 1   );
            report.WriteUInt16BigEndian(11, 100 );
            report.WriteUInt16BigEndian(13, 1003);

            report[39] = 30;
            report[40] = 15;
            report[41] = 12;
            report[42] = 2;
            report[43] = 7;

            report.WriteUInt16BigEndian(44, 2026);
            report.WriteUInt16BigEndian(46, 183 );

            report[48] = 4;
            report[49] = 1;
            report[50] = 2;

            report[51] = 21;

            report.WriteInt16BigEndian(52 , 1234 );
            report.WriteInt16BigEndian(111, 1500 );
            report.WriteInt16BigEndian(123, 12000);
            report.WriteInt16BigEndian(199, 2500 );
            report.WriteInt16BigEndian(201, 18000);

            return report;
        }

        #endregion

        #region Private

        /// <summary>
        /// Verifies that get sensor.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="localID">The local identifier.</param>
        /// <returns>The requested sensor.</returns>
        private static ISensor GetSensor(IPowerMonitorDevice device, string localID)
        {
            foreach (var sensor in device.Sensors)
            {
                if (sensor.ID.EndsWith(HardwareIDUtilities.Separator + localID, StringComparison.Ordinal))
                {
                    return sensor;
                }
            }

            Assert.Fail("Sensor was not found: " + localID);

            return null;
        }

        /// <summary>
        /// Verifies that get sensor unit.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="localID">The local identifier.</param>
        /// <returns>The requested sensor unit.</returns>
        private static string GetSensorUnit(IPowerMonitorDevice device, string localID)
        {
            return GetSensor(device, localID).Unit;
        }

        /// <summary>
        /// Verifies that get sensor name.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="localID">The local identifier.</param>
        /// <returns>The requested sensor name.</returns>
        private static string GetSensorName(IPowerMonitorDevice device, string localID)
        {
            return GetSensor(device, localID).Name;
        }

        /// <summary>
        /// Verifies that get sensor value.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="localID">The local identifier.</param>
        /// <returns>The requested sensor value.</returns>
        private static double GetSensorValue(IPowerMonitorDevice device, string localID)
        {
            var sensor = GetSensor(device, localID);

            Assert.IsTrue(sensor.Value.HasValue, "Sensor has no value: " + localID);

            return sensor.Value.Value;
        }

        #endregion
    }
}
