// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.Profiles
{
    /// <summary>
    /// Defines the contract for super I/O board profile selection priority operations.
    /// </summary>
    public interface ISuperIOBoardProfileSelectionPriority
    {
        #region Properties

        /// <summary>
        /// Gets the selection score.
        /// </summary>
        int SelectionScore { get; }

        #endregion
    }
}
