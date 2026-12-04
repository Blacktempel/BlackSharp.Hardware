// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.Storage.PCI
{
    /// <summary>
    /// Provides the PCI sub device implementation used by the hardware monitoring system.
    /// </summary>
    internal class PCISubDevice
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="PCISubDevice"/> class.
        /// </summary>
        /// <param name="subVendor">The sub vendor used by the operation.</param>
        /// <param name="subDevice">The sub device involved in the operation.</param>
        /// <param name="name">The human-readable name associated with the target object.</param>
        public PCISubDevice(int subVendor, int subDevice, string name)
        {
            SubVendor = subVendor;
            SubDevice = subDevice;
            Name      = name;
        }

        #endregion

        #region Properties

        /// <summary>
        /// Gets the sub vendor.
        /// </summary>
        public int SubVendor { get; }

        /// <summary>
        /// Gets the sub device.
        /// </summary>
        public int SubDevice { get; }

        /// <summary>
        /// Gets the name.
        /// </summary>
        public string Name { get; }

        #endregion
    }
}
