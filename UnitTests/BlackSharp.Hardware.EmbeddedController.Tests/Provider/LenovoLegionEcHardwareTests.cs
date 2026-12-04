// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Abstractions.Interfaces;
using BlackSharp.Hardware.EmbeddedController.Access;
using BlackSharp.Hardware.EmbeddedController.Models;
using BlackSharp.Hardware.EmbeddedController.Provider;
using BlackSharp.Hardware.SuperIO.Access;
using BlackSharp.Hardware.SuperIO.FanControl.Models;
using BlackSharp.Hardware.SuperIO.Identity;

namespace BlackSharp.Hardware.EmbeddedController.Tests.Provider
{
    /// <summary>
    /// Verifies Legion measurements, write permissions and cleanup through a simulated transport.
    /// </summary>
    [TestClass]
    public sealed class LenovoLegionEcHardwareTests
    {
        #region Public

        /// <summary>
        /// Verifies read-only fan capabilities, sensor associations and available initial measurements.
        /// </summary>
        [TestMethod]
        public void InitialStatePublishesSensorsAndReadOnlyTargets()
        {
            // Arrange
            var access = new TestLegionAccess();

            // Act
            using var hardware = CreateHardware(access, false);

            // Assert
            Assert.AreEqual(HardwareType.EmbeddedController, hardware.HardwareType);
            Assert.AreEqual("Legion Board", hardware.Name);
            Assert.AreEqual("Lenovo", hardware.Manufacturer);
            Assert.AreEqual("Lenovo Legion EC", hardware.Model);

            Assert.IsEmpty(hardware.Information);
            Assert.IsEmpty(hardware.SubHardware);

            Assert.HasCount(5, hardware.Sensors);
            Assert.HasCount(2, hardware.Controls);

            Assert.AreEqual(2100.0, hardware.Sensors.Single(sensor => sensor.ID.EndsWith("/fan/0")).Value);
            Assert.AreEqual(63.0, hardware.Sensors.Single(sensor => sensor.ID.EndsWith("/temperature/0")).Value);

            // Check each control's sensor association, read-only capabilities and rejected target request.
            foreach (var control in hardware.Controls.OfType<IFanControl>())
            {
                Assert.IsFalse(control.CanWrite);
                Assert.IsFalse(control.CanSetManualDuty);
                Assert.IsFalse(control.CanSetAutomaticMode);
                Assert.IsFalse(control.CanSetCurvePoints);
                Assert.IsFalse(control.CanSetConfiguration);

                Assert.IsNull(control.CurrentDutyPercent);

                Assert.AreEqual(FanControlMode.Automatic, control.CurrentMode);

                Assert.IsTrue(hardware.Sensors.Any(sensor => sensor.ID == control.SensorID));
                Assert.IsFalse(hardware.TrySetManualFanDutyPercent(control, 50));
            }

            Assert.AreEqual(0, access.WriteCount);
        }

        /// <summary>
        /// Verifies injected discovery, including failed queries and read-only disposal.
        /// </summary>
        [TestMethod]
        public void ProviderDiscoversOnlySuccessfulValidatedResponses()
        {
            // Arrange
            var access   = new TestLegionAccess();

            var provider = new EmbeddedControllerHardwareProvider(new EmbeddedControllerHardwareProviderOptions
            {
                LenovoLegionAccess     = access,
                EnableFanControlWrites = false,
            });

            // Arrange: supply board metadata so discovery needs only the injected transport.
            var identity = new MainboardIdentity("Lenovo", "Test Board");
            // Act
            var hardware = (LenovoLegionEcHardware)provider.DiscoverLenovoLegionHardware(identity);

            // Arrange: make the next transport query fail.
            access.FailRead = true;

            // Act
            var missing = provider.DiscoverLenovoLegionHardware(identity);

            // Assert
            Assert.HasCount(2, hardware.Controls);

            Assert.IsNull(missing);

            Assert.AreEqual(0, access.WriteCount);

            // Act
            hardware.Dispose();

            // Assert
            Assert.AreEqual(0, access.ReleaseCount);
        }

        /// <summary>
        /// Verifies that the provider discovers the configured Legion controller but omits it when the transport fails.
        /// </summary>
        [TestMethod]
        public void DiscoveryIncludesTheConfiguredLegionTransportAndIsolatesReadErrors()
        {
            // Arrange
            var access  = new TestLegionAccess();

            var options = new EmbeddedControllerHardwareProviderOptions
            {
                LenovoLegionAccess       = access,
                MainboardIdentityProvider = new FixtureMainboardIdentityProvider(new MainboardIdentity("Lenovo", "Fixture Legion")),
                LinuxHwmonPath            = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N")),
            };

            var provider = new EmbeddedControllerHardwareProvider((IMainboardChipAccess)null, options);

            // Act
            using var hardware = (LenovoLegionEcHardware)provider.DiscoverHardware().Single();

            access.ReadError = new IOException("The simulated firmware stopped responding.");
            var unavailable = provider.DiscoverHardware();

            // Assert
            Assert.AreEqual("Fixture Legion", hardware.Name);
            Assert.HasCount(2, hardware.Controls);
            Assert.IsEmpty(unavailable);
            Assert.AreEqual(0, access.WriteCount);
        }

        /// <summary>
        /// Verifies that restoring the CPU fan preserves the GPU fan's manual target.
        /// </summary>
        [TestMethod]
        public void ManualTargetsAndAutomaticRestoreAreIndependentPerFan()
        {
            // Arrange
            var access         = new TestLegionAccess();
            using var hardware = CreateHardware(access, true);

            var cpu = (MainboardFanControlChannel)hardware.Controls[0];
            var gpu = (MainboardFanControlChannel)hardware.Controls[1];

            // Act: apply distinct targets before refreshing the reported control state.
            var cpuWritten = hardware.TrySetManualFanDutyPercent(cpu, 40);
            var gpuWritten = hardware.TrySetManualFanDutyPercent(gpu, 60);

            hardware.Refresh();

            var cpuRestored = hardware.TrySetAutomaticFanControl(cpu);

            // Assert
            Assert.IsTrue(cpuWritten);
            Assert.IsTrue(gpuWritten);
            Assert.IsTrue(cpuRestored);

            Assert.IsNull(cpu.ManualDutyPercent);

            Assert.AreEqual(FanControlMode.Automatic, ((IFanControl)cpu).CurrentMode);
            Assert.AreEqual(60.0, gpu.ManualDutyPercent);

            Assert.IsNull(gpu.CurrentDutyPercent);

            Assert.AreEqual(FanControlMode.ManualDuty, ((IFanControl)gpu).CurrentMode);
            Assert.AreEqual(2, access.WriteCount);

            CollectionAssert.AreEqual(new byte[] { 0 }, access.RestoredFans);
        }

        /// <summary>
        /// Verifies rejected percentages, foreign controls and unsupported mode transitions.
        /// </summary>
        [TestMethod]
        public void InvalidTargetsAndForeignControlsDoNotWrite()
        {
            // Arrange
            var access         = new TestLegionAccess();
            using var hardware = CreateHardware(access, true);
            var cpu            = (IFanControl)hardware.Controls[0];
            var foreign        = new MainboardFanControlChannel { ChannelID = cpu.ID };

            // Act
            var below            = hardware.TrySetManualFanDutyPercent(cpu, -1);
            var above            = hardware.TrySetManualFanDutyPercent(cpu, 101);
            var unrelated        = hardware.TrySetManualFanDutyPercent(foreign, 50);
            var noTarget         = hardware.TrySetFanControlMode(cpu, FanControlMode.ManualDuty);
            var unsupported      = hardware.TrySetFanControlMode(cpu, FanControlMode.Curve);
            var alreadyAutomatic = hardware.TrySetFanControlMode(cpu, FanControlMode.Automatic);

            // Assert
            Assert.IsFalse(below);
            Assert.IsFalse(above);
            Assert.IsFalse(unrelated);
            Assert.IsFalse(noTarget);
            Assert.IsFalse(unsupported);
            Assert.IsTrue(alreadyAutomatic);

            Assert.AreEqual(0, access.WriteCount);
        }

        /// <summary>
        /// Verifies missing values after query failure, then sensor reuse when reads recover.
        /// </summary>
        [TestMethod]
        public void FailedReadAndUnavailableTemperaturesDoNotPublishStaleMeasurements()
        {
            // Arrange
            var access         = new TestLegionAccess();
            using var hardware = CreateHardware(access, true);
            var sensor         = hardware.Sensors.Single(item => item.ID.EndsWith("/fan/0"));

            access.FailRead = true;

            // Act
            hardware.Refresh();

            // Assert
            Assert.IsNull(sensor.Value);

            Assert.AreEqual(FanControlMode.Unknown, ((IFanControl)hardware.Controls[0]).CurrentMode);

            Assert.IsFalse(hardware.Controls[0].CanWrite);
            Assert.IsFalse(hardware.TrySetManualFanDutyPercent((IFanControl)hardware.Controls[0], 50));

            Assert.AreEqual(0, access.WriteCount);

            // Arrange: restore fan readings. Keep temperatures unavailable.
            access.FailRead = false;
            access.State    = new LenovoLegionEcState(2500, 2300, null, null, null, 0, null, null);

            // Act
            hardware.Refresh();

            // Assert
            Assert.AreSame(sensor, hardware.Sensors.Single(item => item.ID == sensor.ID));

            Assert.AreEqual(2500.0, sensor.Value);

            Assert.IsTrue(hardware.Controls[0].CanWrite);

            Assert.IsTrue(hardware.Sensors
                .Where(item => item.SensorType == SensorType.Temperature)
                .All(item => item.Value == null));
        }

        /// <summary>
        /// Verifies zero RPM, nullable duty values and preservation of manual mode.
        /// </summary>
        [TestMethod]
        public void UnavailableMeasurementsPreserveControllerAndManualMode()
        {
            // Arrange
            var access = new TestLegionAccess
            {
                State = new LenovoLegionEcState(null, 0, null, 57, null, 1, null, null),
            };

            // Act
            using var hardware = CreateHardware(access, true);

            // Assert
            Assert.HasCount(2, hardware.Controls);
            Assert.HasCount(2, hardware.Sensors);

            Assert.AreEqual(0.0, hardware.Sensors.Single(sensor => sensor.ID.EndsWith("/fan/1")).Value);
            Assert.AreEqual(FanControlMode.ManualDuty, ((IFanControl)hardware.Controls[0]).CurrentMode);

            Assert.IsNull(((MainboardFanControlChannel)hardware.Controls[0]).ManualDutyPercent);
            Assert.IsNull(((IFanControl)hardware.Controls[0]).CurrentDutyPercent);
        }

        /// <summary>
        /// Verifies restoration attempts after failed writes, including disposal-time release.
        /// </summary>
        [TestMethod]
        public void FailedWritesRetainOnlyTheirPendingRestoration()
        {
            // Arrange
            var access = new TestLegionAccess
            {
                FailWrite   = true,
                FailRestore = true,
                FailRelease = true,
            };

            var hardware = CreateHardware(access, true);
            var cpu      = (IFanControl)hardware.Controls[0];

            // Act: fail a target write, then attempt Automatic before disposing the hardware.
            var written  = hardware.TrySetManualFanDutyPercent(cpu, 40);
            var restored = hardware.TrySetAutomaticFanControl(cpu);

            hardware.Dispose();

            // Assert
            Assert.IsFalse(written);
            Assert.IsFalse(restored);

            CollectionAssert.AreEqual(new byte[] { 0, 0 }, access.RestoredFans);

            Assert.AreEqual(1, access.ReleaseCount);

            // Act and assert: disposed hardware rejects another target request.
            Assert.IsFalse(hardware.TrySetManualFanDutyPercent(cpu, 40));
        }

        /// <summary>
        /// Verifies a single CPU-fan restoration after repeated disposal. Further control requests are rejected.
        /// </summary>
        [TestMethod]
        public void DisposeRestoresOnlyLocallyChangedFansAndReleasesSession()
        {
            // Arrange: establish a manual CPU target before exercising disposal.
            var access   = new TestLegionAccess();
            var hardware = CreateHardware(access, true);
            var cpu      = (IFanControl)hardware.Controls[0];

            Assert.IsTrue(hardware.TrySetManualFanDutyPercent(cpu, 45));
            Assert.IsTrue(hardware.TrySetFanControlMode(cpu, FanControlMode.ManualDuty));

            // Act
            hardware.Dispose();
            hardware.Dispose();
            hardware.Refresh();

            // Assert
            CollectionAssert.AreEqual(new byte[] { 0 }, access.RestoredFans);

            Assert.AreEqual(0, access.ReleaseCount);

            // Act and assert: disposed hardware rejects each remaining control operation.
            Assert.IsFalse(hardware.TrySetManualFanDutyPercent(cpu, 50));
            Assert.IsFalse(hardware.TrySetAutomaticFanControl(cpu));
            Assert.IsFalse(hardware.TrySetFanControlMode(cpu, FanControlMode.ManualDuty));
        }

        /// <summary>
        /// Verifies that a later disposal retries failed per-fan restoration.
        /// </summary>
        [TestMethod]
        public void DisposalRetriesFailedRestoration()
        {
            // Arrange: establish a GPU target, then make both cleanup paths fail.
            var access   = new TestLegionAccess();
            var hardware = CreateHardware(access, true);

            Assert.IsTrue(hardware.TrySetManualFanDutyPercent((IFanControl)hardware.Controls[1], 55));

            access.FailRestore = true;
            access.FailRelease = true;

            // Act
            hardware.Dispose();

            // Arrange: allow the next cleanup attempt to succeed.
            access.FailRestore = false;
            access.FailRelease = false;

            // Act
            hardware.Dispose();

            // Assert
            CollectionAssert.AreEqual(new byte[] { 1, 1 }, access.RestoredFans);
            Assert.AreEqual(1, access.ReleaseCount);
        }

        /// <summary>
        /// Verifies restoration capabilities after failed reads, followed by successful Automatic restoration.
        /// </summary>
        [TestMethod]
        public void AutomaticRestorationRemainsAvailableAfterFailedRefresh()
        {
            // Arrange: establish an owned CPU target before making state reads fail.
            var access         = new TestLegionAccess();
            using var hardware = CreateHardware(access, true);
            var control        = (IFanControl)hardware.Controls[0];

            Assert.IsTrue(hardware.TrySetManualFanDutyPercent(control, 45));

            access.FailRead = true;

            // Act
            hardware.Refresh();

            // Assert
            Assert.IsFalse(control.CanSetManualDuty);
            Assert.IsTrue(control.CanSetAutomaticMode);
            Assert.IsTrue(control.CanWrite);
            Assert.IsFalse(control.IsWriteRestricted);
            Assert.IsTrue(control.SupportedModes.Contains(FanControlMode.Automatic));
            // Act and assert: pending recovery rejects another manual target.
            Assert.IsFalse(hardware.TrySetManualFanDutyPercent(control, 50));

            // Act
            var restored = hardware.TrySetAutomaticFanControl(control);

            // Assert
            Assert.IsTrue(restored);

            Assert.AreEqual(FanControlMode.Automatic, control.CurrentMode);

            Assert.IsFalse(control.CanSetManualDuty);

            CollectionAssert.AreEqual(new byte[] { 0 }, access.RestoredFans);
        }

        /// <summary>
        /// Verifies that an observed automatic-state reset prevents a successful manual-mode selection.
        /// </summary>
        [TestMethod]
        public void FirmwareAutomaticResetPreventsFalseManualSuccess()
        {
            // Arrange: establish a CPU target before reporting a subsequent Automatic state.
            var access         = new TestLegionAccess();
            using var hardware = CreateHardware(access, true);
            var control        = (IFanControl)hardware.Controls[0];

            Assert.IsTrue(hardware.TrySetManualFanDutyPercent(control, 45));

            // Arrange: report Automatic after the previously successful manual target.
            access.State = new LenovoLegionEcState(2100, 1900, 63, 57, 42, 0, null, null);

            // Act
            hardware.Refresh();
            var manual = hardware.TrySetFanControlMode(control, FanControlMode.ManualDuty);

            // Assert
            Assert.IsFalse(manual);

            Assert.AreEqual(FanControlMode.Automatic, control.CurrentMode);

            Assert.IsNull(control.ManualDutyPercent);

            Assert.AreEqual(1, access.WriteCount);
        }

        /// <summary>
        /// Verifies that disposing a rejected writer preserves another hardware object's target.
        /// </summary>
        [TestMethod]
        public void ForeignHardwareDisposalDoesNotRestoreActiveWriter()
        {
            // Arrange: create two consumers, then establish the first consumer's target.
            var access      = new TestLegionAccess();
            using var first = CreateHardware(access, true);
            var second      = CreateHardware(access, true);

            Assert.IsTrue(first.TrySetManualFanDutyPercent((IFanControl)first.Controls[0], 40));

            // Act
            var secondWritten = second.TrySetManualFanDutyPercent((IFanControl)second.Controls[0], 60);
            second.Dispose();
            first.Refresh();

            // Assert
            Assert.IsFalse(secondWritten);
            Assert.IsEmpty(access.RestoredFans);

            Assert.AreEqual(0, access.ReleaseCount);
            Assert.AreEqual(40.0, ((IFanControl)first.Controls[0]).ManualDutyPercent);
        }

        #endregion

        #region Private

        /// <summary>
        /// Creates hardware with the requested write permission from the transport's configured state.
        /// </summary>
        /// <param name="access">The test transport.</param>
        /// <param name="writes">Whether fan writes are enabled.</param>
        /// <returns>The hardware under test.</returns>
        private static LenovoLegionEcHardware CreateHardware(TestLegionAccess access, bool writes)
        {
            return new LenovoLegionEcHardware(
                access,
                new MainboardIdentity("Lenovo", "Legion Board"),
                null,
                writes,
                access.State);
        }

        #endregion

        #region Nested Types

        /// <summary>
        /// Models target writes with configurable failures, recording accepted restoration attempts.
        /// </summary>
        private sealed class TestLegionAccess : ILenovoLegionEcAccess
        {
            #region Fields

            /// <summary>
            /// Stores the writer ID for pending fan cleanup.
            /// </summary>
            private Guid _ownerSessionID;

            /// <summary>
            /// Stores fan-index bits awaiting a simulated restoration.
            /// </summary>
            private uint _pendingMask;

            #endregion

            #region Properties

            /// <summary>
            /// Gets or sets the measurements plus manual-control state returned by simulated queries.
            /// </summary>
            public LenovoLegionEcState State { get; set; } = new(2100, 1900, 63, 57, 42, 0, null, null);

            /// <summary>
            /// Gets or sets whether state queries return false with a null state.
            /// </summary>
            public bool FailRead { get; set; }

            /// <summary>
            /// Gets or sets the exception raised by simulated telemetry reads.
            /// </summary>
            public Exception ReadError { get; set; }

            /// <summary>
            /// Gets or sets whether accepted target attempts fail before changing the reported state.
            /// </summary>
            public bool FailWrite { get; set; }

            /// <summary>
            /// Gets or sets whether recorded restoration attempts fail before manual-mask updates.
            /// </summary>
            public bool FailRestore { get; set; }

            /// <summary>
            /// Gets or sets whether counted release attempts fail before clearing the simulated owner.
            /// </summary>
            public bool FailRelease { get; set; }

            /// <summary>
            /// Gets the count of accepted write attempts, including simulated failures.
            /// </summary>
            public int WriteCount { get; private set; }

            /// <summary>
            /// Gets the count of accepted release attempts, including simulated failures.
            /// </summary>
            public int ReleaseCount { get; private set; }

            /// <summary>
            /// Gets accepted restoration attempts in call order, including simulated failures.
            /// </summary>
            public List<byte> RestoredFans { get; } = new();

            #endregion

            #region Public

            /// <summary>
            /// Copies the configured measurements with the caller's remaining pending mask when reads are enabled.
            /// </summary>
            /// <param name="sessionID">The simulated logical caller.</param>
            /// <param name="state">The configured state copy with the caller's mask, or null when reads fail.</param>
            /// <returns>Whether state queries are enabled.</returns>
            public bool TryReadState(Guid sessionID, out LenovoLegionEcState state)
            {
                if (ReadError != null)
                {
                    throw ReadError;
                }

                if (!FailRead)
                {
                    // Reconcile pending attempts with the configured manual-mask bits when reads are enabled.
                    _pendingMask &= State.ManualMask;

                    if (_pendingMask == 0)
                    {
                        _ownerSessionID = Guid.Empty;
                    }
                }

                state = FailRead ? null : new LenovoLegionEcState(
                    State.Fan1Rpm,
                    State.Fan2Rpm,
                    State.CpuTemperature,
                    State.GpuTemperature,
                    State.SystemTemperature,
                    State.ManualMask,
                    State.Fan1TargetPercent,
                    State.Fan2TargetPercent,
                    sessionID == _ownerSessionID ? _pendingMask : 0);

                return !FailRead;
            }

            /// <summary>
            /// Rejects foreign writers before recording an attempted fan target.
            /// </summary>
            /// <param name="sessionID">The simulated logical writer.</param>
            /// <param name="fanIndex">The simulated fan index.</param>
            /// <param name="dutyPercent">The target percentage stored when the attempt succeeds.</param>
            /// <param name="restorationPending">Whether the caller was accepted as the pending writer.</param>
            /// <returns>Whether the caller is accepted with no simulated write failure.</returns>
            public bool TrySetDuty(Guid sessionID, byte fanIndex, byte dutyPercent, out bool restorationPending)
            {
                restorationPending = false;

                if (_ownerSessionID != Guid.Empty && _ownerSessionID != sessionID)
                {
                    return false;
                }

                // Retain the accepted attempt even when the configured write result is failure.
                _ownerSessionID     = sessionID;
                _pendingMask       |= 1U << fanIndex;

                restorationPending = true;

                ++WriteCount;

                if (FailWrite)
                {
                    return false;
                }

                State = new LenovoLegionEcState(
                    State.Fan1Rpm,
                    State.Fan2Rpm,
                    State.CpuTemperature,
                    State.GpuTemperature,
                    State.SystemTemperature,
                    State.ManualMask | (1U << fanIndex),
                    fanIndex == 0 ? dutyPercent : State.Fan1TargetPercent,
                    fanIndex == 1 ? dutyPercent : State.Fan2TargetPercent);

                return true;
            }

            /// <summary>
            /// Records an accepted restoration attempt, clearing the fan's manual-mask bit on success.
            /// </summary>
            /// <param name="sessionID">The simulated logical writer.</param>
            /// <param name="fanIndex">The simulated fan index.</param>
            /// <returns>Whether the caller is accepted with no simulated restoration failure.</returns>
            public bool TryRestore(Guid sessionID, byte fanIndex)
            {
                if (_ownerSessionID != Guid.Empty && _ownerSessionID != sessionID)
                {
                    return false;
                }

                // Record attempts before consulting the failure flag so retries remain observable.
                RestoredFans.Add(fanIndex);

                if (FailRestore)
                {
                    return false;
                }

                State = new LenovoLegionEcState(
                    State.Fan1Rpm,
                    State.Fan2Rpm,
                    State.CpuTemperature,
                    State.GpuTemperature,
                    State.SystemTemperature,
                    State.ManualMask & ~(1U << fanIndex),
                    State.Fan1TargetPercent,
                    State.Fan2TargetPercent);

                _pendingMask &= ~(1U << fanIndex);

                if (_pendingMask == 0)
                {
                    _ownerSessionID = Guid.Empty;
                }

                return true;
            }

            /// <summary>
            /// Counts an accepted release attempt, clearing its logical owner on success.
            /// </summary>
            /// <param name="sessionID">The simulated logical writer.</param>
            /// <returns>Whether the caller is accepted with no simulated release failure.</returns>
            public bool TryRelease(Guid sessionID)
            {
                if (_ownerSessionID != Guid.Empty && _ownerSessionID != sessionID)
                {
                    return false;
                }

                ++ReleaseCount;

                if (FailRelease)
                {
                    return false;
                }

                _ownerSessionID = Guid.Empty;
                _pendingMask    = 0;

                return true;
            }

            #endregion
        }

        #endregion
    }
}
