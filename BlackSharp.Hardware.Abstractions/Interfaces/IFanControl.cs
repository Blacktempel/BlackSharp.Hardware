// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions.Enums;

namespace BlackSharp.Hardware.Abstractions.Interfaces
{
    /// <summary>
    /// Defines the contract for fan control operations.
    /// </summary>
    public interface IFanControl : IControl
    {
        #region Properties

        /// <summary>
        /// Gets the sensor identifier.
        /// </summary>
        string SensorID { get; }

        /// <summary>
        /// Gets the current duty percent.
        /// </summary>
        double? CurrentDutyPercent { get; }

        /// <summary>
        /// Gets the configured manual target percentage, or <see langword="null"/> when it is unavailable.
        /// </summary>
        double? ManualDutyPercent { get; }

        /// <summary>
        /// Gets the current mode.
        /// </summary>
        FanControlMode CurrentMode { get; }

        /// <summary>
        /// Gets the supported modes associated with this instance.
        /// </summary>
        IReadOnlyList<FanControlMode> SupportedModes { get; }

        /// <summary>
        /// Gets a value indicating whether set manual duty can be performed.
        /// </summary>
        bool CanSetManualDuty { get; }

        /// <summary>
        /// Gets a value indicating whether set automatic mode can be performed.
        /// </summary>
        bool CanSetAutomaticMode { get; }

        /// <summary>
        /// Gets a value indicating whether set curve points can be performed.
        /// </summary>
        bool CanSetCurvePoints { get; }

        /// <summary>
        /// Gets a value indicating whether set configuration can be performed.
        /// </summary>
        bool CanSetConfiguration { get; }

        #endregion
    }
}
