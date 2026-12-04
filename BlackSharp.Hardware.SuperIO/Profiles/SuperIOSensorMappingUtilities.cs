// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SuperIO.Models;

namespace BlackSharp.Hardware.SuperIO.Profiles
{
    /// <summary>
    /// Provides reusable operations for super I/O sensor mapping.
    /// </summary>
    internal static class SuperIOSensorMappingUtilities
    {
        #region Public

        /// <summary>
        /// Processes combine for the super I/O sensor mapping component.
        /// </summary>
        /// <param name="groups">The groups used by the operation.</param>
        /// <returns>The combine entries.</returns>
        public static SuperIOSensorMapping[] Combine(params SuperIOSensorMapping[][] groups)
        {
            return groups.SelectMany(group => group).ToArray();
        }

        /// <summary>
        /// Processes to dictionary for the super I/O sensor mapping component.
        /// </summary>
        /// <param name="mappings">The mappings used by the operation.</param>
        /// <returns>The to dictionary entries.</returns>
        public static IReadOnlyDictionary<string, SuperIOSensorMapping> ToDictionary(
            IEnumerable<SuperIOSensorMapping> mappings)
        {
            return mappings.ToDictionary(mapping => mapping.SensorID, StringComparer.OrdinalIgnoreCase);
        }

        #endregion
    }
}
