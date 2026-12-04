// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Driver.Backends;
using BlackSharp.Driver.Devices;
using BlackSharp.Hardware.EmbeddedController.Access;

namespace BlackSharp.Hardware.EmbeddedController.Tests.Access
{
    /// <summary>
    /// Verifies that embedded-controller operations stop before reaching the driver when their access mutex times out.
    /// </summary>
    [TestClass]
    public sealed class DriverHardwareAccessTimeoutTests
    {
        #region Public

        /// <summary>
        /// Verifies that an unavailable EC mutex causes MMIO and port operations to fail before reaching the driver.
        /// </summary>
        [TestMethod]
        public void UnavailableECMutexReturnsFailureWithoutCallingTheDriver()
        {
            // Arrange
            var backend = new CountingBackend();

            using var device = new DriverDevice(backend);

            var access = new DriverHardwareAccess(device,
                new TestEmbeddedControllerAccessLocks { EmbeddedControllerAvailable = false });

            // Act
            var mmioRead = access.TryReadEmbeddedControllerMmioValue(default, 0, 1, out var mmioValue);

            var portRead = access.TryReadEmbeddedControllerByte(
                null, 0, 0, 0, AcpiEmbeddedControllerExternalAccessKind.PortIo, out var value);

            var portWrite = access.TryWriteEmbeddedControllerByte(
                null, 0, 0, 0, AcpiEmbeddedControllerExternalAccessKind.PortIo, 1);

            // Assert
            Assert.IsFalse(mmioRead);

            Assert.AreEqual(0UL, mmioValue);

            Assert.IsFalse(portRead);
            Assert.AreEqual((byte)0, value);

            Assert.IsFalse(portWrite);

            Assert.AreEqual(0, backend.CallCount);
        }

        #endregion

        #region Nested Types

        /// <summary>
        /// Counts attempted native control calls.
        /// </summary>
        private sealed class CountingBackend : NativeHardwareBackend
        {
            #region Properties

            /// <summary>
            /// Gets the number of control operations attempted by the code under test.
            /// </summary>
            public int CallCount { get; private set; }

            /// <inheritdoc/>
            public override bool IsAvailable => true;

            /// <inheritdoc/>
            public override string ExtractedFilePath => string.Empty;

            #endregion

            #region Public

            /// <inheritdoc/>
            public override bool TryControl(
                uint code,
                IntPtr input,
                uint inputLength,
                IntPtr output,
                uint outputLength,
                out uint returned,
                out int error)
            {
                ++CallCount;

                returned = 0;
                error    = 0;

                return false;
            }

            /// <inheritdoc/>
            public override void Dispose()
            {
            }

            #endregion
        }

        #endregion
    }
}
