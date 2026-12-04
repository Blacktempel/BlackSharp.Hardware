// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SuperIO.FanControl.Models;

namespace BlackSharp.Hardware.SuperIO.FanControl.Interfaces
{
    /// <summary>
    /// Defines the contract for mainboard board aware fan control operations.
    /// </summary>
    /// <typeparam name="TAccess">The access type.</typeparam>
    /// <typeparam name="TMainboard">The mainboard type.</typeparam>
    /// <typeparam name="TChip">The chip type.</typeparam>
    public interface IMainboardBoardAwareFanControlProvider<TAccess, TMainboard, TChip> : IMainboardFanControlProvider<TAccess, TChip>
    {
        #region Public

        /// <summary>
        /// Retrieves fan controls.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="mainboard">The mainboard used by the operation.</param>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <returns>The requested fan controls entries.</returns>
        IReadOnlyList<MainboardFanControlChannel> GetFanControls(TAccess access, TMainboard mainboard, TChip chip);

        #endregion
    }
}
