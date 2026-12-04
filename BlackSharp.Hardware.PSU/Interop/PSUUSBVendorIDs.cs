// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.PSU.Interop
{
    /// <summary>
    /// Defines USB vendor identifiers used by supported power supplies and their controllers.
    /// </summary>
    internal static class PSUUSBVendorIDs
    {
        #region Fields

        /// <summary>
        /// Defines the Cooler Master USB vendor identifier.
        /// </summary>
        public const int CoolerMaster = 0x2516;

        /// <summary>
        /// Defines the Corsair USB vendor identifier.
        /// </summary>
        public const int Corsair = 0x1B1C;

        /// <summary>
        /// Defines the Microchip Technology USB vendor identifier.
        /// </summary>
        public const int MicrochipTechnology = 0x04D8;

        /// <summary>
        /// Defines the Gigabyte USB vendor identifier.
        /// </summary>
        public const int Gigabyte = 0x1044;

        /// <summary>
        /// Defines the MSI USB vendor identifier.
        /// </summary>
        public const int MSI = 0x0DB0;

        /// <summary>
        /// Defines the Thermaltake DPS controller USB vendor identifier.
        /// </summary>
        public const int ThermaltakeDPSController = 0x264A;

        #endregion
    }
}
