// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Abstractions.Interfaces;
using BlackSharp.Hardware.Cooler.Models;

namespace BlackSharp.Hardware.Cooler.Devices
{
    /// <summary>
    /// Defines the contract for cooler device operations.
    /// </summary>
    internal interface ICoolerDevice : IHardwareDevice
    {
        #region Properties

        /// <summary>
        /// Gets the protocol.
        /// </summary>
        CoolerProtocol Protocol { get; }

        /// <summary>
        /// Gets the fan controls associated with this instance.
        /// </summary>
        IReadOnlyList<CoolerFanControlChannel> FanControls { get; }

        #endregion

        #region Public

        /// <summary>
        /// Attempts to set manual fan duty percent.
        /// </summary>
        /// <param name="control">The control used by the operation.</param>
        /// <param name="dutyPercent">The duty percent used by the operation.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        bool TrySetManualFanDutyPercent(CoolerFanControlChannel control, int dutyPercent);

        /// <summary>
        /// Attempts to set fan control mode.
        /// </summary>
        /// <param name="control">The control used by the operation.</param>
        /// <param name="mode">The mode used by the operation.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        bool TrySetFanControlMode(CoolerFanControlChannel control, FanControlMode mode);

        /// <summary>
        /// Attempts to set automatic fan control.
        /// </summary>
        /// <param name="control">The control used by the operation.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        bool TrySetAutomaticFanControl(CoolerFanControlChannel control);

        #endregion
    }
}
