// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Extensions;
using BlackSharp.Hardware.Abstractions.Events;
using BlackSharp.Hardware.PowerMonitor.Devices;
using BlackSharp.Hardware.PowerMonitor.Enums;
using BlackSharp.Hardware.PowerMonitor.Models;
using BlackSharp.Hardware.PowerMonitor.Protocols.AquaComputer;
using BlackSharp.Hardware.PowerMonitor.Provider;
using BlackSharp.Hardware.PowerMonitor.Tests.Enums;
using BlackSharp.IO.HID;
using BlackSharp.IO.Ports.Models;

namespace BlackSharp.Hardware.PowerMonitor.Tests.Provider
{
    /// <summary>
    /// Verifies isolation of discovery failures and retention of previously discovered power monitors.
    /// </summary>
    [TestClass]
    public sealed class PowerMonitorDiscoveryTests
    {
        #region Public

        /// <summary>
        /// Verifies that HID discovery reaches a working monitor despite candidate failures.
        /// A truncated report clears its reading until a complete report arrives.
        /// </summary>
        [TestMethod]
        public void HidDiscovery_ContinuesAfterFailuresAndRefreshRecovers()
        {
            // Arrange
            var first  = PowerMonitorProtocolTests.CreateAmpinelInputReport();
            var second = PowerMonitorProtocolTests.CreateAmpinelInputReport();

            second.WriteInt16BigEndian(123, 11500);

            var connection = new ReportConnection(first, new byte[] { 0x01 }, second);
            var broken     = new HIDDevice("fixture-broken", 1, 1);
            var ampinel    = new HIDDevice("fixture-ampinel", first.Length, 64);
            var enumerator = new PowerMonitorTestDeviceEnumerator
            {
                HIDDevices            = new[] { broken, ampinel },
                FailSerialEnumeration = true,
            };

            var options = new PowerMonitorHardwareProviderOptions();
            var factory = new ScriptedDeviceFactory
            {
                BrokenHID = broken,
                HIDDevice = new AquaComputerAmpinelDevice(ampinel, options, connection),
            };

            using var provider = new PowerMonitorHardwareProvider(options, enumerator, enumerator, factory);

            // Act
            using var hardware = provider.DiscoverPowerMonitorHardware().Single();
            var inputVoltage    = hardware.Sensors.Single(sensor => sensor.ID.EndsWith("/Channel1VoltageIn", StringComparison.Ordinal));
            var initialVoltage  = inputVoltage.Value;
            var initialSuccess  = hardware.LastRefreshSucceeded;

            hardware.Refresh();
            var failedVoltage = inputVoltage.Value;
            var failed        = !hardware.LastRefreshSucceeded;

            hardware.Refresh();

            // Assert
            Assert.AreEqual(PowerMonitorProtocol.AquaComputerAmpinelHID, hardware.Protocol);
            Assert.AreEqual("65104691", hardware.SerialNumber);
            Assert.AreEqual(12.0      , initialVoltage);
            Assert.IsTrue(initialSuccess);
            Assert.IsTrue(failed);
            Assert.IsNull(failedVoltage);
            Assert.IsTrue(hardware.LastRefreshSucceeded);
            Assert.AreEqual(11.5, inputVoltage.Value);
            Assert.AreEqual(3   , connection.OpenCount);
        }

        /// <summary>
        /// Verifies that discovery publishes an AMPINEL only after receiving its first complete report.
        /// </summary>
        [TestMethod]
        public void HidDiscoveryWaitsForAnInitialCompleteReport()
        {
            // Arrange
            var report     = PowerMonitorProtocolTests.CreateAmpinelInputReport();
            var connection = new ReportConnection(new byte[] { AmpinelProtocol.SensorInputReportID }, report);
            var descriptor = new HIDDevice("fixture-ampinel", report.Length, 64);
            var options    = new PowerMonitorHardwareProviderOptions { IncludeSerialDevices = false };

            var enumerator = new PowerMonitorTestDeviceEnumerator { HIDDevices = new[] { descriptor } };
            var factory    = new ScriptedDeviceFactory
            {
                HIDDevice = new AquaComputerAmpinelDevice(descriptor, options, connection),
            };

            using var provider = new PowerMonitorHardwareProvider(options, enumerator, enumerator, factory);

            // Act
            var rejected = provider.DiscoverPowerMonitorHardware();

            // Discovery disposes a failed candidate, so retry with a fresh instance for the same endpoint.
            factory.HIDDevice = new AquaComputerAmpinelDevice(descriptor, options, connection);
            using var accepted = provider.DiscoverPowerMonitorHardware().Single();

            // Assert
            Assert.IsEmpty(rejected);
            Assert.IsTrue(accepted.LastRefreshSucceeded);
            Assert.AreEqual("65104691", accepted.SerialNumber);
            Assert.AreEqual(2, connection.OpenCount);
        }

        /// <summary>
        /// Verifies that serial discovery can succeed even if HID enumeration fails.
        /// Rediscovery reuses the known monitor and discards duplicate endpoints.
        /// A confirmed removal raises a change event.
        /// </summary>
        [TestMethod]
        public void SerialRediscovery_ReusesDeviceAndAnnouncesRemoval()
        {
            // Arrange
            var serial = new SerialDeviceInfo { HardwareID = "VID_0483&PID_5740", PortName = "fixture-wireview" };
            var enumerator = new PowerMonitorTestDeviceEnumerator
            {
                FailHIDEnumeration = true,
                SerialDevices      = new[]
                {
                    new SerialDeviceInfo { HardwareID = "VID_0000&PID_0000", PortName = "fixture-unrelated" },
                    serial,
                },
            };

            var rediscoveredDevice = new StubWireViewDevice();
            var duplicateDevice    = new StubWireViewDevice();
            var factory            = new ScriptedDeviceFactory();
            factory.SerialDevices.Enqueue(new StubWireViewDevice());
            factory.SerialDevices.Enqueue(rediscoveredDevice);
            factory.SerialDevices.Enqueue(duplicateDevice);

            var options = new PowerMonitorHardwareProviderOptions();

            using var provider = new PowerMonitorHardwareProvider(options, enumerator, enumerator, factory);

            var changes = new List<HardwareChangedEventArgs<PowerMonitorHardware>>();
            provider.HardwareChanged += (_, args) => changes.Add(args);

            // Act
            using var initial = provider.DiscoverPowerMonitorHardware().Single();
            var initialChangeCount = changes.Count;

            enumerator.SerialDevices = new[] { serial, serial };

            var rediscovered = provider.RediscoverHardware().Single();
            var stableChangeCount = changes.Count;

            enumerator.SerialDevices = Array.Empty<SerialDeviceInfo>();

            var removed = provider.RediscoverHardware();

            // Assert
            Assert.IsTrue(initial.LastRefreshSucceeded);
            Assert.AreEqual(PowerMonitorProtocol.ThermalGrizzlyWireView2, initial.Protocol);
            Assert.AreEqual(0, initialChangeCount);
            Assert.AreSame(initial, rediscovered);
            Assert.AreEqual(0, stableChangeCount);
            Assert.IsTrue(rediscoveredDevice.Disposed);
            Assert.IsTrue(duplicateDevice.Disposed);
            Assert.IsEmpty(removed);
            Assert.IsEmpty(provider.Hardware);
            Assert.HasCount(1, changes);
            Assert.AreEqual(HardwareChangeType.Removed, changes[0].ChangeType);
            Assert.AreSame(initial, changes[0].Hardware);
        }

        #endregion

        #region Nested Types

        /// <summary>
        /// Returns configured devices and fails identification for the selected HID endpoint.
        /// </summary>
        private sealed class ScriptedDeviceFactory : IPowerMonitorDeviceFactory
        {
            #region Properties

            /// <summary>
            /// Gets or sets the endpoint that fails identification.
            /// </summary>
            public HIDDevice BrokenHID { get; set; }

            /// <summary>
            /// Gets or sets the device returned for a working HID endpoint.
            /// </summary>
            public IPowerMonitorDevice HIDDevice { get; set; }

            /// <summary>
            /// Gets the serial devices to return on successive discoveries.
            /// </summary>
            public Queue<IPowerMonitorDevice> SerialDevices { get; } = new();

            #endregion

            #region Public

            /// <inheritdoc/>
            public IPowerMonitorDevice Create(HIDDevice device, PowerMonitorHardwareProviderOptions options)
            {
                return ReferenceEquals(device, BrokenHID)
                    ? throw new IOException("Simulated HID identification failure.")
                    : HIDDevice;
            }

            /// <inheritdoc/>
            public IPowerMonitorDevice Create(SerialDeviceInfo device, PowerMonitorHardwareProviderOptions options)
            {
                Assert.AreEqual("fixture-wireview", device.PortName);
                return SerialDevices.Dequeue();
            }

            #endregion
        }

        /// <summary>
        /// Supplies a fixed serial power-monitor identity and records disposal.
        /// </summary>
        private sealed class StubWireViewDevice : PowerMonitorDeviceBase
        {
            #region Constructor

            /// <summary>
            /// Initializes the simulated monitor with a stable hardware ID.
            /// </summary>
            public StubWireViewDevice()
                : base("fixture-wireview", "WireView", "Thermal Grizzly", "WireView II", "fixture", PowerMonitorProtocol.ThermalGrizzlyWireView2)
            {
            }

            #endregion

            #region Properties

            /// <summary>
            /// Gets whether discovery discarded this candidate.
            /// </summary>
            public bool Disposed { get; private set; }

            #endregion

            #region Public

            /// <inheritdoc/>
            public override bool Refresh() => !Disposed;

            /// <inheritdoc/>
            public override void Dispose()
            {
                Disposed = true;
            }

            #endregion
        }

        /// <summary>
        /// Returns one queued AMPINEL report as a new stream per open call.
        /// </summary>
        private sealed class ReportConnection : IHIDReportConnection
        {
            #region Constructor

            /// <summary>
            /// Initializes the fixtures returned for successive open calls.
            /// </summary>
            /// <param name="reports">The reports in read order.</param>
            public ReportConnection(params byte[][] reports)
            {
                _reports = new Queue<byte[]>(reports);
            }

            #endregion

            #region Fields

            /// <summary>
            /// Holds the unread report fixtures.
            /// </summary>
            private readonly Queue<byte[]> _reports;

            #endregion

            #region Properties

            /// <summary>
            /// Gets the number of stream open calls received.
            /// </summary>
            public int OpenCount { get; private set; }

            /// <inheritdoc/>
            public int InputReportLength => AmpinelProtocol.ParsedInputLength;

            /// <inheritdoc/>
            public int OutputReportLength => 64;

            #endregion

            #region Public

            /// <inheritdoc/>
            public bool TryOpenStream(out Stream stream)
            {
                ++OpenCount;

                stream = new MemoryStream(_reports.Dequeue(), false);
                return true;
            }

            #endregion
        }

        #endregion
    }
}
