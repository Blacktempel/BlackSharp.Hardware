// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.Storage.PCI
{
    /// <summary>
    /// Provides the PCI device implementation used by the hardware monitoring system.
    /// </summary>
    internal class PCIDevice
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="PCIDevice"/> class.
        /// </summary>
        /// <param name="id">The stable identifier associated with the target object.</param>
        /// <param name="name">The human-readable name associated with the target object.</param>
        public PCIDevice(int id, string name)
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

        /// <summary>
        /// Gets the sub devices associated with this instance.
        /// </summary>
        public List<PCISubDevice> SubDevices { get; } = new List<PCISubDevice>();

        #endregion
    }
}
