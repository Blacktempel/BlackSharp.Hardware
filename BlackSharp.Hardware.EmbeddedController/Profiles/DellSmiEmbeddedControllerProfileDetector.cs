// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.EmbeddedController.Access;
using BlackSharp.Hardware.SuperIO.Access;
using BlackSharp.Hardware.SuperIO.Identity;
using HardwareLog = BlackSharp.Hardware.Abstractions.Logging.HardwareAssemblyLog<BlackSharp.Hardware.EmbeddedController.Provider.EmbeddedControllerHardwareProvider>;

namespace BlackSharp.Hardware.EmbeddedController.Profiles
{
    /// <summary>
    /// Detects Dell SMI embedded-controller profiles for the hardware monitoring system.
    /// </summary>
    internal static class DellSmiEmbeddedControllerProfileDetector
    {
        #region Fields

        /// <summary>
        /// Defines the fixed profile ID value used by this component.
        /// </summary>
        internal const uint  ProfileID               = 0xF0EC0101;

        /// <summary>
        /// Defines the fixed probe command value used by this component.
        /// </summary>
        private const ushort ProbeCommand            = 0xFEA3;

        /// <summary>
        /// Defines the fixed temperature value command value used by this component.
        /// </summary>
        private const ushort TemperatureValueCommand = 0x10A3;

        /// <summary>
        /// Defines the fixed fan availability command value used by this component.
        /// </summary>
        private const ushort FanAvailabilityCommand  = 0x00A3;

        #endregion

        #region Internal

        /// <summary>
        /// Attempts to select profile.
        /// </summary>
        /// <param name="mainboard">The mainboard used by the operation.</param>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <param name="smiAccess">The SMI access used by the operation.</param>
        /// <param name="profileIDs">The profile IDs used by the operation.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        internal static bool TrySelectProfile(
            MainboardIdentity mainboard,
            MainboardChipDevice chip,
            ISmiCallAccess smiAccess,
            IDictionary<uint, uint> profileIDs)
        {
            if (mainboard == null
             || chip == null
             || smiAccess == null
             || profileIDs == null
             || profileIDs.ContainsKey(chip.Index)
             || !IsSupportedMainboard(mainboard))
            {
                return false;
            }

            // Firmware generations expose different subsets of Dell's SMI interface. Any harmless discovery command is
            // sufficient evidence that the profile can communicate with this board.
            if (!smiAccess.TryExecuteSmiCall(ProbeCommand           , 0, out _)
             && !smiAccess.TryExecuteSmiCall(TemperatureValueCommand, 0, out _)
             && !smiAccess.TryExecuteSmiCall(FanAvailabilityCommand , 0, out _))
            {
                return false;
            }

            // Cache by chip index so later sensor and fan-control passes make the same profile decision.
            profileIDs[chip.Index] = ProfileID;

            HardwareLog.Debug(
                $"Dell/Alienware SMI embedded-controller profile selected for chip #{chip.Index}: " +
                $"mainboard='{mainboard.ProductName}', profile=0x{ProfileID:X8}.");

            return true;
        }

        #endregion

        #region Private

        /// <summary>
        /// Determines whether the supplied collection contains the requested value.
        /// </summary>
        /// <param name="value">The value to use for contains.</param>
        /// <param name="expected">The expected used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool Contains(string value, string expected)
        {
            return !string.IsNullOrWhiteSpace(value)
                && value.IndexOf(expected, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        /// <summary>
        /// Determines whether supported mainboard.
        /// </summary>
        /// <param name="mainboard">The mainboard used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool IsSupportedMainboard(MainboardIdentity mainboard)
        {
            return Contains(mainboard.Manufacturer, "Dell")
                || Contains(mainboard.Manufacturer, "Alienware")
                || Contains(mainboard.ProductName , "Dell")
                || Contains(mainboard.ProductName , "Alienware")
                || Contains(mainboard.ProductName , "Aurora");
        }

        #endregion
    }
}
