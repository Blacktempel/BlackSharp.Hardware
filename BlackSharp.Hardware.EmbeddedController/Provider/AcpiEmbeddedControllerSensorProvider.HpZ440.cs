// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions.Units;
using BlackSharp.Hardware.EmbeddedController.Access;
using BlackSharp.Hardware.EmbeddedController.Profiles;
using BlackSharp.Hardware.EmbeddedController.Reader;
using BlackSharp.Hardware.Localization;
using BlackSharp.Hardware.SuperIO.Access;
using BlackSharp.Hardware.SuperIO.Models;
using static BlackSharp.Hardware.EmbeddedController.Profiles.EmbeddedControllerProfileFactory;

namespace BlackSharp.Hardware.EmbeddedController.Provider
{
    /// <summary>
    /// Provides HP Z440 firmware-table sensor discovery and banked register access.
    /// </summary>
    public sealed partial class AcpiEmbeddedControllerSensorProvider
    {
        #region Fields

        /// <summary>
        /// Defines the primary physical address of the HP Z440 firmware sensor table.
        /// </summary>
        private const uint HpZ440PrimaryTableAddress           = 0xCBED0000;

        /// <summary>
        /// Defines the alternative table address used when the primary header is zero.
        /// </summary>
        private const uint HpZ440FallbackTableAddress          = 0xCBEF2000;

        /// <summary>
        /// Defines the number of bytes required for the complete firmware sensor table.
        /// </summary>
        private const int  HpZ440TableLength                    = 0xDD;

        /// <summary>
        /// Defines the number of status reads allowed for one mailbox request.
        /// </summary>
        private const int  HpZ440MailboxPollLimit              = 200;

        /// <summary>
        /// Defines the delay in milliseconds after a busy mailbox status.
        /// </summary>
        private const int  HpZ440MailboxPollDelayMilliseconds  = 1;

        /// <summary>
        /// Stores the optional wait implementation for HP mailbox polling.
        /// </summary>
        private readonly IEmbeddedControllerPollDelay _hpMailboxPollDelay;

        /// <summary>
        /// Stores the sensor name references in HP Z440 firmware slot order.
        /// </summary>
        private static readonly LocalizedSensorName[] s_hpZ440SensorNames =
        {
            new(SensorNameKey.CpuFanNumber              , 0),
            new(SensorNameKey.CpuFanNumber              , 1),
            new(SensorNameKey.RearChassisFanNumber      , 0),
            new(SensorNameKey.RearChassisFanNumber      , 1),
            new(SensorNameKey.FrontChassisFanNumber     , 0),
            new(SensorNameKey.FrontChassisFanNumber     , 1),
            new(SensorNameKey.MemoryFanNumber           , 0),
            new(SensorNameKey.MemoryFanNumber           , 1),
            new(SensorNameKey.MemoryFanNumber           , 2),
            new(SensorNameKey.MemoryFanNumber           , 3),
                SensorNameKey.AuxiliaryFan              ,
            new(SensorNameKey.CpuLiquidCoolingPumpNumber, 0),
            new(SensorNameKey.CpuLiquidCoolingPumpNumber, 1),
            new(SensorNameKey.CpuTemperatureNumber      , 0),
            new(SensorNameKey.CpuTemperatureNumber      , 1),
                SensorNameKey.SystemAmbientTemperature  ,
        };

        #endregion

        #region Private

        /// <summary>
        /// Resolves the sixteen firmware slots before accessing any HP sensor ports. No table is reused across chips
        /// or refreshes.
        /// </summary>
        /// <param name="access">The mainboard register access implementation.</param>
        /// <param name="options">The reader options containing optional external access.</param>
        /// <param name="chip">The detected embedded controller.</param>
        /// <param name="name">The name of the resolved sensor profile.</param>
        /// <returns>The resolved profile, or <see langword="null"/> if the complete table cannot be read.</returns>
        private static EmbeddedControllerProfile<AcpiEcDescriptor> ResolveHpZ440Profile(
            IMainboardChipAccess access,
            EmbeddedControllerReaderOptions options,
            MainboardChipDevice chip,
            string name)
        {
            var externalAccess = GetExternalAccess(access, options);

            if (externalAccess == null)
            {
                return null;
            }

            try
            {
                uint header = 0;

                // Read the header to determine whether the primary table is valid.
                for (int offset = 0; offset < sizeof(uint); ++offset)
                {
                    if (!TryReadHpZ440MemoryByte(externalAccess, chip, HpZ440PrimaryTableAddress + (uint)offset, out var value))
                    {
                        return null;
                    }

                    header |= (uint)value << (offset * 8);
                }

                var address = header == 0 ? HpZ440FallbackTableAddress : HpZ440PrimaryTableAddress;
                var table   = new byte[HpZ440TableLength];

                // Read the complete table into a local buffer before creating any descriptors.
                // This avoids leaving a partially usable profile behind if the table is inaccessible.
                for (int offset = 0; offset < table.Length; ++offset)
                {
                    if (!TryReadHpZ440MemoryByte(externalAccess, chip, address + (uint)offset, out table[offset]))
                    {
                        return null;
                    }
                }

                var descriptors = new List<AcpiEcDescriptor>();

                // Build a sensor descriptor for each firmware slot with a recognized type.
                for (int slot = 0; slot < s_hpZ440SensorNames.Length; ++slot)
                {
                    var offset = 0x7D + slot * 6;
                    var type   = table[offset];

                    if (type != 0 && type != 1)
                    {
                        continue;
                    }

                    var fan = type == 0;

                    descriptors.Add(new AcpiEcDescriptor(
                        fan ? MainboardSensorType.Fan : MainboardSensorType.Temperature,
                        $"{SensorIDPrefix}.{(fan ? "FAN" : "TEMP")}{slot + 1}",
                        s_hpZ440SensorNames[slot],
                        table[offset + 3],
                        table[offset + 2],
                        fan ? AcpiEcDecodeMode.HpZ440Fan : AcpiEcDecodeMode.HpZ440Temperature,
                        ushort.MaxValue,
                        1,
                        fan ? HardwareUnits.RevolutionsPerMinute : HardwareUnits.Celsius,
                        minimumRawValue: 0,
                        invalidRawValue: null,
                        externalAccessKind: table[offset + 1] == 0
                            ? AcpiEmbeddedControllerExternalAccessKind.PortIo
                            : AcpiEmbeddedControllerExternalAccessKind.VendorMailbox));
                }

                return RawChipProfile(name, ProfileHpZ440Workstation, descriptors.ToArray());
            }
            catch (Exception)
            {
                // An inaccessible firmware table must not leave a partially usable profile behind.
                return null;
            }
        }

        /// <summary>
        /// Uses the existing mapped-memory transport's high-address/low-register encoding.
        /// </summary>
        /// <param name="access">The external hardware access implementation.</param>
        /// <param name="chip">The detected embedded controller.</param>
        /// <param name="address">The physical address of the firmware byte.</param>
        /// <param name="value">When this method returns, contains the firmware byte.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryReadHpZ440MemoryByte(
            IAcpiEmbeddedControllerExternalAccess access,
            MainboardChipDevice chip,
            uint address,
            out byte value)
        {
            return access.TryReadEmbeddedControllerByte(
                chip,
                address >> 16,
                (ushort)address,
                0,
                AcpiEmbeddedControllerExternalAccessKind.MappedMemory,
                out value);
        }

        /// <summary>
        /// Reads one firmware-described sensor while keeping the bank and mailbox operations together.
        /// </summary>
        /// <param name="access">The mainboard register access implementation.</param>
        /// <param name="options">The reader options containing optional external access.</param>
        /// <param name="chip">The detected embedded controller.</param>
        /// <param name="descriptor">The firmware-derived sensor register and access configuration.</param>
        /// <param name="raw">When this method returns, contains the raw register value before conversion.</param>
        /// <param name="value">When this method returns, contains RPM or temperature in degrees Celsius.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private bool TryReadHpZ440Sensor(
            IMainboardChipAccess access,
            EmbeddedControllerReaderOptions options,
            MainboardChipDevice chip,
            AcpiEcDescriptor descriptor,
            out uint raw,
            out double value)
        {
            raw   = 0;
            value = 0;

            var externalAccess = GetExternalAccess(access, options);

            if (externalAccess == null)
            {
                return false;
            }

            // Acquire the EC lock before ISA, matching DriverHardwareAccess's port operations.
            if (!_accessLocks.TryAcquireEmbeddedControllerAccess(out var embeddedControllerGuard))
            {
                return false;
            }

            using var embeddedControllerAccess = embeddedControllerGuard;

            if (!_accessLocks.TryAcquireIsaBusAccess(out var isaBusGuard))
            {
                return false;
            }

            using (isaBusGuard)
            {
                var smbus = descriptor.ExternalAccessKind == AcpiEmbeddedControllerExternalAccessKind.VendorMailbox;

                if (!TryReadHpZ440SensorByte(externalAccess, chip, descriptor, (byte)descriptor.Register, out var low))
                {
                    return false;
                }

                raw = low;

                if (descriptor.DecodeMode == AcpiEcDecodeMode.HpZ440Fan)
                {
                    if (!TryReadHpZ440SensorByte(externalAccess, chip, descriptor, unchecked((byte)(descriptor.Register + 1)), out var high))
                    {
                        return false;
                    }

                    raw   = (uint)(low | (high << 8));
                    value = smbus ? (raw == 0 || raw == ushort.MaxValue ? 0 : 0x476940 / raw) : raw;
                }
                else
                {
                    value = low;

                    if (smbus)
                    {
                        if (!TryReadHpZ440BankByte(externalAccess, chip, 3, 0x84, out var adjustment))
                        {
                            return false;
                        }

                        value += unchecked((sbyte)adjustment);
                    }
                }

                return true;
            }
        }

        /// <summary>
        /// Reads a sensor byte through the direct or SMBus access path selected by its firmware entry.
        /// </summary>
        /// <param name="access">The external hardware access implementation.</param>
        /// <param name="chip">The detected embedded controller.</param>
        /// <param name="descriptor">The firmware entry selecting direct or SMBus access.</param>
        /// <param name="register">The byte register to read.</param>
        /// <param name="value">When this method returns, contains the sensor byte.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private bool TryReadHpZ440SensorByte(
            IAcpiEmbeddedControllerExternalAccess access,
            MainboardChipDevice chip,
            AcpiEcDescriptor descriptor,
            byte register,
            out byte value)
        {
            return descriptor.ExternalAccessKind == AcpiEmbeddedControllerExternalAccessKind.VendorMailbox
                 ? TryReadHpZ440SmbusByte(access, chip, descriptor.Index, register, out value)
                 : TryReadHpZ440BankByte(access, chip, 0, register, out value);
        }

        /// <summary>
        /// Selects the HP register bank before reading its data port.
        /// </summary>
        /// <param name="access">The external hardware access implementation.</param>
        /// <param name="chip">The detected embedded controller.</param>
        /// <param name="bank">The bank selected before the register read.</param>
        /// <param name="register">The byte register within the selected bank.</param>
        /// <param name="value">When this method returns, contains the register byte.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryReadHpZ440BankByte(
            IAcpiEmbeddedControllerExternalAccess access,
            MainboardChipDevice chip,
            byte bank,
            byte register,
            out byte value)
        {
            value = 0;

            return TryWritePortIoByte(access, chip, 0x8FF, bank)
                && TryReadPortIoByte(access, chip, (ushort)(0x800 + register), out value);
        }

        /// <summary>
        /// Selects bank zero and writes one HP mailbox register.
        /// </summary>
        /// <param name="access">The external hardware access implementation.</param>
        /// <param name="chip">The detected embedded controller.</param>
        /// <param name="register">The mailbox register to write.</param>
        /// <param name="value">The value to write to the mailbox register.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryWriteHpZ440BankByte(
            IAcpiEmbeddedControllerExternalAccess access,
            MainboardChipDevice chip,
            byte register,
            byte value)
        {
            return TryWritePortIoByte(access, chip, 0x8FF, 0)
                && TryWritePortIoByte(access, chip, (ushort)(0x800 + register), value);
        }

        /// <summary>
        /// Executes the HP SMBus read mailbox and publishes values from completed transactions.
        /// </summary>
        /// <param name="access">The external hardware access implementation.</param>
        /// <param name="chip">The detected embedded controller.</param>
        /// <param name="address">The SMBus device address from the firmware entry.</param>
        /// <param name="register">The SMBus register to read.</param>
        /// <param name="value">When this method returns, contains the completed mailbox response byte.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private bool TryReadHpZ440SmbusByte(
            IAcpiEmbeddedControllerExternalAccess access,
            MainboardChipDevice chip,
            byte address,
            byte register,
            out byte value)
        {
            value = 0;

            if (!TryWriteHpZ440BankByte(access, chip, 0xE5, address)
             || !TryWriteHpZ440BankByte(access, chip, 0xE8, register)
             || !TryWriteHpZ440BankByte(access, chip, 0xE7, 1)
             || !TryWriteHpZ440BankByte(access, chip, 0xE6, 1)
             || !TryWriteHpZ440BankByte(access, chip, 0xF0, 1))
            {
                return false;
            }

            // Read the mailbox status until it signals completion or the polling limit is reached.
            for (int attempt = 0; attempt < HpZ440MailboxPollLimit; ++attempt)
            {
                if (!TryReadHpZ440BankByte(access, chip, 0, 0xF0, out var status))
                {
                    return false;
                }

                if ((status & 1) == 0)
                {
                    return TryReadHpZ440BankByte(access, chip, 0, 0xE8, out value);
                }

                if (_hpMailboxPollDelay == null)
                {
                    Thread.Sleep(HpZ440MailboxPollDelayMilliseconds);
                }
                else
                {
                    _hpMailboxPollDelay.Wait(HpZ440MailboxPollDelayMilliseconds);
                }
            }

            // An unfinished mailbox transaction may still contain a stale result.
            return false;
        }

        #endregion
    }
}
