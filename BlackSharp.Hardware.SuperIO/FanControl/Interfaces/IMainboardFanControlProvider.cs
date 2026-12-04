// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SuperIO.FanControl.Models;

namespace BlackSharp.Hardware.SuperIO.FanControl.Interfaces
{
    /// <summary>
    /// Defines the contract for mainboard fan control operations.
    /// </summary>
    /// <typeparam name="TAccess">The access type.</typeparam>
    /// <typeparam name="TChip">The chip type.</typeparam>
    public interface IMainboardFanControlProvider<TAccess, TChip>
    {
        #region Public

        /// <summary>
        /// Retrieves fan controls.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <returns>The requested fan controls entries.</returns>
        IReadOnlyList<MainboardFanControlChannel> GetFanControls(TAccess access, TChip chip);

        /// <summary>
        /// Attempts to set manual fan duty.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <param name="channelID">The channel identifier.</param>
        /// <param name="duty">The duty used by the operation.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        bool TrySetManualFanDuty(TAccess access, TChip chip, string channelID, byte duty);

        /// <summary>
        /// Attempts to set automatic fan control.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <param name="channelID">The channel identifier.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        bool TrySetAutomaticFanControl(TAccess access, TChip chip, string channelID);

        #endregion
    }
}
