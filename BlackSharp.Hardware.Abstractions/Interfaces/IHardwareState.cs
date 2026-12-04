// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions.Enums;

namespace BlackSharp.Hardware.Abstractions.Interfaces
{
    /// <summary>
    /// Defines the contract for hardware state operations.
    /// </summary>
    public interface IHardwareState
    {
        #region Properties

        /// <summary>
        /// Gets the stable identifier associated with this instance.
        /// </summary>
        string ID { get; }

        /// <summary>
        /// Gets the name.
        /// </summary>
        string Name { get; }

        /// <summary>
        /// Gets the state kind.
        /// </summary>
        HardwareStateKind StateKind { get; }

        /// <summary>
        /// Gets the value.
        /// </summary>
        string Value { get; }

        /// <summary>
        /// Gets the raw value.
        /// </summary>
        string RawValue { get; }

        /// <summary>
        /// Gets the children associated with this instance.
        /// </summary>
        IReadOnlyList<IHardwareState> Children { get; }

        #endregion
    }
}
