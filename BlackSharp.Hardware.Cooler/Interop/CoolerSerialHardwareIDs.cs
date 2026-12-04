// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.Cooler.Interop
{
    /// <summary>
    /// Provides the cooler serial hardware IDs implementation used by the hardware monitoring system.
    /// </summary>
    internal static class CoolerSerialHardwareIDs
    {
        #region Public

        /// <summary>
        /// Determines whether EK loop control.
        /// </summary>
        /// <param name="hardwareID">The hardware identifier.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        public static bool IsEKLoopControl(string hardwareID)
        {
            return Contains(hardwareID, "VID_0483")
                && Contains(hardwareID, "PID_5740");
        }

        #endregion

        #region Private

        /// <summary>
        /// Processes contains for the cooler serial hardware IDs component.
        /// </summary>
        /// <param name="value">The value to use for contains.</param>
        /// <param name="part">The part used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool Contains(string value, string part)
        {
            return value != null
                && value.IndexOf(part, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        #endregion
    }
}
