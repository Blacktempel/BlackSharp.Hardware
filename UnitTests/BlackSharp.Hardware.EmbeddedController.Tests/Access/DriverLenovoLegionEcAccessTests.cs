// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Driver.Devices;
using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Abstractions.Interfaces;
using BlackSharp.Hardware.EmbeddedController.Access;
using BlackSharp.Hardware.EmbeddedController.Models;
using BlackSharp.Hardware.SuperIO.Identity;

namespace BlackSharp.Hardware.EmbeddedController.Tests.Access
{
    /// <summary>
    /// Verifies raw driver adaptation, logical ownership and restoration using an in-memory native backend.
    /// </summary>
    [TestClass]
    public sealed class DriverLenovoLegionEcAccessTests
    {
        #region Public

        /// <summary>
        /// Verifies that adapter lookup reuses the instance for one driver device.
        /// A null driver device is rejected.
        /// </summary>
        [TestMethod]
        public void DriverDeviceSharesAdapterAndKeepsCallerOwnership()
        {
            // Arrange
            var backend      = new LenovoLegionTestBackend();
            using var device = new DriverDevice(backend);

            // Act
            var first  = DriverLenovoLegionEcAccess.GetShared(device);
            var second = DriverLenovoLegionEcAccess.GetShared(device);

            // Assert
            Assert.AreSame(first, second);

            Assert.IsFalse(backend.Disposed);

            // Act and assert
            Assert.ThrowsExactly<ArgumentNullException>(() => DriverLenovoLegionEcAccess.GetShared(null));
        }

        /// <summary>
        /// Verifies that a second hardware instance cannot write or restore the first instance's fan target.
        /// </summary>
        [TestMethod]
        public void SharedDeviceRejectsSecondHardwareWriterAndForeignDisposal()
        {
            // Arrange
            var backend      = new LenovoLegionTestBackend();
            using var device = new DriverDevice(backend);
            var access       = DriverLenovoLegionEcAccess.GetShared(device);

            using var first  = CreateHardware(access);
            var second       = CreateHardware(access);
            var control      = (IFanControl)first.Controls[0];

            Assert.IsTrue(first.TrySetManualFanDutyPercent(control, 33));

            // Act
            var secondWritten       = second.TrySetManualFanDutyPercent((IFanControl)second.Controls[0], 50);
            var callsBeforeDisposal = backend.Calls;

            second.Dispose();
            first.Refresh();

            // Assert
            Assert.IsFalse(secondWritten);

            Assert.AreEqual(callsBeforeDisposal + 1, backend.Calls);
            Assert.AreEqual(1, backend.SetCalls);
            Assert.AreEqual(0, backend.RestoreCalls);
            Assert.AreEqual(0, backend.ReleaseCalls);
            Assert.AreEqual(33.0, control.ManualDutyPercent);

            Assert.IsNull(control.CurrentDutyPercent);

            Assert.IsFalse(backend.Disposed);
        }

        /// <summary>
        /// Verifies rejected foreign cleanup requests and ownership transfer after the writer releases its fan.
        /// </summary>
        [TestMethod]
        public void ForeignLogicalOwnerCannotRestoreOrRelease()
        {
            // Arrange
            var backend      = new LenovoLegionTestBackend();
            using var device = new DriverDevice(backend);
            var access       = DriverLenovoLegionEcAccess.GetShared(device);

            var owner        = Guid.NewGuid();
            var foreign      = Guid.NewGuid();

            Assert.IsTrue(access.TrySetDuty(owner, 0, 33, out var pending));

            var calls = backend.Calls;

            // Act
            var restored = access.TryRestore(foreign, 0);
            var released = access.TryRelease(foreign);

            // Assert
            Assert.IsTrue(pending);
            Assert.IsFalse(restored);
            Assert.IsFalse(released);

            Assert.AreEqual(calls, backend.Calls);

            // Act and assert
            Assert.IsTrue(access.TryReadState(foreign, out var state));

            Assert.AreEqual(0U, state.RestorationPendingMask);
            Assert.AreEqual(1U, state.ManualMask);

            // Act and assert
            Assert.IsTrue(access.TryRelease(owner));
            var nextWritten = access.TrySetDuty(foreign, 0, 50, out pending);

            // Assert
            Assert.IsTrue(nextWritten);
            Assert.IsTrue(pending);

            // Act and assert
            Assert.IsTrue(access.TryRestore(foreign, 0));
        }

        /// <summary>
        /// Verifies that a changed original maximum rejects a stale percentage conversion before target application.
        /// </summary>
        [TestMethod]
        public void ChangedMaximumRejectsStaleConvertedTarget()
        {
            // Arrange
            var backend = new LenovoLegionTestBackend
            {
                ChangeMaximumBeforeSet = true,
            };

            using var device = new DriverDevice(backend);
            var access       = DriverLenovoLegionEcAccess.GetShared(device);
            var owner        = Guid.NewGuid();

            // Act
            var written = access.TrySetDuty(owner, 0, 50, out var pending);

            // Assert
            Assert.IsFalse(written);
            Assert.IsFalse(pending);

            Assert.AreEqual(0U, backend.State.ManualMask);
            Assert.AreEqual(1, backend.SetCalls);

            // Arrange
            backend.ChangeMaximumBeforeSet = false;

            // Act
            written = access.TrySetDuty(owner, 0, 50, out pending);

            // Assert
            Assert.IsTrue(written);
            Assert.IsTrue(pending);

            Assert.AreEqual((byte)60, backend.LastRequest.ExpectedMaximumRaw);
            Assert.AreEqual(30U, backend.LastRequest.TargetRaw);

            // Act and assert
            Assert.IsTrue(access.TryRelease(owner));
        }

        /// <summary>
        /// Verifies that partial native writes remain recoverable after their state queries fail.
        /// </summary>
        [TestMethod]
        public void PartialNativeWriteCanRestoreAfterFailedQuery()
        {
            // Arrange
            var backend = new LenovoLegionTestBackend
            {
                FailSet      = true,
                PartialWrite = true,
            };

            using var device   = new DriverDevice(backend);
            var access         = DriverLenovoLegionEcAccess.GetShared(device);

            using var hardware = CreateHardware(access);
            var control        = (IFanControl)hardware.Controls[0];

            // Act
            var written = hardware.TrySetManualFanDutyPercent(control, 33);
            hardware.Refresh();

            // Assert
            Assert.IsFalse(written);

            Assert.AreEqual(FanControlMode.Unknown, control.CurrentMode);

            Assert.IsNull(control.ManualDutyPercent);

            Assert.IsFalse(control.CanSetManualDuty);
            Assert.IsTrue(control.CanSetAutomaticMode);
            Assert.IsTrue(control.CanWrite);

            // Act
            var restored = hardware.TrySetAutomaticFanControl(control);

            // Assert
            Assert.IsTrue(restored);

            Assert.AreEqual(1, backend.RestoreCalls);
            Assert.AreEqual(0U, backend.State.ManualMask);
            Assert.AreEqual(FanControlMode.Automatic, control.CurrentMode);
        }

        /// <summary>
        /// Verifies that unavailable raw values remain nullable and a zero maximum prevents native writes.
        /// </summary>
        [TestMethod]
        public void InvalidRawMeasurementsAndMaximumDoNotBecomeFakeZeroTargets()
        {
            // Arrange
            var backend = new LenovoLegionTestBackend();
            var raw     = backend.State;

            raw.Fan1Raw           = 10001;
            raw.Fan2Raw           = 0;
            raw.CpuTemperature    = byte.MaxValue;
            raw.Fan1MaximumRaw    = 0;
            backend.State         = raw;

            using var device = new DriverDevice(backend);
            var access       = DriverLenovoLegionEcAccess.GetShared(device);
            var owner        = Guid.NewGuid();

            // Act
            var read    = access.TryReadState(owner, out var state);
            var written = access.TrySetDuty(owner, 0, 50, out var pending);

            // Assert
            Assert.IsTrue(read);

            Assert.IsNull(state.Fan1Rpm);

            Assert.AreEqual(0U, state.Fan2Rpm);

            Assert.IsNull(state.CpuTemperature);
            Assert.IsNull(state.Fan1TargetPercent);

            Assert.IsFalse(written);
            Assert.IsFalse(pending);

            Assert.AreEqual(0, backend.SetCalls);
        }

        #endregion

        #region Private

        /// <summary>
        /// Reads the simulated controller state and creates writable hardware with fixed mainboard metadata.
        /// </summary>
        /// <param name="access">The adapter backed by an in-memory native backend.</param>
        /// <returns>The hardware initialized with the simulated state.</returns>
        private static LenovoLegionEcHardware CreateHardware(DriverLenovoLegionEcAccess access)
        {
            Assert.IsTrue(access.TryReadState(Guid.Empty, out var initial));

            return new LenovoLegionEcHardware(
                access,
                new MainboardIdentity("Lenovo", "Test Board"),
                null,
                true,
                initial);
        }

        #endregion
    }
}
