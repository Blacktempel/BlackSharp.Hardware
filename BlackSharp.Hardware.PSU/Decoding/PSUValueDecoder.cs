// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.PSU.Decoding
{
    /// <summary>
    /// Provides the PSU value decoder implementation used by the hardware monitoring system.
    /// </summary>
    public static class PSUValueDecoder
    {
        #region Public

        /// <summary>
        /// Processes decode linear 11 for the PSU value decoder component.
        /// </summary>
        /// <param name="value">The value to use for decode linear 11.</param>
        /// <returns>The value produced by decode linear 11.</returns>
        public static double DecodeLinear11(ushort value)
        {
            // PMBus LINEAR11 stores a signed five-bit exponent above a signed eleven-bit mantissa. Sign-extend both
            // fields before applying the binary scale.
            int exponent = value >> 11;

            if ((exponent & 0x10) != 0)
            {
                exponent -= 0x20;
            }

            int mantissa = value & 0x07FF;

            if ((mantissa & 0x0400) != 0)
            {
                mantissa -= 0x0800;
            }

            return mantissa * Math.Pow(2.0, exponent);
        }

        /// <summary>
        /// Processes decode unsigned mantissa linear 11 for the PSU value decoder component.
        /// </summary>
        /// <param name="value">The value to use for decode unsigned mantissa linear 11.</param>
        /// <returns>The value produced by decode unsigned mantissa linear 11.</returns>
        public static double DecodeUnsignedMantissaLinear11(ushort value)
        {
            // Some vendor commands reuse LINEAR11's signed exponent but define the mantissa as unsigned.
            int exponent = value >> 11;

            if ((exponent & 0x10) != 0)
            {
                exponent -= 0x20;
            }

            int mantissa = value & 0x07FF;

            return mantissa * Math.Pow(2.0, exponent);
        }

        #endregion
    }
}
