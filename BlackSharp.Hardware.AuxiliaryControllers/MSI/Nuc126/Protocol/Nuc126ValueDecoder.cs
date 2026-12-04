// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.AuxiliaryControllers.MSI.Nuc126.Protocol
{
    /// <summary>
    /// Provides the nuc 126 value decoder implementation used by the hardware monitoring system.
    /// </summary>
    public static class Nuc126ValueDecoder
    {
        #region Fields

        /// <summary>
        /// Defines the fixed maximum valid temperature value used by this component.
        /// </summary>
        private const byte   MaximumValidTemperature = 191;

        /// <summary>
        /// Defines the fixed maximum valid fan divisor value used by this component.
        /// </summary>
        private const int    MaximumValidFanDivisor  = 8183;

        /// <summary>
        /// Defines the fixed minimum valid voltage value used by this component.
        /// </summary>
        private const int    MinimumValidVoltage     = 11;

        /// <summary>
        /// Synchronizes access to state shared by concurrent operations.
        /// </summary>
        private const int    FanClock                = 1350000;

        /// <summary>
        /// Defines the fixed invalid voltage value used by this component.
        /// </summary>
        private const ushort InvalidVoltage          = ushort.MaxValue;

        /// <summary>
        /// Defines the fixed legacy voltage multiplier value used by this component.
        /// </summary>
        private const double LegacyVoltageMultiplier = 0.002;

        /// <summary>
        /// Defines the fixed rtd fraction multiplier value used by this component.
        /// </summary>
        private const double RtdFractionMultiplier   = 0.125;

        /// <summary>
        /// Defines the fixed voltage divisor value used by this component.
        /// </summary>
        private const double VoltageDivisor          = 1000.0;

        /// <summary>
        /// Defines the fixed water flow divisor value used by this component.
        /// </summary>
        private const double WaterFlowDivisor        = 9.8;

        /// <summary>
        /// Defines the fixed water flow multiplier value used by this component.
        /// </summary>
        private const double WaterFlowMultiplier     = 0.25;

        #endregion

        #region Public

        /// <summary>
        /// Processes decode fan speed for the nuc 126 value decoder component.
        /// </summary>
        /// <param name="lowByte">The low byte used by the operation.</param>
        /// <param name="packedHighByte">The packed high byte used by the operation.</param>
        /// <returns>The value produced by decode fan speed.</returns>
        public static double? DecodeFanSpeed(byte lowByte, byte packedHighByte)
        {
            var divisor = lowByte * 32 | packedHighByte >> 3;

            if (divisor == 0 || divisor > MaximumValidFanDivisor)
            {
                return 0.0;
            }

            return (double)(FanClock / divisor);
        }

        /// <summary>
        /// Processes decode legacy voltage for the nuc 126 value decoder component.
        /// </summary>
        /// <param name="lowByte">The low byte used by the operation.</param>
        /// <param name="packedHighByte">The packed high byte used by the operation.</param>
        /// <returns>The value produced by decode legacy voltage.</returns>
        public static double? DecodeLegacyVoltage(byte lowByte, byte packedHighByte)
        {
            var rawValue = lowByte * 4 | packedHighByte >> 6;

            return rawValue == 0 ? null : rawValue * LegacyVoltageMultiplier;
        }

        /// <summary>
        /// Processes decode rtd temperature for the nuc 126 value decoder component.
        /// </summary>
        /// <param name="integerPart">The integer part used by the operation.</param>
        /// <param name="packedFraction">The packed fraction used by the operation.</param>
        /// <returns>The value produced by decode rtd temperature.</returns>
        public static double? DecodeRtdTemperature(byte integerPart, byte packedFraction)
        {
            if (integerPart == 0x80 || unchecked((byte)(integerPart + 0x40)) <= 0x0F)
            {
                return null;
            }

            return integerPart + (packedFraction >> 5) * RtdFractionMultiplier;
        }

        /// <summary>
        /// Processes decode temperature for the nuc 126 value decoder component.
        /// </summary>
        /// <param name="rawValue">The raw value used by the operation.</param>
        /// <returns>The value produced by decode temperature.</returns>
        public static double? DecodeTemperature(byte rawValue)
        {
            return rawValue >= 1 && rawValue <= MaximumValidTemperature
                 ? rawValue
                 : null;
        }

        /// <summary>
        /// Processes decode voltage for the nuc 126 value decoder component.
        /// </summary>
        /// <param name="rawValue">The raw value used by the operation.</param>
        /// <returns>The value produced by decode voltage.</returns>
        public static double? DecodeVoltage(ushort rawValue)
        {
            if (rawValue < MinimumValidVoltage || rawValue == InvalidVoltage)
            {
                return null;
            }

            return rawValue / VoltageDivisor;
        }

        /// <summary>
        /// Processes decode water flow for the nuc 126 value decoder component.
        /// </summary>
        /// <param name="rawValue">The raw value used by the operation.</param>
        /// <returns>The value produced by decode water flow.</returns>
        public static double? DecodeWaterFlow(ushort rawValue)
        {
            return rawValue / WaterFlowDivisor * WaterFlowMultiplier;
        }

        #endregion
    }
}
