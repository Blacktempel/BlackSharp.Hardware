// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions.Enums;

namespace BlackSharp.Hardware.Abstractions.Interfaces
{
    /// <summary>
    /// Defines the shared lifecycle and metadata of a hardware transport device.
    /// </summary>
    public interface IHardwareDevice : IDisposable
    {
        #region Properties

        /// <summary>
        /// Gets the stable device identifier.
        /// </summary>
        string ID { get; }

        /// <summary>
        /// Gets the display name.
        /// </summary>
        string Name { get; }

        /// <summary>
        /// Gets the manufacturer name.
        /// </summary>
        string Manufacturer { get; }

        /// <summary>
        /// Gets the model name.
        /// </summary>
        string Model { get; }

        /// <summary>
        /// Gets the serial number.
        /// </summary>
        string SerialNumber { get; }

        /// <summary>
        /// Gets the hardware version.
        /// </summary>
        string HardwareVersion { get; }

        /// <summary>
        /// Gets the firmware version.
        /// </summary>
        string FirmwareVersion { get; }

        /// <summary>
        /// Gets the hardware category.
        /// </summary>
        HardwareType HardwareType { get; }

        /// <summary>
        /// Gets the device sensors.
        /// </summary>
        IReadOnlyList<ISensor> Sensors { get; }

        #endregion

        #region Public

        /// <summary>
        /// Initializes communication with the device.
        /// </summary>
        /// <returns><see langword="true"/> when initialization succeeds.</returns>
        bool Initialize();

        /// <summary>
        /// Refreshes device state.
        /// </summary>
        /// <returns><see langword="true"/> when refresh succeeds.</returns>
        bool Refresh();

        #endregion
    }
}
