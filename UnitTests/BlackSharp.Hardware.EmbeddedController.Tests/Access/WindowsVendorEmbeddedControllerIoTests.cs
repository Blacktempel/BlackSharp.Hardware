// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Interop.Windows.Enums;
using BlackSharp.Hardware.EmbeddedController.Access;
using System.ComponentModel;

namespace BlackSharp.Hardware.EmbeddedController.Tests.Access
{
    /// <summary>
    /// Verifies vendor firmware command framing and handle ownership through simulated Windows I/O.
    /// </summary>
    [TestClass]
    public sealed class WindowsVendorEmbeddedControllerIoTests
    {
        #region Public

        /// <summary>
        /// Verifies that ATKACPI rejects partial replies and reuses the device handle across reads.
        /// </summary>
        [TestMethod]
        public void AsusVendorMailboxReusesHandleAndRejectsPartialReplies()
        {
            // Arrange
            var io = new FixtureWindowsEmbeddedControllerIo
            {
                Reply = new AsusAcpiCommand { Command = 0x12345678ABCDEF47 },
            };

            using var access = new WindowsAsusAcpiEmbeddedControllerExternalAccess(io);

            // Act
            var valid = ReadAsusByte(access, out var value);
            var handle = io.LastHandle;

            io.ReturnedBytes = 8;
            var truncated = ReadAsusByte(access, out var truncatedValue);

            io.ReturnedBytes = null;
            io.ExchangeSucceeded = false;
            var rejected = ReadAsusByte(access, out var rejectedValue);

            // Assert
            Assert.IsTrue(valid);
            Assert.AreEqual((byte)0x47, value);
            Assert.IsFalse(truncated);

            Assert.AreEqual((byte)0, truncatedValue);
            Assert.IsFalse(rejected);
            Assert.AreEqual((byte)0, rejectedValue);

            Assert.AreEqual(@"\\.\ATKACPI", io.DevicePath);
            Assert.AreEqual(DesiredAccess.GenericRead | DesiredAccess.GenericWrite, io.DeviceAccess);
            Assert.AreEqual(FileShareMode.Read | FileShareMode.Write, io.Sharing);
            Assert.AreEqual(0x0022240Cu, io.DeviceControlCode);

            var command = (AsusAcpiCommand)io.Request;
            Assert.AreEqual(0x0000000853545344UL, command.Command);
            Assert.AreEqual(0x1303u, command.Argument);
            Assert.AreEqual(1, io.OpenCalls);
            Assert.AreEqual(3, io.Exchanges);

            Assert.AreSame(handle, io.LastHandle);
            Assert.IsFalse(handle.IsClosed);

            // Act
            access.Dispose();

            // Assert
            Assert.IsTrue(handle.IsClosed);
            Assert.IsFalse(ReadAsusByte(access, out _));
            Assert.AreEqual(3, io.Exchanges);
        }

        /// <summary>
        /// Verifies that discovery does not repeatedly open an unavailable ATKACPI device.
        /// </summary>
        /// <param name="failure">Whether the failure is an invalid handle, missing library or missing entry point.</param>
        [TestMethod]
        [DataRow(0)]
        [DataRow(1)]
        [DataRow(2)]
        public void AsusVendorMailboxCachesDeviceOpenFailure(int failure)
        {
            // Arrange
            var io = new FixtureWindowsEmbeddedControllerIo
            {
                OpenSucceeded = false,
                OpenError = failure switch
                {
                    1 => new DllNotFoundException(),
                    2 => new EntryPointNotFoundException(),
                    _ => null,
                },
            };

            using var access = new WindowsAsusAcpiEmbeddedControllerExternalAccess(io);

            // Act
            var first   = ReadAsusByte(access, out _);
            var retried = ReadAsusByte(access, out _);

            // Assert
            Assert.IsFalse(first);
            Assert.IsFalse(retried);

            Assert.AreEqual(1, io.OpenCalls);
            Assert.AreEqual(0, io.Exchanges);
        }

        /// <summary>
        /// Verifies that a temporary I/O failure does not permanently disable a valid ATKACPI handle.
        /// </summary>
        /// <param name="failure">The simulated exception type.</param>
        [TestMethod]
        [DataRow(0)]
        [DataRow(1)]
        [DataRow(2)]
        [DataRow(3)]
        public void AsusVendorMailboxRecoversAfterCommandFailure(int failure)
        {
            // Arrange
            var io = new FixtureWindowsEmbeddedControllerIo
            {
                ExchangeError = CreateExchangeError(failure),
                Reply = new AsusAcpiCommand { Command = 0x59 },
            };

            using var access = new WindowsAsusAcpiEmbeddedControllerExternalAccess(io);

            // Act
            var failed = ReadAsusByte(access, out var unavailable);

            io.ExchangeError = null;
            var recovered = ReadAsusByte(access, out var value);

            // Assert
            Assert.IsFalse(failed);
            Assert.AreEqual((byte)0, unavailable);
            Assert.IsTrue(recovered);

            Assert.AreEqual((byte)0x59, value);
            Assert.AreEqual(1, io.OpenCalls);
            Assert.AreEqual(2, io.Exchanges);
        }

        /// <summary>
        /// Verifies both Toshiba fan requests use read-only handles that are released after each query.
        /// </summary>
        [TestMethod]
        public void ToshibaFanReadsReleaseHandlesOnSuccessAndIoctlFailure()
        {
            // Arrange
            var io = new FixtureWindowsEmbeddedControllerIo
            {
                Reply = new ToshibaTvalzCommand { Available = 1, Rpm = 1680 },
            };

            var access = new WindowsToshibaTvalzFanAccess(io);

            // Act
            var first = access.TryReadFan(0, out var firstRPM);
            var firstHandle = io.LastHandle;

            io.ExchangeSucceeded = false;
            var second = access.TryReadFan(1, out var secondRPM);

            // Assert
            Assert.IsTrue(first);
            Assert.AreEqual((ushort)1680, firstRPM);
            Assert.IsFalse(second);

            Assert.AreEqual((ushort)0, secondRPM);
            Assert.AreEqual(@"\\.\TVALZ", io.DevicePath);
            Assert.AreEqual(DesiredAccess.GenericRead, io.DeviceAccess);
            Assert.AreEqual(FileShareMode.Read, io.Sharing);
            Assert.AreEqual(0x222880u, io.DeviceControlCode);
            Assert.AreEqual(2, io.OpenCalls);
            Assert.AreEqual(2, io.Exchanges);

            Assert.AreNotSame(firstHandle, io.LastHandle);
            Assert.IsTrue(firstHandle.IsClosed);
            Assert.IsTrue(io.LastHandle.IsClosed);

            var command = (ToshibaTvalzCommand)io.Request;

            Assert.AreEqual(0xFE00u, command.Command);
            Assert.AreEqual(0xA2u, command.Function);
            Assert.AreEqual(1u, command.FanIndex);
        }

        /// <summary>
        /// Verifies platform access errors during Toshiba reads return no RPM and close the handle.
        /// </summary>
        /// <param name="failure">The simulated Windows error type.</param>
        [TestMethod]
        [DataRow(0)]
        [DataRow(1)]
        [DataRow(2)]
        public void ToshibaFanReadHandlesVendorDriverFailure(int failure)
        {
            // Arrange
            var io = new FixtureWindowsEmbeddedControllerIo { ExchangeError = CreateExchangeError(failure) };
            var access = new WindowsToshibaTvalzFanAccess(io);

            // Act
            var read = access.TryReadFan(0, out var rpm);

            // Assert
            Assert.IsFalse(read);
            Assert.AreEqual((ushort)0, rpm);
            Assert.IsTrue(io.LastHandle.IsClosed);
        }

        #endregion

        #region Private

        /// <summary>
        /// Requests one ATKACPI byte from the simulated vendor mailbox.
        /// </summary>
        /// <param name="access">The mailbox reader under test.</param>
        /// <param name="value">Receives the decoded byte.</param>
        /// <returns>Whether the simulated ATKACPI read succeeded.</returns>
        private static bool ReadAsusByte(WindowsAsusAcpiEmbeddedControllerExternalAccess access, out byte value)
        {
            return access.TryReadEmbeddedControllerByte(null, 0, 0x12FF, 4, AcpiEmbeddedControllerExternalAccessKind.VendorMailbox, out value);
        }

        /// <summary>
        /// Creates a representative native-command failure.
        /// </summary>
        /// <param name="failure">The requested failure type.</param>
        /// <returns>The exception the simulated exchange will raise.</returns>
        private static Exception CreateExchangeError(int failure)
        {
            return failure switch
            {
                0 => new Win32Exception("Simulated IOCTL failure."),
                1 => new DllNotFoundException(),
                2 => new EntryPointNotFoundException(),
                _ => new ObjectDisposedException("Simulated device"),
            };
        }

        #endregion
    }
}
