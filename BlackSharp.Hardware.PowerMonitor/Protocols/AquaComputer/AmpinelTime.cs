// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.PowerMonitor.Protocols.AquaComputer
{
    /// <summary>
    /// Provides the AMPINEL time implementation used by the hardware monitoring system.
    /// </summary>
    internal sealed class AmpinelTime
    {
        #region Properties

        /// <summary>
        /// Gets or sets the second.
        /// </summary>
        public byte Second { get; set; }

        /// <summary>
        /// Gets or sets the minute.
        /// </summary>
        public byte Minute { get; set; }

        /// <summary>
        /// Gets or sets the hour.
        /// </summary>
        public byte Hour { get; set; }

        /// <summary>
        /// Gets or sets the day.
        /// </summary>
        public byte Day { get; set; }

        /// <summary>
        /// Gets or sets the month.
        /// </summary>
        public byte Month { get; set; }

        /// <summary>
        /// Gets or sets the year.
        /// </summary>
        public ushort Year { get; set; }

        /// <summary>
        /// Gets or sets the year day.
        /// </summary>
        public ushort YearDay { get; set; }

        /// <summary>
        /// Gets or sets the week day.
        /// </summary>
        public byte WeekDay { get; set; }

        /// <summary>
        /// Gets a value indicating whether the plausible condition is present.
        /// </summary>
        public bool IsPlausible =>
            Second <= 59
         && Minute <= 59
         && Hour <= 23
         && Day >= 1 && Day <= 31
         && Month >= 1 && Month <= 12
         && Year >= 2020 && Year <= 2100
         && YearDay <= 366
         && WeekDay <= 6;

        #endregion
    }
}
