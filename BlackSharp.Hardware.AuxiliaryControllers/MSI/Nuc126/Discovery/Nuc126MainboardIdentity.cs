// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.AuxiliaryControllers.MSI.Nuc126.Discovery
{
    /// <summary>
    /// Provides the nuc 126 mainboard identity implementation used by the hardware monitoring system.
    /// </summary>
    public sealed class Nuc126MainboardIdentity
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="Nuc126MainboardIdentity"/> class.
        /// </summary>
        /// <param name="manufacturer">The manufacturer used by the operation.</param>
        /// <param name="productName">The product name used by the operation.</param>
        public Nuc126MainboardIdentity(string manufacturer, string productName)
        {
            Manufacturer = manufacturer ?? string.Empty;
            ProductName  = productName  ?? string.Empty;
        }

        #endregion

        #region Properties

        /// <summary>
        /// Gets the manufacturer.
        /// </summary>
        public string Manufacturer { get; }

        /// <summary>
        /// Gets the product name.
        /// </summary>
        public string ProductName { get; }

        #endregion
    }
}
