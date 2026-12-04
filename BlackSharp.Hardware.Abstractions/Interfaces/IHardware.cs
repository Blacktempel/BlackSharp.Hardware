// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions.Enums;

namespace BlackSharp.Hardware.Abstractions.Interfaces
{
    /// <summary>
    /// Defines the contract for hardware operations.
    /// </summary>
    public interface IHardware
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
        /// Gets the hardware type.
        /// </summary>
        HardwareType HardwareType { get; }

        /// <summary>
        /// Gets the manufacturer.
        /// </summary>
        string Manufacturer { get; }

        /// <summary>
        /// Gets the model.
        /// </summary>
        string Model { get; }

        /// <summary>
        /// Gets the serial number.
        /// </summary>
        string SerialNumber { get; }

        /// <summary>
        /// Gets the information associated with this instance.
        /// </summary>
        IReadOnlyList<IHardwareInformation> Information { get; }

        /// <summary>
        /// Gets the sensors associated with this instance.
        /// </summary>
        IReadOnlyList<ISensor> Sensors { get; }

        /// <summary>
        /// Gets the controls associated with this instance.
        /// </summary>
        IReadOnlyList<IControl> Controls { get; }

        /// <summary>
        /// Gets the sub hardware associated with this instance.
        /// </summary>
        IReadOnlyList<IHardware> SubHardware { get; }

        #endregion

        #region Public

        /// <summary>
        /// Processes refresh for the hardware component.
        /// </summary>
        void Refresh();

        #endregion
    }
}
