// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.PSU.Devices;
using BlackSharp.Hardware.PSU.Enums;
using BlackSharp.Hardware.PSU.Models;

namespace BlackSharp.Hardware.PSU.Tests.Devices
{
    /// <summary>
    /// Verifies the behavior of PSU internal coverage.
    /// </summary>
    [TestClass]
    public sealed class PSUInternalCoverageTests
    {
        #region Public

        /// <summary>
        /// Verifies that PSU hardware constructor rejects null device.
        /// </summary>
        [TestMethod]
        public void PSUHardwareConstructorRejectsNullDevice()
        {
            // Act and assert
            Assert.ThrowsExactly<ArgumentNullException>(() => new PSUHardware(null));
        }

        /// <summary>
        /// Verifies that PSU device base static helpers decode reference values.
        /// </summary>
        [TestMethod]
        public void PSUDeviceBaseStaticHelpersDecodeReferenceValues()
        {
            // Arrange
            byte[] data = { 0x34, 0x12, 0xFE, 0xFF };

            // Act and assert
            Assert.AreEqual((ushort)0x1234             , PSUDeviceBaseAccessor.ReadUInt16LittleEndianValue(data, 0));
            Assert.AreEqual((ushort)0x3412             , PSUDeviceBaseAccessor.ReadUInt16BigEndianValue(data, 0)   );
            Assert.AreEqual((short)-2                  , PSUDeviceBaseAccessor.ReadInt16LittleEndianValue(data, 2) );
            Assert.AreEqual(unchecked((uint)0xFFFE1234), PSUDeviceBaseAccessor.ReadUInt32LittleEndianValue(data, 0));
        }

        #endregion

        #region Nested Types

        /// <summary>
        /// Provides the PSU device base accessor implementation used by the hardware monitoring system.
        /// </summary>
        private sealed class PSUDeviceBaseAccessor : PSUDeviceBase
        {
            #region Constructor

            /// <summary>
            /// Initializes a new instance of the <see cref="PSUDeviceBaseAccessor"/> class.
            /// </summary>
            public PSUDeviceBaseAccessor()
                : base("Test", "Test", "Test", "Test", "Test", PSUProtocol.Unknown)
            {
            }

            #endregion

            #region Public

            /// <inheritdoc/>
            public override bool Refresh()
            {
                return true;
            }

            /// <summary>
            /// Verifies that read Int16 little endian value.
            /// </summary>
            /// <param name="data">The raw data to process.</param>
            /// <param name="offset">The zero-based byte offset at which processing begins.</param>
            /// <returns>The Int16 little endian value value read from the underlying device or platform.</returns>
            public static short ReadInt16LittleEndianValue(byte[] data, int offset)
            {
                return ReadInt16LittleEndian(data, offset);
            }

            /// <summary>
            /// Verifies that read UInt16 big endian value.
            /// </summary>
            /// <param name="data">The raw data to process.</param>
            /// <param name="offset">The zero-based byte offset at which processing begins.</param>
            /// <returns>The UInt16 big endian value value read from the underlying device or platform.</returns>
            public static ushort ReadUInt16BigEndianValue(byte[] data, int offset)
            {
                return ReadUInt16BigEndian(data, offset);
            }

            /// <summary>
            /// Verifies that read UInt16 little endian value.
            /// </summary>
            /// <param name="data">The raw data to process.</param>
            /// <param name="offset">The zero-based byte offset at which processing begins.</param>
            /// <returns>The UInt16 little endian value value read from the underlying device or platform.</returns>
            public static ushort ReadUInt16LittleEndianValue(byte[] data, int offset)
            {
                return ReadUInt16LittleEndian(data, offset);
            }

            /// <summary>
            /// Verifies that read UInt32 little endian value.
            /// </summary>
            /// <param name="data">The raw data to process.</param>
            /// <param name="offset">The zero-based byte offset at which processing begins.</param>
            /// <returns>The UInt32 little endian value value read from the underlying device or platform.</returns>
            public static uint ReadUInt32LittleEndianValue(byte[] data, int offset)
            {
                return ReadUInt32LittleEndian(data, offset);
            }

            #endregion
        }

        #endregion
    }
}
