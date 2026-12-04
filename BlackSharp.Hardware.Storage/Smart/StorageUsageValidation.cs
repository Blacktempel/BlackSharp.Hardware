// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.Storage.Smart
{
    /// <summary>
    /// Captures drive-reported operating hours read during a single validation attempt.
    /// </summary>
    public sealed class StorageUsageValidation
    {
        #region Constructor

        /// <summary>
        /// Stores the operating hours obtained from each available log.
        /// </summary>
        /// <param name="standardPowerOnHours">Hours reported by ATA SMART or SCSI Background Scan Results.</param>
        /// <param name="farmPowerOnHours">Hours reported by Seagate FARM.</param>
        /// <param name="deviceStatisticsPowerOnHours">Hours reported by ATA Device Statistics.</param>
        internal StorageUsageValidation(ulong? standardPowerOnHours, ulong? farmPowerOnHours, ulong? deviceStatisticsPowerOnHours)
        {
            StandardPowerOnHours         = standardPowerOnHours;
            FarmPowerOnHours             = farmPowerOnHours;
            DeviceStatisticsPowerOnHours = deviceStatisticsPowerOnHours;
        }

        #endregion

        #region Fields

        /// <summary>
        /// Allows for rounding and reads on opposite sides of an hourly counter update.
        /// </summary>
        private const ulong ComparisonToleranceHours = 1;

        #endregion

        #region Properties

        /// <summary>
        /// Gets the hours reported by ATA SMART or SCSI Background Scan Results, if available.
        /// </summary>
        public ulong? StandardPowerOnHours { get; }

        /// <summary>
        /// Gets the hours reported by Seagate FARM, if available.
        /// </summary>
        public ulong? FarmPowerOnHours { get; }

        /// <summary>
        /// Gets the hours reported by ATA Device Statistics, if available.
        /// </summary>
        public ulong? DeviceStatisticsPowerOnHours { get; }

        /// <summary>
        /// Gets whether a baseline and at least one reference counter were read successfully.
        /// </summary>
        public bool CanCompare => StandardPowerOnHours.HasValue
                               && (FarmPowerOnHours.HasValue || DeviceStatisticsPowerOnHours.HasValue);

        /// <summary>
        /// Gets whether a reference counter exceeds the baseline by more than one hour.
        /// </summary>
        /// <remarks>A discrepancy does not establish its cause or authenticate the drive.</remarks>
        public bool HasDiscrepancy => ExceedsBaseline(FarmPowerOnHours) || ExceedsBaseline(DeviceStatisticsPowerOnHours);

        #endregion

        #region Private

        /// <summary>
        /// Compares a reference count with the baseline when both are present.
        /// </summary>
        /// <param name="reference">The reference operating hours.</param>
        /// <returns>Whether the reference exceeds the baseline beyond the comparison tolerance.</returns>
        private bool ExceedsBaseline(ulong? reference)
        {
            return reference.HasValue && StandardPowerOnHours.HasValue
                && reference.Value > StandardPowerOnHours.Value
                && reference.Value - StandardPowerOnHours.Value > ComparisonToleranceHours;
        }

        #endregion
    }
}
