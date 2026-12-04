// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions.Enums;

namespace BlackSharp.Hardware.Abstractions.Interfaces
{
    /// <summary>
    /// Defines the contract for scoped fan control controller operations.
    /// </summary>
    /// <remarks>
    /// Implementations capture the original state before the first write and restore changed controls when disposed.
    /// </remarks>
    public interface IFanControlController : IDisposable
    {
        #region Public

        /// <summary>
        /// Attempts to set manual fan duty percent.
        /// </summary>
        /// <param name="control">The control used by the operation.</param>
        /// <param name="dutyPercent">The duty percent used by the operation.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        bool TrySetManualFanDutyPercent(IFanControl control, int dutyPercent);

        /// <summary>
        /// Attempts to set fan control mode.
        /// </summary>
        /// <param name="control">The control used by the operation.</param>
        /// <param name="mode">The mode used by the operation.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        bool TrySetFanControlMode(IFanControl control, FanControlMode mode);

        /// <summary>
        /// Attempts to set automatic fan control.
        /// </summary>
        /// <param name="control">The control used by the operation.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        bool TrySetAutomaticFanControl(IFanControl control);

        #endregion
    }
}
