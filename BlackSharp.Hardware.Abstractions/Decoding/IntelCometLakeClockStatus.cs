// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.Abstractions.Decoding
{
    /// <summary>
    /// Decodes the memory clock fields of the Intel Comet Lake host bridge.
    /// </summary>
    public static class IntelCometLakeClockStatus
    {
        #region Fields

        /// <summary>
        /// Specifies the clock status register's byte offset within MCHBAR.
        /// </summary>
        public const uint RegisterOffset = 0x5918;

        /// <summary>
        /// Specifies the number of DDR transfers per physical memory clock cycle.
        /// </summary>
        public const double TransfersPerClock = 2.0;

        /// <summary>
        /// Selects the seven bits containing the DDR transfer ratio.
        /// </summary>
        private const uint QclkRatioMask = 0x7F;

        /// <summary>
        /// Selects the reference bit that indicates 100 MHz when set.
        /// </summary>
        private const uint Qclk100MHzReferenceBit = 0x80;

        /// <summary>
        /// Stores the 100 MHz reference frequency in hertz.
        /// </summary>
        private const double Reference100MHz = 100_000_000.0;

        /// <summary>
        /// Stores the 133⅓ MHz reference frequency in hertz.
        /// </summary>
        private const double Reference133MHz = 400_000_000.0 / 3.0;

        #endregion

        #region Public

        /// <summary>
        /// Converts the QCLK transfer ratio to the physical DDR clock ratio and reads its reference frequency.
        /// </summary>
        /// <param name="clockStatus">The 32-bit Comet Lake clock status register.</param>
        /// <param name="memoryClockRatio">Receives the physical clock ratio, or zero for an invalid register value.</param>
        /// <param name="referenceClockHz">Receives the reference frequency in hertz, or zero for an invalid register value.</param>
        /// <returns><see langword="true"/> when the transfer ratio is between 1 and 126.</returns>
        public static bool TryDecodeMemoryClockRatio(uint clockStatus, out double memoryClockRatio, out double referenceClockHz)
        {
            uint transferRatio = clockStatus & QclkRatioMask;

            if (transferRatio == 0 || transferRatio == QclkRatioMask)
            {
                memoryClockRatio = 0;
                referenceClockHz = 0;

                return false;
            }

            memoryClockRatio = transferRatio / TransfersPerClock;
            referenceClockHz = (clockStatus & Qclk100MHzReferenceBit) != 0 ? Reference100MHz : Reference133MHz;

            return true;
        }

        #endregion
    }
}
