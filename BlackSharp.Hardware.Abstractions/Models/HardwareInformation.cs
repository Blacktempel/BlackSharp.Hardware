// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Abstractions.Interfaces;

namespace BlackSharp.Hardware.Abstractions.Models
{
    /// <summary>
    /// Provides the hardware information implementation used by the hardware monitoring system.
    /// </summary>
    public sealed class HardwareInformation : IHardwareInformation
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="HardwareInformation"/> class.
        /// </summary>
        /// <param name="informationID">The information identifier.</param>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <param name="category">The category used by the operation.</param>
        /// <param name="informationKind">The information kind used by the operation.</param>
        /// <param name="value">The value to use for hardware information.</param>
        /// <param name="rawValue">The raw value used by the operation.</param>
        /// <exception cref="ArgumentException">
        /// Thrown when <paramref name="informationID"/> is invalid or numeric information has no raw value.
        /// </exception>
        public HardwareInformation(
            string informationID,
            string name,
            string category,
            HardwareInformationKind informationKind,
            string value,
            string rawValue = "")
            : this(informationID, name, category, informationKind, value, rawValue, Array.Empty<IHardwareInformation>())
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="HardwareInformation"/> class.
        /// </summary>
        /// <param name="informationID">The information identifier.</param>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <param name="category">The category used by the operation.</param>
        /// <param name="children">The children used by the operation.</param>
        /// <param name="value">The value to use for hardware information.</param>
        public HardwareInformation(
            string informationID,
            string name,
            string category,
            IReadOnlyList<IHardwareInformation> children,
            string value = "")
            : this(informationID, name, category, HardwareInformationKind.List, value, string.Empty, children)
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="HardwareInformation"/> class.
        /// </summary>
        /// <param name="informationID">The information identifier.</param>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <param name="category">The category used by the operation.</param>
        /// <param name="informationKind">The information kind used by the operation.</param>
        /// <param name="value">The value to use for hardware information.</param>
        /// <param name="rawValue">The raw value used by the operation.</param>
        /// <param name="children">The children used by the operation.</param>
        /// <exception cref="ArgumentException">Thrown when <paramref name="informationID"/> is invalid.</exception>
        HardwareInformation(
            string informationID,
            string name,
            string category,
            HardwareInformationKind informationKind,
            string value,
            string rawValue,
            IReadOnlyList<IHardwareInformation> children)
        {
            ID = string.IsNullOrWhiteSpace(informationID)
                ? throw new ArgumentException("The information ID must not be empty.", nameof(informationID))
                : informationID;

            if ((informationKind == HardwareInformationKind.Integer
              || informationKind == HardwareInformationKind.Number)
             && string.IsNullOrWhiteSpace(rawValue))
            {
                throw new ArgumentException(
                    "Numeric hardware information requires an unformatted raw value.",
                    nameof(rawValue));
            }

            Name            = name     ?? string.Empty;
            Category        = category ?? string.Empty;
            InformationKind = informationKind;
            Value           = value ?? string.Empty;
            RawValue        = string.IsNullOrEmpty(rawValue) ? Value : rawValue;

            Children = Array.AsReadOnly(
                (children ?? Array.Empty<IHardwareInformation>())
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
        public string Category { get; }

        /// <inheritdoc/>
        public HardwareInformationKind InformationKind { get; }

        /// <inheritdoc/>
        public string Value { get; }

        /// <inheritdoc/>
        public string RawValue { get; }

        /// <inheritdoc/>
        public IReadOnlyList<IHardwareInformation> Children { get; }

        #endregion
    }
}
