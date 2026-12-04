// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SuperIO.FanControl.Models;

namespace BlackSharp.Hardware.SuperIO.FanControl.Interfaces
{
    /// <summary>
    /// Defines the contract for mainboard reader options aware fan control operations.
    /// </summary>
    /// <typeparam name="TAccess">The access type.</typeparam>
    /// <typeparam name="TMainboard">The mainboard type.</typeparam>
    /// <typeparam name="TChip">The chip type.</typeparam>
    /// <typeparam name="TOptions">The options type.</typeparam>
    public interface IMainboardReaderOptionsAwareFanControlProvider<TAccess, TMainboard, TChip, TOptions>
        : IMainboardBoardAwareFanControlProvider<TAccess, TMainboard, TChip>
    {
        #region Public

        /// <summary>
        /// Retrieves fan controls.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="mainboard">The mainboard used by the operation.</param>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <param name="options">The options that control the operation.</param>
        /// <returns>The requested fan controls entries.</returns>
        IReadOnlyList<MainboardFanControlChannel> GetFanControls(TAccess access, TMainboard mainboard, TChip chip, TOptions options);

        #endregion
    }
}
