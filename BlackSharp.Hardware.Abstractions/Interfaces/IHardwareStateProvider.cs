// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.Abstractions.Interfaces
{
    /// <summary>
    /// Defines the contract for hardware state operations.
    /// </summary>
    public interface IHardwareStateProvider
    {
        #region Properties

        /// <summary>
        /// Gets the state associated with this instance.
        /// </summary>
        IReadOnlyList<IHardwareState> State { get; }

        #endregion
    }
}
