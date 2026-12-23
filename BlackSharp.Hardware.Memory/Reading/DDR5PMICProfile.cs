// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Memory.Enums;

namespace BlackSharp.Hardware.Memory.Reading
{
    /// <summary>
    /// Describes PMIC capability bits and ADC voltage channels for the supported DDR5 device types.
    /// </summary>
    internal static class DDR5PMICProfile
    {
        #region Fields

        /// <summary>
        /// Selects the family-dependent capability bits in R3B.
        /// </summary>
        private const byte CapabilityMask = 0xC1;

        /// <summary>
        /// Selects the capability extension in R3B.
        /// The low capability bit is not significant for these codes.
        /// </summary>
        private const byte CapabilityExtensionMask = 0xC0;

        /// <summary>
        /// Selects the parallel-phase configuration in R4F.
        /// </summary>
        private const byte ParallelPhaseMask = 0x01;

        /// <summary>
        /// Selects the extended phase configuration in PMIC5030 R4F.
        /// </summary>
        private const byte ExtendedPhaseMask = 0x20;

        /// <summary>
        /// Selects the PMIC5030 phase configuration that includes SWF in a parallel group.
        /// </summary>
        private const byte SWFPhaseMask = 0x40;

        /// <summary>
        /// Contains the PMIC5100 and PMIC5120 voltage selectors.
        /// </summary>
        private static readonly byte[] s_standardClientSelectors = { 0x00, 0x02, 0x03, 0x05, 0x08, 0x09 };

        /// <summary>
        /// Contains the PMIC5200 voltage selectors.
        /// </summary>
        private static readonly byte[] s_PMIC5200Selectors = { 0x00, 0x01, 0x02, 0x03, 0x05, 0x08, 0x09, 0x0F };

        /// <summary>
        /// Contains the PMIC5000, PMIC5010 and PMIC5020 voltage selectors.
        /// </summary>
        private static readonly byte[] s_serverSelectors = { 0x00, 0x01, 0x02, 0x03, 0x05, 0x06, 0x07, 0x08, 0x09 };

        /// <summary>
        /// Contains the PMIC5030 voltage selectors for the standard rails and the first VBIAS regulator.
        /// </summary>
        private static readonly byte[] s_PMIC5030Selectors = { 0x00, 0x01, 0x02, 0x03, 0x04, 0x05, 0x06, 0x07, 0x08, 0x09, 0x0A };

        #endregion

        #region Internal

        /// <summary>
        /// Checks the live capability bits against the SPD-declared PMIC type.
        /// </summary>
        /// <param name="type">The PMIC type declared in SPD.</param>
        /// <param name="revisionID">The live R3B byte.</param>
        /// <returns><see langword="true"/> when the capability encoding matches the declared type.</returns>
        internal static bool MatchesCapability(DDR5PMICType type, byte revisionID)
        {
            return type switch
            {
                DDR5PMICType.PMIC5000 or DDR5PMICType.PMIC5200 => (revisionID & CapabilityMask) == 0x01,
                DDR5PMICType.PMIC5010 or DDR5PMICType.PMIC5100 => (revisionID & CapabilityMask) == 0x00,
                DDR5PMICType.PMIC5020 => (revisionID & CapabilityExtensionMask) == 0x40,
                DDR5PMICType.PMIC5120 => (revisionID & CapabilityMask         ) == 0x40,
                DDR5PMICType.PMIC5030 => (revisionID & CapabilityExtensionMask) == 0x80,
                _ => false,
            };
        }

        /// <summary>
        /// Gets the ADC selectors used to poll voltage channels for a PMIC type.
        /// </summary>
        /// <param name="type">The validated PMIC type.</param>
        /// <returns>The selectors in polling order.</returns>
        internal static ReadOnlySpan<byte> GetVoltageSelectors(DDR5PMICType type)
        {
            return type switch
            {
                DDR5PMICType.PMIC5000 or DDR5PMICType.PMIC5010 or DDR5PMICType.PMIC5020 => s_serverSelectors,
                DDR5PMICType.PMIC5100 or DDR5PMICType.PMIC5120 => s_standardClientSelectors,
                DDR5PMICType.PMIC5200 => s_PMIC5200Selectors,
                DDR5PMICType.PMIC5030 => s_PMIC5030Selectors,
                _ => ReadOnlySpan<byte>.Empty,
            };
        }

        /// <summary>
        /// Gets the phase-configuration bits that must be clear for an ADC selector to be meaningful.
        /// </summary>
        /// <param name="type">The validated PMIC type.</param>
        /// <param name="selector">The ADC selector.</param>
        /// <returns>A mask for R4F. Zero indicates that the selector has no phase restriction.</returns>
        internal static byte GetVoltagePhaseMask(DDR5PMICType type, byte selector)
        {
            return type switch
            {
                DDR5PMICType.PMIC5000 or DDR5PMICType.PMIC5010 or DDR5PMICType.PMIC5020 when selector == 0x01
                    => ParallelPhaseMask,
                DDR5PMICType.PMIC5100 or DDR5PMICType.PMIC5120 when selector == 0x02
                    => ParallelPhaseMask,
                DDR5PMICType.PMIC5030 when selector is 0x01 or 0x04 => ParallelPhaseMask | ExtendedPhaseMask,
                DDR5PMICType.PMIC5030 when selector == 0x0A => SWFPhaseMask,
                _ => 0,
            };
        }

        /// <summary>
        /// Resolves an ADC selector to a voltage rail and its transfer scale.
        /// </summary>
        /// <param name="type">The validated PMIC type.</param>
        /// <param name="selector">The ADC selector.</param>
        /// <param name="railName">The electrical name of the rail.</param>
        /// <param name="voltsPerStep">The ADC value in volts per step.</param>
        /// <returns><see langword="true"/> when the selector maps to a voltage channel for this type.</returns>
        internal static bool TryGetVoltageChannel(
            DDR5PMICType type,
            byte selector,
            out string railName,
            out double voltsPerStep)
        {
            railName     = null;
            voltsPerStep = 0;

            if (GetVoltageSelectors(type).IndexOf(selector) < 0)
            {
                return false;
            }

            var standardClient = type is DDR5PMICType.PMIC5100 or DDR5PMICType.PMIC5120;
            var client         = standardClient || type == DDR5PMICType.PMIC5200;

            // Server PMICs map SWB to selector 1. PMIC5200 uses the same selector for SWD.
            railName = selector switch
            {
                0x00 => standardClient ? "VDD (SWA)" : "SWA",
                0x01 => client ? "SWD" : "SWB",
                0x02 => standardClient ? "VDDQ (SWB)" : client ? "SWB" : "SWC",
                0x03 => standardClient ? "VPP (SWC)" : client ? "SWC" : "SWD",
                0x04 => "SWE",
                0x05 => "VIN",
                0x06 => "VIN_MGMT",
                0x07 => "VBIAS",
                0x08 => "1.8V VOUT",
                0x09 => "1.0V VOUT",
                0x0A => "SWF",
                0x0F => "VBIAS",
                _    => null,
            };

            voltsPerStep = selector switch
            {
                0x05         => 0.070,
                0x07 or 0x0F => 0.025,
                _            => 0.015,
            };

            return railName != null;
        }

        #endregion
    }
}
