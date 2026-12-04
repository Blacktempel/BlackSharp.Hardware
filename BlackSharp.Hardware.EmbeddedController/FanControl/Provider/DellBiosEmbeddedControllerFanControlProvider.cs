// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.EmbeddedController.Provider;
using BlackSharp.Hardware.Localization;
using BlackSharp.Hardware.SuperIO.Access;
using BlackSharp.Hardware.SuperIO.FanControl.Models;
using BlackSharp.Hardware.SuperIO.Provider;
using MainboardFanControlProvider = BlackSharp.Hardware.SuperIO.FanControl.Interfaces.IMainboardFanControlProvider<BlackSharp.Hardware.SuperIO.Access.IMainboardChipAccess, BlackSharp.Hardware.SuperIO.Access.MainboardChipDevice>;

namespace BlackSharp.Hardware.EmbeddedController.FanControl.Provider
{
    /// <summary>
    /// Provides Dell BIOS embedded controller fan control services to the hardware monitoring pipeline.
    /// </summary>
    public sealed class DellBiosEmbeddedControllerFanControlProvider :
        DellBiosEmbeddedControllerSensorProvider,
        ISuperIOSensorProvider,
        MainboardFanControlProvider
    {
        #region Fields

        /// <summary>
        /// Defines the fixed command fan set duty value used by this component.
        /// </summary>
        private const byte CommandFanSetDuty        = 0x01;

        /// <summary>
        /// Defines the fixed command fan manual duty mode value used by this component.
        /// </summary>
        private const byte CommandFanManualDutyMode = 0x03;

        /// <summary>
        /// Defines the fixed control family value used by this component.
        /// </summary>
        private const string ControlFamily   = "Dell BIOS EC direct mailbox";

        /// <summary>
        /// Gets the localized notice for the validated device-specific write path.
        /// </summary>
        private static string WriteSafetyNote => HardwareTextTranslation.GetText(HardwareTextKey.FanControlWritesLimited);

        #endregion

        #region Public

        /// <summary>
        /// Retrieves fan controls.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <returns>The requested fan controls entries.</returns>
        public IReadOnlyList<MainboardFanControlChannel> GetFanControls(IMainboardChipAccess access, MainboardChipDevice chip)
        {
            var channels = new List<MainboardFanControlChannel>();

            // Expose each Dell fan only when the BIOS interface reports a writable channel and valid speed levels.
            for (int fanIndex = 0; fanIndex < FanCount; ++fanIndex)
            {
                if (!TryReadFanAvailability(access, chip, fanIndex, out var availability) || !IsFanAvailable(availability))
                {
                    continue;
                }

                var channelID = CreateFanID(fanIndex);
                var name      = GetFanName(fanIndex);

                channels.Add(new MainboardFanControlChannel
                {
                    ChipIndex          = chip.Index,
                    Vendor             = chip.Identity.Vendor,
                    Chip               = chip.Identity.Chip,
                    VendorName         = chip.Identity.VendorName,
                    ChipName           = chip.Identity.ChipName,
                    ChannelID          = channelID,
                    SensorID           = channelID,
                    Name               = name,
                    ControlFamily      = ControlFamily,
                    WriteSafetyNote    = WriteSafetyNote,
                    ChannelIndex       = fanIndex,
                    ManualDutyRegister = RegisterArgument3,
                    CurrentMode        = MainboardFanControlMode.ManualDuty,
                    SupportedModes     = new[] { MainboardFanControlMode.ManualDuty },
                    Registers = new[]
                    {
                        new MainboardFanControlRegister
                        {
                            Name      = "Manual-duty mode argument",
                            ValueName = "Manual duty",
                            Register  = RegisterArgument2,
                            CanWrite  = true,
                        },
                        new MainboardFanControlRegister
                        {
                            Name      = "Manual-duty low byte",
                            ValueName = "Duty low",
                            Register  = RegisterArgument3,
                            CanWrite  = true,
                        },
                        new MainboardFanControlRegister
                        {
                            Name      = "Manual-duty high byte",
                            ValueName = "Duty high",
                            Register  = RegisterArgument4,
                            CanWrite  = true,
                        },
                    },
                    IsWriteRestricted = true,
                    CanSetManualDuty  = true,
                });
            }

            return channels;
        }

        /// <summary>
        /// Attempts to set manual fan duty.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <param name="channelID">The channel identifier.</param>
        /// <param name="duty">The duty used by the operation.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        public bool TrySetManualFanDuty(IMainboardChipAccess access, MainboardChipDevice chip, string channelID, byte duty)
        {
            if (!TryGetFanIndex(channelID, out var fanIndex) || fanIndex < 0 || fanIndex >= FanCount)
            {
                return false;
            }

            // Query availability immediately before the write because Dell firmware can hide a fan in the current power
            // or thermal mode even if it was present during discovery.
            if (!TryReadFanAvailability(access, chip, fanIndex, out var availability) || !IsFanAvailable(availability))
            {
                return false;
            }

            return TryWriteManualFanDuty(access, chip, fanIndex, duty);
        }

        /// <summary>
        /// Attempts to set automatic fan control.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <param name="channelID">The channel identifier.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        public bool TrySetAutomaticFanControl(IMainboardChipAccess access, MainboardChipDevice chip, string channelID)
        {
            return false;
        }

        #endregion

        #region Private

        /// <summary>
        /// Attempts to write manual fan duty.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <param name="fanIndex">The fan index used by the operation.</param>
        /// <param name="duty">The duty used by the operation.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryWriteManualFanDuty(IMainboardChipAccess access, MainboardChipDevice chip, int fanIndex, byte duty)
        {
            return WaitReady(access, chip)
                && TryWriteRuntimeByte(access, chip, RegisterArgument0, CommandFanSetDuty)
                && TryWriteRuntimeByte(access, chip, RegisterArgument1, (byte)fanIndex)
                && TryWriteRuntimeByte(access, chip, RegisterArgument2, CommandFanManualDutyMode)
                && TryWriteRuntimeByte(access, chip, RegisterArgument3, duty)
                && TryWriteRuntimeByte(access, chip, RegisterArgument4, 0)
                && TryWriteRuntimeByte(access, chip, RegisterCommand, CommandExecute)
                && WaitReady(access, chip);
        }

        /// <summary>
        /// Attempts to get fan index.
        /// </summary>
        /// <param name="channelID">The channel identifier.</param>
        /// <param name="fanIndex">When this method returns, contains the fan index result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryGetFanIndex(string channelID, out int fanIndex)
        {
            fanIndex = -1;

            if (string.IsNullOrWhiteSpace(channelID) || !channelID.StartsWith($"{SensorIDPrefix}.FAN", StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            var suffix = channelID.Substring($"{SensorIDPrefix}.FAN".Length);

            // Public sensor IDs are one-based for readability; the BIOS command interface addresses fans from zero.
            if (!int.TryParse(suffix, out var oneBased) || oneBased < 1)
            {
                return false;
            }

            fanIndex = oneBased - 1;

            return true;
        }

        #endregion
    }
}
