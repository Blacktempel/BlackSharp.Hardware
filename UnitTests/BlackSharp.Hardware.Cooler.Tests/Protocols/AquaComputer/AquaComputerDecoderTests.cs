// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Extensions;
using BlackSharp.Hardware.Cooler.Models;
using BlackSharp.Hardware.Cooler.Protocols.AquaComputer;

namespace BlackSharp.Hardware.Cooler.Tests.Protocols.AquaComputer
{
    /// <summary>
    /// Verifies the behavior of aqua computer decoder.
    /// </summary>
    [TestClass]
    public sealed class AquaComputerDecoderTests
    {
        #region Public

        /// <summary>
        /// Verifies that convert big endian rejects missing out of range and invalid values.
        /// </summary>
        [TestMethod]
        public void ConvertBigEndianRejectsMissingOutOfRangeAndInvalidValues()
        {
            // Act and assert
            Assert.IsFalse(AquaComputerDeviceAccessor.ConvertBigEndianValue(null, 0).HasValue);
            Assert.IsFalse(AquaComputerDeviceAccessor.ConvertBigEndianValue(new byte[] { 1 }, 0).HasValue);
            Assert.IsFalse(AquaComputerDeviceAccessor.ConvertBigEndianValue(new byte[] { 1, 2 }, -1).HasValue);
            Assert.IsFalse(AquaComputerDeviceAccessor.ConvertBigEndianValue(new byte[] { 0x7F, 0xFF }, 0).HasValue);
        }

        /// <summary>
        /// Verifies that convert big endian reads unsigned sensor values.
        /// </summary>
        [TestMethod]
        public void ConvertBigEndianReadsUnsignedSensorValues()
        {
            // Act and assert
            Assert.AreEqual(
                0x1234,
                AquaComputerDeviceAccessor.ConvertBigEndianValue(
                    new byte[] { 0x12, 0x34 },
                    0).GetValueOrDefault(),
                0.0001);
            Assert.AreEqual(
                0x0102,
                AquaComputerDeviceAccessor.ConvertBigEndianValue(
                    new byte[] { 0, 0x01, 0x02 },
                    1).GetValueOrDefault(),
                0.0001);
        }

        /// <summary>
        /// Verifies that scale preserves unavailable values.
        /// </summary>
        [TestMethod]
        public void ScalePreservesUnavailableValues()
        {
            // Act and assert
            Assert.IsFalse(AquaComputerDeviceAccessor.ScaleValue(null, 100.0).HasValue);

            Assert.AreEqual(12.34, AquaComputerDeviceAccessor.ScaleValue(1234.0, 100.0).GetValueOrDefault(), 0.0001);
        }

        /// <summary>
        /// Verifies that leak shield read valid value applies zero and sentinel rules.
        /// </summary>
        [TestMethod]
        public void ReadValidValue_ZeroAndSentinelRules()
        {
            // Arrange
            var data = new byte[8];

            // Act
            data.WriteUInt16BigEndian(0, 0x7FFF);

            // Assert
            Assert.IsFalse(AquaComputerLeakShieldDevice.ReadValidValue(data, 0, true).HasValue);

            data.WriteUInt16BigEndian(2, 0);

            Assert.IsFalse(AquaComputerLeakShieldDevice.ReadValidValue(data, 2, false).HasValue);

            Assert.AreEqual(0.0, AquaComputerLeakShieldDevice.ReadValidValue(data, 2, true).GetValueOrDefault(), 0.0001);

            data.WriteUInt16BigEndian(4, 1234);

            Assert.AreEqual(
                1234.0,
                AquaComputerLeakShieldDevice.ReadValidValue(data, 4, false).GetValueOrDefault(),
                0.0001);
        }

        #endregion

        #region Nested Types

        /// <summary>
        /// Provides the aqua computer device accessor implementation used by the hardware monitoring system.
        /// </summary>
        private sealed class AquaComputerDeviceAccessor : AquaComputerDevice
        {
            #region Constructor

            /// <summary>
            /// Initializes a new instance of the <see cref="AquaComputerDeviceAccessor"/> class.
            /// </summary>
            private AquaComputerDeviceAccessor()
                : base(null, null, string.Empty, CoolerProtocol.Unknown)
            {
            }

            #endregion

            #region Public

            /// <inheritdoc/>
            public override bool Refresh()
            {
                return false;
            }

            /// <summary>
            /// Verifies that convert big endian value.
            /// </summary>
            /// <param name="data">The raw data to process.</param>
            /// <param name="index">The zero-based index of the target entry.</param>
            /// <returns>The converted big endian value value.</returns>
            public static double? ConvertBigEndianValue(byte[] data, int index)
            {
                return ConvertBigEndian(data, index);
            }

            /// <summary>
            /// Verifies that scale value.
            /// </summary>
            /// <param name="value">The value to use for scale value.</param>
            /// <param name="divisor">The divisor used by the operation.</param>
            /// <returns>The scaled reading, or null if the input reading is absent.</returns>
            public static double? ScaleValue(double? value, double divisor)
            {
                return Scale(value, divisor);
            }

            #endregion
        }

        #endregion
    }
}
