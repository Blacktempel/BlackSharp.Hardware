// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.PSU.Decoding;

namespace BlackSharp.Hardware.PSU.Tests.Decoding
{
    /// <summary>
    /// Verifies the behavior of PSU value decoder.
    /// </summary>
    [TestClass]
    public sealed class PSUValueDecoderTests
    {
        #region Public

        /// <summary>
        /// Verifies that decode linear 11 decodes positive exponent.
        /// </summary>
        [TestMethod]
        public void DecodeLinear11_DecodesPositiveExponent()
        {
            // Arrange
            var value = (ushort)((2 << 11) | 25);

            // Act and assert
            Assert.AreEqual(100.0, PSUValueDecoder.DecodeLinear11(value), 0.0001);
        }

        /// <summary>
        /// Verifies that decode linear 11 decodes negative exponent.
        /// </summary>
        [TestMethod]
        public void DecodeLinear11_DecodesNegativeExponent()
        {
            // Arrange
            var value = (ushort)((0x1F << 11) | 100);

            // Act and assert
            Assert.AreEqual(50.0, PSUValueDecoder.DecodeLinear11(value), 0.0001);
        }

        /// <summary>
        /// Verifies that decode linear 11 decodes negative mantissa.
        /// </summary>
        [TestMethod]
        public void DecodeLinear11_DecodesNegativeMantissa()
        {
            // Arrange
            ushort value = 0x07FF;

            // Act and assert
            Assert.AreEqual(-1.0, PSUValueDecoder.DecodeLinear11(value), 0.0001);
        }

        /// <summary>
        /// Verifies that decode unsigned mantissa linear 11 keeps mantissa unsigned.
        /// </summary>
        [TestMethod]
        public void DecodeUnsignedMantissaLinear11_KeepsMantissaUnsigned()
        {
            // Arrange
            ushort value = 0x07FF;

            // Act and assert
            Assert.AreEqual(2047.0, PSUValueDecoder.DecodeUnsignedMantissaLinear11(value), 0.0001);
        }

        #endregion
    }
}
