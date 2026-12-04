// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.Abstractions.Units
{
    /// <summary>
    /// Provides the hardware units implementation used by the hardware monitoring system.
    /// </summary>
    public static class HardwareUnits
    {
        #region Fields

        /// <summary>
        /// Defines the fixed amperes value used by this component.
        /// </summary>
        public const string Amperes                   = "A";

        /// <summary>
        /// Defines the fixed bars value used by this component.
        /// </summary>
        public const string Bars                      = "bar";

        /// <summary>
        /// Defines the fixed bits value used by this component.
        /// </summary>
        public const string Bits                      = "bit";

        /// <summary>
        /// Defines the fixed boolean value used by this component.
        /// </summary>
        public const string Boolean                   = "Yes/No";

        /// <summary>
        /// Defines the fixed bytes value used by this component.
        /// </summary>
        public const string Bytes                     = "B";

        /// <summary>
        /// Defines the fixed bytes per second value used by this component.
        /// </summary>
        public const string BytesPerSecond            = "B/s";

        /// <summary>
        /// Defines the fixed celsius value used by this component.
        /// </summary>
        public const string Celsius                   = "°C";

        /// <summary>
        /// Defines the fixed days value used by this component.
        /// </summary>
        public const string Days                      = "d";

        /// <summary>
        /// Defines the fixed decibels A weighted value used by this component.
        /// </summary>
        public const string DecibelsAWeighted         = "dBA";

        /// <summary>
        /// Defines the fixed degrees value used by this component.
        /// </summary>
        public const string Degrees                   = "°";

        /// <summary>
        /// Counts hardware events per second.
        /// </summary>
        public const string EventsPerSecond           = "events/s";

        /// <summary>
        /// Defines the fixed fahrenheit value used by this component.
        /// </summary>
        public const string Fahrenheit                = "°F";

        /// <summary>
        /// Defines the fixed frames per second value used by this component.
        /// </summary>
        public const string FramesPerSecond           = "FPS";

        /// <summary>
        /// Defines the fixed gallons per hour value used by this component.
        /// </summary>
        public const string GallonsPerHour            = "gal/h";

        /// <summary>
        /// Defines the fixed gallons per minute value used by this component.
        /// </summary>
        public const string GallonsPerMinute          = "gal/min";

        /// <summary>
        /// Defines the fixed gigabits value used by this component.
        /// </summary>
        public const string Gigabits                  = "Gbit";

        /// <summary>
        /// Defines the fixed gigabits per second value used by this component.
        /// </summary>
        public const string GigabitsPerSecond         = "Gbit/s";

        /// <summary>
        /// Defines the fixed gigabytes value used by this component.
        /// </summary>
        public const string Gigabytes                 = "GB";

        /// <summary>
        /// Defines the fixed gigahertz value used by this component.
        /// </summary>
        public const string Gigahertz                 = "GHz";

        /// <summary>
        /// Defines the fixed grams value used by this component.
        /// </summary>
        public const string Grams                     = "g";

        /// <summary>
        /// Defines the fixed hertz value used by this component.
        /// </summary>
        public const string Hertz                     = "Hz";

        /// <summary>
        /// Defines the fixed hours value used by this component.
        /// </summary>
        public const string Hours                     = "h";

        /// <summary>
        /// Defines the fixed inches value used by this component.
        /// </summary>
        public const string Inches                    = "in";

        /// <summary>
        /// Defines the fixed joules value used by this component.
        /// </summary>
        public const string Joules                    = "J";

        /// <summary>
        /// Defines the fixed kilobits value used by this component.
        /// </summary>
        public const string Kilobits                  = "kbit";

        /// <summary>
        /// Defines the fixed kilobits per second value used by this component.
        /// </summary>
        public const string KilobitsPerSecond         = "kbit/s";

        /// <summary>
        /// Defines the fixed kilobytes value used by this component.
        /// </summary>
        public const string Kilobytes                 = "kB";

        /// <summary>
        /// Defines the fixed kilograms value used by this component.
        /// </summary>
        public const string Kilograms                 = "kg";

        /// <summary>
        /// Defines the fixed kilohertz value used by this component.
        /// </summary>
        public const string Kilohertz                 = "kHz";

        /// <summary>
        /// Defines the fixed kilowatts value used by this component.
        /// </summary>
        public const string Kilowatts                 = "kW";

        /// <summary>
        /// Defines the fixed lanes value used by this component.
        /// </summary>
        public const string Lanes                     = "lanes";

        /// <summary>
        /// Defines the fixed liters value used by this component.
        /// </summary>
        public const string Liters                    = "L";

        /// <summary>
        /// Defines the fixed liters per hour value used by this component.
        /// </summary>
        public const string LitersPerHour             = "L/h";

        /// <summary>
        /// Defines the fixed liters per minute value used by this component.
        /// </summary>
        public const string LitersPerMinute           = "L/min";

        /// <summary>
        /// Defines the fixed megabits value used by this component.
        /// </summary>
        public const string Megabits                  = "Mbit";

        /// <summary>
        /// Defines the fixed megabits per second value used by this component.
        /// </summary>
        public const string MegabitsPerSecond         = "Mbit/s";

        /// <summary>
        /// Defines the fixed megabytes value used by this component.
        /// </summary>
        public const string Megabytes                 = "MB";

        /// <summary>
        /// Defines the fixed megabytes per second value used by this component.
        /// </summary>
        public const string MegabytesPerSecond        = "MB/s";

        /// <summary>
        /// Defines the fixed megahertz value used by this component.
        /// </summary>
        public const string Megahertz                 = "MHz";

        /// <summary>
        /// Defines the fixed metric tons value used by this component.
        /// </summary>
        public const string MetricTons                = "t";

        /// <summary>
        /// Defines the fixed microsiemens per centimeter value used by this component.
        /// </summary>
        public const string MicrosiemensPerCentimeter = "µS/cm";

        /// <summary>
        /// Defines the fixed milliamperes value used by this component.
        /// </summary>
        public const string Milliamperes              = "mA";

        /// <summary>
        /// Defines the fixed millibar minutes value used by this component.
        /// </summary>
        public const string MillibarMinutes           = "mbar·min";

        /// <summary>
        /// Defines the fixed millibars value used by this component.
        /// </summary>
        public const string Millibars                 = "mbar";

        /// <summary>
        /// Defines the fixed millibars per minute value used by this component.
        /// </summary>
        public const string MillibarsPerMinute        = "mbar/min";

        /// <summary>
        /// Defines the fixed milliliters value used by this component.
        /// </summary>
        public const string Milliliters               = "ml";

        /// <summary>
        /// Defines the fixed milliliters per hour value used by this component.
        /// </summary>
        public const string MillilitersPerHour        = "ml/h";

        /// <summary>
        /// Defines the fixed millimeters value used by this component.
        /// </summary>
        public const string Millimeters               = "mm";

        /// <summary>
        /// Defines the fixed milliohms value used by this component.
        /// </summary>
        public const string Milliohms                 = "mΩ";

        /// <summary>
        /// Defines the fixed milliseconds value used by this component.
        /// </summary>
        public const string Milliseconds              = "ms";

        /// <summary>
        /// Defines the fixed millivolts value used by this component.
        /// </summary>
        public const string Millivolts                = "mV";

        /// <summary>
        /// Defines the fixed milliwatt hours value used by this component.
        /// </summary>
        public const string MilliwattHours            = "mWh";

        /// <summary>
        /// Defines the fixed milliwatts value used by this component.
        /// </summary>
        public const string Milliwatts                = "mW";

        /// <summary>
        /// Defines the fixed minutes value used by this component.
        /// </summary>
        public const string Minutes                   = "min";

        /// <summary>
        /// Defines the fixed nanoseconds value used by this component.
        /// </summary>
        public const string Nanoseconds               = "ns";

        /// <summary>
        /// Defines the fixed none value used by this component.
        /// </summary>
        public const string None                      = "";

        /// <summary>
        /// Defines the fixed packets value used by this component.
        /// </summary>
        public const string Packets                   = "packets";

        /// <summary>
        /// Defines the fixed percent value used by this component.
        /// </summary>
        public const string Percent                   = "%";

        /// <summary>
        /// Defines the fixed percent relative humidity value used by this component.
        /// </summary>
        public const string PercentRelativeHumidity   = "%RH";

        /// <summary>
        /// Defines the fixed ratio value used by this component.
        /// </summary>
        public const string Ratio                     = "x";

        /// <summary>
        /// Defines the fixed ratio text value used by this component.
        /// </summary>
        public const string RatioText                 = "ratio";

        /// <summary>
        /// Defines the fixed revolutions per minute value used by this component.
        /// </summary>
        public const string RevolutionsPerMinute      = "RPM";

        /// <summary>
        /// Defines the fixed seconds value used by this component.
        /// </summary>
        public const string Seconds                   = "s";

        /// <summary>
        /// Defines the fixed terabytes value used by this component.
        /// </summary>
        public const string Terabytes                 = "TB";

        /// <summary>
        /// Defines the fixed volts value used by this component.
        /// </summary>
        public const string Volts                     = "V";

        /// <summary>
        /// Defines the fixed watt hours value used by this component.
        /// </summary>
        public const string WattHours                 = "Wh";

        /// <summary>
        /// Defines the fixed watts value used by this component.
        /// </summary>
        public const string Watts                     = "W";

        #endregion
    }
}
