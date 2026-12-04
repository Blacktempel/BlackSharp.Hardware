// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.CPU.Tests.Monitoring
{
    /// <summary>
    /// Provides the CPU value test data implementation used by the hardware monitoring system.
    /// </summary>
    internal static class CPUValueTestData
    {
        #region Public

        /// <summary>
        /// Encodes an AMD Family 15h TDP running-average test value.
        /// </summary>
        /// <param name="tdpToWattRaw">The TDP to watt raw used by the operation.</param>
        /// <param name="apmTdpLimit">The apm TDP limit used by the operation.</param>
        /// <returns>The encoded running-average test value.</returns>
        public static uint EncodeAmdFamily15TdpRunningAverage(uint tdpToWattRaw, uint apmTdpLimit)
        {
            return ((tdpToWattRaw >> 6) & 0x3FFu) |
                ((tdpToWattRaw & 0x3Fu) << 10) |
                ((apmTdpLimit & 0x1FFFu) << 16);
        }

        #endregion
    }
}
