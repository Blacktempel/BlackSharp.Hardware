// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SuperIO.FanControl.Models;

namespace BlackSharp.Hardware.SuperIO.FanControl.Interfaces
{
    /// <summary>
    /// Defines the contract for mainboard fan control mode operations.
    /// </summary>
    /// <typeparam name="TAccess">The access type.</typeparam>
    /// <typeparam name="TChip">The chip type.</typeparam>
    public interface IMainboardFanControlModeProvider<TAccess, TChip>
    {
        #region Public

        /// <summary>
        /// Attempts to set fan control mode.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <param name="channelID">The channel identifier.</param>
        /// <param name="mode">The mode used by the operation.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        bool TrySetFanControlMode(TAccess access, TChip chip, string channelID, MainboardFanControlMode mode);

        #endregion
    }
}
