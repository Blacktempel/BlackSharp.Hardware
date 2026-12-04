// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.PowerMonitor.Protocols.AquaComputer.Enums
{
    /// <summary>
    /// Defines the engineering-unit and fixed-point scaling codes used by AMPINEL sensor records.
    /// </summary>
    internal enum AmpinelUnitCode : byte
    {
        /// <summary>
        /// Indicates that the sensor unit and scaling are unknown.
        /// </summary>
        Unknown                       = 0,

        /// <summary>
        /// Interprets the raw value as a unitless quantity in tenths.
        /// </summary>
        UnitlessTenths                = 1,

        /// <summary>
        /// Interprets the raw value as a unitless quantity in hundredths.
        /// </summary>
        UnitlessHundredths            = 2,

        /// <summary>
        /// Interprets the raw value as revolutions per minute.
        /// </summary>
        RevolutionsPerMinute          = 3,

        /// <summary>
        /// Interprets the raw value as a percentage in hundredths.
        /// </summary>
        PercentHundredths             = 4,

        /// <summary>
        /// Interprets the raw value as frames per second.
        /// </summary>
        FramesPerSecond               = 5,

        /// <summary>
        /// Interprets the raw value as milliamperes.
        /// </summary>
        Milliamperes                  = 6,

        /// <summary>
        /// Interprets the raw value as amperes in hundredths.
        /// </summary>
        AmperesHundredths             = 7,

        /// <summary>
        /// Interprets the raw value as millivolts.
        /// </summary>
        Millivolts                    = 8,

        /// <summary>
        /// Interprets the raw value as volts in hundredths.
        /// </summary>
        VoltsHundredths               = 9,

        /// <summary>
        /// Interprets the raw value as degrees Celsius in hundredths.
        /// </summary>
        CelsiusHundredths             = 10,

        /// <summary>
        /// Interprets the raw value as degrees Fahrenheit in hundredths.
        /// </summary>
        FahrenheitHundredths          = 11,

        /// <summary>
        /// Interprets the raw value as liters per hour in tenths.
        /// </summary>
        LitersPerHourTenths           = 12,

        /// <summary>
        /// Interprets the raw value as liters per minute in hundredths.
        /// </summary>
        LitersPerMinuteHundredths     = 13,

        /// <summary>
        /// Interprets the raw value as gallons per hour in tenths.
        /// </summary>
        GallonsPerHourTenths          = 14,

        /// <summary>
        /// Interprets the raw value as gallons per minute in hundredths.
        /// </summary>
        GallonsPerMinuteHundredths    = 15,

        /// <summary>
        /// Interprets the raw value as hertz.
        /// </summary>
        Hertz                         = 16,

        /// <summary>
        /// Interprets the raw value as kilohertz in thousandths.
        /// </summary>
        KilohertzThousandths          = 17,

        /// <summary>
        /// Interprets the raw value as megahertz in millionths.
        /// </summary>
        MegahertzMillionths           = 18,

        /// <summary>
        /// Interprets the raw value as gigahertz in billionths.
        /// </summary>
        GigahertzBillionths           = 19,

        /// <summary>
        /// Interprets the raw value as milliwatts.
        /// </summary>
        Milliwatts                    = 20,

        /// <summary>
        /// Interprets the raw value as watts in tenths.
        /// </summary>
        WattsTenths                   = 21,

        /// <summary>
        /// Interprets the raw value as kilowatts in ten-thousandths.
        /// </summary>
        KilowattsTenThousandths       = 22,

        /// <summary>
        /// Interprets the raw value as milliseconds.
        /// </summary>
        Milliseconds                  = 23,

        /// <summary>
        /// Interprets the raw value as seconds in hundredths.
        /// </summary>
        SecondsHundredths             = 24,

        /// <summary>
        /// Interprets the raw value as minutes in hundredths.
        /// </summary>
        MinutesHundredths             = 25,

        /// <summary>
        /// Interprets the raw value as hours in hundredths.
        /// </summary>
        HoursHundredths               = 26,

        /// <summary>
        /// Interprets the raw value as days in hundredths.
        /// </summary>
        DaysHundredths                = 27,

        /// <summary>
        /// Interprets the raw value as bits.
        /// </summary>
        Bits                          = 28,

        /// <summary>
        /// Interprets the raw value as kilobits.
        /// </summary>
        Kilobits                      = 29,

        /// <summary>
        /// Interprets the raw value as megabits.
        /// </summary>
        Megabits                      = 30,

        /// <summary>
        /// Interprets the raw value as gigabits.
        /// </summary>
        Gigabits                      = 31,

        /// <summary>
        /// Interprets the raw value as millibars.
        /// </summary>
        Millibars                     = 32,

        /// <summary>
        /// Interprets the raw value as bars in thousandths.
        /// </summary>
        BarsThousandths               = 33,

        /// <summary>
        /// Interprets the raw value as a ratio in hundredths.
        /// </summary>
        RatioHundredths               = 34,

        /// <summary>
        /// Interprets the raw value as megabytes.
        /// </summary>
        Megabytes                     = 35,

        /// <summary>
        /// Interprets the raw value as gigabytes.
        /// </summary>
        Gigabytes                     = 36,

        /// <summary>
        /// Interprets the raw value as terabytes.
        /// </summary>
        Terabytes                     = 37,

        /// <summary>
        /// Interprets the raw value as a unitless level.
        /// </summary>
        Level                         = 38,

        /// <summary>
        /// Interprets the raw value as grams.
        /// </summary>
        Grams                         = 39,

        /// <summary>
        /// Interprets the raw value as kilograms in thousandths.
        /// </summary>
        KilogramsThousandths          = 40,

        /// <summary>
        /// Interprets the raw value as metric tons in millionths.
        /// </summary>
        MetricTonsMillionths          = 41,

        /// <summary>
        /// Interprets the raw value as angular degrees in hundredths.
        /// </summary>
        DegreesHundredths             = 42,

        /// <summary>
        /// Interprets the raw value as relative humidity in hundredths of a percent.
        /// </summary>
        RelativeHumidityHundredths    = 43,

        /// <summary>
        /// Interprets the raw value as liters in hundredths.
        /// </summary>
        LitersHundredths              = 44,

        /// <summary>
        /// Interprets the raw value as microsiemens per centimeter.
        /// </summary>
        MicrosiemensPerCentimeter     = 45,

        /// <summary>
        /// Interprets the raw value as millibar-minutes.
        /// </summary>
        MillibarMinutes               = 46,

        /// <summary>
        /// Interprets the raw value as milliliters per hour in hundredths.
        /// </summary>
        MillilitersPerHourHundredths  = 47,
    }
}
