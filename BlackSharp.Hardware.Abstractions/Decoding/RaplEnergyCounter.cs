// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.Abstractions.Decoding
{
    /// <summary>
    /// Decodes the energy scale in a RAPL unit register.
    /// </summary>
    public static class RaplEnergyCounter
    {
        #region Public

        /// <summary>
        /// Converts the energy exponent into joules represented by one counter unit.
        /// </summary>
        /// <param name="unitRegister">The raw RAPL unit register.</param>
        /// <returns>The energy scale in joules per counter unit.</returns>
        public static double DecodeEnergyUnit(ulong unitRegister)
        {
            var exponent = (int)((unitRegister >> 8) & 0x1F);

            return Math.Pow(0.5, exponent);
        }

        #endregion
    }
}
