// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Abstractions.Interfaces;

namespace BlackSharp.Hardware.Abstractions.Models
{
    /// <summary>
    /// Provides the hardware state implementation used by the hardware monitoring system.
    /// </summary>
    public sealed class HardwareState : IHardwareState
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="HardwareState"/> class.
        /// </summary>
        /// <param name="stateID">The state identifier.</param>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <param name="stateKind">The state kind used by the operation.</param>
        /// <param name="value">The value to use for hardware state.</param>
        /// <param name="rawValue">The raw value used by the operation.</param>
        public HardwareState(string stateID, string name, HardwareStateKind stateKind, string value, string rawValue = "")
            : this(stateID, name, stateKind, value, rawValue, Array.Empty<IHardwareState>())
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="HardwareState"/> class.
        /// </summary>
        /// <param name="stateID">The state identifier.</param>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <param name="children">The children used by the operation.</param>
        /// <param name="value">The value to use for hardware state.</param>
        public HardwareState(string stateID, string name, IReadOnlyList<IHardwareState> children, string value = "")
            : this(stateID, name, HardwareStateKind.List, value, string.Empty, children)
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="HardwareState"/> class.
        /// </summary>
        /// <param name="stateID">The state identifier.</param>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <param name="stateKind">The state kind used by the operation.</param>
        /// <param name="value">The value to use for hardware state.</param>
        /// <param name="rawValue">The raw value used by the operation.</param>
        /// <param name="children">The children used by the operation.</param>
        /// <exception cref="ArgumentException">Thrown when <paramref name="stateID"/> is invalid.</exception>
        HardwareState(
            string stateID,
            string name,
            HardwareStateKind stateKind,
            string value,
            string rawValue,
            IReadOnlyList<IHardwareState> children)
        {
            ID = string.IsNullOrWhiteSpace(stateID)
                ? throw new ArgumentException("The state ID must not be empty.", nameof(stateID))
                : stateID;

            Name      = name ?? string.Empty;
            StateKind = stateKind;
            Value     = value    ?? string.Empty;
            RawValue  = rawValue ?? string.Empty;
            Children = Array.AsReadOnly(
                (children ?? Array.Empty<IHardwareState>())
                    .Where(child => child != null)
                    .ToArray());
        }

        #endregion

        #region Properties

        /// <inheritdoc/>
        public string ID { get; }

        /// <inheritdoc/>
        public string Name { get; }

        /// <inheritdoc/>
        public HardwareStateKind StateKind { get; }

        /// <inheritdoc/>
        public string Value { get; }

        /// <inheritdoc/>
        public string RawValue { get; }

        /// <inheritdoc/>
        public IReadOnlyList<IHardwareState> Children { get; }

        #endregion
    }
}
