// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SuperIO.FanControl.Models;

namespace BlackSharp.Hardware.SuperIO.FanControl.Interfaces
{
    /// <summary>
    /// Defines the contract for mainboard fan control profile operations.
    /// </summary>
    /// <typeparam name="TMainboard">The mainboard type.</typeparam>
    /// <typeparam name="TChip">The chip type.</typeparam>
    public interface IMainboardFanControlProfile<TMainboard, TChip>
    {
        #region Public

        /// <summary>
        /// Applies fan controls.
        /// </summary>
        /// <param name="mainboard">The mainboard used by the operation.</param>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <param name="channels">The channels used by the operation.</param>
        /// <returns>The apply fan controls entries.</returns>
        IReadOnlyList<MainboardFanControlChannel> ApplyFanControls(
            TMainboard mainboard,
            TChip chip,
            IReadOnlyList<MainboardFanControlChannel> channels);

        #endregion
    }
}
