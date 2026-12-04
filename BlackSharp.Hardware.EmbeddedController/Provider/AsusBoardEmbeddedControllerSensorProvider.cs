// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Driver.Interop.Enums;
using BlackSharp.Driver.Synchronization;
using BlackSharp.Hardware.Abstractions.Units;
using BlackSharp.Hardware.EmbeddedController.Interfaces;
using BlackSharp.Hardware.EmbeddedController.Reader;
using BlackSharp.Hardware.Localization;
using BlackSharp.Hardware.SuperIO.Access;
using BlackSharp.Hardware.SuperIO.Identity;
using BlackSharp.Hardware.SuperIO.Models;
using System.ComponentModel;
using Channel = BlackSharp.Hardware.EmbeddedController.Provider.AsusBoardEmbeddedControllerChannel;
using Family = BlackSharp.Hardware.EmbeddedController.Provider.AsusBoardEmbeddedControllerFamily;

namespace BlackSharp.Hardware.EmbeddedController.Provider
{
    /// <summary>
    /// Reads the board-specific ASUS EC channels exposed through the standard ACPI EC transport.
    /// </summary>
    public sealed class AsusBoardEmbeddedControllerSensorProvider : IEmbeddedControllerSensorProvider
    {
        #region Fields

        /// <summary>
        /// Identifies the generic ACPI EC chip published by the native drivers.
        /// </summary>
        private const uint AcpiEcRawChipID = 0x41435049;

        /// <summary>
        /// Identifies the EC register used to select a bank.
        /// </summary>
        private const byte AcpiEcBankSelectRegister = 0xFF;

        /// <summary>
        /// Contains the verified board identities and their available EC channels.
        /// </summary>
        private static readonly AsusBoardEmbeddedControllerProfile[] s_boards =
        {
            new("PRIME X470-PRO"                  , Family.Amd400  , Channel.Chipset | Channel.CPU |                      Channel.Motherboard | Channel.VRM |                                        Channel.CPUOptionalFan |                                                                               Channel.CPUCurrent | Channel.CPUVoltage                                                            ),
            new("PRIME X570-PRO"                  , Family.Amd500  , Channel.Chipset | Channel.CPU |                      Channel.Motherboard | Channel.VRM | Channel.TSensor |                                                                Channel.ChipsetFan                                                                                                                                              ),
            new("PROART X570-CREATOR WIFI"        , Family.Amd500  , Channel.Chipset | Channel.CPU |                      Channel.Motherboard | Channel.VRM | Channel.TSensor |                      Channel.CPUOptionalFan |                                                                               Channel.CPUCurrent | Channel.CPUVoltage                                                            ),
            new("PRO WS X570-ACE"                 , Family.Amd500  , Channel.Chipset | Channel.CPU |                      Channel.Motherboard | Channel.VRM |                                                                                  Channel.ChipsetFan |                                         Channel.CPUCurrent | Channel.CPUVoltage                                                            ),
            new("ROG CROSSHAIR VIII HERO"         , Family.Amd500  , Channel.Chipset | Channel.CPU |                      Channel.Motherboard | Channel.VRM | Channel.TSensor |                      Channel.CPUOptionalFan |                  Channel.ChipsetFan |                     Channel.WaterFlow | Channel.CPUCurrent | Channel.CPUVoltage | Channel.WaterIn | Channel.WaterOut                       ),
            new("ROG CROSSHAIR VIII HERO (WI-FI)" , Family.Amd500  , Channel.Chipset | Channel.CPU |                      Channel.Motherboard | Channel.VRM | Channel.TSensor |                      Channel.CPUOptionalFan |                  Channel.ChipsetFan |                     Channel.WaterFlow | Channel.CPUCurrent | Channel.CPUVoltage | Channel.WaterIn | Channel.WaterOut                       ),
            new("ROG CROSSHAIR VIII FORMULA"      , Family.Amd500  , Channel.Chipset | Channel.CPU |                      Channel.Motherboard | Channel.VRM | Channel.TSensor |                      Channel.CPUOptionalFan |                  Channel.ChipsetFan |                     Channel.WaterFlow | Channel.CPUCurrent | Channel.CPUVoltage | Channel.WaterIn | Channel.WaterOut                       ),
            new("ROG CROSSHAIR VIII DARK HERO"    , Family.Amd500  , Channel.Chipset | Channel.CPU |                      Channel.Motherboard | Channel.VRM | Channel.TSensor |                      Channel.CPUOptionalFan |                                                           Channel.WaterFlow | Channel.CPUCurrent | Channel.CPUVoltage | Channel.WaterIn | Channel.WaterOut                       ),
            new("ROG CROSSHAIR VIII IMPACT"       , Family.Amd500  , Channel.Chipset | Channel.CPU |                      Channel.Motherboard | Channel.VRM | Channel.TSensor |                                                                Channel.ChipsetFan |                                         Channel.CPUCurrent | Channel.CPUVoltage                                                            ),
            new("ROG STRIX B550-E GAMING"         , Family.Amd500  , Channel.Chipset | Channel.CPU |                      Channel.Motherboard | Channel.VRM | Channel.TSensor |                      Channel.CPUOptionalFan                                                                                                                                                                                    ),
            new("ROG STRIX B550-I GAMING"         , Family.Amd500  , Channel.Chipset | Channel.CPU |                      Channel.Motherboard | Channel.VRM | Channel.TSensor |                                               Channel.VRMFan |                                                              Channel.CPUCurrent | Channel.CPUVoltage                                                            ),
            new("ROG STRIX X570-E GAMING"         , Family.Amd500  , Channel.Chipset | Channel.CPU |                      Channel.Motherboard | Channel.VRM | Channel.TSensor |                                                                Channel.ChipsetFan |                                         Channel.CPUCurrent | Channel.CPUVoltage                                                            ),
            new("ROG STRIX X570-E GAMING WIFI II" , Family.Amd500  , Channel.Chipset | Channel.CPU |                      Channel.Motherboard | Channel.VRM | Channel.TSensor                                                                                                                                                                                                                                  ),
            new("ROG STRIX X570-F GAMING"         , Family.Amd500  , Channel.Chipset | Channel.CPU |                      Channel.Motherboard |               Channel.TSensor |                                                                Channel.ChipsetFan                                                                                                                                              ),
            new("ROG STRIX X570-I GAMING"         , Family.Amd500  , Channel.Chipset |                                                          Channel.VRM | Channel.TSensor |                                               Channel.VRMFan | Channel.ChipsetFan |                                         Channel.CPUCurrent | Channel.CPUVoltage                                                            ),
            new("ROG CROSSHAIR X670E EXTREME"     , Family.Amd600  ,                                                                                                                                 Channel.CPUOptionalFan |                                                                                                                         Channel.WaterIn | Channel.WaterOut                       ),
            new("ROG CROSSHAIR X670E HERO"        , Family.Amd600  ,                                                                                                                                 Channel.CPUOptionalFan |                                                                                                                         Channel.WaterIn | Channel.WaterOut                       ),
            new("ROG CROSSHAIR X670E GENE"        , Family.Amd600  ,                                                                                                                                 Channel.CPUOptionalFan |                                                                                                                         Channel.WaterIn | Channel.WaterOut                       ),
            new("ROG STRIX X670E-E GAMING WIFI"   , Family.Amd600  ,                                                                                                                                 Channel.CPUOptionalFan |                                                                                                                         Channel.WaterIn | Channel.WaterOut                       ),
            new("ROG STRIX X670E-F GAMING WIFI"   , Family.Amd600  ,                                                                                                                                 Channel.CPUOptionalFan |                                                                                                                         Channel.WaterIn | Channel.WaterOut                       ),
            new("ROG STRIX B850-E GAMING WIFI"    , Family.Amd800  ,                                 Channel.CPUPackage |                       Channel.VRM |                   Channel.TSensorAlt                                                                                                                                                                                                             ),
            new("ROG CROSSHAIR X870E DARK HERO"   , Family.Amd800  ,                                                                                          Channel.TSensor                                                                                                                                                                                                                                  ),
            new("ROG CROSSHAIR X870E HERO BTF"    , Family.Amd800  ,                   Channel.CPU | Channel.CPUPackage | Channel.Motherboard | Channel.VRM | Channel.TSensor |                      Channel.CPUOptionalFan                                                                                                                                                                                    ),
            new("ROG CROSSHAIR X870E HERO"        , Family.Amd800  ,                   Channel.CPU | Channel.CPUPackage | Channel.Motherboard | Channel.VRM | Channel.TSensor |                      Channel.CPUOptionalFan                                                                                                                                                                                    ),
            new("TUF GAMING X870-PLUS WIFI"       , Family.Amd800  ,                                                                            Channel.VRM |                                        Channel.CPUOptionalFan                                                                                                                                                                                    ),
            new("ROG STRIX X870E-E GAMING WIFI"   , Family.Amd800  ,                   Channel.CPU | Channel.CPUPackage | Channel.Motherboard | Channel.VRM |                                        Channel.CPUOptionalFan                                                                                                                                                                                    ),
            new("ROG STRIX X870-I GAMING WIFI"    , Family.Amd800  ,                   Channel.CPU | Channel.CPUPackage | Channel.Motherboard | Channel.VRM                                                                                                                                                                                                                                                    ),
            new("Z170-A"                          , Family.Intel100, Channel.Chipset |                                                                        Channel.TSensor |                                                                                     Channel.WaterPump |                     Channel.CPUCurrent | Channel.CPUVoltage                                                            ),
            new("Z170 PRO GAMING"                 , Family.Intel100, Channel.Chipset |                                                          Channel.VRM | Channel.TSensor                                                                                                                                                                                                                                  ),
            new("ROG STRIX Z390-E GAMING"         , Family.Intel300, Channel.Chipset |                                                          Channel.VRM | Channel.TSensor |                      Channel.CPUOptionalFan                                                                                                                                                                                    ),
            new("ROG STRIX Z390-F GAMING"         , Family.Intel300, Channel.Chipset |                                                          Channel.VRM | Channel.TSensor |                      Channel.CPUOptionalFan                                                                                                                                                                                    ),
            new("ROG STRIX Z390-I GAMING"         , Family.Intel300, Channel.Chipset |                                                          Channel.VRM | Channel.TSensor                                                                                                                                                                                                                                  ),
            new("ROG MAXIMUS XI FORMULA"          , Family.Intel300, Channel.Chipset |                                                          Channel.VRM | Channel.TSensor |                      Channel.CPUOptionalFan |                                                                                                                         Channel.WaterIn | Channel.WaterOut                       ),
            new("ROG STRIX Z370-G GAMING"         , Family.Intel370, Channel.Chipset |                                                                        Channel.TSensor |                      Channel.CPUOptionalFan |                                       Channel.WaterPump                                                                                                                          ),
            new("ROG MAXIMUS XII FORMULA"         , Family.Intel400,                                                                            Channel.VRM | Channel.TSensor |                                                                                                         Channel.WaterFlow |                                           Channel.WaterIn | Channel.WaterOut                       ),
            new("ROG MAXIMUS XII HERO (WI-FI)"    , Family.Intel400, Channel.Chipset |                                                          Channel.VRM | Channel.TSensor |                      Channel.CPUOptionalFan |                                                           Channel.WaterFlow | Channel.CPUCurrent |                      Channel.WaterIn | Channel.WaterOut                       ),
            new("ROG STRIX Z690-A GAMING WIFI D4" , Family.Intel600,                                                                            Channel.VRM | Channel.TSensor                                                                                                                                                                                                                                  ),
            new("ROG STRIX Z690-G GAMING WIFI"    , Family.Intel600,                                                                            Channel.VRM | Channel.TSensor                                                                                                                                                                                                                                  ),
            new("ROG MAXIMUS Z690 HERO"           , Family.Intel600,                                                                                          Channel.TSensor |                                                                                                         Channel.WaterFlow |                                           Channel.WaterIn | Channel.WaterOut                       ),
            new("ROG MAXIMUS Z690 FORMULA"        , Family.Intel600,                                                                            Channel.VRM | Channel.TSensor |                                                                                                         Channel.WaterFlow |                                           Channel.WaterIn | Channel.WaterOut | Channel.WaterBlockIn),
            new("ROG MAXIMUS Z690 EXTREME GLACIAL", Family.Intel600,                                                                            Channel.VRM |                                                                                                                           Channel.WaterFlow |                                           Channel.WaterIn | Channel.WaterOut | Channel.WaterBlockIn),
            new("PRIME Z690-A"                    , Family.Intel600,                                                                            Channel.VRM | Channel.TSensor                                                                                                                                                                                                                                  ),
            new("ROG MAXIMUS Z790 HERO"           , Family.Intel700,                                                                            Channel.VRM | Channel.TSensor |                      Channel.CPUOptionalFan |                                                           Channel.WaterFlow |                                           Channel.WaterIn | Channel.WaterOut                       ),
            new("ROG MAXIMUS Z790 DARK HERO"      , Family.Intel700,                                                                            Channel.VRM | Channel.TSensor |                      Channel.CPUOptionalFan |                                                           Channel.WaterFlow |                                           Channel.WaterIn | Channel.WaterOut                       ),
            new("ROG STRIX Z790-I GAMING WIFI"    , Family.Intel700,                                                                                          Channel.TSensor | Channel.TSensor2                                                                                                                                                                                                               ),
            new("ROG STRIX Z790-E GAMING WIFI"    , Family.Intel700,                                                                                                                                                                                                                                                                                  Channel.WaterIn                                          ),
            new("ROG STRIX Z790-E GAMING WIFI II" , Family.Intel700,                                                                            Channel.VRM | Channel.TSensor |                      Channel.CPUOptionalFan                                                                                                                                                                                    ),
            new("ROG MAXIMUS Z790 FORMULA"        , Family.Intel700,                                                                                                                                                                                                                                                                                  Channel.WaterIn | Channel.WaterOut                       ),
        };

        #endregion

        #region Public

        /// <inheritdoc/>
        public bool Supports(MainboardChipDevice chip)
        {
            return chip != null
                && chip.Identity.Vendor == MainboardChipVendor.AcpiEmbeddedController
                && chip.Info.AccessKind == MainboardChipAccessKind.AcpiEc
                && chip.Info.RawChipID == AcpiEcRawChipID
                && chip.Info.BankSelectRegister == AcpiEcBankSelectRegister
                && (chip.Info.Flags & MainboardChipFlags.HasBankedRuntimeIo) != 0;
        }

        /// <inheritdoc/>
        public IReadOnlyList<MainboardSensorReading> ReadSensors(
            IMainboardChipAccess access,
            MainboardIdentity mainboard,
            MainboardChipDevice chip,
            EmbeddedControllerReaderOptions options)
        {
            if (!Supports(chip) || mainboard == null || string.IsNullOrWhiteSpace(mainboard.ProductName)
             || (mainboard.Manufacturer?.IndexOf("ASUS", StringComparison.OrdinalIgnoreCase) ?? -1) < 0
             || options?.ProfileIDs?.ContainsKey(chip.Index) == true)
            {
                return Array.Empty<MainboardSensorReading>();
            }

            // Only harmless brand and punctuation variants are accepted; the complete model must match.
            foreach (var board in s_boards)
            {
                if (!board.Matches(mainboard.ProductName))
                {
                    continue;
                }

                if (!DriverHardwareAccessMutexes.TryAcquireEmbeddedControllerAccess(out var guard))
                {
                    return Array.Empty<MainboardSensorReading>();
                }

                using (guard)
                {
                    return ReadBoardSensors(access, mainboard, chip, board.Family, board.Channels);
                }
            }

            return Array.Empty<MainboardSensorReading>();
        }

        #endregion

        #region Private

        /// <summary>
        /// Reads only the channels verified for a particular board model.
        /// </summary>
        /// <param name="access">The EC register access.</param>
        /// <param name="mainboard">The detected board identity.</param>
        /// <param name="chip">The generic ACPI EC chip.</param>
        /// <param name="family">The board register layout.</param>
        /// <param name="channels">The channels exposed by this board.</param>
        /// <returns>Successfully decoded channel readings.</returns>
        private static IReadOnlyList<MainboardSensorReading> ReadBoardSensors(
            IMainboardChipAccess access,
            MainboardIdentity mainboard,
            MainboardChipDevice chip,
            Family family,
            Channel channels)
        {
            var readings = new List<MainboardSensorReading>();

            // The EC register layout is not consistent between board families, so each channel must be verified individually.
            foreach (Channel channel in Enum.GetValues(typeof(Channel)))
            {
                if ((channels & channel) == 0 || !TryGetRegister(family, channel, out var register))
                {
                    continue;
                }

                try
                {
                    var type = GetSensorType(channel);

                    var isWord = type == MainboardSensorType.Fan || type == MainboardSensorType.Flow || channel == Channel.CPUVoltage;

                    if (!TryReadByte(access, chip, register, out var high))
                    {
                        continue;
                    }

                    byte low = 0;
                    if (isWord && !TryReadByte(access, chip, (ushort)(register + 1), out low))
                    {
                        continue;
                    }

                    var raw = isWord ? (uint)((high << 8) | low) : high;

                    var decoded = isWord ? unchecked((short)raw)
                        : type == MainboardSensorType.Temperature ? unchecked((sbyte)raw) : (int)raw;

                    // An unconnected thermistor reports -40; negative speeds and voltages are not physical readings.
                    if ((type == MainboardSensorType.Temperature && decoded == -40)
                     || (type != MainboardSensorType.Temperature && decoded < 0))
                    {
                        continue;
                    }

                    var factor = channel == Channel.CPUVoltage ? 0.001
                        : channel == Channel.WaterFlow ? (family == Family.Intel700 ? 1.0 / 42 : 60.0 / 42)
                        : 1.0;

                    var reading = MainboardSensorReading.Create(
                        chip,
                        type,
                        $"EC.ASUS.{channel}",
                        GetSensorName(channel),
                        register,
                        raw,
                        decoded * factor,
                        GetUnit(type));

                    reading.ProfileName = "ASUS EC";
                    reading.BoardVendor = mainboard.Manufacturer;
                    reading.BoardName   = mainboard.ProductName;

                    readings.Add(reading);
                }
                catch (Exception exception)
                    when (exception is IOException
                       || exception is InvalidOperationException
                       || exception is Win32Exception)
                {
                    // A failed optional EC register must not hide the other verified channels.
                }
            }

            return readings;
        }

        /// <summary>
        /// Reads one EC byte while the native driver selects and restores its bank atomically.
        /// </summary>
        /// <param name="access">The EC register access.</param>
        /// <param name="chip">The generic ACPI EC chip.</param>
        /// <param name="register">The sixteen-bit EC register address.</param>
        /// <param name="value">Receives the register byte on success.</param>
        /// <returns>Whether the register was read.</returns>
        private static bool TryReadByte(IMainboardChipAccess access, MainboardChipDevice chip, ushort register, out byte value)
        {
            return access.TryReadRegister(
                chip.Index,
                MainboardChipRegisterSpace.Runtime,
                (byte)register,
                (byte)(register >> 8),
                MainboardChipRegisterAccessFlags.UseBank,
                out value,
                out _);
        }

        /// <summary>
        /// Finds the family-specific address of a verified sensor channel.
        /// </summary>
        /// <param name="family">The board register layout.</param>
        /// <param name="channel">The requested channel.</param>
        /// <param name="register">The resulting EC register address.</param>
        /// <returns><see langword="true"/> when an address exists.</returns>
        private static bool TryGetRegister(Family family, Channel channel, out ushort register)
        {
            register = channel switch
            {
                Channel.Chipset        => 0x003A,
                Channel.CPU            => family == Family.Amd800 ? (ushort)0x0030 : (ushort)0x003B,
                Channel.CPUPackage     => 0x0031,
                Channel.Motherboard    => family == Family.Amd800 ? (ushort)0x0032 : (ushort)0x003C,
                Channel.VRM            => family == Family.Amd800 || family == Family.Intel700 ? (ushort)0x0033 : (ushort)0x003E,
                Channel.TSensor        => family == Family.Amd800 ? (ushort)0x0036 : family == Family.Intel700 ? (ushort)0x0109 : (ushort)0x003D,
                Channel.TSensorAlt     => 0x0035,
                Channel.TSensor2       => 0x0105,
                Channel.CPUOptionalFan => family == Family.Amd400 || family == Family.Intel370 ? (ushort)0x00BC : (ushort)0x00B0,
                Channel.VRMFan         => 0x00B2,
                Channel.ChipsetFan     => 0x00B4,
                Channel.WaterPump      => family == Family.Intel100 ? (ushort)0x00BC : (ushort)0x00BE,
                Channel.WaterFlow      => family == Family.Amd400 ? (ushort)0x00B4 : family == Family.Amd500 || family == Family.Intel700 ? (ushort)0x00BC : (ushort)0x00BE,
                Channel.CPUCurrent     => 0x00F4,
                Channel.CPUVoltage     => 0x00A2,
                Channel.WaterIn        => family == Family.Amd400 ? (ushort)0x010D : (ushort)0x0100,
                Channel.WaterOut       => family == Family.Amd400 ? (ushort)0x010B : (ushort)0x0101,
                Channel.WaterBlockIn   => 0x0102,
                _                      => 0,
            };

            return register != 0;
        }

        /// <summary>
        /// Determines the physical quantity represented by a channel.
        /// </summary>
        /// <param name="channel">The requested channel.</param>
        /// <returns>The sensor type.</returns>
        private static MainboardSensorType GetSensorType(Channel channel)
        {
            return channel switch
            {
                Channel.CPUOptionalFan
                    or Channel.VRMFan
                    or Channel.ChipsetFan
                    or Channel.WaterPump    => MainboardSensorType.Fan,
                Channel.WaterFlow           => MainboardSensorType.Flow,
                Channel.CPUCurrent          => MainboardSensorType.Current,
                Channel.CPUVoltage          => MainboardSensorType.Voltage,
                _                           => MainboardSensorType.Temperature,
            };
        }

        /// <summary>
        /// Gets the user-facing channel label.
        /// </summary>
        /// <param name="channel">The requested channel.</param>
        /// <returns>The channel label.</returns>
        private static string GetSensorName(Channel channel)
        {
            var key = channel switch
            {
                Channel.Chipset        => SensorNameKey.Chipset,
                Channel.CPU            => SensorNameKey.Cpu,
                Channel.CPUPackage     => SensorNameKey.CpuPackage,
                Channel.Motherboard    => SensorNameKey.Motherboard,
                Channel.VRM            => SensorNameKey.Vrm,
                Channel.TSensor        => SensorNameKey.TemperatureSensor1,
                Channel.TSensorAlt     => SensorNameKey.TemperatureSensor1,
                Channel.TSensor2       => SensorNameKey.TemperatureSensor2,
                Channel.CPUOptionalFan => SensorNameKey.CpuOptionalFan,
                Channel.VRMFan         => SensorNameKey.VrmHeatSinkFan,
                Channel.ChipsetFan     => SensorNameKey.ChipsetFan,
                Channel.WaterPump      => SensorNameKey.WaterPump,
                Channel.WaterFlow      => SensorNameKey.WaterFlow,
                Channel.CPUCurrent     => SensorNameKey.CpuCurrent,
                Channel.CPUVoltage     => SensorNameKey.CpuCoreVoltage,
                Channel.WaterIn        => SensorNameKey.WaterInlet,
                Channel.WaterOut       => SensorNameKey.WaterOutlet,
                Channel.WaterBlockIn   => SensorNameKey.WaterBlockInlet,
                _                      => throw new ArgumentOutOfRangeException(nameof(channel)),
            };

            // MainboardSensorReading resolves this invariant text for the active culture when its Name is accessed.
            return SensorNameTranslation.GetInvariantText(key);
        }

        /// <summary>
        /// Gets the established unit for a board sensor type.
        /// </summary>
        /// <param name="type">The sensor type.</param>
        /// <returns>The sensor unit.</returns>
        private static string GetUnit(MainboardSensorType type)
        {
            return type switch
            {
                MainboardSensorType.Temperature => HardwareUnits.Celsius,
                MainboardSensorType.Fan         => HardwareUnits.RevolutionsPerMinute,
                MainboardSensorType.Flow        => HardwareUnits.LitersPerMinute,
                MainboardSensorType.Current     => HardwareUnits.Amperes,
                MainboardSensorType.Voltage     => HardwareUnits.Volts,
                _                               => string.Empty,
            };
        }

        #endregion
    }
}
