// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions.Enums;

namespace BlackSharp.Hardware.Abstractions.Interfaces
{
    /// <summary>
    /// Defines the contract for hardware information operations.
    /// </summary>
    public interface IHardwareInformation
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
        /// Gets the category.
        /// </summary>
        string Category { get; }

        /// <summary>
        /// Gets the information kind.
        /// </summary>
        HardwareInformationKind InformationKind { get; }

        /// <summary>
        /// Gets the value.
        /// </summary>
        string Value { get; }

        /// <summary>
        /// Gets the unformatted value or the display value when no separate raw representation exists.
        /// </summary>
        string RawValue { get; }

        /// <summary>
        /// Gets the children associated with this instance.
        /// </summary>
        IReadOnlyList<IHardwareInformation> Children { get; }

        #endregion
    }
}
