// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Driver.Interop.Enums;
using BlackSharp.Hardware.Abstractions.Units;
using BlackSharp.Hardware.EmbeddedController.Interfaces;
using BlackSharp.Hardware.EmbeddedController.Reader;
using BlackSharp.Hardware.Localization;
using BlackSharp.Hardware.SuperIO.Access;
using BlackSharp.Hardware.SuperIO.Identity;
using BlackSharp.Hardware.SuperIO.Models;

namespace BlackSharp.Hardware.EmbeddedController.Provider
{
    /// <summary>
    /// Provides Dell BIOS embedded controller sensor services to the hardware monitoring pipeline.
    /// </summary>
    public class DellBiosEmbeddedControllerSensorProvider : IEmbeddedControllerSensorProvider
    {
        #region Fields

        /// <summary>
        /// Defines the fixed register status value used by this component.
        /// </summary>
        private const byte  RegisterStatus            = 0x82;

        /// <summary>
        /// Defines the fixed register command value used by this component.
        /// </summary>
        internal const byte RegisterCommand           = 0x82;

        /// <summary>
        /// Defines the fixed register argument 0 value used by this component.
        /// </summary>
        internal const byte RegisterArgument0         = 0x84;

        /// <summary>
        /// Defines the fixed register argument 1 value used by this component.
        /// </summary>
        internal const byte RegisterArgument1         = 0x85;

        /// <summary>
        /// Defines the fixed register argument 2 value used by this component.
        /// </summary>
        internal const byte RegisterArgument2         = 0x86;

        /// <summary>
        /// Defines the fixed register argument 3 value used by this component.
        /// </summary>
        internal const byte RegisterArgument3         = 0x87;

        /// <summary>
        /// Defines the fixed register argument 4 value used by this component.
        /// </summary>
        internal const byte RegisterArgument4         = 0x88;

        /// <summary>
        /// Defines the fixed register temperature status value used by this component.
        /// </summary>
        private const byte  RegisterTemperatureStatus = 0x8A;

        /// <summary>
        /// Defines the fixed command fan available value used by this component.
        /// </summary>
        private const byte  CommandFanAvailable      = 0x00;

        /// <summary>
        /// Defines the fixed command fan read divisor RPM value used by this component.
        /// </summary>
        private const byte  CommandFanReadDivisorRpm = 0x02;

        /// <summary>
        /// Defines the fixed command fan read direct RPM value used by this component.
        /// </summary>
        private const byte  CommandFanReadDirectRpm  = 0x20;

        /// <summary>
        /// Defines the fixed command temperature read value used by this component.
        /// </summary>
        private const byte  CommandTemperatureRead   = 0x2C;

        /// <summary>
        /// Defines the fixed command execute value used by this component.
        /// </summary>
        internal const byte CommandExecute           = 0x2E;

        /// <summary>
        /// Defines the fixed unavailable value used by this component.
        /// </summary>
        private const byte Unavailable               = 0xFF;

        /// <summary>
        /// Defines the fixed wait retries value used by this component.
        /// </summary>
        private const int  WaitRetries               = 250;

        /// <summary>
        /// Defines the expected size of fan count.
        /// </summary>
        internal const int FanCount                  = 3;

        /// <summary>
        /// Defines the expected size of temperature count.
        /// </summary>
        private const int  TemperatureCount          = 10;

        /// <summary>
        /// Synchronizes access to state shared by concurrent operations.
        /// </summary>
        private const int  FanRpmClock               = 0x780000;

        /// <summary>
        /// Defines the stable prefix used when creating sensor ID prefix identifiers.
        /// </summary>
        internal const string SensorIDPrefix         = "DELL.EC";

        /// <summary>
        /// Stores the known fan names entries used by this component.
        /// </summary>
        private static readonly LocalizedSensorName[] s_fanNames =
        {
            new LocalizedSensorName(SensorNameKey.CpuFan),
            new LocalizedSensorName(SensorNameKey.GpuFanNumber, 1),
            new LocalizedSensorName(SensorNameKey.GpuFanNumber, 2),
        };

        #endregion

        #region Public

        /// <inheritdoc/>
        public bool Supports(MainboardChipDevice chip)
        {
            return chip.Identity.Vendor == MainboardChipVendor.DellBiosEmbeddedController
                && chip.Info.AccessKind == MainboardChipAccessKind.BiosInterface;
        }

        /// <inheritdoc/>
        public IReadOnlyList<MainboardSensorReading> ReadSensors(
            IMainboardChipAccess access,
            MainboardIdentity mainboard,
            MainboardChipDevice chip,
            EmbeddedControllerReaderOptions options)
        {
            return ReadSensors(access, chip);
        }

        /// <summary>
        /// Reads sensors from the underlying device or platform.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <returns>The sensors entries read from the underlying device or platform.</returns>
        public IReadOnlyList<MainboardSensorReading> ReadSensors(IMainboardChipAccess access, MainboardChipDevice chip)
        {
            var readings = new List<MainboardSensorReading>();

            ReadTemperatures(access, chip, readings);

            ReadFans(access, chip, readings);

            return readings;
        }

        #endregion

        #region Internal

        /// <summary>
        /// Attempts to read fan availability.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <param name="fanIndex">The fan index used by the operation.</param>
        /// <param name="availability">When this method returns, contains the availability result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        internal static bool TryReadFanAvailability(
            IMainboardChipAccess access,
            MainboardChipDevice chip,
            int fanIndex,
            out byte availability)
        {
            availability = Unavailable;

            if (!WaitReady(access, chip))
            {
                return false;
            }

            // Arguments must be written before the execute register, then the mailbox must return to idle before its
            // response byte is valid.
            if (!TryWriteRuntimeByte(access, chip, RegisterArgument0, CommandFanAvailable)
             || !TryWriteRuntimeByte(access, chip, RegisterArgument1, (byte)fanIndex)
             || !TryWriteRuntimeByte(access, chip, RegisterCommand  , CommandExecute)
             || !WaitReady(access, chip)
             || !TryReadRuntimeByte(access, chip, RegisterArgument0, out availability))
            {
                availability = Unavailable;

                return false;
            }

            return true;
        }

        /// <summary>
        /// Waits for ready.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        internal static bool WaitReady(IMainboardChipAccess access, MainboardChipDevice chip)
        {
            // Leave a millisecond between status reads so firmware has time to service the command without a hot spin.
            for (int i = 0; i < WaitRetries; ++i)
            {
                if (TryReadRuntimeByte(access, chip, RegisterStatus, out var status) && status == 0)
                {
                    return true;
                }

                System.Threading.Thread.Sleep(1);
            }

            return false;
        }

        /// <summary>
        /// Attempts to write runtime byte.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <param name="registerIndex">The register index used by the operation.</param>
        /// <param name="value">The value to write to the target device or register.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        internal static bool TryWriteRuntimeByte(
            IMainboardChipAccess access,
            MainboardChipDevice chip,
            byte registerIndex,
            byte value)
        {
            try
            {
                return access.TryWriteRegister(chip.Index, MainboardChipRegisterSpace.Runtime, registerIndex, value, 0, MainboardChipRegisterAccessFlags.None, out _);
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// Determines whether fan available.
        /// </summary>
        /// <param name="availability">The availability used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        internal static bool IsFanAvailable(byte availability)
        {
            return availability != 0 && availability != Unavailable;
        }

        /// <summary>
        /// Creates fan ID.
        /// </summary>
        /// <param name="fanIndex">The fan index used by the operation.</param>
        /// <returns>A new fan ID instance.</returns>
        internal static string CreateFanID(int fanIndex)
        {
            return $"{SensorIDPrefix}.FAN{fanIndex + 1}";
        }

        /// <summary>
        /// Retrieves fan name.
        /// </summary>
        /// <param name="fanIndex">The fan index used by the operation.</param>
        /// <returns>The requested fan name.</returns>
        internal static string GetFanName(int fanIndex)
        {
            return fanIndex >= 0 && fanIndex < s_fanNames.Length
                 ? s_fanNames[fanIndex].Text
                 : SensorNameTranslation.GetText(SensorNameKey.FanNumber, fanIndex + 1);
        }

        #endregion

        #region Private

        /// <summary>
        /// Reads temperatures from the underlying device or platform.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <param name="readings">The readings used by the operation.</param>
        private static void ReadTemperatures(IMainboardChipAccess access, MainboardChipDevice chip, List<MainboardSensorReading> readings)
        {
            // Individual temperature slots are optional; a failed slot does not invalidate the rest of the controller.
            for (int index = 0; index < TemperatureCount; ++index)
            {
                if (!TryReadTemperature(access, chip, index, out var raw))
                {
                    continue;
                }

                readings.Add(MainboardSensorReading.Create(
                    chip,
                    MainboardSensorType.Temperature,
                    $"{SensorIDPrefix}.TEMP{index + 1}",
                    SensorNameTranslation.GetText(SensorNameKey.TemperatureNumber, index + 1),
                    CreateEncodedRegister(CommandTemperatureRead, index),
                    raw,
                    raw,
                    HardwareUnits.Celsius));
            }
        }

        /// <summary>
        /// Reads fans from the underlying device or platform.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <param name="readings">The readings used by the operation.</param>
        private static void ReadFans(IMainboardChipAccess access, MainboardChipDevice chip, List<MainboardSensorReading> readings)
        {
            // Availability and RPM encoding vary per slot, so probe each fan independently.
            for (int fanIndex = 0; fanIndex < FanCount; ++fanIndex)
            {
                if (!TryReadFanRpm(access, chip, fanIndex, out var rpm, out var raw, out var command))
                {
                    continue;
                }

                readings.Add(MainboardSensorReading.Create(
                    chip,
                    MainboardSensorType.Fan,
                    CreateFanID(fanIndex),
                    GetFanName(fanIndex),
                    CreateEncodedRegister(command, fanIndex),
                    raw,
                    rpm,
                    HardwareUnits.RevolutionsPerMinute));
            }
        }

        /// <summary>
        /// Attempts to read temperature.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <param name="temperatureIndex">The temperature index used by the operation.</param>
        /// <param name="temperature">When this method returns, contains the temperature result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryReadTemperature(IMainboardChipAccess access, MainboardChipDevice chip, int temperatureIndex, out byte temperature)
        {
            temperature = 0;

            if (!WaitReady(access, chip))
            {
                return false;
            }

            if (!TryWriteRuntimeByte(access, chip, RegisterArgument0, (byte)(temperatureIndex + 1))
             || !TryWriteRuntimeByte(access, chip, RegisterCommand, CommandTemperatureRead)
             || !WaitReady(access, chip)
             || !TryReadRuntimeByte(access, chip, RegisterTemperatureStatus, out var status)
             || status == Unavailable
             || !TryReadRuntimeByte(access, chip, RegisterArgument1, out var raw)
             || raw == Unavailable)
            {
                return false;
            }

            temperature = raw;

            return raw < 128;
        }

        /// <summary>
        /// Attempts to read fan RPM.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <param name="fanIndex">The fan index used by the operation.</param>
        /// <param name="rpm">When this method returns, contains the RPM result.</param>
        /// <param name="raw">When this method returns, contains the raw result.</param>
        /// <param name="command">When this method returns, contains the command result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryReadFanRpm(IMainboardChipAccess access, MainboardChipDevice chip, int fanIndex, out double rpm, out ushort raw, out byte command)
        {
            rpm     = 0;
            raw     = 0;
            command = CommandFanReadDivisorRpm;

            if (!TryReadFanAvailability(access, chip, fanIndex, out var availability) || !IsFanAvailable(availability))
            {
                return false;
            }

            if (TryReadFanDivisorRpm(access, chip, fanIndex, out rpm, out raw))
            {
                return true;
            }

            // Newer firmware returns RPM directly when the legacy clock/divisor command is unsupported.
            command = CommandFanReadDirectRpm;

            return TryReadFanDirectRpm(access, chip, fanIndex, out rpm, out raw);
        }

        /// <summary>
        /// Attempts to read fan divisor RPM.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <param name="fanIndex">The fan index used by the operation.</param>
        /// <param name="rpm">When this method returns, contains the RPM result.</param>
        /// <param name="raw">When this method returns, contains the raw result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryReadFanDivisorRpm(IMainboardChipAccess access, MainboardChipDevice chip, int fanIndex, out double rpm, out ushort raw)
        {
            rpm = 0;
            raw = 0;

            if (!TryExecuteFanReadCommand(access, chip, CommandFanReadDivisorRpm, fanIndex, out var low, out var high))
            {
                return false;
            }

            raw = (ushort)((high << 8) | low);

            if (low == 0 || high == 0)
            {
                return false;
            }

            // Legacy Dell firmware returns a period divisor split across both response bytes.
            rpm = FanRpmClock / (double)(low * high);

            return rpm > 0;
        }

        /// <summary>
        /// Attempts to read fan direct RPM.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <param name="fanIndex">The fan index used by the operation.</param>
        /// <param name="rpm">When this method returns, contains the RPM result.</param>
        /// <param name="raw">When this method returns, contains the raw result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryReadFanDirectRpm(IMainboardChipAccess access, MainboardChipDevice chip, int fanIndex, out double rpm, out ushort raw)
        {
            rpm = 0;
            raw = 0;

            if (!TryExecuteFanReadCommand(access, chip, CommandFanReadDirectRpm, fanIndex, out var low, out var high))
            {
                return false;
            }

            raw = (ushort)(low | (high << 8));

            if (raw == 0 || raw == ushort.MaxValue)
            {
                return false;
            }

            rpm = raw;

            return true;
        }

        /// <summary>
        /// Attempts to execute fan read command.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <param name="command">The command used by the operation.</param>
        /// <param name="fanIndex">The fan index used by the operation.</param>
        /// <param name="low">When this method returns, contains the low result.</param>
        /// <param name="high">When this method returns, contains the high result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryExecuteFanReadCommand(
            IMainboardChipAccess access,
            MainboardChipDevice chip,
            byte command,
            int fanIndex,
            out byte low,
            out byte high)
        {
            low  = 0;
            high = 0;

            return WaitReady(access, chip)
                && TryWriteRuntimeByte(access, chip, RegisterArgument0, command)
                && TryWriteRuntimeByte(access, chip, RegisterArgument1, (byte)fanIndex)
                && TryWriteRuntimeByte(access, chip, RegisterCommand  , CommandExecute)
                && WaitReady(access, chip)
                && TryReadRuntimeByte(access, chip, RegisterArgument0, out low)
                && TryReadRuntimeByte(access, chip, RegisterArgument1, out high);
        }

        /// <summary>
        /// Attempts to read runtime byte.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <param name="registerIndex">The register index used by the operation.</param>
        /// <param name="value">When this method returns, contains the value result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryReadRuntimeByte(IMainboardChipAccess access, MainboardChipDevice chip, byte registerIndex, out byte value)
        {
            try
            {
                return access.TryReadRegister(chip.Index, MainboardChipRegisterSpace.Runtime, registerIndex, 0, MainboardChipRegisterAccessFlags.None, out value, out _);
            }
            catch
            {
                value = 0;

                return false;
            }
        }

        /// <summary>
        /// Creates encoded register.
        /// </summary>
        /// <param name="command">The command used by the operation.</param>
        /// <param name="index">The zero-based index of the target entry.</param>
        /// <returns>A new encoded register instance.</returns>
        private static ushort CreateEncodedRegister(byte command, int index)
        {
            return (ushort)((command << 8) | (byte)(index & 0xFF));
        }

        #endregion
    }
}
