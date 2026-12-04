// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.PowerMonitor.Protocols.ThermalGrizzly;
using BlackSharp.Hardware.PowerMonitor.Protocols.ThermalGrizzly.Enums;
using BlackSharp.Hardware.PowerMonitor.Protocols.ThermalGrizzly.Structures;
using BlackSharp.Hardware.PowerMonitor.Provider;
using BlackSharp.IO.Ports.Models;
using System.Text;

namespace BlackSharp.Hardware.PowerMonitor.Tests.Protocols
{
    /// <summary>
    /// Verifies WireView firmware transactions with simulated serial ports.
    /// </summary>
    [TestClass]
    public sealed class WireViewSerialTransactionTests
    {
        #region Public

        /// <summary>
        /// Verifies that a valid vendor frame identifies the device on the first port.
        /// </summary>
        /// <param name="allowWelcomeHandshake">Whether the legacy handshake is available for a retry.</param>
        [TestMethod]
        [DataRow(false)]
        [DataRow(true)]
        public void BinaryIdentityDoesNotRequireTheWelcomeHandshake(bool allowWelcomeHandshake)
        {
            // Arrange
            var factory = new ScriptedPowerMonitorSerialPortFactory();
            var port    = factory.Enqueue(new byte[] { 0xEF, (byte)WireViewProduct.Pro2Noctua, 7 });

            // Act
            var identified = ThermalGrizzlyWireViewProbe.TryReadIdentity(
                "fixture-wireview", 5000, allowWelcomeHandshake, out var vendorData, factory);

            // Assert
            Assert.IsTrue(identified);
            Assert.AreEqual(WireViewProduct.Pro2Noctua, vendorData.ProductID);
            CollectionAssert.AreEqual(new[] { false }, factory.RtsOnOpen.ToArray());
            CollectionAssert.AreEqual(new[] { (byte)WireViewCommand.ReadVendorData }, port.Writes.Single());
            Assert.IsEmpty(port.RtsChanges);
            Assert.IsTrue(port.Disposed);
            Assert.AreEqual(0, factory.Pending);
        }

        /// <summary>
        /// Verifies that a failed binary request retries on a new port with the legacy RTS handshake.
        /// </summary>
        [TestMethod]
        public void WindowsRetriesBinaryIdentityAfterTheWelcomeHandshake()
        {
            // Arrange
            var factory  = new ScriptedPowerMonitorSerialPortFactory();
            var original = factory.Enqueue(Array.Empty<byte>());
            var fallback = factory.Enqueue(
                Encoding.ASCII.GetBytes("Thermal Grizzly WireView Pro II Noctua Edition\0"),
                new byte[] { 0xEF, (byte)WireViewProduct.Pro2Noctua, 7 });

            // Act
            var identified = ThermalGrizzlyWireViewProbe.TryReadIdentity(
                "fixture-wireview", 5000, true, out var vendorData, factory);

            // Assert
            Assert.IsTrue(identified);
            Assert.AreEqual(WireViewProduct.Pro2Noctua, vendorData.ProductID);
            CollectionAssert.AreEqual(new[] { false, true }, factory.RtsOnOpen.ToArray());
            CollectionAssert.AreEqual(new[] { (byte)WireViewCommand.ReadVendorData }, original.Writes.Single());
            CollectionAssert.AreEqual(
                new[] { (byte)WireViewCommand.Welcome, (byte)WireViewCommand.ReadVendorData },
                fallback.Writes.Select(frame => frame.Single()).ToArray());
            CollectionAssert.AreEqual(new[] { false }, fallback.RtsChanges.ToArray());
            Assert.IsTrue(original.Disposed);
            Assert.IsTrue(fallback.Disposed);
            Assert.AreEqual(0, factory.Pending);
        }

        /// <summary>
        /// Verifies that Linux rejects an invalid vendor frame on the first port.
        /// </summary>
        [TestMethod]
        public void LinuxRejectsInvalidBinaryIdentityOnTheFirstPort()
        {
            // Arrange
            var factory = new ScriptedPowerMonitorSerialPortFactory();
            var port    = factory.Enqueue(new byte[] { 0x01, (byte)WireViewProduct.Pro2, 7 });

            using var fallback = factory.Enqueue(Encoding.ASCII.GetBytes("Thermal Grizzly WireView Pro II\0"));

            // Act
            var identified = ThermalGrizzlyWireViewProbe.TryReadIdentity(
                "fixture-wireview", 5000, false, out _, factory);

            // Assert
            Assert.IsFalse(identified);
            CollectionAssert.AreEqual(new[] { false }, factory.RtsOnOpen.ToArray());
            CollectionAssert.AreEqual(new[] { (byte)WireViewCommand.ReadVendorData }, port.Writes.Single());
            Assert.IsEmpty(port.RtsChanges);
            Assert.IsTrue(port.Disposed);
            Assert.IsEmpty(fallback.Writes);
            Assert.AreEqual(1, factory.Pending);
        }

        /// <summary>
        /// Verifies WireView checks firmware identity before requesting configuration data.
        /// </summary>
        [TestMethod]
        public void InitializationRejectsAProductMismatchBeforeReadingConfiguration()
        {
            // Arrange
            var factory = new ScriptedPowerMonitorSerialPortFactory();
            var vendor  = factory.Enqueue(new byte[] { 0xEF, (byte)WireViewProduct.WireView2, 7 });

            using var device = CreateDevice(factory);

            // Act
            var initialized = device.Initialize();

            // Assert
            Assert.IsFalse(initialized);
            CollectionAssert.AreEqual(new[] { false }, factory.RtsOnOpen.ToArray());
            Assert.IsEmpty(vendor.RtsChanges);
            CollectionAssert.AreEqual(new[] { (byte)WireViewCommand.ReadVendorData }, vendor.Writes.Single());
            Assert.IsTrue(vendor.Disposed);
            Assert.AreEqual(0, factory.Pending);
        }

        /// <summary>
        /// Verifies that a fragmented status frame still updates the monitor.
        /// The displayed fan mode changes only after the configuration write completes.
        /// Retries and automatic restoration preserve unrelated settings.
        /// </summary>
        [TestMethod]
        public void FanConfigurationPreservesOtherSettingsAcrossRetryAndAutomaticRestore()
        {
            // Arrange
            var factory = new ScriptedPowerMonitorSerialPortFactory();

            var configuration = WireViewStructureMarshal.Write(new WireViewPro2ConfigurationV3
            {
                Version          = (byte)WireViewConfigurationVersion.Version3,
                FriendlyName     = new byte[32],
                BacklightDuty    = 68,
                FaultBuzzerEnable = 0x1234,
                FanConfiguration = new WireViewFanConfiguration { Mode = WireViewFanMode.Curve, MinimumDuty = 24 },
            });

            factory.Enqueue(new byte[] { 0xEF, (byte)WireViewProduct.Pro2, 7 });
            factory.Enqueue(configuration.Take(4).ToArray());
            factory.Enqueue(Enumerable.Repeat((byte)0xAB, 12).ToArray());
            factory.Enqueue(configuration);
            factory.Enqueue(WireViewStructureMarshal.Write(new WireViewPro2SensorFrame
            {
                Temperatures  = new short[] { 321, 312, 337, 353 },
                PowerReadings = new WireViewPowerReading[6],
                FanDuty       = 42,
            }));
            factory.Enqueue(configuration);

            factory.Enqueue(configuration);
            var failedWrite = factory.Enqueue(Array.Empty<byte>());
            failedWrite.FailWriteIndex = 1;

            factory.Enqueue(configuration);
            var manualWrite = factory.Enqueue(Array.Empty<byte>());

            factory.Enqueue(configuration);
            var automaticWrite = factory.Enqueue(Array.Empty<byte>());

            using var device = CreateDevice(factory);
            var control = device.FanControls.Single();

            // Act
            var initialized = device.Initialize();
            var initializedDuty = control.CurrentDutyPercent;
            var refreshed = device.Refresh();
            var liveDuty  = control.CurrentDutyPercent;

            var failed     = device.TrySetManualFanDutyPercent(control, 70);
            var failedMode = control.CurrentMode;
            var failedDuty = control.CurrentDutyPercent;

            var manual     = device.TrySetManualFanDutyPercent(control, 70);
            var manualMode = control.CurrentMode;
            var manualDuty = control.CurrentDutyPercent;
            var automatic  = device.TrySetAutomaticFanControl(control);

            // Assert
            Assert.IsTrue(initialized);
            Assert.AreEqual("7", device.FirmwareVersion);
            Assert.IsFalse(string.IsNullOrEmpty(device.SerialNumber));
            Assert.AreEqual(24D, initializedDuty);
            Assert.IsTrue(refreshed);
            Assert.AreEqual(42D, liveDuty);
            Assert.IsFalse(failed);
            Assert.AreEqual(FanControlMode.Automatic, failedMode);
            Assert.AreEqual(42D, failedDuty);
            Assert.HasCount(1, failedWrite.Writes);
            Assert.IsTrue(failedWrite.Disposed);
            Assert.IsTrue(manual);
            Assert.AreEqual(FanControlMode.ManualDuty, manualMode);
            Assert.AreEqual(70D, manualDuty);
            Assert.IsTrue(automatic);
            Assert.AreEqual(FanControlMode.Automatic, control.CurrentMode);

            var manualConfiguration    = DecodeConfiguration(manualWrite.Writes, configuration.Length);
            var automaticConfiguration = DecodeConfiguration(automaticWrite.Writes, configuration.Length);

            Assert.AreEqual((byte)68, manualConfiguration.BacklightDuty);
            Assert.AreEqual((ushort)0x1234, manualConfiguration.FaultBuzzerEnable);
            Assert.AreEqual(WireViewFanMode.Fixed, manualConfiguration.FanConfiguration.Mode);
            Assert.AreEqual((byte)70, manualConfiguration.FanConfiguration.MinimumDuty);
            Assert.AreEqual((byte)70, manualConfiguration.FanConfiguration.MaximumDuty);
            Assert.AreEqual((byte)68, automaticConfiguration.BacklightDuty);
            Assert.AreEqual(WireViewFanMode.Curve, automaticConfiguration.FanConfiguration.Mode);
            Assert.AreEqual((byte)100, automaticConfiguration.FanConfiguration.MaximumDuty);
            Assert.AreEqual(0, factory.Pending);
        }

        #endregion

        #region Private

        /// <summary>
        /// Creates a WireView device that opens only the supplied fixture ports.
        /// </summary>
        /// <param name="factory">The scripted port source.</param>
        /// <returns>The configured monitor.</returns>
        private static ThermalGrizzlyWireViewPro2Device CreateDevice(ScriptedPowerMonitorSerialPortFactory factory)
        {
            return new ThermalGrizzlyWireViewPro2Device(
                new SerialDeviceInfo { PortName = "fixture-wireview" },
                new PowerMonitorHardwareProviderOptions { EnableFanControlWrites = true, IOTimeoutMilliseconds = 5000 },
                WireViewProduct.Pro2,
                factory);
        }

        /// <summary>
        /// Verifies offset-addressed write frames and reconstructs the complete configuration.
        /// </summary>
        /// <param name="writes">The recorded write commands in order.</param>
        /// <param name="length">The number of bytes in a complete configuration.</param>
        /// <returns>The decoded firmware configuration.</returns>
        private static WireViewPro2ConfigurationV3 DecodeConfiguration(IReadOnlyList<byte[]> writes, int length)
        {
            var payload = new List<byte>();

            // Reconstruct the configuration in order; the firmware uses each frame's offset to place its payload.
            foreach (var frame in writes)
            {
                Assert.AreEqual((byte)WireViewCommand.WriteConfiguration, frame[0]);
                Assert.AreEqual(payload.Count, frame[1]);
                Assert.IsLessThanOrEqualTo(64, frame.Length);
                payload.AddRange(frame.Skip(2));
            }

            Assert.HasCount(length, payload);
            Assert.IsTrue(WireViewStructureMarshal.TryRead(payload.ToArray(), out WireViewPro2ConfigurationV3 configuration));

            return configuration;
        }

        #endregion
    }
}
