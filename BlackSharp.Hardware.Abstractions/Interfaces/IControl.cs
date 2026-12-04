// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions.Enums;

namespace BlackSharp.Hardware.Abstractions.Interfaces
{
    /// <summary>
    /// Defines the contract for control operations.
    /// </summary>
    public interface IControl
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
        /// Gets the control type.
        /// </summary>
        ControlType ControlType { get; }

        /// <summary>
        /// Gets a value indicating whether write can be performed.
        /// </summary>
        bool CanWrite { get; }

        /// <summary>
        /// Gets a value indicating whether the write restricted condition is present.
        /// </summary>
        bool IsWriteRestricted { get; }

        /// <summary>
        /// Gets the write safety note.
        /// </summary>
        string WriteSafetyNote { get; }

        #endregion
    }
}
