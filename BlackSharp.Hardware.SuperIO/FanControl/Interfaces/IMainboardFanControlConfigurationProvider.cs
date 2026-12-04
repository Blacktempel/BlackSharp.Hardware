// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SuperIO.FanControl.Models;

namespace BlackSharp.Hardware.SuperIO.FanControl.Interfaces
{
    /// <summary>
    /// Defines the contract for mainboard fan control configuration operations.
    /// </summary>
    /// <typeparam name="TAccess">The access type.</typeparam>
    /// <typeparam name="TChip">The chip type.</typeparam>
    public interface IMainboardFanControlConfigurationProvider<TAccess, TChip>
    {
        #region Public

        /// <summary>
        /// Attempts to set fan control configuration.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <param name="channelID">The channel identifier.</param>
        /// <param name="configuration">The configuration used by the operation.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        bool TrySetFanControlConfiguration(TAccess access, TChip chip, string channelID, MainboardFanControlConfiguration configuration);

        #endregion
    }
}
