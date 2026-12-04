// SPDX-License-Identifier: MPL-2.0

using System.Globalization;

namespace BlackSharp.Hardware.Abstractions
{
    /// <summary>
    /// Creates stable control IDs from centrally defined category prefixes.
    /// </summary>
    public static class HardwareControlID
    {
        #region Fields

        /// <summary>
        /// Defines the stable prefix used when creating control prefix identifiers.
        /// </summary>
        public const string ControlPrefix = HardwareIDSegments.Control + HardwareIDUtilities.Separator;

        #endregion

        #region Public

        /// <summary>
        /// Processes create for the hardware control ID component.
        /// </summary>
        /// <param name="identifier">The stable identifier associated with the target object.</param>
        /// <returns>The value produced by create.</returns>
        public static string Create(string identifier) => ControlPrefix + (identifier ?? string.Empty);

        /// <summary>
        /// Processes fan for the hardware control ID component.
        /// </summary>
        /// <param name="channel">The channel used by the operation.</param>
        /// <returns>The value produced by fan.</returns>
        public static string Fan(int channel)           => Create(HardwareIDSegments.Fan + channel.ToString(CultureInfo.InvariantCulture));

        /// <summary>
        /// Processes pump for the hardware control ID component.
        /// </summary>
        /// <param name="channel">The channel used by the operation.</param>
        /// <returns>The value produced by pump.</returns>
        public static string Pump(int channel)          => Create("Pump" + channel.ToString(CultureInfo.InvariantCulture));

        #endregion
    }
}
