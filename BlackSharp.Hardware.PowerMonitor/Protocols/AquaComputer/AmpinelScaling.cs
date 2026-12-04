// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Converters;
using BlackSharp.Core.Converters.Enums;
using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Abstractions.Units;
using BlackSharp.Hardware.Localization;
using BlackSharp.Hardware.PowerMonitor.Protocols.AquaComputer.Enums;

namespace BlackSharp.Hardware.PowerMonitor.Protocols.AquaComputer
{
    /// <summary>
    /// Provides the AMPINEL scaling implementation used by the hardware monitoring system.
    /// </summary>
    internal static class AmpinelScaling
    {
        #region Fields

        /// <summary>
        /// Defines the fixed sensor not available value used by this component.
        /// </summary>
        public const short  SensorNotAvailable         = short.MaxValue;

        /// <summary>
        /// Defines the expected size of current ampere per count.
        /// </summary>
        public const double CurrentAmperePerCount      = 0.001;

        /// <summary>
        /// Defines the expected size of voltage volt per count.
        /// </summary>
        public const double VoltageVoltPerCount        = 0.001;

        /// <summary>
        /// Defines the expected size of power watt per count.
        /// </summary>
        public const double PowerWattPerCount          = 0.1;

        /// <summary>
        /// Defines the expected size of temperature celsius per count.
        /// </summary>
        public const double TemperatureCelsiusPerCount = 0.01;

        /// <summary>
        /// Defines the expected size of resistance milli ohm per count.
        /// </summary>
        public const double ResistanceMilliOhmPerCount = 1.0;

        /// <summary>
        /// Stores the byte count in one bit.
        /// </summary>
        private static readonly double s_bytesPerBit      = (double)DataUnitConverter.ToByte(1m, DataUnit.Bit);

        /// <summary>
        /// Stores the byte count in one kilobit.
        /// </summary>
        private static readonly double s_bytesPerKilobit  = (double)DataUnitConverter.ToByte(1m, DataUnit.KiloBit);

        /// <summary>
        /// Stores the byte count in one megabit.
        /// </summary>
        private static readonly double s_bytesPerMegabit  = (double)DataUnitConverter.ToByte(1m, DataUnit.MegaBit);

        /// <summary>
        /// Stores the byte count in one gigabit.
        /// </summary>
        private static readonly double s_bytesPerGigabit  = (double)DataUnitConverter.ToByte(1m, DataUnit.GigaBit);

        /// <summary>
        /// Stores the byte count in one megabyte.
        /// </summary>
        private static readonly double s_bytesPerMegabyte = (double)DataUnitConverter.ToByte(1m, DataUnit.MegaByte);

        /// <summary>
        /// Stores the byte count in one gigabyte.
        /// </summary>
        private static readonly double s_bytesPerGigabyte = (double)DataUnitConverter.ToByte(1m, DataUnit.GigaByte);

        /// <summary>
        /// Stores the byte count in one terabyte.
        /// </summary>
        private static readonly double s_bytesPerTerabyte = (double)DataUnitConverter.ToByte(1m, DataUnit.TeraByte);

        #endregion

        #region Public

        /// <summary>
        /// Processes decode current for the AMPINEL scaling component.
        /// </summary>
        /// <param name="raw">The raw used by the operation.</param>
        /// <returns>The value produced by decode current.</returns>
        public static double? DecodeCurrent(short raw)
        {
            return Decode(raw, CurrentAmperePerCount);
        }

        /// <summary>
        /// Processes decode voltage for the AMPINEL scaling component.
        /// </summary>
        /// <param name="raw">The raw used by the operation.</param>
        /// <returns>The value produced by decode voltage.</returns>
        public static double? DecodeVoltage(short raw)
        {
            return Decode(raw, VoltageVoltPerCount);
        }

        /// <summary>
        /// Processes decode power for the AMPINEL scaling component.
        /// </summary>
        /// <param name="raw">The raw used by the operation.</param>
        /// <returns>The value produced by decode power.</returns>
        public static double? DecodePower(short raw)
        {
            return Decode(raw, PowerWattPerCount);
        }

        /// <summary>
        /// Processes decode temperature for the AMPINEL scaling component.
        /// </summary>
        /// <param name="raw">The raw used by the operation.</param>
        /// <returns>The value produced by decode temperature.</returns>
        public static double? DecodeTemperature(short raw)
        {
            return Decode(raw, TemperatureCelsiusPerCount);
        }

        /// <summary>
        /// Processes decode resistance for the AMPINEL scaling component.
        /// </summary>
        /// <param name="raw">The raw used by the operation.</param>
        /// <returns>The value produced by decode resistance.</returns>
        public static double? DecodeResistance(short raw)
        {
            return Decode(raw, ResistanceMilliOhmPerCount);
        }

        /// <summary>
        /// Processes decode sensor for the AMPINEL scaling component.
        /// </summary>
        /// <param name="raw">The raw used by the operation.</param>
        /// <param name="unitCode">The unit code used by the operation.</param>
        /// <param name="sensorType">When this method returns, contains the sensor type result.</param>
        /// <param name="unit">When this method returns, contains the unit result.</param>
        /// <returns>The value produced by decode sensor.</returns>
        public static double? DecodeSensor(short raw, byte unitCode, out SensorType sensorType, out string unit)
        {
            GetSensorMetadata((AmpinelUnitCode)unitCode, out var scale, out sensorType, out unit);

            return Decode(raw, scale);
        }

        #endregion

        #region Private

        /// <summary>
        /// Processes decode for the AMPINEL scaling component.
        /// </summary>
        /// <param name="raw">The raw used by the operation.</param>
        /// <param name="scale">The scale used by the operation.</param>
        /// <returns>The value produced by decode.</returns>
        private static double? Decode(short raw, double scale)
        {
            return raw == SensorNotAvailable ? (double?)null : raw * scale;
        }

        /// <summary>
        /// Retrieves sensor metadata.
        /// </summary>
        /// <param name="unitCode">The unit code used by the operation.</param>
        /// <param name="scale">When this method returns, contains the scale result.</param>
        /// <param name="sensorType">When this method returns, contains the sensor type result.</param>
        /// <param name="unit">When this method returns, contains the unit result.</param>
        private static void GetSensorMetadata(AmpinelUnitCode unitCode, out double scale, out SensorType sensorType, out string unit)
        {
            scale      = 1.0;
            sensorType = SensorType.Unknown;
            unit       = HardwareUnits.None;

            // AMPINEL stores both the engineering unit and its fixed-point divisor in this protocol code.
            switch (unitCode)
            {
                case AmpinelUnitCode.UnitlessTenths:
                {
                    scale = 0.1;
                } break;
                case AmpinelUnitCode.UnitlessHundredths:
                {
                    scale = 0.01;
                } break;
                case AmpinelUnitCode.RevolutionsPerMinute:
                {
                    sensorType = SensorType.Fan;
                    unit       = HardwareUnits.RevolutionsPerMinute;
                } break;
                case AmpinelUnitCode.PercentHundredths:
                {
                    scale      = 0.01;
                    sensorType = SensorType.Load;
                    unit       = HardwareUnits.Percent;
                } break;
                case AmpinelUnitCode.FramesPerSecond:
                {
                    unit = HardwareUnits.FramesPerSecond;
                } break;
                case AmpinelUnitCode.Milliamperes:
                {
                    sensorType = SensorType.Current;
                    unit       = HardwareUnits.Milliamperes;
                } break;
                case AmpinelUnitCode.AmperesHundredths:
                {
                    scale      = 0.01;
                    sensorType = SensorType.Current;
                    unit       = HardwareUnits.Amperes;
                } break;
                case AmpinelUnitCode.Millivolts:
                {
                    sensorType = SensorType.Voltage;
                    unit       = HardwareUnits.Millivolts;
                } break;
                case AmpinelUnitCode.VoltsHundredths:
                {
                    scale      = 0.01;
                    sensorType = SensorType.Voltage;
                    unit       = HardwareUnits.Volts;
                } break;
                case AmpinelUnitCode.CelsiusHundredths:
                {
                    scale      = 0.01;
                    sensorType = SensorType.Temperature;
                    unit       = HardwareUnits.Celsius;
                } break;
                case AmpinelUnitCode.FahrenheitHundredths:
                {
                    scale      = 0.01;
                    sensorType = SensorType.Temperature;
                    unit       = HardwareUnits.Fahrenheit;
                } break;
                case AmpinelUnitCode.LitersPerHourTenths:
                {
                    scale      = 0.1;
                    sensorType = SensorType.Flow;
                    unit       = HardwareUnits.LitersPerHour;
                } break;
                case AmpinelUnitCode.LitersPerMinuteHundredths:
                {
                    scale      = 0.01;
                    sensorType = SensorType.Flow;
                    unit       = HardwareUnits.LitersPerMinute;
                } break;
                case AmpinelUnitCode.GallonsPerHourTenths:
                {
                    scale      = 0.1;
                    sensorType = SensorType.Flow;
                    unit       = HardwareUnits.GallonsPerHour;
                } break;
                case AmpinelUnitCode.GallonsPerMinuteHundredths:
                {
                    scale      = 0.01;
                    sensorType = SensorType.Flow;
                    unit       = HardwareUnits.GallonsPerMinute;
                } break;
                case AmpinelUnitCode.Hertz:
                case AmpinelUnitCode.KilohertzThousandths:
                case AmpinelUnitCode.MegahertzMillionths:
                case AmpinelUnitCode.GigahertzBillionths:
                {
                    sensorType = SensorType.Clock;
                    unit       = HardwareUnits.Hertz;
                } break;
                case AmpinelUnitCode.Milliwatts:
                {
                    sensorType = SensorType.Power;
                    unit       = HardwareUnits.Milliwatts;
                } break;
                case AmpinelUnitCode.WattsTenths:
                {
                    scale      = 0.1;
                    sensorType = SensorType.Power;
                    unit       = HardwareUnits.Watts;
                } break;
                case AmpinelUnitCode.KilowattsTenThousandths:
                {
                    scale      = 0.0001;
                    sensorType = SensorType.Power;
                    unit       = HardwareUnits.Kilowatts;
                } break;
                case AmpinelUnitCode.Milliseconds:
                {
                    sensorType = SensorType.Time;
                    unit       = HardwareUnits.Milliseconds;
                } break;
                case AmpinelUnitCode.SecondsHundredths:
                {
                    scale      = 0.01;
                    sensorType = SensorType.Time;
                    unit       = HardwareUnits.Seconds;
                } break;
                case AmpinelUnitCode.MinutesHundredths:
                {
                    scale      = 0.01;
                    sensorType = SensorType.Time;
                    unit       = HardwareUnits.Minutes;
                } break;
                case AmpinelUnitCode.HoursHundredths:
                {
                    scale      = 0.01;
                    sensorType = SensorType.Time;
                    unit       = HardwareUnits.Hours;
                } break;
                case AmpinelUnitCode.DaysHundredths:
                {
                    scale      = 0.01;
                    sensorType = SensorType.Time;
                    unit       = HardwareUnits.Days;
                } break;
                case AmpinelUnitCode.Bits:
                {
                    scale      = s_bytesPerBit;
                    sensorType = SensorType.Data;
                    unit       = HardwareUnits.Bytes;
                } break;
                case AmpinelUnitCode.Kilobits:
                {
                    scale      = s_bytesPerKilobit;
                    sensorType = SensorType.Data;
                    unit       = HardwareUnits.Bytes;
                } break;
                case AmpinelUnitCode.Megabits:
                {
                    scale      = s_bytesPerMegabit;
                    sensorType = SensorType.Data;
                    unit       = HardwareUnits.Bytes;
                } break;
                case AmpinelUnitCode.Gigabits:
                {
                    scale      = s_bytesPerGigabit;
                    sensorType = SensorType.Data;
                    unit       = HardwareUnits.Bytes;
                } break;
                case AmpinelUnitCode.Millibars:
                {
                    sensorType = SensorType.Pressure;
                    unit       = HardwareUnits.Millibars;
                } break;
                case AmpinelUnitCode.BarsThousandths:
                {
                    scale      = 0.001;
                    sensorType = SensorType.Pressure;
                    unit       = HardwareUnits.Bars;
                } break;
                case AmpinelUnitCode.RatioHundredths:
                {
                    scale      = 0.01;
                    sensorType = SensorType.Level;
                    unit       = HardwareTextTranslation.GetText(HardwareTextKey.RatioUnit);
                } break;
                case AmpinelUnitCode.Megabytes:
                {
                    scale      = s_bytesPerMegabyte;
                    sensorType = SensorType.Capacity;
                    unit       = HardwareUnits.Bytes;
                } break;
                case AmpinelUnitCode.Gigabytes:
                {
                    scale      = s_bytesPerGigabyte;
                    sensorType = SensorType.Capacity;
                    unit       = HardwareUnits.Bytes;
                } break;
                case AmpinelUnitCode.Terabytes:
                {
                    scale      = s_bytesPerTerabyte;
                    sensorType = SensorType.Capacity;
                    unit       = HardwareUnits.Bytes;
                } break;
                case AmpinelUnitCode.Level:
                {
                    sensorType = SensorType.Level;
                    unit       = HardwareUnits.None;
                } break;
                case AmpinelUnitCode.Grams:
                {
                    sensorType = SensorType.Other;
                    unit       = HardwareUnits.Grams;
                } break;
                case AmpinelUnitCode.KilogramsThousandths:
                {
                    scale      = 0.001;
                    sensorType = SensorType.Other;
                    unit       = HardwareUnits.Kilograms;
                } break;
                case AmpinelUnitCode.MetricTonsMillionths:
                {
                    scale      = 0.000001;
                    sensorType = SensorType.Other;
                    unit       = HardwareUnits.MetricTons;
                } break;
                case AmpinelUnitCode.DegreesHundredths:
                {
                    scale      = 0.01;
                    sensorType = SensorType.Level;
                    unit       = HardwareUnits.Degrees;
                } break;
                case AmpinelUnitCode.RelativeHumidityHundredths:
                {
                    scale      = 0.01;
                    sensorType = SensorType.Humidity;
                    unit       = HardwareUnits.PercentRelativeHumidity;
                } break;
                case AmpinelUnitCode.LitersHundredths:
                {
                    scale      = 0.01;
                    sensorType = SensorType.Capacity;
                    unit       = HardwareUnits.Liters;
                } break;
                case AmpinelUnitCode.MicrosiemensPerCentimeter:
                {
                    sensorType = SensorType.Other;
                    unit       = HardwareUnits.MicrosiemensPerCentimeter;
                } break;
                case AmpinelUnitCode.MillibarMinutes:
                {
                    sensorType = SensorType.Other;
                    unit       = HardwareUnits.MillibarMinutes;
                } break;
                case AmpinelUnitCode.MillilitersPerHourHundredths:
                {
                    scale      = 0.01;
                    sensorType = SensorType.Flow;
                    unit       = HardwareUnits.MillilitersPerHour;
                } break;
                default:
                {
                    if (unitCode != AmpinelUnitCode.Unknown)
                    {
                        unit = "unit-" + (byte)unitCode;
                    }
                } break;
            }
        }

        #endregion
    }
}
