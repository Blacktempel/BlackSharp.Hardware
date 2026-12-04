// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.PowerMonitor.Protocols.ThermalGrizzly.Enums;
using BlackSharp.Hardware.PowerMonitor.Protocols.ThermalGrizzly.Structures;

namespace BlackSharp.Hardware.PowerMonitor.Protocols.ThermalGrizzly
{
    /// <summary>
    /// Reads and updates the versioned WireView Pro II configuration structures.
    /// </summary>
    internal static class WireViewPro2Configuration
    {
        #region Public

        /// <summary>
        /// Retrieves the packed configuration size for a firmware-reported configuration version.
        /// </summary>
        /// <param name="version">The firmware-reported configuration version.</param>
        /// <returns>The packed structure size, or zero when the version is unknown.</returns>
        public static int GetLength(int version)
        {
            switch ((WireViewConfigurationVersion)version)
            {
                case WireViewConfigurationVersion.Version1:
                    return WireViewStructureMarshal.SizeOf<WireViewPro2ConfigurationV1>();
                case WireViewConfigurationVersion.Version2:
                    return WireViewStructureMarshal.SizeOf<WireViewPro2ConfigurationV2>();
                case WireViewConfigurationVersion.Version3:
                    return WireViewStructureMarshal.SizeOf<WireViewPro2ConfigurationV3>();
                default:
                    return 0;
            }
        }

        /// <summary>
        /// Attempts to apply the Thermal Grizzly automatic fan-control defaults.
        /// </summary>
        /// <param name="configuration">The packed configuration record to update.</param>
        /// <returns><see langword="true"/> when a supported structure was updated; otherwise, <see langword="false"/>.</returns>
        public static bool TryApplyAutomaticDefaults(byte[] configuration)
        {
            // Recreate the vendor curve without touching any non-fan configuration fields.
            return TryUpdateFanConfiguration(
                configuration,
                fanConfiguration =>
                {
                    fanConfiguration.Mode               = WireViewFanMode.Curve;
                    fanConfiguration.TemperatureSource  = WireViewTemperatureSource.Maximum;
                    fanConfiguration.MinimumDuty        = 0;
                    fanConfiguration.MaximumDuty        = 100;
                    fanConfiguration.MinimumTemperature = 500;
                    fanConfiguration.MaximumTemperature = 800;

                    return fanConfiguration;
                });
        }

        /// <summary>
        /// Attempts to apply a fixed fan duty to a packed configuration record.
        /// </summary>
        /// <param name="configuration">The packed configuration record to update.</param>
        /// <param name="dutyPercent">The requested duty percentage.</param>
        /// <returns><see langword="true"/> when a supported structure was updated; otherwise, <see langword="false"/>.</returns>
        public static bool TryApplyManualDuty(byte[] configuration, int dutyPercent)
        {
            if (dutyPercent < 0 || dutyPercent > 100)
            {
                return false;
            }

            // Fixed mode represents one duty by storing the same value at both curve endpoints.
            return TryUpdateFanConfiguration(
                configuration,
                fanConfiguration =>
                {
                    fanConfiguration.Mode               = WireViewFanMode.Fixed;
                    fanConfiguration.MinimumDuty        = (byte)dutyPercent;
                    fanConfiguration.MaximumDuty        = (byte)dutyPercent;
                    fanConfiguration.MinimumTemperature = 0;
                    fanConfiguration.MaximumTemperature = 800;

                    return fanConfiguration;
                });
        }

        /// <summary>
        /// Attempts to read fan state from any supported WireView Pro II configuration structure.
        /// </summary>
        /// <param name="configuration">The packed configuration record.</param>
        /// <param name="fanConfiguration">The decoded fan configuration.</param>
        /// <returns><see langword="true"/> when the record uses a supported structure; otherwise, <see langword="false"/>.</returns>
        public static bool TryReadFanConfiguration(byte[] configuration, out WireViewFanConfiguration fanConfiguration)
        {
            fanConfiguration = default;

            if (configuration == null)
            {
                return false;
            }

            // Select the structure exclusively by its packed size, then expose only its common fan record.
            if (configuration.Length == WireViewStructureMarshal.SizeOf<WireViewPro2ConfigurationV1>()
             && WireViewStructureMarshal.TryRead(configuration, out WireViewPro2ConfigurationV1 version1))
            {
                fanConfiguration = version1.FanConfiguration;

                return true;
            }

            if (configuration.Length == WireViewStructureMarshal.SizeOf<WireViewPro2ConfigurationV2>()
             && WireViewStructureMarshal.TryRead(configuration, out WireViewPro2ConfigurationV2 version2))
            {
                fanConfiguration = version2.FanConfiguration;

                return true;
            }

            if (configuration.Length == WireViewStructureMarshal.SizeOf<WireViewPro2ConfigurationV3>()
             && WireViewStructureMarshal.TryRead(configuration, out WireViewPro2ConfigurationV3 version3))
            {
                fanConfiguration = version3.FanConfiguration;

                return true;
            }

            return false;
        }

        #endregion

        #region Internal

        /// <summary>
        /// Replaces the contents of the existing packed configuration buffer.
        /// </summary>
        /// <param name="destination">The caller-owned buffer to replace.</param>
        /// <param name="source">The newly packed configuration bytes.</param>
        /// <returns><see langword="true"/> when both buffers have the same valid length; otherwise, <see langword="false"/>.</returns>
        internal static bool TryOverwrite(byte[] destination, byte[] source)
        {
            if (destination == null || source == null || destination.Length != source.Length)
            {
                return false;
            }

            Buffer.BlockCopy(source, 0, destination, 0, source.Length);

            return true;
        }

        #endregion

        #region Private

        /// <summary>
        /// Updates the fan record in any supported packed configuration layout.
        /// </summary>
        /// <param name="configuration">The packed configuration record to update in place.</param>
        /// <param name="update">The transformation to apply to the decoded fan record.</param>
        /// <returns><see langword="true"/> when a supported configuration was decoded and updated; otherwise, <see langword="false"/>.</returns>
        private static bool TryUpdateFanConfiguration(
            byte[] configuration,
            Func<WireViewFanConfiguration, WireViewFanConfiguration> update)
        {
            if (configuration == null || update == null)
            {
                return false;
            }

            // Match the exact packed length before marshaling so each firmware layout keeps its untouched fields.
            if (configuration.Length == WireViewStructureMarshal.SizeOf<WireViewPro2ConfigurationV1>()
             && WireViewStructureMarshal.TryRead(configuration, out WireViewPro2ConfigurationV1 version1))
            {
                version1.FanConfiguration = update(version1.FanConfiguration);

                return TryOverwrite(configuration, WireViewStructureMarshal.Write(version1));
            }

            if (configuration.Length == WireViewStructureMarshal.SizeOf<WireViewPro2ConfigurationV2>()
             && WireViewStructureMarshal.TryRead(configuration, out WireViewPro2ConfigurationV2 version2))
            {
                version2.FanConfiguration = update(version2.FanConfiguration);

                return TryOverwrite(configuration, WireViewStructureMarshal.Write(version2));
            }

            if (configuration.Length == WireViewStructureMarshal.SizeOf<WireViewPro2ConfigurationV3>()
             && WireViewStructureMarshal.TryRead(configuration, out WireViewPro2ConfigurationV3 version3))
            {
                version3.FanConfiguration = update(version3.FanConfiguration);

                return TryOverwrite(configuration, WireViewStructureMarshal.Write(version3));
            }

            return false;
        }

        #endregion
    }
}
