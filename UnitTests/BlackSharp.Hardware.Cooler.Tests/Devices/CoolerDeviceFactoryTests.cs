// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Cooler.Devices;
using BlackSharp.Hardware.Cooler.Models;
using BlackSharp.Hardware.Cooler.Protocols.Asetek;
using BlackSharp.Hardware.Cooler.Protocols.Razer;
using BlackSharp.Hardware.Cooler.Provider;
using BlackSharp.Hardware.Cooler.Tests.TestInfrastructure;
using BlackSharp.IO.HID;
using BlackSharp.IO.Ports;
using BlackSharp.IO.Ports.Models;
using System.Runtime.InteropServices;
using PlatformOperatingSystem = BlackSharp.Core.Platform.OperatingSystem;

namespace BlackSharp.Hardware.Cooler.Tests.Devices
{
    /// <summary>
    /// Verifies every supported HID identity through the complete cooler device model.
    /// </summary>
    [TestClass]
    public sealed class CoolerDeviceFactoryTests
    {
        #region Public

        /// <summary>
        /// Verifies that every supported HID identity selects the expected protocol implementation.
        /// </summary>
        [TestMethod]
        public void SupportedHIDIdentitiesCreateExpectedProtocolModels()
        {
            // Arrange
            var identities = new HidProtocolCase[]
            {
                new HidProtocolCase(0x0C70, 0xF003, CoolerProtocol.AquaComputerMPS               ),
                new HidProtocolCase(0x0C70, 0xF00A, CoolerProtocol.AquaComputerFarbwerk          ),
                new HidProtocolCase(0x0C70, 0xF00B, CoolerProtocol.AquaComputerAquastreamUltimate),
                new HidProtocolCase(0x0C70, 0xF00D, CoolerProtocol.AquaComputerQuadro            ),
                new HidProtocolCase(0x0C70, 0xF00E, CoolerProtocol.AquaComputerD5Next            ),
                new HidProtocolCase(0x0C70, 0xF010, CoolerProtocol.AquaComputerFarbwerk360       ),
                new HidProtocolCase(0x0C70, 0xF011, CoolerProtocol.AquaComputerOcto              ),
                new HidProtocolCase(0x0C70, 0xF012, CoolerProtocol.AquaComputerHighFlowNext      ),
                new HidProtocolCase(0x0C70, 0xF014, CoolerProtocol.AquaComputerLeakShield        ),
                new HidProtocolCase(0x0C70, 0xF0B6, CoolerProtocol.AquaComputerAquastreamXT      ),
                new HidProtocolCase(0x3904, 0xF001, CoolerProtocol.ArcticFanController           ),
                new HidProtocolCase(0x1532, 0x0F3C, CoolerProtocol.RazerPWMFanController         ),
                new HidProtocolCase(0x1E71, 0x170E, CoolerProtocol.NZXTKrakenV2                  ),
                new HidProtocolCase(0x1E71, 0x1711, CoolerProtocol.NZXTGridV3                    ),
                new HidProtocolCase(0x1E71, 0x2007, CoolerProtocol.NZXTKrakenV3                  ),
                new HidProtocolCase(0x1E71, 0x2014, CoolerProtocol.NZXTKrakenV3                  ),
                new HidProtocolCase(0x1E71, 0x3008, CoolerProtocol.NZXTKrakenV3                  ),
                new HidProtocolCase(0x1E71, 0x300C, CoolerProtocol.NZXTKrakenV3                  ),
                new HidProtocolCase(0x1E71, 0x300E, CoolerProtocol.NZXTKrakenV3                  ),
                new HidProtocolCase(0x1E71, 0x3012, CoolerProtocol.NZXTKrakenV3                  ),
                new HidProtocolCase(0x1B1C, 0x0C1C, CoolerProtocol.CorsairCommanderCore          ),
                new HidProtocolCase(0x1B1C, 0x0C2A, CoolerProtocol.CorsairCommanderCore          ),
                new HidProtocolCase(0x1B1C, 0x0C32, CoolerProtocol.CorsairCommanderCore          ),
                new HidProtocolCase(0x1B1C, 0x0C10, CoolerProtocol.CorsairCommanderPro           ),
                new HidProtocolCase(0x1B1C, 0x0C1A, CoolerProtocol.CorsairCommanderPro           ),
                new HidProtocolCase(0x1B1C, 0x1D00, CoolerProtocol.CorsairCommanderPro           ),
                new HidProtocolCase(0x1B1C, 0x1D02, CoolerProtocol.CorsairCommanderPro           ),
                new HidProtocolCase(0x1B1C, 0x1D04, CoolerProtocol.CorsairCommanderPro           ),
                new HidProtocolCase(0x1B1C, 0x1D06, CoolerProtocol.CorsairCommanderPro           ),
                new HidProtocolCase(0x1B1C, 0x1D08, CoolerProtocol.CorsairCommanderPro           ),
                new HidProtocolCase(0x1B1C, 0x1D0A, CoolerProtocol.CorsairCommanderPro           ),
                new HidProtocolCase(0x1B1C, 0x0C14, CoolerProtocol.CorsairPlatinum               ),
                new HidProtocolCase(0x1B1C, 0x0C17, CoolerProtocol.CorsairPlatinum               ),
                new HidProtocolCase(0x1B1C, 0x0C18, CoolerProtocol.CorsairPlatinum               ),
                new HidProtocolCase(0x1B1C, 0x0C19, CoolerProtocol.CorsairPlatinum               ),
                new HidProtocolCase(0x1B1C, 0x0C20, CoolerProtocol.CorsairPlatinum               ),
                new HidProtocolCase(0x1B1C, 0x0C21, CoolerProtocol.CorsairPlatinum               ),
                new HidProtocolCase(0x1B1C, 0x0C22, CoolerProtocol.CorsairPlatinum               ),
                new HidProtocolCase(0x1B1C, 0x0C2D, CoolerProtocol.CorsairPlatinum               ),
                new HidProtocolCase(0x1B1C, 0x0C2E, CoolerProtocol.CorsairPlatinum               ),
                new HidProtocolCase(0x1B1C, 0x0C2F, CoolerProtocol.CorsairPlatinum               ),
                new HidProtocolCase(0x1B1C, 0x0C30, CoolerProtocol.CorsairPlatinum               ),
                new HidProtocolCase(0x1B1C, 0x0C34, CoolerProtocol.CorsairPlatinum               ),
                new HidProtocolCase(0x1B1C, 0x0C35, CoolerProtocol.CorsairPlatinum               ),
                new HidProtocolCase(0x1B1C, 0x0C36, CoolerProtocol.CorsairPlatinum               ),
                new HidProtocolCase(0x1B1C, 0x0C37, CoolerProtocol.CorsairPlatinum               ),
                new HidProtocolCase(0x1B1C, 0x0C40, CoolerProtocol.CorsairPlatinum               ),
                new HidProtocolCase(0x1B1C, 0x0C41, CoolerProtocol.CorsairPlatinum               ),
                new HidProtocolCase(0x2433, 0xB111, CoolerProtocol.AsetekHydro                   ),
                new HidProtocolCase(0x2433, 0xB200, CoolerProtocol.AsetekHydro                   ),
                new HidProtocolCase(0x1B1C, 0x0C02, CoolerProtocol.AsetekHydro                   ),
                new HidProtocolCase(0x1B1C, 0x0C03, CoolerProtocol.AsetekHydro                   ),
                new HidProtocolCase(0x1B1C, 0x0C07, CoolerProtocol.AsetekHydro                   ),
                new HidProtocolCase(0x1B1C, 0x0C08, CoolerProtocol.AsetekHydro                   ),
                new HidProtocolCase(0x1B1C, 0x0C09, CoolerProtocol.AsetekHydro                   ),
                new HidProtocolCase(0x1B1C, 0x0C0A, CoolerProtocol.AsetekHydro                   ),
                new HidProtocolCase(0x1B1C, 0x0C12, CoolerProtocol.AsetekHydro                   ),
                new HidProtocolCase(0x1B1C, 0x0C13, CoolerProtocol.AsetekHydro                   ),
                new HidProtocolCase(0x1B1C, 0x0C15, CoolerProtocol.AsetekHydro                   ),
                new HidProtocolCase(0x1B1C, 0x0C16, CoolerProtocol.AsetekHydro                   ),
                new HidProtocolCase(0x0DB0, 0x6A04, CoolerProtocol.MSICoreLiquid                 ),
                new HidProtocolCase(0x0DB0, 0x6A05, CoolerProtocol.MSICoreLiquid                 ),
                new HidProtocolCase(0x0DB0, 0x6A10, CoolerProtocol.MSICoreLiquid                 ),
                new HidProtocolCase(0x0DB0, 0x6A11, CoolerProtocol.MSICoreLiquid                 ),
                new HidProtocolCase(0x0DB0, 0x6A15, CoolerProtocol.MSICoreLiquid                 ),
                new HidProtocolCase(0x0DB0, 0x6A16, CoolerProtocol.MSICoreLiquid                 ),
            };
            var options = new CoolerHardwareProviderOptions();

            // Act and assert
            foreach (var identity in identities)
            {
                using var device = CoolerDeviceFactory.Create(
                    HIDDeviceTestFactory.Create("unused", identity.VendorID, identity.ProductID),
                    options);

                if (!PlatformOperatingSystem.IsWindows()
                 && identity.Protocol == CoolerProtocol.AsetekHydro)
                {
                    Assert.IsNull(
                        device,
                        $"Asetek VID {identity.VendorID:X4}, PID {identity.ProductID:X4} must use direct USB discovery on this platform.");

                    continue;
                }

                Assert.IsNotNull(device, $"VID {identity.VendorID:X4}, PID {identity.ProductID:X4}");
                Assert.AreEqual(identity.Protocol, device.Protocol);
            }

            using var serialDevice = CoolerDeviceFactory.Create(
                new SerialDeviceInfo
                {
                    HardwareID   = "USB\\VID_0483&PID_5740",
                    PortName     = "COM_DOES_NOT_EXIST",
                    FriendlyName = "EK Loop Control",
                    Manufacturer = "EK",
                },
                options);

            Assert.IsNotNull(serialDevice);
            Assert.AreEqual(CoolerProtocol.EKLoopControl, serialDevice.Protocol);
        }

        /// <summary>
        /// Verifies every distinct HID protocol implementation through its public initialization and refresh boundary.
        /// </summary>
        [TestMethod]
        public void RepresentativeHIDDevicesExerciseEveryProtocolImplementation()
        {
            // Arrange
            var identities = new HidIdentity[]
            {
                new HidIdentity(0x0C70, 0xF003),
                new HidIdentity(0x0C70, 0xF00A),
                new HidIdentity(0x0C70, 0xF00B),
                new HidIdentity(0x0C70, 0xF00D),
                new HidIdentity(0x0C70, 0xF00E),
                new HidIdentity(0x0C70, 0xF010),
                new HidIdentity(0x0C70, 0xF011),
                new HidIdentity(0x0C70, 0xF012),
                new HidIdentity(0x0C70, 0xF014),
                new HidIdentity(0x0C70, 0xF0B6),
                new HidIdentity(0x3904, 0xF001),
                new HidIdentity(0x1532, 0x0F3C),
                new HidIdentity(0x1E71, 0x170E),
                new HidIdentity(0x1E71, 0x1711),
                new HidIdentity(0x1E71, 0x2007),
                new HidIdentity(0x1B1C, 0x0C1C),
                new HidIdentity(0x1B1C, 0x0C10),
                new HidIdentity(0x1B1C, 0x0C14),
                new HidIdentity(0x2433, 0xB111),
                new HidIdentity(0x0DB0, 0x6A04),
            };

            var options = new CoolerHardwareProviderOptions
            {
                EnableFanControlWrites = true,
                IOTimeoutMilliseconds  = 10,
            };

            var path = Path.GetTempFileName();

            // Act and assert
            try
            {
                // Exercise each cooler through the HID factory and refresh the devices it opens.
                foreach (var identity in identities)
                {
                    File.WriteAllBytes(path, CreateProtocolPayload(identity.VendorID, identity.ProductID));

                    using var device = CoolerDeviceFactory.Create(
                        HIDDeviceTestFactory.Create(path, identity.VendorID, identity.ProductID),
                        options);

                    if (!PlatformOperatingSystem.IsWindows()
                     && AsetekHydroDevice.IsSupported(identity.VendorID, identity.ProductID))
                    {
                        Assert.IsNull(device, "Asetek coolers are discovered over USB on Linux.");

                        continue;
                    }

                    Assert.IsNotNull(device, $"VID {identity.VendorID:X4}, PID {identity.ProductID:X4}");

                    var initialized = device.Initialize();

                    if (initialized)
                    {
                        File.WriteAllBytes(path, CreateProtocolPayload(identity.VendorID, identity.ProductID, true));
                        device.Refresh();
                    }

                    using var hardware = new CoolerHardware(device);

                    _ = hardware.ID;
                    _ = hardware.Name;
                    _ = hardware.Manufacturer;
                    _ = hardware.Model;
                    _ = hardware.SerialNumber;
                    _ = hardware.HardwareVersion;
                    _ = hardware.FirmwareVersion;
                    _ = hardware.Protocol;
                    _ = hardware.Information;
                    _ = hardware.Sensors;
                    _ = hardware.FanControls;
                    _ = hardware.Controls;
                    _ = hardware.SubHardware;

                    if (initialized)
                    {
                        hardware.Refresh();
                    }

                    hardware.TrySetAutomaticFanControl(null);
                    hardware.TrySetFanControlMode(null, FanControlMode.Automatic);
                    hardware.TrySetFanControlMode(null, FanControlMode.ManualDuty);
                    hardware.TrySetManualFanDutyPercent(null, 50);

                    foreach (var control in hardware.FanControls)
                    {
                        hardware.TrySetAutomaticFanControl(control);
                        hardware.TrySetFanControlMode(control, FanControlMode.Automatic);
                        hardware.TrySetFanControlMode(control, FanControlMode.ManualDuty);
                        hardware.TrySetManualFanDutyPercent(control, 50);
                    }
                }

                using var serialDevice = CoolerDeviceFactory.Create(
                    new SerialDeviceInfo
                    {
                        HardwareID   = "USB\\VID_0483&PID_5740",
                        PortName     = string.Empty,
                        FriendlyName = "EK Loop Control",
                        Manufacturer = "EK",
                    },
                    options);

                Assert.IsNotNull(serialDevice);
                serialDevice.Initialize();
                serialDevice.Refresh();
            }
            finally
            {
                try
                {
                    File.Delete(path);
                }
                catch (IOException)
                {
                }
            }
        }

        /// <summary>
        /// Verifies that every Asetek identity remains part of the direct USB discovery set.
        /// </summary>
        [TestMethod]
        public void AsetekHIDIdentitiesRemainSupportedForDirectUSBDiscovery()
        {
            // Arrange
            var identities = new HidIdentity[]
            {
                new HidIdentity(0x2433, 0xB111),
                new HidIdentity(0x2433, 0xB200),
                new HidIdentity(0x1B1C, 0x0C02),
                new HidIdentity(0x1B1C, 0x0C03),
                new HidIdentity(0x1B1C, 0x0C07),
                new HidIdentity(0x1B1C, 0x0C08),
                new HidIdentity(0x1B1C, 0x0C09),
                new HidIdentity(0x1B1C, 0x0C0A),
                new HidIdentity(0x1B1C, 0x0C12),
                new HidIdentity(0x1B1C, 0x0C13),
                new HidIdentity(0x1B1C, 0x0C15),
                new HidIdentity(0x1B1C, 0x0C16),
            };

            // Act and assert
            foreach (var identity in identities)
            {
                Assert.IsTrue(AsetekHydroDevice.IsSupported(identity.VendorID, identity.ProductID));
            }
        }

        /// <summary>
        /// Verifies that a discovered cooler is tracked and disposed providers ignore topology changes.
        /// </summary>
        [TestMethod]
        public void ProviderDiscoversInjectedDevicesAndPublishesTopologyChanges()
        {
            // Arrange
            var path = Path.GetTempFileName();

            try
            {
                var data = new byte[2048];

                data[0] = 1;
                File.WriteAllBytes(path, data);

                var options = new CoolerHardwareProviderOptions
                {
                    IncludeHIDDevices     = true,
                    IncludeSerialDevices  = true,
                    IOTimeoutMilliseconds = 25,
                };

                var enumerator = new ScriptedCoolerDeviceEnumerator
                {
                    HIDDevices = new[]
                    {
                        HIDDeviceTestFactory.Create(path, 0x3904, 0xF001),
                        HIDDeviceTestFactory.Create(path, 0xFFFF, 0xFFFF),
                    },
                    SerialDevices = new[]
                    {
                        new SerialDeviceInfo
                        {
                            HardwareID = "USB\\VID_0483&PID_5740",
                            PortName   = string.Empty
                        },
                    },
                };

                using var provider = new CoolerHardwareProvider(options, enumerator, enumerator);

                int rediscoveryCount = 0;

                provider.RediscoveryRequested += (_, _) => ++rediscoveryCount;

                // Act
                var discoveredHardware = provider.DiscoverHardware();
                provider.OnDeviceListChanged(null, EventArgs.Empty);
                provider.Dispose();
                provider.Dispose();
                provider.OnDeviceListChanged(null, EventArgs.Empty);

                // Assert
                Assert.HasCount(1, discoveredHardware);

                Assert.AreSame(discoveredHardware[0], provider.Hardware[0]);

                Assert.AreEqual(1, rediscoveryCount);
            }
            finally
            {
                try
                {
                    File.Delete(path);
                }
                catch (IOException)
                {
                }
            }
        }

        /// <summary>
        /// Verifies that discovery tolerates missing enumeration results.
        /// </summary>
        [TestMethod]
        public void ProviderContainsNullEnumerationResults()
        {
            // Arrange
            var enumerator = new ScriptedCoolerDeviceEnumerator { HIDDevices = null, SerialDevices = null };

            using var provider = new CoolerHardwareProvider(
                new CoolerHardwareProviderOptions(),
                enumerator,
                enumerator,
                new ScriptedAsetekHydroDiscovery());

            // Act
            var hardware = provider.DiscoverCoolerHardwareCore(OSPlatform.Linux);

            // Assert
            Assert.IsEmpty(hardware);
        }

        /// <summary>
        /// Verifies that enumeration and malformed-device failures remain isolated to their discovery source.
        /// </summary>
        [TestMethod]
        public void ProviderContainsInjectedEnumerationFailures()
        {
            // Arrange
            var options = new CoolerHardwareProviderOptions
            {
                IncludeHIDDevices     = true,
                IncludeSerialDevices  = true,
                IOTimeoutMilliseconds = 25,
            };

            var failingEnumerator = new ScriptedCoolerDeviceEnumerator
            {
                HIDFailure    = new IOException("HID enumeration failed."),
                SerialFailure = new UnauthorizedAccessException("Serial enumeration failed."),
            };

            var malformedEnumerator = new ScriptedCoolerDeviceEnumerator
            {
                HIDDevices    = new HIDDevice[] { null },
                SerialDevices = new SerialDeviceInfo[] { null },
            };

            // Act and assert
            using (var provider = new CoolerHardwareProvider(options, failingEnumerator, failingEnumerator))
            {
                Assert.AreEqual(0, provider.DiscoverCoolerHardware().Count);
            }

            using (var provider = new CoolerHardwareProvider(options, malformedEnumerator, malformedEnumerator))
            {
                Assert.AreEqual(0, provider.DiscoverCoolerHardware().Count);
            }

            Assert.ThrowsExactly<ArgumentNullException>(() => new CoolerHardwareProvider(null));
            Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => new CoolerHardwareProvider(
                new CoolerHardwareProviderOptions { IOTimeoutMilliseconds = 0 }));

            Assert.ThrowsExactly<ArgumentNullException>(() => new CoolerHardwareProvider(options, null, failingEnumerator));
            Assert.ThrowsExactly<ArgumentNullException>(() => new CoolerHardwareProvider(options, failingEnumerator, null));
        }

        /// <summary>
        /// Verifies the direct Asetek USB discovery boundary and its isolated failure handling.
        /// </summary>
        [TestMethod]
        public void ProviderContainsDirectAsetekDiscoveryFailures()
        {
            // Arrange
            var options = new CoolerHardwareProviderOptions
            {
                IncludeHIDDevices    = false,
                IncludeSerialDevices = false,
                IncludeAsetekDevices = true,
            };

            var discovery = new ScriptedAsetekHydroDiscovery
            {
                Devices = new[] { new USBDeviceInfo(0x2433, 0xB111, 1, 2), null },
            };

            var enumerator = new ScriptedCoolerDeviceEnumerator();

            using var provider = new CoolerHardwareProvider(options, enumerator, enumerator, discovery);

            // Act
            var afterOpenFailure = provider.DiscoverCoolerHardwareCore(OSPlatform.Linux);

            discovery.ThrowOnEnumeration = true;

            var afterEnumerationFailure = provider.DiscoverCoolerHardwareCore(OSPlatform.Linux);

            // Assert
            Assert.IsEmpty(afterOpenFailure);
            Assert.IsEmpty(afterEnumerationFailure);

            Assert.AreEqual(1, discovery.TransportOpenCount);
        }

        /// <summary>
        /// Verifies that the HID device base maps transport failures to unsuccessful protocol operations.
        /// </summary>
        [TestMethod]
        public void HIDDeviceBaseContainsTransportFailures()
        {
            // Arrange
            var exceptions = new Exception[]
            {
                new IOException("transport"),
                new TimeoutException("transport"),
                new UnauthorizedAccessException("transport"),
                new ObjectDisposedException("transport"),
            };

            // Act and assert
            Assert.IsTrue(HIDCoolerDeviceBase.TryReadInputCore(
                buffer =>
                {
                    new byte[] { 1, 2, 3 }.CopyTo(buffer, 0);

                    return 3;
                },
                8,
                2,
                out var inputResponse));

            Assert.HasCount(3, inputResponse);
            CollectionAssert.AreEqual(new byte[] { 1, 2, 3 }, inputResponse);

            Assert.IsFalse(HIDCoolerDeviceBase.TryReadInputCore(_ => 1, 8, 2, out _));

            foreach (var exception in exceptions)
            {
                Assert.IsFalse(HIDCoolerDeviceBase.TryReadInputCore(_ => throw exception, 8, 1, out _));
            }

            Assert.IsTrue(HIDCoolerDeviceBase.TryReadFeatureCore(
                buffer =>
                {
                    Assert.AreEqual((byte)7, buffer[0]);
                    buffer[1] = 42;
                },
                7,
                2,
                out var featureResponse));
            CollectionAssert.AreEqual(new byte[] { 7, 42 }, featureResponse);

            Assert.IsFalse(HIDCoolerDeviceBase.TryReadFeatureCore(buffer => buffer[0] = 8, 7, 2, out _));

            foreach (var exception in exceptions)
            {
                Assert.IsFalse(HIDCoolerDeviceBase.TryReadFeatureCore(_ => throw exception, 7, 2, out _));
            }

            byte[] paddedOutput = null;

            Assert.IsTrue(HIDCoolerDeviceBase.TryWriteCore(
                output => paddedOutput = output,
                new byte[] { 1, 2 },
                4));
            CollectionAssert.AreEqual(new byte[] { 1, 2, 0, 0 }, paddedOutput);

            var unpaddedRequest = new byte[] { 3, 4 };
            byte[] unpaddedOutput = null;

            Assert.IsTrue(HIDCoolerDeviceBase.TryWriteCore(
                output => unpaddedOutput = output,
                unpaddedRequest,
                0));

            Assert.AreSame(unpaddedRequest, unpaddedOutput);
            Assert.IsFalse(HIDCoolerDeviceBase.TryWriteCore(_ => { }, new byte[3], 2));

            Assert.ThrowsExactly<ArgumentNullException>(() => HIDCoolerDeviceBase.TryWriteCore(_ => { }, null, 2));

            foreach (var exception in exceptions)
            {
                Assert.IsFalse(HIDCoolerDeviceBase.TryWriteCore(_ => throw exception, new byte[] { 1 }, 2));
            }
        }

        /// <summary>
        /// Verifies argument validation and unavailable-device handling at the HID protocol boundary.
        /// </summary>
        [TestMethod]
        public void HIDDeviceBaseRejectsInvalidRequestsAndUnavailableDevices()
        {
            // Arrange
            var descriptor = HIDDeviceTestFactory.Create(
                Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".missing"),
                1,
                2);

            var device     = new TestHIDCoolerDevice(descriptor);

            // Act and assert
            Assert.IsFalse(device.ReadFirmware(null, 1, 1));
            Assert.IsFalse(device.ReadFirmware(new byte[1], 0, 1));
            Assert.IsFalse(device.ReadFirmware(new byte[1], 1, 0));
            Assert.IsFalse(device.Read(1, out _));
            Assert.IsFalse(device.ReadFeature(1, 8, out _));
            Assert.IsFalse(device.Write(new byte[] { 1 }));
        }

        /// <summary>
        /// Verifies the cooler sensor constructors and mutable package-internal projection properties.
        /// </summary>
        [TestMethod]
        public void CoolerSensorProjectsMutableSensorState()
        {
            // Act
            var sensor = new CoolerSensor("Sensor/1", "Original", SensorType.Temperature, null)
            {
                Name       = "Changed",
                SensorType = SensorType.Fan,
                Unit       = "RPM",
                Value      = 123,
            };

            // Assert
            Assert.AreEqual("Sensor/1"    , sensor.ID        );
            Assert.AreEqual("Changed"     , sensor.Name      );
            Assert.AreEqual(SensorType.Fan, sensor.SensorType);
            Assert.AreEqual("RPM"         , sensor.Unit      );
            Assert.AreEqual(123           , sensor.Value     );
        }

        /// <summary>
        /// Verifies that the cooler factory requires options for both transports.
        /// Unsupported device identities return no cooler.
        /// </summary>
        [TestMethod]
        public void FactoryRejectsInvalidArgumentsAndUnsupportedIdentities()
        {
            // Arrange
            var options    = new CoolerHardwareProviderOptions();
            var descriptor = HIDDeviceTestFactory.Create("unused", 0x0C70, 0xFFFF);
            var serial = new SerialDeviceInfo
            {
                HardwareID = "USB\\VID_FFFF&PID_FFFF",
                PortName   = "COM_NONE",
            };

            // Act and assert
            Assert.ThrowsExactly<ArgumentNullException>(() => CoolerDeviceFactory.Create(descriptor, null));
            Assert.ThrowsExactly<ArgumentNullException>(() => CoolerDeviceFactory.Create(serial, null));

            Assert.IsNull(CoolerDeviceFactory.Create((SerialDeviceInfo)null, options));
            Assert.IsNull(CoolerDeviceFactory.Create(serial, options));
            Assert.IsNull(CoolerDeviceFactory.Create(descriptor, options));
        }

        /// <summary>
        /// Verifies Razer packet serialization, parsing, checksum validation and sequence wrapping.
        /// </summary>
        [TestMethod]
        public void RazerPacketRoundTripsCompleteWireRepresentation()
        {
            // Act and assert
            var packet = new RazerPWMFanControllerDevice.Packet(2, 3, 4, 5);

            packet.Data[0] = 42;

            var buffer = packet.ToBuffer();
            var parsed = RazerPWMFanControllerDevice.Packet.FromBuffer(buffer);

            Assert.AreEqual((byte)4 , parsed.Command);
            Assert.AreEqual((byte)42, parsed.Data[0]);
            Assert.IsTrue(parsed.IsChecksumValid);

            buffer[10] ^= 0xFF;
            parsed = RazerPWMFanControllerDevice.Packet.FromBuffer(buffer);

            Assert.IsFalse(parsed.IsChecksumValid);

            using var device = new RazerPWMFanControllerDevice(
                HIDDeviceTestFactory.Create("unused", 0x1532, 0x0F3C),
                new CoolerHardwareProviderOptions());

            for (int index = 0; index < 127; ++index)
            {
                device.NextSequenceID();
            }

            Assert.AreEqual((byte)0x02, device.NextSequenceID());
            Assert.AreEqual((byte)0x04, device.NextSequenceID());
        }

        /// <summary>
        /// Verifies Razer feature-report exchanges across success, busy, invalid, and failure responses.
        /// </summary>
        [TestMethod]
        public void RazerFeatureExchangeHandlesEveryTransportOutcome()
        {
            // Arrange
            var request   = new RazerPWMFanControllerDevice.Packet(2, 3, 4, 5);
            var busy      = CreateRazerResponse(RazerPWMFanControllerDevice.DeviceStatus.Busy);
            var success   = CreateRazerResponse(RazerPWMFanControllerDevice.DeviceStatus.Success);
            var responses = new Queue<byte[]>(new[] { busy, success });
            int writes    = 0;
            int delays    = 0;

            // Act and assert
            Assert.IsTrue(RazerPWMFanControllerDevice.TryWriteAndReadCore(
                request,
                _ => ++writes,
                () => responses.Dequeue(),
                _ => ++delays,
                out var response));
            Assert.AreEqual(RazerPWMFanControllerDevice.DeviceStatus.Success, response.Status);
            Assert.AreEqual(1                                               , writes         );
            Assert.AreEqual(2                                               , delays         );

            var invalid = CreateRazerResponse(RazerPWMFanControllerDevice.DeviceStatus.Success);

            invalid[10] ^= 0xFF;

            Assert.IsFalse(RazerPWMFanControllerDevice.TryWriteAndReadCore(
                request,
                _ => { },
                () => invalid,
                _ => { },
                out _));

            Assert.IsFalse(RazerPWMFanControllerDevice.TryWriteAndReadCore(
                request,
                _ => { },
                () => busy,
                _ => { },
                out _));

            foreach (var exception in new Exception[]
            {
                new IOException("feature"),
                new TimeoutException("feature"),
                new UnauthorizedAccessException("feature"),
                new ObjectDisposedException("feature"),
            })
            {
                Assert.IsFalse(RazerPWMFanControllerDevice.TryWriteAndReadCore(
                    request,
                    _ => throw exception,
                    () => success,
                    _ => { },
                    out _));
            }
        }

        #endregion

        #region Private

        /// <summary>
        /// Creates deterministic report frames for a representative protocol device.
        /// </summary>
        private static byte[] CreateProtocolPayload(int vendorID, int productID, bool refresh = false)
        {
            var data = new byte[65536];

            if (vendorID == 0x3904)
            {
                data[0] = 0x01;
            }

            if (vendorID == 0x1B1C)
            {
                for (int offset = 2; offset < 16; ++offset)
                {
                    data[offset] = 1;
                }
            }

            if (vendorID == 0x1E71 && productID == 0x1711)
            {
                data[0]  = 0x04;
                data[11] = 0x01;
            }

            if (vendorID == 0x1E71 && productID != 0x1711 && productID != 0x170E)
            {
                data[0] = refresh ? (byte)0x75 : (byte)0x11;
                data[1] = 0x01;
            }

            if (vendorID == 0x1E71 && productID == 0x170E)
            {
                data[0] = refresh ? (byte)0x04 : (byte)0x11;
                data[1] = refresh ? (byte)20 : (byte)0x01;
            }

            if (vendorID == 0x1B1C && (productID == 0x0C1C || productID == 0x0C2A || productID == 0x0C32))
            {
                SetCommanderCoreResponse(data,     0,  1,  0);
                SetCommanderCoreResponse(data,  1025, 13,  0);
                SetCommanderCoreResponse(data,  2050,  8,  9);
                SetCommanderCoreResponse(data,  3075,  5,  0);
                SetCommanderCoreResponse(data,  4100, 13,  0);
                SetCommanderCoreResponse(data,  5125,  8,  6);
                SetCommanderCoreResponse(data,  6150,  5,  0);
                SetCommanderCoreResponse(data,  7175, 13,  0);
                SetCommanderCoreResponse(data,  8200,  8, 16);
                SetCommanderCoreResponse(data,  9225,  5,  0);
            }

            return data;
        }

        /// <summary>
        /// Adds a successful Commander Core response frame at the specified stream offset.
        /// </summary>
        private static void SetCommanderCoreResponse(byte[] data, int offset, byte command, byte blockType)
        {
            data[offset + 2] = command;
            data[offset + 4] = blockType;
            data[offset + 5] = 0;
        }

        /// <summary>
        /// Creates a checksum-valid Razer response for a selected controller status.
        /// </summary>
        private static byte[] CreateRazerResponse(RazerPWMFanControllerDevice.DeviceStatus status)
        {
            var packet = new RazerPWMFanControllerDevice.Packet(2, 3, 4, 5)
            {
                Status = status,
            };

            return packet.ToBuffer();
        }

        /// <summary>
        /// Exposes the protected HID protocol boundary to this test fixture.
        /// </summary>
        private sealed class TestHIDCoolerDevice : HIDCoolerDeviceBase
        {
            #region Constructor

            /// <summary>
            /// Initializes a test device around the supplied HID descriptor.
            /// </summary>
            public TestHIDCoolerDevice(HIDDevice device)
                : base(
                    device,
                    new CoolerHardwareProviderOptions { IOTimeoutMilliseconds = 25 },
                    "Test",
                    "Test",
                    CoolerProtocol.Unknown)
            {
            }

            #endregion

            #region Public

            /// <inheritdoc/>
            public override bool Initialize()
            {
                return true;
            }

            /// <inheritdoc/>
            public override bool Refresh()
            {
                return true;
            }

            /// <summary>
            /// Reads through a newly opened stream at the protected transport boundary.
            /// </summary>
            public bool Read(int minimumLength, out byte[] response)
            {
                return TryReadInput(minimumLength, out response);
            }

            /// <summary>
            /// Reads a feature report through the protected transport boundary.
            /// </summary>
            public bool ReadFeature(byte reportID, int length, out byte[] response)
            {
                return TryReadFeature(reportID, length, out response);
            }

            /// <summary>
            /// Validates firmware request arguments through the protected transport boundary.
            /// </summary>
            public bool ReadFirmware(byte[] request, int minimumLength, int attempts)
            {
                return TryReadFirmwareVersion(request, minimumLength, 0, 0, 0, 0, 0, attempts);
            }

            /// <summary>
            /// Writes through a newly opened stream at the protected transport boundary.
            /// </summary>
            public bool Write(byte[] request)
            {
                return TryWrite(request);
            }

            #endregion
        }

        #endregion
        #region Nested Types

        /// <summary>
        /// Identifies a device by its USB vendor and product IDs.
        /// </summary>
        private readonly struct HidIdentity
        {
            #region Constructor

            /// <summary>
            /// Creates a value that identifies a device by its USB vendor and product IDs.
            /// </summary>
            /// <param name="vendorID">The USB vendor identifier.</param>
            /// <param name="productID">The USB product identifier.</param>
            public HidIdentity(int vendorID, int productID)
            {
                VendorID  = vendorID;
                ProductID = productID;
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

            #endregion
        }

        /// <summary>
        /// Associates a HID identity with its expected cooler protocol.
        /// </summary>
        private readonly struct HidProtocolCase
        {
            #region Constructor

            /// <summary>
            /// Creates a value that associates a HID identity with its expected cooler protocol.
            /// </summary>
            /// <param name="vendorID">The USB vendor identifier.</param>
            /// <param name="productID">The USB product identifier.</param>
            /// <param name="protocol">The expected cooler protocol.</param>
            public HidProtocolCase(int vendorID, int productID, CoolerProtocol protocol)
            {
                VendorID  = vendorID;
                ProductID = productID;
                Protocol  = protocol;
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
            /// Gets the expected cooler protocol.
            /// </summary>
            public CoolerProtocol Protocol { get; }

            #endregion
        }

        #endregion
    }
}
