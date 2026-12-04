// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.EmbeddedController.Models;

namespace BlackSharp.Hardware.EmbeddedController.Access
{
    /// <summary>
    /// Reads a validated Legion EC and identifies logical callers of fan-table changes.
    /// </summary>
    /// <remarks>
    /// Implementations must reject unsupported firmware and capture the original curve before writing.
    /// A session identifier separates hardware consumers sharing the same transport.
    /// An active caller's changes must be restored before another caller can write.
    /// </remarks>
    public interface ILenovoLegionEcAccess
    {
        #region Public

        /// <summary>
        /// Reads the fan speeds, temperatures and active manual targets.
        /// </summary>
        /// <param name="sessionID">The logical caller, or <see cref="Guid.Empty"/> for discovery only.</param>
        /// <param name="state">Receives decoded measurements, targets and this caller's pending restoration mask.</param>
        /// <returns>Whether a supported controller returned a complete state.</returns>
        bool TryReadState(Guid sessionID, out LenovoLegionEcState state);

        /// <summary>
        /// Sets one fan's speed target relative to its original curve's maximum RPM.
        /// </summary>
        /// <param name="sessionID">The nonempty identifier of the logical writer.</param>
        /// <param name="fanIndex">The fan index, zero for CPU or one for GPU.</param>
        /// <param name="dutyPercent">The target from zero through 100 percent.</param>
        /// <param name="restorationPending">Whether this caller may need to restore the attempted fan write.</param>
        /// <returns>Whether the original curve was captured and the target was applied.</returns>
        /// <remarks>
        /// The original high-temperature curve point remains active.
        /// </remarks>
        bool TrySetDuty(Guid sessionID, byte fanIndex, byte dutyPercent, out bool restorationPending);

        /// <summary>
        /// Restores the original curve for a fan changed by this session.
        /// </summary>
        /// <param name="sessionID">The nonempty identifier of the logical writer.</param>
        /// <param name="fanIndex">The fan index, zero for CPU or one for GPU.</param>
        /// <returns>Whether the original curve was restored or this session had no change to restore.</returns>
        bool TryRestore(Guid sessionID, byte fanIndex);

        /// <summary>
        /// Restores all changes owned by this session and releases its fan-control ownership.
        /// </summary>
        /// <param name="sessionID">The nonempty identifier of the logical writer.</param>
        /// <returns>Whether the session's original state was restored.</returns>
        bool TryRelease(Guid sessionID);

        #endregion
    }
}
