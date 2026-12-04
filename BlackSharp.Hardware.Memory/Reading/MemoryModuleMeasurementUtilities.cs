// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Memory.Models;

namespace BlackSharp.Hardware.Memory.Reading
{
    /// <summary>
    /// Provides reusable operations for memory module measurement.
    /// </summary>
    internal static class MemoryModuleMeasurementUtilities
    {
        #region Public

        /// <summary>
        /// Creates prefix.
        /// </summary>
        /// <param name="location">The location used by the operation.</param>
        /// <returns>A new prefix instance.</returns>
        public static string CreatePrefix(MemoryModuleLocation location)
        {
            if (location == null)
            {
                return "Unknown Module";
            }

            return "Controller " +
                location.SMBusControllerIndex +
                " Slot " +
                location.SlotIndex;
        }

        #endregion
    }
}
