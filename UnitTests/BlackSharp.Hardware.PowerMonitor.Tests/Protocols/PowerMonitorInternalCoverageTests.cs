// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Extensions;
using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Abstractions.Interfaces;
using BlackSharp.Hardware.Abstractions.Units;
using BlackSharp.Hardware.Localization;
using BlackSharp.Hardware.PowerMonitor.Devices;
using BlackSharp.Hardware.PowerMonitor.Models;
using BlackSharp.Hardware.PowerMonitor.Protocols.AquaComputer;
using BlackSharp.Hardware.PowerMonitor.Protocols.AquaComputer.Enums;
using BlackSharp.Hardware.PowerMonitor.Protocols.ThermalGrizzly;
using BlackSharp.Hardware.PowerMonitor.Protocols.ThermalGrizzly.Enums;
using BlackSharp.Hardware.PowerMonitor.Protocols.ThermalGrizzly.Structures;
using BlackSharp.Hardware.PowerMonitor.Provider;
using BlackSharp.Hardware.PowerMonitor.Tests.Enums;
using BlackSharp.Hardware.PowerMonitor.Tests.Provider;
using BlackSharp.IO.HID;
using BlackSharp.IO.Ports.Models;
using System.Globalization;
using System.Reflection;

namespace BlackSharp.Hardware.PowerMonitor.Tests.Protocols
{
    /// <summary>
    /// Verifies the behavior of power monitor internal coverage.
    /// </summary>
    [TestClass]
    public sealed class PowerMonitorInternalCoverageTests
    {
        #region Public

        /// <summary>
        /// Verifies that ampinel names feature report parses and rejects malformed reports.
        /// </summary>
        [TestMethod]
        public void AmpinelNamesFeatureReportParsesAndRejectsMalformedReports()
        {
            // Arrange
            var report = CreateNamesReport();

            // Act
            var success = AmpinelProtocol.TryParseNamesFeatureReport(report, out var names, out var reason);

            // Assert
            Assert.IsTrue(success, reason);

            Assert.AreEqual("SensorName00", names.GetSensorName(0).Text );
            Assert.AreEqual("SensorName19", names.GetSensorName(19).Text);
            Assert.AreEqual(20            , names.SensorNames.Count     );
            Assert.AreEqual("ExtraName20" , names.AdditionalNames[0]    );

            Assert.IsFalse(AmpinelProtocol.TryParseNamesFeatureReport(null, out _, out reason));

            StringAssert.Contains(reason, "too short");

            var wrongReportID = CreateNamesReport();

            wrongReportID[0] = 0x07;

            Assert.IsFalse(AmpinelProtocol.TryParseNamesFeatureReport(wrongReportID, out _, out reason));

            StringAssert.Contains(reason, "not 0x08");

            var sparseNames = new byte[AmpinelProtocol.RequiredNamesFeatureReportLength];

            sparseNames[0] = AmpinelProtocol.NamesFeatureReportID;

            WriteFixedText(sparseNames, 1, "OnlyOne");

            Assert.IsFalse(AmpinelProtocol.TryParseNamesFeatureReport(sparseNames, out _, out reason));

            StringAssert.Contains(reason, "plausible");
        }

        /// <summary>
        /// Verifies that unchanged AMPINEL firmware names resolve through localization resources.
        /// </summary>
        [TestMethod]
        [DoNotParallelize]
        public void AmpinelDefaultProtocolNamesAreLocalized()
        {
            // Arrange
            var previousCulture = SensorNameTranslation.Culture;
            var names = new AmpinelNames(
                new[]
                {
                    "Power",
                    "Current",
                    "Deviation",
                    "Temp. In",
                    "Temp. Out",
                    "Hotspot",
                    "Temp. T1",
                    "VCC In",
                },
                null);

            try
            {
                SensorNameTranslation.Culture = CultureInfo.GetCultureInfo("de-DE");

                // Act and assert
                Assert.AreEqual("Leistung"          , names.GetSensorName(0).Text);
                Assert.AreEqual("Stromabweichung"   , names.GetSensorName(2).Text);
                Assert.AreEqual("Eingangstemperatur", names.GetSensorName(3).Text);
                Assert.AreEqual("Hotspot-Temperatur", names.GetSensorName(5).Text);
                Assert.AreEqual("Temperatursensor 1", names.GetSensorName(6).Text);
            }
            finally
            {
                SensorNameTranslation.Culture = previousCulture;
            }
        }

        /// <summary>
        /// Verifies that ampinel input report parser rejects malformed headers and clock.
        /// </summary>
        [TestMethod]
        public void AmpinelInputReportParserRejectsMalformedHeadersAndClock()
        {
            // Act and assert
            Assert.IsFalse(AmpinelProtocol.TryParseInputReport(null, null, out _, out var reason));

            StringAssert.Contains(reason, "shorter");

            var wrongReportID = CreateMinimalInputReport();

            wrongReportID[0] = 0x02;

            Assert.IsFalse(AmpinelProtocol.TryParseInputReport(wrongReportID, null, out _, out reason));

            StringAssert.Contains(reason, "not 0x01");

            var implausibleClock = CreateMinimalInputReport();

            implausibleClock[39] = 61;

            Assert.IsFalse(AmpinelProtocol.TryParseInputReport(implausibleClock, null, out _, out reason));

            StringAssert.Contains(reason, "timestamp");
        }

        /// <summary>
        /// Verifies that ampinel binary reader tracks position and throws when structure ends.
        /// </summary>
        [TestMethod]
        public void AmpinelBinaryReaderTracksPositionAndThrowsWhenStructureEnds()
        {
            // Arrange
            var reader = new AmpinelBinaryReader(new byte[] { 0, 1, 2, 3, 4, 5 }, 1, 5);

            // Act and assert
            Assert.AreEqual((byte)1       , reader.ReadByte()           );
            Assert.AreEqual((ushort)0x0203, reader.ReadUInt16BigEndian());
            CollectionAssert.AreEqual(new byte[] { 4, 5 }, reader.ReadBytes(2));
            Assert.AreEqual(5, reader.Position);

            Assert.ThrowsExactly<InvalidDataException>(() => reader.ReadByte());
            Assert.ThrowsExactly<ArgumentNullException>(() => new AmpinelBinaryReader(null, 0, 1));
            Assert.ThrowsExactly<ArgumentOutOfRangeException>(() =>
                new AmpinelBinaryReader(new byte[2], 1, 2));
        }

        /// <summary>
        /// Verifies AMPINEL scaling limits, fallback names, and device time decoding.
        /// </summary>
        [TestMethod]
        public void AmpinelScalingNamesAndTimeHandleFallbacksAndBoundaries()
        {
            // Act and assert
            Assert.IsNull(AmpinelScaling.DecodePower(AmpinelScaling.SensorNotAvailable));

            Assert.AreEqual(12.3, AmpinelScaling.DecodeVoltage(12300).Value   , 0.0001);
            Assert.AreEqual(45.6, AmpinelScaling.DecodeTemperature(4560).Value, 0.0001);

            var flow = AmpinelScaling.DecodeSensor(
                123,
                (byte)AmpinelUnitCode.MillilitersPerHourHundredths,
                out var sensorType,
                out var unit).Value;

            Assert.AreEqual(1.23, flow, 0.0001);
            Assert.AreEqual(SensorType.Flow, sensorType);
            Assert.AreEqual("ml/h"         , unit      );

            var unknown = AmpinelScaling.DecodeSensor(55, 99, out sensorType, out unit).Value;

            Assert.AreEqual(55.0, unknown, 0.0001);
            Assert.AreEqual(SensorType.Unknown, sensorType);
            Assert.AreEqual("unit-99"         , unit      );

            var names = new AmpinelNames(new[] { "", "Custom" }, null);

            Assert.AreEqual("Power"    , names.GetSensorName(0).Text );
            Assert.AreEqual("Custom"   , names.GetSensorName(1).Text );
            Assert.AreEqual("Sensor 26", names.GetSensorName(25).Text);

            var clock = new AmpinelTime
            {
                Second  = 59,
                Minute  = 58,
                Hour    = 23,
                Day     = 31,
                Month   = 12,
                Year    = 2026,
                YearDay = 366,
                WeekDay = 6,
            };

            Assert.IsTrue(clock.IsPlausible);

            clock.Second = 60;

            Assert.IsFalse(clock.IsPlausible);
        }

        /// <summary>
        /// Verifies scaling metadata for every AMPINEL engineering-unit code.
        /// </summary>
        [TestMethod]
        public void AmpinelScalingDecodesEveryEngineeringUnit()
        {
            // Act and assert
            foreach (AmpinelUnitCode unitCode in Enum.GetValues(typeof(AmpinelUnitCode)))
            {
                var value = AmpinelScaling.DecodeSensor(1234, (byte)unitCode, out var sensorType, out var unit);

                Assert.IsTrue(value.HasValue);

                Assert.IsNotNull(unit);

                Assert.IsTrue(Enum.IsDefined(typeof(SensorType), sensorType));

                Assert.IsNull(AmpinelScaling.DecodeSensor(
                    AmpinelScaling.SensorNotAvailable,
                    (byte)unitCode,
                    out _,
                    out _));
            }

            Assert.AreEqual(1.0   , AmpinelScaling.DecodeCurrent(1000)    );
            Assert.AreEqual(1.0   , AmpinelScaling.DecodeVoltage(1000)    );
            Assert.AreEqual(100.0 , AmpinelScaling.DecodePower(1000)      );
            Assert.AreEqual(10.0  , AmpinelScaling.DecodeTemperature(1000));
            Assert.AreEqual(1000.0, AmpinelScaling.DecodeResistance(1000) );
        }

        /// <summary>
        /// Verifies AMPINEL values in base units. Checks metadata for the data and frequency readings.
        /// </summary>
        /// <param name="unitCode">The encoded AMPINEL unit.</param>
        /// <param name="expectedValue">The decoded value for a raw reading of two.</param>
        /// <param name="expectedType">The resulting sensor type.</param>
        /// <param name="expectedUnit">The resulting base-unit label.</param>
        [TestMethod]
        [DataRow((byte)AmpinelUnitCode.Hertz               ,                 2.0 , SensorType.Clock   , HardwareUnits.Hertz)]
        [DataRow((byte)AmpinelUnitCode.KilohertzThousandths,                 2.0 , SensorType.Clock   , HardwareUnits.Hertz)]
        [DataRow((byte)AmpinelUnitCode.MegahertzMillionths ,                 2.0 , SensorType.Clock   , HardwareUnits.Hertz)]
        [DataRow((byte)AmpinelUnitCode.GigahertzBillionths ,                 2.0 , SensorType.Clock   , HardwareUnits.Hertz)]
        [DataRow((byte)AmpinelUnitCode.Bits                ,                 0.25, SensorType.Data    , HardwareUnits.Bytes)]
        [DataRow((byte)AmpinelUnitCode.Kilobits            ,               250.0 , SensorType.Data    , HardwareUnits.Bytes)]
        [DataRow((byte)AmpinelUnitCode.Megabits            ,           250_000.0 , SensorType.Data    , HardwareUnits.Bytes)]
        [DataRow((byte)AmpinelUnitCode.Gigabits            ,       250_000_000.0 , SensorType.Data    , HardwareUnits.Bytes)]
        [DataRow((byte)AmpinelUnitCode.Megabytes           ,         2_000_000.0 , SensorType.Capacity, HardwareUnits.Bytes)]
        [DataRow((byte)AmpinelUnitCode.Gigabytes           ,     2_000_000_000.0 , SensorType.Capacity, HardwareUnits.Bytes)]
        [DataRow((byte)AmpinelUnitCode.Terabytes           , 2_000_000_000_000.0 , SensorType.Capacity, HardwareUnits.Bytes)]
        public void AmpinelDataAndFrequencyReadingsUseBaseUnits(byte unitCode, double expectedValue, SensorType expectedType, string expectedUnit)
        {
            // Arrange
            short raw = 2;

            // Act
            var value = AmpinelScaling.DecodeSensor(raw, unitCode, out var sensorType, out var unit);

            // Assert
            Assert.AreEqual(expectedValue, value);
            Assert.AreEqual(expectedType , sensorType);
            Assert.AreEqual(expectedUnit , unit);
        }

        /// <summary>
        /// Verifies AMPINEL construction, failed transport access and hardware forwarding.
        /// </summary>
        [TestMethod]
        public void AmpinelDeviceAndHardwareHandleUnavailableTransport()
        {
            // Arrange
            var hidDevice = new HIDDevice("missing-ampinel-device", AmpinelProtocol.ParsedInputLength, 64);
            var options   = new PowerMonitorHardwareProviderOptions { IOTimeoutMilliseconds = 10 };

            // Act and assert
            using var device = new AquaComputerAmpinelDevice(
                hidDevice,
                options,
                new UnavailableHIDReportConnection(AmpinelProtocol.ParsedInputLength, 64));

            Assert.IsTrue(device.Sensors.Count > 70);

            Assert.AreEqual(0, device.FanControls.Count);

            Assert.IsFalse(device.Initialize());
            Assert.IsFalse(device.Refresh());
            Assert.IsFalse(device.TrySetFanControlMode(null, FanControlMode.ManualDuty));
            Assert.IsFalse(device.TrySetManualFanDutyPercent(null, 50));
            Assert.IsFalse(device.TrySetAutomaticFanControl(null));

            using var hardware = new PowerMonitorHardware(device);

            Assert.AreEqual(device.ID                , hardware.ID               );
            Assert.AreEqual(device.Name              , hardware.Name             );
            Assert.AreEqual(device.Manufacturer      , hardware.Manufacturer     );
            Assert.AreEqual(device.Model             , hardware.Model            );
            Assert.AreEqual(device.SerialNumber      , hardware.SerialNumber     );
            Assert.AreEqual(device.HardwareVersion   , hardware.HardwareVersion  );
            Assert.AreEqual(device.FirmwareVersion   , hardware.FirmwareVersion  );
            Assert.AreEqual(device.Protocol          , hardware.Protocol         );
            Assert.AreEqual(HardwareType.PowerMonitor, hardware.HardwareType     );
            Assert.AreEqual(0                        , hardware.Information.Count);
            Assert.AreEqual(0                        , hardware.SubHardware.Count);

            Assert.AreSame(device.Sensors, hardware.Sensors);
            Assert.AreSame(device.FanControls, hardware.FanControls);
            Assert.AreSame(device.FanControls, hardware.Controls);

            hardware.Refresh();

            Assert.IsFalse(hardware.LastRefreshSucceeded);

            Assert.IsTrue(hardware.LastRefreshUtc.HasValue);

            Assert.IsFalse(hardware.TrySetManualFanDutyPercent(null, 10));
            Assert.IsFalse(hardware.TrySetFanControlMode(null, FanControlMode.Automatic));
            Assert.IsFalse(hardware.TrySetAutomaticFanControl(null));

            var controller = (IFanControlController)hardware;

            Assert.IsFalse(controller.TrySetManualFanDutyPercent(null, 10));
            Assert.IsFalse(controller.TrySetFanControlMode(null, FanControlMode.Automatic));
            Assert.IsFalse(controller.TrySetAutomaticFanControl(null));
        }

        /// <summary>
        /// Verifies device factories, WireView probing validation and disabled provider discovery.
        /// </summary>
        [TestMethod]
        public void FactoriesProbeAndProviderHandleUnavailableDevices()
        {
            // Arrange
            var options = new PowerMonitorHardwareProviderOptions
            {
                IncludeHIDDevices     = false,
                IncludeSerialDevices  = false,
                IOTimeoutMilliseconds = 10,
            };

            var factory = new PowerMonitorDeviceFactory();

            // Act and assert
            Assert.IsNull(factory.Create((HIDDevice)null, options));
            Assert.IsNull(factory.Create((SerialDeviceInfo)null, options));

            Assert.IsFalse(ThermalGrizzlyWireViewProbe.TryIdentify(null, options, out _));
            Assert.IsFalse(ThermalGrizzlyWireViewProbe.TryIdentify(new SerialDeviceInfo(), options, out _));
            Assert.IsFalse(ThermalGrizzlyWireViewProbe.TryIdentify(
                new SerialDeviceInfo
                {
                    HardwareID = "VID_0483&PID_5740",
                    PortName   = string.Empty,
                },
                options,
                out _));

            foreach (WireViewProduct product in Enum.GetValues(typeof(WireViewProduct)))
            {
                Assert.AreEqual(
                    product == WireViewProduct.Pro2
                 || product == WireViewProduct.Pro2Noctua
                 || product == WireViewProduct.WireView2
                 || product == WireViewProduct.WireView2Phanteks,
                    ThermalGrizzlyWireViewProbe.IsSupported(product));
            }

            Assert.ThrowsExactly<ArgumentNullException>(() => new PowerMonitorHardwareProvider(null));
            Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => new PowerMonitorHardwareProvider(
                new PowerMonitorHardwareProviderOptions { IOTimeoutMilliseconds = 0 }));

            var enumerator = new PowerMonitorTestDeviceEnumerator();
            var provider = new PowerMonitorHardwareProvider(options, enumerator, enumerator);

            Assert.AreEqual(0, provider.DiscoverPowerMonitorHardware().Count);
            Assert.AreEqual(0, provider.DiscoverHardware().Count            );
            Assert.AreEqual(0, provider.Hardware.Count                      );

            provider.Dispose();
            provider.Dispose();

            provider.OnDeviceListChanged(null, EventArgs.Empty);

            var supportedHID = CreateAmpinelHIDDevice();

            Assert.IsTrue(AquaComputerAmpinelDevice.IsSupported(supportedHID));

            using var supportedDevice = factory.Create(supportedHID, options);

            Assert.IsInstanceOfType<AquaComputerAmpinelDevice>(supportedDevice);
        }

        /// <summary>
        /// Verifies that discovery rejects unsupported candidates and publishes rediscovery requests.
        /// </summary>
        [TestMethod]
        public void DiscoveryRejectsUnsupportedCandidatesAndSignalsRediscovery()
        {
            // Arrange
            var options = new PowerMonitorHardwareProviderOptions
            {
                IncludeHIDDevices     = true,
                IncludeSerialDevices  = true,
                IOTimeoutMilliseconds = 10,
            };

            var enumerator = new PowerMonitorTestDeviceEnumerator
            {
                HIDDevices = new[] { new HIDDevice("unsupported-device", 1, 1) },
                SerialDevices = new[]
                {
                    new SerialDeviceInfo { HardwareID = "VID_0483&PID_5740", PortName = string.Empty },
                },
            };

            using var provider = new PowerMonitorHardwareProvider(options, enumerator, enumerator);

            int rediscoveryRequests = 0;
            provider.RediscoveryRequested += (_, _) => ++rediscoveryRequests;

            // Act
            var hardware = provider.DiscoverPowerMonitorHardware();
            provider.OnDeviceListChanged(null, EventArgs.Empty);

            // Assert
            Assert.IsEmpty(hardware);

            Assert.AreEqual(1, rediscoveryRequests);
        }

        /// <summary>
        /// Verifies complete AMPINEL snapshot projection and pending-snapshot refresh handling.
        /// </summary>
        [TestMethod]
        public void AmpinelDeviceAppliesCompleteParsedSnapshot()
        {
            // Act and assert
            var report = PowerMonitorProtocolTests.CreateAmpinelInputReport();

            Assert.IsTrue(AmpinelProtocol.TryParseInputReport(report, null, out var snapshot, out var reason), reason);

            var hidDevice = new HIDDevice("missing-ampinel-device", AmpinelProtocol.ParsedInputLength, 64);

            using var device = new AquaComputerAmpinelDevice(
                hidDevice,
                new PowerMonitorHardwareProviderOptions { IOTimeoutMilliseconds = 10 });

            device.ApplyDeviceInformation(null);
            device.ApplyDeviceInformation(snapshot.DeviceInfo);
            device.ApplySnapshot(snapshot);

            Assert.AreEqual(snapshot.DeviceInfo.SerialNumber.ToString(CultureInfo.InvariantCulture)   , device.SerialNumber   );
            Assert.AreEqual(snapshot.DeviceInfo.HardwareVersion.ToString(CultureInfo.InvariantCulture), device.HardwareVersion);
            Assert.AreEqual(snapshot.DeviceInfo.FirmwareVersion.ToString(CultureInfo.InvariantCulture), device.FirmwareVersion);

            Assert.IsTrue(device.Sensors.Any(sensor => sensor.Value.HasValue));

            device.PendingSnapshot = snapshot;

            Assert.IsTrue(device.Refresh());

            Assert.IsNull(device.PendingSnapshot);
        }

        /// <summary>
        /// Verifies WireView transport failures, control guards and model validation.
        /// </summary>
        [TestMethod]
        public void WireViewDevicesHandleUnavailableSerialTransportAndInvalidModels()
        {
            // Arrange
            var serialInfo = new SerialDeviceInfo
            {
                HardwareID   = "VID_0483&PID_5740",
                PortName     = string.Empty,
                FriendlyName = "WireView",
                Manufacturer = "Thermal Grizzly",
            };
            var options = new PowerMonitorHardwareProviderOptions
            {
                EnableFanControlWrites = true,
                IOTimeoutMilliseconds  = 10,
            };

            using var pro2 = new ThermalGrizzlyWireViewPro2Device(serialInfo, options);

            using var wireView2 = new ThermalGrizzlyWireView2Device(serialInfo, options, WireViewProduct.WireView2);

            // Act and assert
            Assert.IsFalse(pro2.Initialize());
            Assert.IsFalse(pro2.Refresh());
            Assert.IsFalse(wireView2.Initialize());
            Assert.IsFalse(wireView2.Refresh());
            Assert.IsFalse(pro2.ParseFrame(null));
            Assert.IsFalse(wireView2.ParseFrame(null));

            var fanControl = pro2.FanControls.Single();

            Assert.IsFalse(pro2.TrySetManualFanDutyPercent(null, 50));
            Assert.IsFalse(pro2.TrySetManualFanDutyPercent(fanControl, -1));
            Assert.IsFalse(pro2.TrySetManualFanDutyPercent(fanControl, 101));
            Assert.IsFalse(pro2.TrySetManualFanDutyPercent(fanControl, 50));
            Assert.IsFalse(pro2.TrySetAutomaticFanControl(null));
            Assert.IsFalse(pro2.TrySetAutomaticFanControl(fanControl));
            Assert.IsFalse(pro2.TrySetFanControlMode(fanControl, FanControlMode.ManualDuty));
            Assert.IsFalse(pro2.TrySetFanControlMode(fanControl, FanControlMode.Automatic));
            Assert.IsFalse(pro2.TrySetFanControlMode(fanControl, (FanControlMode)(-1)));

            Assert.ThrowsExactly<ArgumentNullException>(
                () => new ThermalGrizzlyWireViewPro2Device(null, options));
            Assert.ThrowsExactly<ArgumentNullException>(
                () => new ThermalGrizzlyWireViewPro2Device(serialInfo, null));
            Assert.ThrowsExactly<ArgumentOutOfRangeException>(
                () => new ThermalGrizzlyWireViewPro2Device(serialInfo, options, WireViewProduct.WireView2));
            Assert.ThrowsExactly<ArgumentOutOfRangeException>(
                () => new ThermalGrizzlyWireView2Device(serialInfo, options, WireViewProduct.Pro2));

            foreach (WireViewPowerCapability capability in Enum.GetValues(typeof(WireViewPowerCapability)))
            {
                Assert.IsTrue(ThermalGrizzlyWireViewDeviceBase.DecodePowerCapability(capability).HasValue);
            }

            Assert.IsNull(ThermalGrizzlyWireViewDeviceBase.DecodePowerCapability((WireViewPowerCapability)byte.MaxValue));
        }

        /// <summary>
        /// Verifies WireView protected transport guards and fan-configuration projection.
        /// </summary>
        [TestMethod]
        public void WireViewProtectedHelpersHandleInvalidDataAndConfigurations()
        {
            // Arrange
            var serialInfo = new SerialDeviceInfo
            {
                HardwareID   = "VID_0483&PID_5740",
                PortName     = string.Empty,
                FriendlyName = "WireView",
            };
            var options = new PowerMonitorHardwareProviderOptions
            {
                EnableFanControlWrites = true,
                IOTimeoutMilliseconds  = 10,
            };

            using var pro2 = new ThermalGrizzlyWireViewPro2Device(serialInfo, options);

            // Act and assert
            pro2.SetCommonSensorValues(null, 0, 0, 0, WireViewPowerCapability.Watts600, 0, 0);
            pro2.SetCommonSensorValues(Array.Empty<WireViewPowerReading>(), 0, 0, 0, WireViewPowerCapability.Watts600, 0, 0);

            Assert.IsFalse(pro2.TryWriteConfiguration(null, 0));
            Assert.IsFalse(pro2.TryWriteConfiguration(new byte[1], 2));
            Assert.IsFalse(pro2.TryWriteConfiguration(new byte[10], 10));

            pro2.ApplyFanConfiguration(Array.Empty<byte>(), 42);

            var fixedConfiguration = WireViewStructureMarshal.Write(
                new WireViewPro2ConfigurationV3
                {
                    Version      = (byte)WireViewConfigurationVersion.Version3,
                    FriendlyName = new byte[32],
                    FanConfiguration = new WireViewFanConfiguration
                    {
                        Mode        = WireViewFanMode.Fixed,
                        MinimumDuty = 37,
                    },
                });
            var curveConfiguration = WireViewStructureMarshal.Write(
                new WireViewPro2ConfigurationV3
                {
                    Version      = (byte)WireViewConfigurationVersion.Version3,
                    FriendlyName = new byte[32],
                    FanConfiguration = new WireViewFanConfiguration
                    {
                        Mode        = WireViewFanMode.Curve,
                        MinimumDuty = 20,
                    },
                });
            var unknownConfiguration = WireViewStructureMarshal.Write(
                new WireViewPro2ConfigurationV3
                {
                    Version      = (byte)WireViewConfigurationVersion.Version3,
                    FriendlyName = new byte[32],
                    FanConfiguration = new WireViewFanConfiguration
                    {
                        Mode        = (WireViewFanMode)byte.MaxValue,
                        MinimumDuty = 10,
                    },
                });

            pro2.ApplyFanConfiguration(fixedConfiguration, null);

            Assert.AreEqual(FanControlMode.ManualDuty, pro2.FanControls.Single().CurrentMode);

            pro2.ApplyFanConfiguration(curveConfiguration, 55);

            Assert.AreEqual(FanControlMode.Automatic, pro2.FanControls.Single().CurrentMode       );
            Assert.AreEqual(55.0                    , pro2.FanControls.Single().CurrentDutyPercent);

            pro2.ApplyFanConfiguration(unknownConfiguration, null);

            Assert.AreEqual(FanControlMode.Unknown, pro2.FanControls.Single().CurrentMode);

            pro2.ConfigurationVersion = 99;

            Assert.IsFalse(pro2.TryReadConfiguration(out var configuration));
            Assert.IsNull(configuration);

            var sensor = new PowerMonitorSensor("power/sensor", "Sensor", SensorType.Power, null);

            Assert.AreEqual("Sensor"    , sensor.Name);
            Assert.AreEqual(string.Empty, sensor.Unit);

            Assert.ThrowsExactly<ArgumentNullException>(
                () => new PowerMonitorSensor(null, "Sensor", SensorType.Power, "W"));
        }

        /// <summary>
        /// Verifies failure branches using simulated HID and serial transports.
        /// </summary>
        [TestMethod]
        public void NativeTransportHelpersRejectUnavailableAndMalformedInputs()
        {
            // Arrange
            var options  = new PowerMonitorHardwareProviderOptions { IOTimeoutMilliseconds = 10 };
            var smallHID = new HIDDevice("missing-ampinel-device", AmpinelProtocol.ParsedInputLength, 64);
            var fullHID  = CreateAmpinelHIDDevice();

            // Act and assert
            Assert.IsFalse(AquaComputerAmpinelDevice.IsSupported(null));
            Assert.IsFalse(AquaComputerAmpinelDevice.IsSupported(new HIDDevice("wrong-device", 1, 1)));

            Assert.IsTrue(AquaComputerAmpinelDevice.IsAmpinelInterface("hid#vid_0c70&pid_f015&mi_01"));

            Assert.IsFalse(AquaComputerAmpinelDevice.IsAmpinelInterface("hid#vid_0c70&pid_f015&mi_00"));

            using var smallDevice = new AquaComputerAmpinelDevice(smallHID, options);

            using var fullDevice = new AquaComputerAmpinelDevice(fullHID, options);

            smallDevice.TryReadNamesFeatureReportCore(null);

            var namesReport = CreateNamesReport();

            fullDevice.TryReadNamesFeatureReportCore(buffer => Buffer.BlockCopy(namesReport, 0, buffer, 0, namesReport.Length));

            Assert.AreEqual("SensorName00", fullDevice.Names.GetSensorName(0).Text);

            foreach (var exception in new Exception[]
            {
                new IOException(),
                new TimeoutException(),
                new UnauthorizedAccessException(),
                new NotSupportedException(),
            })
            {
                fullDevice.TryReadNamesFeatureReportCore(_ => throw exception);
            }

            using var validSnapshotStream = new MemoryStream(CreateMinimalInputReport());

            Assert.IsTrue(fullDevice.TryReadSnapshot(validSnapshotStream, out var parsedSnapshot));
            Assert.IsNotNull(parsedSnapshot);

            using var shortSnapshotStream = new MemoryStream(new byte[] { AmpinelProtocol.SensorInputReportID });

            Assert.IsFalse(fullDevice.TryReadSnapshot(shortSnapshotStream, out parsedSnapshot));

            Assert.IsNull(parsedSnapshot);

            var malformedReports = new byte[AmpinelProtocol.ParsedInputLength * 4];

            for (int offset = 0; offset < malformedReports.Length; offset += AmpinelProtocol.ParsedInputLength)
            {
                malformedReports[offset] = 0xFF;
            }

            using var malformedSnapshotStream = new MemoryStream(malformedReports);

            Assert.IsFalse(fullDevice.TryReadSnapshot(malformedSnapshotStream, out parsedSnapshot));

            Assert.IsNull(parsedSnapshot);

            foreach (var exception in new Exception[]
            {
                new IOException(),
                new TimeoutException(),
                new UnauthorizedAccessException(),
            })
            {
                using var throwingStream = new ThrowingReadStream(exception);

                Assert.IsFalse(fullDevice.TryReadSnapshot(throwingStream, out parsedSnapshot));

                Assert.IsNull(parsedSnapshot);
            }

            var serialInfo = new SerialDeviceInfo
            {
                HardwareID = "VID_0483&PID_5740",
                PortName   = string.Empty,
            };

            using var zeroTimeoutDevice = new ThermalGrizzlyWireViewPro2Device(
                serialInfo,
                new PowerMonitorHardwareProviderOptions { IOTimeoutMilliseconds = 0 });

            Assert.IsFalse(ThermalGrizzlyWireViewProbe.IsSupported((WireViewProduct)byte.MaxValue));
            Assert.IsFalse(WireViewPro2Configuration.TryOverwrite(null, Array.Empty<byte>()));

            Assert.IsFalse(WireViewPro2Configuration.TryReadFanConfiguration(null, out _));
            Assert.IsFalse(WireViewPro2Configuration.TryApplyAutomaticDefaults(null));

            var fragmentedResponse = new Queue<byte[]>(new[]
            {
                new byte[] { 1, 2 },
                new byte[] { 3, 4, 5 },
            });

            Assert.IsTrue(ThermalGrizzlyWireViewProbe.TryReadExactlyCore(
                (buffer, offset, count) =>
                {
                    var fragment = fragmentedResponse.Dequeue();

                    Buffer.BlockCopy(fragment, 0, buffer, offset, Math.Min(count, fragment.Length));

                    return Math.Min(count, fragment.Length);
                },
                5,
                1000,
                out var exactResponse));
            CollectionAssert.AreEqual(new byte[] { 1, 2, 3, 4, 5 }, exactResponse);

            Assert.IsFalse(ThermalGrizzlyWireViewProbe.TryReadExactlyCore(
                (_, _, _) => throw new TimeoutException(),
                1,
                1000,
                out exactResponse));

            Assert.IsNull(exactResponse);

            var welcomeBytes   = System.Text.Encoding.ASCII.GetBytes("Thermal Grizzly WireView\0");
            int availableCalls = 0;
            int waitCalls      = 0;
            bool rtsDisabled   = false;

            Assert.IsTrue(ThermalGrizzlyWireViewProbe.TryReadWelcomeMessageCore(
                () => availableCalls++ == 0 ? 0 : welcomeBytes.Length,
                (buffer, offset, count) =>
                {
                    Buffer.BlockCopy(welcomeBytes, 0, buffer, offset, Math.Min(count, welcomeBytes.Length));

                    return Math.Min(count, welcomeBytes.Length);
                },
                () => rtsDisabled = true,
                _ => ++waitCalls,
                1000,
                out var welcomeMessage));

            Assert.AreEqual("Thermal Grizzly WireView", welcomeMessage);
            Assert.AreEqual(1                         , waitCalls     );

            Assert.IsTrue(rtsDisabled);

            Assert.IsFalse(ThermalGrizzlyWireViewProbe.TryReadWelcomeMessageCore(
                () => 0,
                (_, _, _) => 0,
                () => rtsDisabled = true,
                _ => { },
                0,
                out welcomeMessage));

            Assert.AreEqual(string.Empty, welcomeMessage);

            Assert.IsFalse(ThermalGrizzlyWireViewProbe.TryReadWelcomeMessageCore(
                () => 1,
                (_, _, _) => 0,
                () => { },
                _ => { },
                1,
                out welcomeMessage));

            var fullWelcome = Enumerable.Repeat((byte)'A', 64).ToArray();

            Assert.IsTrue(ThermalGrizzlyWireViewProbe.TryReadWelcomeMessageCore(
                () => fullWelcome.Length,
                (buffer, offset, count) =>
                {
                    Buffer.BlockCopy(fullWelcome, 0, buffer, offset, count);

                    return count;
                },
                () => { },
                _ => { },
                1000,
                out welcomeMessage));

            Assert.AreEqual(new string('A', 64), welcomeMessage);

            var mutableSensor = new PowerMonitorSensor("mutable", "Original", SensorType.Other, null);

            mutableSensor.Name = "Renamed";

            Assert.AreEqual("Renamed", mutableSensor.Name              );
            Assert.AreEqual("Renamed", mutableSensor.LocalizedName.Text);

            Assert.ThrowsExactly<ArgumentNullException>(() => mutableSensor.LocalizedName = null);

            var availableFanControl = zeroTimeoutDevice.FanControls.Single();

            Assert.IsFalse(string.IsNullOrWhiteSpace(availableFanControl.ID));
            Assert.IsFalse(string.IsNullOrWhiteSpace(availableFanControl.Name));
        }

        #endregion

        #region Private

        /// <summary>
        /// Verifies that create minimal input report.
        /// </summary>
        /// <returns>The newly created minimal input report entries.</returns>
        private static byte[] CreateMinimalInputReport()
        {
            var report = new byte[AmpinelProtocol.ParsedInputLength];

            report[0] = AmpinelProtocol.SensorInputReportID;

            report.WriteUInt16BigEndian(1, AmpinelProtocol.KnownStructureID);

            report[39] = 30;
            report[40] = 15;
            report[41] = 12;
            report[42] = 17;
            report[43] = 7;

            report.WriteUInt16BigEndian(44, 2026);
            report.WriteUInt16BigEndian(46, 198 );

            report[48] = 5;

            return report;
        }

        /// <summary>
        /// Creates a synthetic AMPINEL HID descriptor.
        /// </summary>
        private static HIDDevice CreateAmpinelHIDDevice()
        {
            return (HIDDevice)Activator.CreateInstance(
                typeof(HIDDevice),
                BindingFlags.Instance | BindingFlags.NonPublic,
                null,
                new object[]
                {
                    "missing-ampinel-device",
                    "missing-ampinel-device",
                    0x0C70,
                    AmpinelProtocol.KnownProductID,
                    0,
                    (int?)1,
                    "Aqua Computer",
                    "AMPINEL",
                    "TEST",
                    AmpinelProtocol.ParsedInputLength,
                    64,
                    AmpinelProtocol.RequiredNamesFeatureReportLength,
                    true,
                },
                CultureInfo.InvariantCulture);
        }

        /// <summary>
        /// Verifies that create names report.
        /// </summary>
        /// <returns>The newly created names report entries.</returns>
        private static byte[] CreateNamesReport()
        {
            var report = new byte[AmpinelProtocol.RequiredNamesFeatureReportLength];

            report[0] = AmpinelProtocol.NamesFeatureReportID;

            // Populate every fixed-width Ampinel name slot with deterministic test data.
            // Populate every fixed-width Ampinel name slot with deterministic test data.
            for (int index = 0; index < AmpinelProtocol.FeatureNameCount; ++index)
            {
                var name = index < AmpinelProtocol.SensorCount
                    ? "SensorName" + index.ToString("00")
                    : "ExtraName" + index.ToString("00");

                WriteFixedText(report, 1 + index * AmpinelProtocol.FeatureNameLength, name);
            }

            return report;
        }

        /// <summary>
        /// Verifies that write fixed text.
        /// </summary>
        /// <param name="buffer">The buffer that receives or supplies the operation data.</param>
        /// <param name="offset">The zero-based byte offset at which processing begins.</param>
        /// <param name="value">The value to write to the target device or register.</param>
        private static void WriteFixedText(byte[] buffer, int offset, string value)
        {
            for (int index = 0; index < value.Length; ++index)
            {
                buffer[offset + index] = (byte)value[index];
            }
        }

        /// <summary>
        /// Provides a deterministic failing stream for native transport error tests.
        /// </summary>
        private sealed class ThrowingReadStream : MemoryStream
        {
            #region Constructor

            /// <summary>
            /// Initializes a new instance that throws the supplied exception from every read.
            /// </summary>
            /// <param name="exception">The exception raised by the simulated transport.</param>
            public ThrowingReadStream(Exception exception)
            {
                _exception = exception;
            }

            #endregion

            #region Fields

            readonly Exception _exception;

            #endregion

            #region Public

            /// <inheritdoc/>
            public override int Read(byte[] buffer, int offset, int count)
            {
                throw _exception;
            }

            #endregion
        }

        #endregion
    }
}
