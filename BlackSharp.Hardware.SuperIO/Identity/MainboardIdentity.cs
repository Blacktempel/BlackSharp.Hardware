// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.Identity
{
    /// <summary>
    /// Provides the mainboard identity implementation used by the hardware monitoring system.
    /// </summary>
    public sealed class MainboardIdentity
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MainboardIdentity"/> class.
        /// </summary>
        public MainboardIdentity()
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="MainboardIdentity"/> class.
        /// </summary>
        /// <param name="manufacturer">The manufacturer used by the operation.</param>
        /// <param name="productName">The product name used by the operation.</param>
        /// <param name="version">The version used by the operation.</param>
        /// <param name="serialNumber">The serial number used by the operation.</param>
        public MainboardIdentity(string manufacturer, string productName, string version = "", string serialNumber = "")
        {
            Manufacturer = manufacturer ?? string.Empty;
            ProductName  = productName  ?? string.Empty;
            Version      = version      ?? string.Empty;
            SerialNumber = serialNumber ?? string.Empty;
        }

        #endregion

        #region Fields

        /// <summary>
        /// Stores the shared empty state used across component instances.
        /// </summary>
        public static readonly MainboardIdentity Empty = new();

        #endregion

        #region Properties

        /// <summary>
        /// Gets or sets the manufacturer.
        /// </summary>
        public string Manufacturer { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the product name.
        /// </summary>
        public string ProductName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the version.
        /// </summary>
        public string Version { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the serial number.
        /// </summary>
        public string SerialNumber { get; set; } = string.Empty;

        /// <summary>
        /// Gets a value indicating whether the empty condition is present.
        /// </summary>
        public bool IsEmpty => string.IsNullOrWhiteSpace(Manufacturer) && string.IsNullOrWhiteSpace(ProductName);

        #endregion
    }
}
