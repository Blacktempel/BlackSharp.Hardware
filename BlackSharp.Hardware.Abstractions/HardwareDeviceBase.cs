// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Extensions;
using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Abstractions.Interfaces;

namespace BlackSharp.Hardware.Abstractions
{
    /// <summary>
    /// Provides shared metadata, lifecycle defaults, and binary decoding for hardware devices.
    /// </summary>
    /// <typeparam name="TProtocol">The device protocol type.</typeparam>
    public abstract class HardwareDeviceBase<TProtocol> : IHardwareDevice
    {
        #region Constructor

        /// <summary>
        /// Initializes a hardware device.
        /// </summary>
        protected HardwareDeviceBase(
            string id,
            string name,
            string manufacturer,
            string model,
            string serialNumber,
            HardwareType hardwareType,
            TProtocol protocol)
        {
            ID = id ?? throw new ArgumentNullException(nameof(id));

            Name         = name         ?? string.Empty;
            Manufacturer = manufacturer ?? string.Empty;
            Model        = model        ?? string.Empty;
            SerialNumber = serialNumber ?? string.Empty;
            HardwareType = hardwareType;
            Protocol     = protocol;
        }

        #endregion

        #region Properties

        /// <inheritdoc/>
        public string ID { get; }

        /// <inheritdoc/>
        public string Name { get; protected set; }

        /// <inheritdoc/>
        public string Manufacturer { get; protected set; }

        /// <inheritdoc/>
        public string Model { get; protected set; }

        /// <inheritdoc/>
        public string SerialNumber { get; protected set; }

        /// <inheritdoc/>
        public string HardwareVersion { get; protected set; } = string.Empty;

        /// <inheritdoc/>
        public string FirmwareVersion { get; protected set; } = string.Empty;

        /// <inheritdoc/>
        public HardwareType HardwareType { get; protected set; }

        /// <summary>
        /// Gets the device protocol.
        /// </summary>
        public TProtocol Protocol { get; }

        /// <inheritdoc/>
        public abstract IReadOnlyList<ISensor> Sensors { get; }

        #endregion

        #region Public

        /// <inheritdoc/>
        public virtual void Dispose()
        {
        }

        /// <inheritdoc/>
        public virtual bool Initialize()
        {
            return true;
        }

        /// <inheritdoc/>
        public abstract bool Refresh();

        #endregion

        #region Protected

        /// <summary>
        /// Reads an unsigned 16-bit little-endian value.
        /// </summary>
        protected static ushort ReadUInt16LittleEndian(byte[] data, int offset)
        {
            return data.ToUInt16LittleEndian(offset);
        }

        /// <summary>
        /// Reads a signed 16-bit little-endian value.
        /// </summary>
        protected static short ReadInt16LittleEndian(byte[] data, int offset)
        {
            return data.ToInt16LittleEndian(offset);
        }

        /// <summary>
        /// Reads an unsigned 16-bit big-endian value.
        /// </summary>
        protected static ushort ReadUInt16BigEndian(byte[] data, int offset)
        {
            return data.ToUInt16BigEndian(offset);
        }

        /// <summary>
        /// Reads a signed 32-bit little-endian value.
        /// </summary>
        protected static int ReadInt32LittleEndian(byte[] data, int offset)
        {
            return data.ToInt32LittleEndian(offset);
        }

        /// <summary>
        /// Reads an unsigned 32-bit little-endian value.
        /// </summary>
        protected static uint ReadUInt32LittleEndian(byte[] data, int offset)
        {
            return data.ToUInt32LittleEndian(offset);
        }

        #endregion
    }
}
