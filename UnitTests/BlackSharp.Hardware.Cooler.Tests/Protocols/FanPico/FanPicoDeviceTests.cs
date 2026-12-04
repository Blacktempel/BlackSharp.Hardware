// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Cooler.Devices;
using BlackSharp.Hardware.Cooler.Protocols.FanPico;
using BlackSharp.Hardware.Cooler.Provider;
using BlackSharp.Hardware.Cooler.Tests.TestInfrastructure;
using BlackSharp.IO.Ports.Models;
using Exchange = BlackSharp.Hardware.Cooler.Tests.TestInfrastructure.ScriptedCoolerSerialPort.Exchange;
using Session = BlackSharp.Hardware.Cooler.Tests.TestInfrastructure.ScriptedCoolerSerialPort.Session;

namespace BlackSharp.Hardware.Cooler.Tests.Protocols.FanPico
{
    /// <summary>
    /// Verifies FanPico discovery and response validation.
    /// </summary>
    [TestClass]
    public sealed class FanPicoDeviceTests
    {
        #region Fields

        /// <summary>
        /// Supplies the identity response of the simulated two-channel controller.
        /// </summary>
        private const string Identity = "TJKO Industries,FANPICO-0204,test-device,1.0\r\n";

        #endregion

        #region Public

        /// <summary>
        /// Does not probe unrelated serial devices unless a port was explicitly selected.
        /// </summary>
        [TestMethod]
        public void IsCandidate_RequiresNamedOrConfiguredPort()
        {
            // Arrange
            var named = new SerialDeviceInfo { PortName = "COM7", FriendlyName = "FanPico Console" };
            var unnamed = new SerialDeviceInfo { PortName = "COM8", FriendlyName = "USB Serial Device" };

            // Act and assert
            Assert.IsTrue(FanPicoDevice.IsCandidate(named, string.Empty));
            Assert.IsFalse(FanPicoDevice.IsCandidate(unnamed, string.Empty));
            Assert.IsTrue(FanPicoDevice.IsCandidate(unnamed, "COM8"));
            Assert.IsFalse(FanPicoDevice.IsCandidate(unnamed, "COM9"));
            Assert.IsFalse(FanPicoDevice.IsCandidate(null, "COM8"));
        }

        /// <summary>
        /// Ensures the provider's serial enumeration actually reaches eligible FanPico ports.
        /// </summary>
        [TestMethod]
        public void ProviderFilter_IncludesConfiguredFanPicoPort()
        {
            // Arrange
            var port = new SerialDeviceInfo { PortName = "COM8", FriendlyName = "USB Serial Device" };
            var options = new CoolerHardwareProviderOptions { FanPicoPortName = "COM8" };

            // Act and assert
            Assert.IsTrue(CoolerHardwareProvider.IsSupportedSerialCandidate(port, options));

            options.FanPicoPortName = "COM9";

            Assert.IsFalse(CoolerHardwareProvider.IsSupportedSerialCandidate(port, options));
        }

        /// <summary>
        /// Derives only supported fan counts from a validated FanPico identity.
        /// </summary>
        [TestMethod]
        public void TryParseIdentity_RejectsOtherSerialControllers()
        {
            // Arrange and act
            var valid = FanPicoDevice.TryParseIdentity("TJKO Industries,FANPICO-0804,e660c0d1c768a330,1.0", out var model, out var serial, out var count);

            // Assert
            Assert.IsTrue(valid);

            Assert.AreEqual("FANPICO-0804", model);
            Assert.AreEqual("e660c0d1c768a330", serial);
            Assert.AreEqual(8, count);

            Assert.IsFalse(FanPicoDevice.TryParseIdentity("Other,FANPICO-0804,abc,1.0", out _, out _, out _));
            Assert.IsFalse(FanPicoDevice.TryParseIdentity("TJKO Industries,FANPICO-1604,abc,1.0", out _, out _, out _));
            Assert.IsFalse(FanPicoDevice.TryParseIdentity("TJKO Industries,FANPICO-0804,,1.0", out _, out _, out _));
        }

        /// <summary>
        /// Keeps requested duty and measured tachometer speed as distinct values.
        /// </summary>
        [TestMethod]
        public void TryParseMeasurement_RejectsMalformedValues()
        {
            // Arrange and act
            var valid = FanPicoDevice.TryParseMeasurement("42,34.4,1032", out var duty, out var rpm);

            // Assert
            Assert.IsTrue(valid);

            Assert.AreEqual(42D, duty);
            Assert.AreEqual(1032D, rpm);

            Assert.IsFalse(FanPicoDevice.TryParseMeasurement("42,34.4", out _, out _));
            Assert.IsFalse(FanPicoDevice.TryParseMeasurement("NaN,34.4,1032", out _, out _));
            Assert.IsFalse(FanPicoDevice.TryParseMeasurement("42,34.4,-1", out _, out _));
        }

        /// <summary>
        /// Rejects source text that could inject a second serial command during restoration.
        /// </summary>
        [TestMethod]
        public void IsValidSource_AcceptsOnlyDocumentedModes()
        {
            // Act and assert
            Assert.IsTrue(FanPicoDevice.IsValidSource("mbfan,1"));
            Assert.IsTrue(FanPicoDevice.IsValidSource("SENSOR,2"));
            Assert.IsTrue(FanPicoDevice.IsValidSource("FIXED,50"));
            Assert.IsFalse(FanPicoDevice.IsValidSource("FIXED,101"));
            Assert.IsFalse(FanPicoDevice.IsValidSource("MBFAN,0"));
            Assert.IsFalse(FanPicoDevice.IsValidSource("SENSOR,2\n*RST"));
        }

        /// <summary>
        /// Verifies that FanPico handles an echoed command and publishes readings only from the valid channel.
        /// A failed identity check clears those readings on refresh.
        /// </summary>
        [TestMethod]
        public void RefreshKeepsOnlyTelemetryFromValidatedResponses()
        {
            // Arrange
            var port = new ScriptedCoolerSerialPort(
                new Session(
                    new Exchange("*IDN?", "\r\n*idn?\r\n" + Identity),
                    new Exchange("MEAS:FAN1?", "MEAS:FAN1?\r\n42,34.4,1032\r\n"),
                    new Exchange("MEAS:FAN2?", "invalid\n")),
                new Session(new Exchange("*IDN?", "*IDN?\r\n")));

            using var device = CreateDevice(port);

            // Act
            var initialized   = device.Initialize();
            var initialValues = device.Sensors.Select(sensor => sensor.Value).ToArray();
            var refreshed     = device.Refresh();

            // Assert
            Assert.IsTrue(initialized);

            Assert.AreEqual("FANPICO-0204", device.Model);
            Assert.AreEqual("test-device", device.SerialNumber);

            Assert.HasCount(2, device.FanControls);

            CollectionAssert.AreEqual(new double?[] { 1032D, 42D, null, null }, initialValues);

            Assert.IsFalse(refreshed);
            Assert.IsTrue(device.Sensors.All(sensor => sensor.Value == null));

            Assert.AreEqual(0, port.RemainingSessions);
        }

        /// <summary>
        /// Verifies that malformed source replies prevent fan writes even on enabled channels.
        /// </summary>
        [TestMethod]
        public void ControlRejectsWritesWhenOriginalSourceCannotBeCaptured()
        {
            // Arrange
            var port = new ScriptedCoolerSerialPort(
                CreateMeasurementSession(),
                new Session(
                    new Exchange("*IDN?", Identity),
                    new Exchange("CONF:FAN1:SOU?", "MBFAN,0\r\n")));

            using var device = CreateDevice(port);
            Assert.IsTrue(device.Initialize());

            var state   = (ICoolerDeviceFanControlState)device;
            var control = device.FanControls[0];

            // Act
            var captured = state.TryCaptureFanControlState(control);
            var manual   = device.TrySetManualFanDutyPercent(control, 80);
            var restored = device.TrySetAutomaticFanControl(control);

            // Assert
            Assert.IsFalse(captured);
            Assert.IsFalse(manual);
            Assert.IsFalse(restored);

            Assert.AreEqual(42D, control.CurrentDutyPercent);
            Assert.AreEqual(FanControlMode.Unknown, control.CurrentMode);
            Assert.AreEqual(0, port.RemainingSessions);
        }

        /// <summary>
        /// Verifies that a mismatched readback prompts another attempt to restore the exact original source.
        /// </summary>
        [TestMethod]
        public void RestorationRetriesOriginalSourceAfterMismatchedReadback()
        {
            // Arrange
            var port = new ScriptedCoolerSerialPort(
                CreateMeasurementSession(),
                new Session(
                    new Exchange("*IDN?", Identity),
                    new Exchange("CONF:FAN1:SOU?", "mbfan,02\n")),
                new Session(
                    new Exchange("*IDN?", Identity),
                    new Exchange("CONF:FAN1:SOURCE FIXED,100", string.Empty),
                    new Exchange("CONF:FAN1:SOU?", "fixed,100\n")),
                new Session(
                    new Exchange("*IDN?", Identity),
                    new Exchange("CONF:FAN1:SOURCE mbfan,02", string.Empty),
                    new Exchange("CONF:FAN1:SOU?", "FIXED,100\n")),
                new Session(
                    new Exchange("*IDN?", Identity),
                    new Exchange("CONF:FAN1:SOURCE mbfan,02", string.Empty),
                    new Exchange("CONF:FAN1:SOU?", "MBFAN,02\n")));

            using var device = CreateDevice(port);
            Assert.IsTrue(device.Initialize());

            var state   = (ICoolerDeviceFanControlState)device;
            var control = device.FanControls[0];

            // Act
            var captured       = state.TryCaptureFanControlState(control);
            var capturedAgain  = state.TryCaptureFanControlState(control);
            var manual         = device.TrySetManualFanDutyPercent(control, 120);
            var currentMode    = control.CurrentMode;
            var currentDuty    = control.CurrentDutyPercent;
            var firstRestored  = state.TryRestoreFanControlState();
            var secondRestored = state.TryRestoreFanControlState();
            var restoredAgain  = state.TryRestoreFanControlState();

            // Assert
            Assert.IsTrue(captured);
            Assert.IsTrue(capturedAgain);
            Assert.IsTrue(manual);

            Assert.AreEqual(FanControlMode.ManualDuty, currentMode);
            Assert.AreEqual(100D, currentDuty);

            Assert.IsFalse(firstRestored);
            Assert.IsTrue(secondRestored);
            Assert.IsTrue(restoredAgain);

            Assert.AreEqual(0, port.RemainingSessions);
        }

        /// <summary>
        /// Verifies that confirming the original source in automatic mode clears the pending restoration.
        /// </summary>
        [TestMethod]
        public void AutomaticModeRestoresOriginalSourceAndFinishesPendingRestore()
        {
            // Arrange
            var port = new ScriptedCoolerSerialPort(
                CreateMeasurementSession(),
                new Session(
                    new Exchange("*IDN?", Identity),
                    new Exchange("CONF:FAN1:SOU?", "VSENSOR,3\n")),
                new Session(
                    new Exchange("*IDN?", Identity),
                    new Exchange("CONF:FAN1:SOURCE FIXED,0", string.Empty),
                    new Exchange("CONF:FAN1:SOU?", "FIXED,0\n")),
                new Session(
                    new Exchange("*IDN?", Identity),
                    new Exchange("CONF:FAN1:SOURCE VSENSOR,3", string.Empty),
                    new Exchange("CONF:FAN1:SOU?", "VSENSOR,3\n")));

            using var device = CreateDevice(port);
            Assert.IsTrue(device.Initialize());

            var state   = (ICoolerDeviceFanControlState)device;
            var control = device.FanControls[0];

            Assert.IsTrue(state.TryCaptureFanControlState(control));
            Assert.IsTrue(device.TrySetManualFanDutyPercent(control, -1));

            // Act
            var automatic = device.TrySetAutomaticFanControl(control);
            var restored  = state.TryRestoreFanControlState();

            // Assert
            Assert.IsTrue(automatic);
            Assert.AreEqual(FanControlMode.Automatic, control.CurrentMode);

            Assert.IsTrue(restored);
            Assert.AreEqual(0, port.RemainingSessions);
        }

        #endregion

        #region Private

        /// <summary>
        /// Creates a controller that opens only the supplied scripted serial sessions.
        /// </summary>
        /// <param name="port">The source of the scripted serial sessions.</param>
        /// <returns>The simulated controller.</returns>
        private static FanPicoDevice CreateDevice(ScriptedCoolerSerialPort port)
        {
            return new FanPicoDevice(
                new SerialDeviceInfo { PortName = "test-serial" },
                new CoolerHardwareProviderOptions
                {
                    IOTimeoutMilliseconds  = 10_000,
                    EnableFanControlWrites = true
                },
                port);
        }

        /// <summary>
        /// Returns a valid identity and two complete channel samples.
        /// </summary>
        /// <returns>The scripted discovery session.</returns>
        private static Session CreateMeasurementSession()
        {
            return new Session(
                new Exchange("*IDN?", Identity),
                new Exchange("MEAS:FAN1?", "42,34.4,1032\n"),
                new Exchange("MEAS:FAN2?", "30,31.2,955\n"));
        }

        #endregion
    }
}
