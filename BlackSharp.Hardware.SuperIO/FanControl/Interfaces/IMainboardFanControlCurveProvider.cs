// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SuperIO.FanControl.Models;

namespace BlackSharp.Hardware.SuperIO.FanControl.Interfaces
{
    /// <summary>
    /// Defines the contract for mainboard fan control curve operations.
    /// </summary>
    /// <typeparam name="TAccess">The access type.</typeparam>
    /// <typeparam name="TChip">The chip type.</typeparam>
    public interface IMainboardFanControlCurveProvider<TAccess, TChip>
    {
        #region Public

        /// <summary>
        /// Attempts to set fan control curve point.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <param name="channelID">The channel identifier.</param>
        /// <param name="pointIndex">The point index used by the operation.</param>
        /// <param name="temperature">The temperature used by the operation.</param>
        /// <param name="output">The output used by the operation.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        bool TrySetFanControlCurvePoint(TAccess access, TChip chip, string channelID, int pointIndex, byte temperature, byte output);

        /// <summary>
        /// Attempts to set fan control curve.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <param name="channelID">The channel identifier.</param>
        /// <param name="points">The points used by the operation.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        bool TrySetFanControlCurve(TAccess access, TChip chip, string channelID, IReadOnlyList<MainboardFanControlCurvePoint> points);

        #endregion
    }
}
