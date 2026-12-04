// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.PSU.Interop
{
    /// <summary>
    /// Provides the USB xpress device info implementation used by the hardware monitoring system.
    /// </summary>
    internal sealed class USBXpressDeviceInfo
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="USBXpressDeviceInfo"/> class.
        /// </summary>
        /// <param name="devicePath">The platform-specific path identifying the device.</param>
        /// <param name="vendorID">The vendor identifier.</param>
        /// <param name="productID">The product identifier.</param>
        public USBXpressDeviceInfo(string devicePath, int vendorID, int productID)
            : this(devicePath, vendorID, productID, USBXpressTransportKind.WindowsDevice, 0, 0)
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="USBXpressDeviceInfo"/> class.
        /// </summary>
        /// <param name="devicePath">The platform-specific path identifying the device.</param>
        /// <param name="vendorID">The vendor identifier.</param>
        /// <param name="productID">The product identifier.</param>
        /// <param name="transportKind">The transport kind used by the operation.</param>
        /// <param name="busNumber">The bus number used by the operation.</param>
        /// <param name="deviceAddress">The device address involved in the operation.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="devicePath"/> is <see langword="null"/>.
        /// </exception>
        public USBXpressDeviceInfo(
            string devicePath,
            int vendorID,
            int productID,
            USBXpressTransportKind transportKind,
            byte busNumber,
            byte deviceAddress)
        {
            DevicePath = devicePath ?? throw new ArgumentNullException(nameof(devicePath));

            VendorID      = vendorID;
            ProductID     = productID;
            TransportKind = transportKind;
            BusNumber     = busNumber;
            DeviceAddress = deviceAddress;
            HardwareID    = "VID_" + vendorID.ToString("X4") + "&PID_" + productID.ToString("X4");
        }

        #endregion

        #region Properties

        /// <summary>
        /// Gets the bus number.
        /// </summary>
        public byte BusNumber { get; }

        /// <summary>
        /// Gets the device address.
        /// </summary>
        public byte DeviceAddress { get; }

        /// <summary>
        /// Gets the device path.
        /// </summary>
        public string DevicePath { get; }

        /// <summary>
        /// Gets the hardware identifier.
        /// </summary>
        public string HardwareID { get; }

        /// <summary>
        /// Gets the vendor identifier.
        /// </summary>
        public int VendorID { get; }

        /// <summary>
        /// Gets the product identifier.
        /// </summary>
        public int ProductID { get; }

        /// <summary>
        /// Gets the transport kind.
        /// </summary>
        public USBXpressTransportKind TransportKind { get; }

        #endregion

        #region Public

        /// <summary>
        /// Determines whether supported.
        /// </summary>
        /// <param name="vendorID">The vendor identifier.</param>
        /// <param name="productID">The product identifier.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        public static bool IsSupported(int vendorID, int productID)
        {
            if (vendorID != PSUUSBVendorIDs.Corsair)
            {
                return false;
            }

            switch (productID)
            {
                case PSUUSBProductIDs.CorsairLinkUSBComDongleRevision1:
                case PSUUSBProductIDs.CorsairLinkUSBComDongleRevision2:
                case PSUUSBProductIDs.CorsairAX1500iOrLinkUSBComDongleRevision3:
                case PSUUSBProductIDs.CorsairAX850i:
                case PSUUSBProductIDs.CorsairAX1000i:
                case PSUUSBProductIDs.CorsairAX1300i:
                case PSUUSBProductIDs.CorsairAX1600i:
                    return true;
                default:
                    return false;
            }
        }

        #endregion
    }
}
