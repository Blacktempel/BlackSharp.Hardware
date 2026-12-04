// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.Storage.Usb
{
    /// <summary>
    /// Provides the USB interface implementation used by the hardware monitoring system.
    /// </summary>
    internal class UsbInterface
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="UsbInterface"/> class.
        /// </summary>
        /// <param name="id">The stable identifier associated with the target object.</param>
        /// <param name="name">The human-readable name associated with the target object.</param>
        public UsbInterface(int id, string name)
        {
            ID   = id;
            Name = name;
        }

        #endregion

        #region Properties

        /// <summary>
        /// Gets the stable identifier associated with this instance.
        /// </summary>
        public int ID { get; }

        /// <summary>
        /// Gets the name.
        /// </summary>
        public string Name { get; }

        #endregion
    }
}
