// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.PSU.Interop
{
    /// <summary>
    /// Provides the PSU serial hardware IDs implementation used by the hardware monitoring system.
    /// </summary>
    internal static class PSUSerialHardwareIDs
    {
        #region Fields

        /// <summary>
        /// Defines the USB hardware ID prefix used by the supported high-speed serial PSU adapter.
        /// </summary>
        private static readonly string s_highSpeedSerialAdapterHardwareIDPrefix =
            $"VID_{PSUUSBVendorIDs.MicrochipTechnology:X4}&PID_{PSUUSBProductIDs.HighSpeedSerialPSUAdapter:X4}";

        #endregion

        #region Public

        /// <summary>
        /// Determines whether high speed serial.
        /// </summary>
        /// <param name="hardwareID">The hardware identifier.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        public static bool IsHighSpeedSerial(string hardwareID)
        {
            return StartsWithHardwareID(hardwareID, s_highSpeedSerialAdapterHardwareIDPrefix);
        }

        #endregion

        #region Private

        /// <summary>
        /// Starts s with hardware ID.
        /// </summary>
        /// <param name="hardwareID">The hardware identifier.</param>
        /// <param name="prefix">The prefix used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool StartsWithHardwareID(string hardwareID, string prefix)
        {
            if (string.IsNullOrWhiteSpace(hardwareID))
            {
                return false;
            }

            return hardwareID.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)
                || hardwareID.StartsWith("USB\\" + prefix, StringComparison.OrdinalIgnoreCase);
        }

        #endregion
    }
}
