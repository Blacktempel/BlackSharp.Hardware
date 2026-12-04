// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions;
using System.Globalization;

namespace BlackSharp.Hardware.PowerMonitor.Interop
{
    /// <summary>
    /// Provides the power monitor identifier implementation used by the hardware monitoring system.
    /// </summary>
    internal static class PowerMonitorIdentifier
    {
        #region Public

        /// <summary>
        /// Processes create for the power monitor identifier component.
        /// </summary>
        /// <param name="protocol">The protocol used by the operation.</param>
        /// <param name="path">The platform path identifying the target resource.</param>
        /// <returns>The value produced by create.</returns>
        public static string Create(string protocol, string path)
        {
            unchecked
            {
                uint hash  = 2166136261;
                var  value = path ?? string.Empty;

                for (int index = 0; index < value.Length; ++index)
                {
                    hash ^= char.ToUpperInvariant(value[index]);
                    hash *= 16777619;
                }

                return HardwareIDUtilities.CombineSegments(
                    HardwareIDSegments.PowerMonitor,
                    protocol,
                    hash.ToString("X8", CultureInfo.InvariantCulture));
            }
        }

        #endregion
    }
}
