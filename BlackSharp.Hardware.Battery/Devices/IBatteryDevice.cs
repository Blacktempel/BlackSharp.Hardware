// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Battery.Interop.Structures;
using BlackSharp.Hardware.Battery.Models;

namespace BlackSharp.Hardware.Battery.Devices
{
    /// <summary>
    /// Defines the contract for battery device operations.
    /// </summary>
    internal interface IBatteryDevice : IDisposable
    {
        #region Properties

        /// <summary>
        /// Gets the battery tag.
        /// </summary>
        uint BatteryTag { get; }

        /// <summary>
        /// Gets the percentage from the most recent status read, or <see langword="null"/> when unavailable.
        /// </summary>
        /// <remarks>
        /// Values range from 0 to 100. <see cref="IsChargeLevelEstimated"/> distinguishes voltage calibration from a reported percentage.
        /// </remarks>
        double? ChargeLevel { get; }

        /// <summary>
        /// Gets the chemistry.
        /// </summary>
        BatteryChemistry Chemistry { get; }

        /// <summary>
        /// Gets the chemistry code.
        /// </summary>
        string ChemistryCode { get; }

        /// <summary>
        /// Gets the device path.
        /// </summary>
        string DevicePath { get; }

        /// <summary>
        /// Gets the information.
        /// </summary>
        BatteryInformation Information { get; }

        /// <summary>
        /// Gets whether the latest charge level is a voltage-based estimate.
        /// </summary>
        bool IsChargeLevelEstimated { get; }

        /// <summary>
        /// Gets a value indicating whether the attached condition is present.
        /// </summary>
        bool IsAttached { get; }

        /// <summary>
        /// Gets the manufacturer.
        /// </summary>
        string Manufacturer { get; }

        /// <summary>
        /// Gets the name.
        /// </summary>
        string Name { get; }

        /// <summary>
        /// Gets the serial number.
        /// </summary>
        string SerialNumber { get; }

        /// <summary>
        /// Gets the unique identifier.
        /// </summary>
        string UniqueID { get; }

        #endregion

        #region Public

        /// <summary>
        /// Attempts to read estimated time.
        /// </summary>
        /// <param name="seconds">When this method returns, contains the seconds result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        bool TryReadEstimatedTime(out uint seconds);

        /// <summary>
        /// Attempts to read status.
        /// </summary>
        /// <param name="status">When this method returns, contains the status result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        bool TryReadStatus(out BatteryStatus status);

        /// <summary>
        /// Attempts to read temperature.
        /// </summary>
        /// <param name="tenthsKelvin">When this method returns, contains the tenths kelvin result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        bool TryReadTemperature(out uint tenthsKelvin);

        #endregion
    }
}
