// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Memory.Models;

namespace BlackSharp.Hardware.Memory.Hardware
{
    /// <summary>
    /// Provides reusable operations for memory module snapshot.
    /// </summary>
    internal static class MemoryModuleSnapshotExtensions
    {
        #region Public

        /// <summary>
        /// Gets the hardware identifier for the snapshot location.
        /// </summary>
        /// <param name="snapshot">The module snapshot.</param>
        /// <returns>The module hardware identifier.</returns>
        public static string IDPrefix(this MemoryModuleSnapshot snapshot)
        {
            return MemoryHardware.CreateHardwareID(snapshot.Location);
        }

        /// <summary>
        /// Gets the thermal sensor capability for the module.
        /// </summary>
        /// <param name="snapshot">The module snapshot.</param>
        /// <returns>The capability, or null when the alternate transport has not read it.</returns>
        public static bool? GetThermalCapability(this MemoryModuleSnapshot snapshot)
        {
            return snapshot.Location.AccessPath == null
                 ? snapshot.StaticData.HasThermalSensor
                 : snapshot.VolatileData.HasThermalSensor;
        }

        #endregion
    }
}
