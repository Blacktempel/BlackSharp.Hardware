// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.PowerMonitor.Interop
{
    /// <summary>
    /// Provides the power monitor serial hardware IDs implementation used by the hardware monitoring system.
    /// </summary>
    internal static class PowerMonitorSerialHardwareIDs
    {
        #region Public

        /// <summary>
        /// Determines whether the hardware identifier belongs to a Thermal Grizzly WireView virtual COM port.
        /// </summary>
        /// <param name="hardwareID">The hardware identifier.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        public static bool IsThermalGrizzlyWireView(string hardwareID)
        {
            if (string.IsNullOrWhiteSpace(hardwareID))
            {
                return false;
            }

            const string ID = "VID_0483&PID_5740";

            return hardwareID.StartsWith(ID, StringComparison.OrdinalIgnoreCase)
                || hardwareID.StartsWith("USB\\" + ID, StringComparison.OrdinalIgnoreCase);
        }

        #endregion
    }
}
