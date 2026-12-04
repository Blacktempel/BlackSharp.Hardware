// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Driver.Interop.Enums;
using BlackSharp.Hardware.Abstractions.Units;
using BlackSharp.Hardware.EmbeddedController.Access;
using BlackSharp.Hardware.EmbeddedController.Profiles;
using BlackSharp.Hardware.EmbeddedController.Reader;
using BlackSharp.Hardware.SuperIO.Access;
using BlackSharp.Hardware.SuperIO.Models;

namespace BlackSharp.Hardware.EmbeddedController.Provider
{
    /// <summary>
    /// Provides model-specific notebook sensor profiles and their ACPI embedded controller decoding operations.
    /// </summary>
    public sealed partial class AcpiEmbeddedControllerSensorProvider
    {
        #region Private

        /// <summary>
        /// Creates the Clevo notebook profile with model-specific temperature modes, fan masks and divisor clocks.
        /// </summary>
        /// <returns>The model-dependent notebook sensor profile.</returns>
        private static EmbeddedControllerProfile<AcpiEcDescriptor> ClevoNotebookProfile()
        {
            var descriptors = new List<AcpiEcDescriptor>();
            var products    = new List<string>();
            var vendors     = new[]
            {
                "Clevo", "EUROCOM", "XMG", "SchenkerTechnologies", "SANTECH", "Notebook", "COLORFUL", "BAKED",
            };

            AddClevoNotebookTable(
                descriptors, products, vendors, 1, 0x0, ClevoEcFanClock,
                "M570U", "M570RU", "M570TU", "M860TU", "M980NU");
            AddClevoNotebookTable(
                descriptors, products, vendors, 1, 0x1, ClevoEcFanClock,
                "W35_37", "W350ET", "W350ST", "W370ET");
            AddClevoNotebookTable(
                descriptors, products, vendors, 0, 0x1, ClevoEcFanClock,
                "W840AU");
            AddClevoNotebookTable(
                descriptors, products, vendors, 2, 0x1, ClevoEcFanClock,
                "W230SS", "W230SD", "W230ST", "N750HU");
            AddClevoNotebookTable(
                descriptors, products, vendors, 1, 0x3, ClevoEcFanClock,
                "W860CU", "W870CU", "W880CU", "W740SU", "P150EM", "P150HM", "P150SM", "P151EM", "P151SM", "P157SM",
                "P15SM", "P170HM", "P170EM", "P170SM", "P17SM", "P177SM", "P180HM", "P750ZM", "P7xxDM", "P15xEMx");
            AddClevoNotebookTable(
                descriptors, products, vendors, 2, 0x3, ClevoEcFanClock,
                "P775DM3", "P7xxTM1", "7xPNP1");
            AddClevoNotebookTable(
                descriptors, products, vendors, 2, 0x3, ClevoX170FanClock,
                "X170KM");
            AddClevoNotebookTable(
                descriptors, products, vendors, 2, 0x7, ClevoEcFanClock,
                "P65_P67S", "P65_P67R", "P65_67", "P65xHP", "W65_67", "P95_HR", "P370SM3");
            AddClevoNotebookTable(
                descriptors, products, vendors, 2, 0xB, ClevoEcFanClock,
                "P870DM", "P870KM", "P870TM", "1710");
            AddClevoNotebookTable(
                descriptors, products, new[] { "EUROCOM" }, 1, 0x3, ClevoEcFanClock,
                "P5 Pro");
            AddClevoNotebookTable(
                descriptors, products, new[] { "EUROCOM" }, 2, 0x3, ClevoEcFanClock,
                "Sky X4E2");
            AddClevoNotebookTable(
                descriptors, products, new[] { "COLORFUL" }, 2, 0x3, ClevoX170FanClock,
                "X15 AT", "X17 Pro");

            return new EmbeddedControllerProfile<AcpiEcDescriptor>(
                "Clevo ODM notebook ACPI EC model-dependent sensor table",
                new[] { ProfileClevoOdmNotebook },
                vendors,
                products,
                descriptors);
        }

        /// <summary>
        /// Appends the temperature and fan descriptors for a Clevo notebook model group.
        /// </summary>
        /// <param name="descriptors">The sensor descriptor collection to extend.</param>
        /// <param name="products">The profile's recognized product patterns.</param>
        /// <param name="selectedVendors">The manufacturers eligible for this model group.</param>
        /// <param name="temperatureMode">The layout: zero for none, one for decikelvin, two for Celsius.</param>
        /// <param name="fanMask">The mask of available tachometer channels.</param>
        /// <param name="clock">The clock used to convert tachometer counts to RPM.</param>
        /// <param name="models">The model patterns eligible for these descriptors.</param>
        private static void AddClevoNotebookTable(
            List<AcpiEcDescriptor> descriptors,
            List<string> products,
            IReadOnlyList<string> selectedVendors,
            int temperatureMode,
            int fanMask,
            int clock,
            params string[] models)
        {
            products.AddRange(models);

            if (temperatureMode != 0)
            {
                var decodeMode = temperatureMode == 1
                    ? AcpiEcDecodeMode.LittleEndianDeciKelvinTemperature
                    : AcpiEcDecodeMode.ByteTemperature;

                descriptors.Add(new AcpiEcDescriptor(
                    MainboardSensorType.Temperature,
                    $"{SensorIDPrefix}.TEMP1",
                    "CPU",
                    (ushort)(temperatureMode == 1 ? 0x0A : 0x07),
                    0,
                    decodeMode,
                    ushort.MaxValue,
                    1,
                    HardwareUnits.Celsius,
                    minimumRawValue: 0,
                    invalidRawValue: null,
                    requiredVendorPatterns: selectedVendors,
                    requiredProductPatterns: models));
            }

            // Append the fan descriptors for each channel indicated by the fan mask.
            for (int channel = 0; channel < 4; ++channel)
            {
                if ((fanMask & (1 << channel)) == 0)
                {
                    continue;
                }

                var name = channel == 0 ? "CPU"
                         : channel == 1 ? ((fanMask & 0xC) != 0 ? "GPU1" : "GPU")
                         : channel == 2 ? "GPU2" : ((fanMask & 4) != 0 ? "GPU3" : "GPU2");

                descriptors.Add(new AcpiEcDescriptor(
                    MainboardSensorType.Fan,
                    $"{SensorIDPrefix}.FAN{channel + 1}",
                    name,
                    (ushort)(channel == 3 ? 0xE0 : 0xD0 + channel * 2),
                    0,
                    AcpiEcDecodeMode.ClevoWordFan,
                    ushort.MaxValue,
                    1,
                    HardwareUnits.RevolutionsPerMinute,
                    clock,
                    0,
                    invalidRawValue: null,
                    requiredVendorPatterns: selectedVendors,
                    requiredProductPatterns: models));
            }
        }

        /// <summary>
        /// Creates the ASUS notebook profile for models with a known indexed EC or indexed port layout.
        /// </summary>
        /// <returns>The model-dependent notebook sensor profile.</returns>
        private static EmbeddedControllerProfile<AcpiEcDescriptor> AsusNotebookProfile()
        {
            var descriptors = new List<AcpiEcDescriptor>();
            var products    = new List<string>();
            var vendors     = new[] { "ASUS", "ASUSTeK" };

            AddAsusNotebookTable(
                descriptors, products, vendors, 0, 0x46, 0x93, AsusG73G74IndexedFanClock,
                "G73J", "G73S", "G74S");
            AddAsusNotebookTable(
                descriptors, products, vendors, 1, 0x46, 0x93, AsusG75IndexedFanClock,
                "G75V", "G751J", "G56J", "X75V", "X751", "N55S", "N550", "N551");
            AddAsusNotebookTable(
                descriptors, products, vendors, 2, 0x46, 0x68, AsusGl55IndexedInvertedFanClock,
                "GL553");
            AddAsusNotebookTable(
                descriptors, products, vendors, 3, 0x46, 0x66, AsusG75IndexedFanClock,
                "GL503", "GA503R", "GL703", "FA506");
            AddAsusNotebookTable(
                descriptors, products, vendors, 10, 0x382, 0x9C, 0,
                "N552", "X512", "X513", "G703", "G531", "G731", "G752", "GA502", "GL502", "GL552", "GL702", "GL752",
                "GA503Q", "GL504", "GL704", "GA401", "GX501", "GM501", "GX531", "GX551", "GX700", "GX701", "GX800",
                "UX840");
            AddAsusNotebookTable(
                descriptors, products, vendors, 11, 0x8A2, 0x9C, 0,
                "GA402R", "GX650", "GZ301V");

            return new EmbeddedControllerProfile<AcpiEcDescriptor>(
                "ASUS notebook ACPI EC model-dependent fan table",
                new[] { ProfileAsusNotebook },
                vendors,
                products,
                descriptors);
        }

        /// <summary>
        /// Appends the CPU and GPU fan descriptors for an ASUS notebook model group.
        /// </summary>
        /// <param name="descriptors">The sensor descriptor collection to extend.</param>
        /// <param name="products">The profile's recognized product patterns.</param>
        /// <param name="vendors">The manufacturers eligible for this model group.</param>
        /// <param name="mode">The model-specific transport and decoding mode.</param>
        /// <param name="register">The EC command register or indexed I/O port.</param>
        /// <param name="index">The low-byte index of the first fan channel.</param>
        /// <param name="clock">The clock used by divisor-based fan modes.</param>
        /// <param name="models">The model patterns eligible for these descriptors.</param>
        private static void AddAsusNotebookTable(
            List<AcpiEcDescriptor> descriptors,
            List<string> products,
            IReadOnlyList<string> vendors,
            int mode,
            ushort register,
            byte index,
            int clock,
            params string[] models)
        {
            products.AddRange(models);

            AcpiEcDecodeMode decodeMode;

            if (mode == 2)
            {
                decodeMode = AcpiEcDecodeMode.AsusNotebookInvertedWordFan;
            }
            else if (mode == 3)
            {
                decodeMode = AcpiEcDecodeMode.AsusNotebookZeroFFFFWordFan;
            }
            else if (mode >= 10)
            {
                decodeMode = AcpiEcDecodeMode.AsusNotebookPortWordFan;
            }
            else
            {
                decodeMode = AcpiEcDecodeMode.AsusNotebookWordFan;
            }

            var accessKind = mode >= 10
                ? AcpiEmbeddedControllerExternalAccessKind.IndexedPortIo
                : AcpiEmbeddedControllerExternalAccessKind.None;

            // Append the CPU and GPU fan descriptors for this model group.
            for (int channel = 0; channel < 2; ++channel)
            {
                descriptors.Add(new AcpiEcDescriptor(
                    MainboardSensorType.Fan,
                    $"{SensorIDPrefix}.FAN{channel + 1}",
                    channel == 0 ? "CPU" : "GPU",
                    register,
                    (byte)(index + channel * 2),
                    decodeMode,
                    ushort.MaxValue,
                    1,
                    HardwareUnits.RevolutionsPerMinute,
                    clock,
                    0,
                    invalidRawValue: null,
                    externalAccessKind: accessKind,
                    requiredVendorPatterns: vendors,
                    requiredProductPatterns: models));
            }
        }

        /// <summary>
        /// Describes one of the two CPU fan slots queried through the Toshiba TVALZ driver.
        /// </summary>
        /// <param name="channel">The zero-based fan channel index.</param>
        /// <returns>The Toshiba TVALZ fan descriptor.</returns>
        private static AcpiEcDescriptor ToshibaTvalzFan(byte channel)
        {
            return new AcpiEcDescriptor(
                MainboardSensorType.Fan,
                $"{SensorIDPrefix}.FAN{channel + 1}",
                "CPU",
                0,
                channel,
                AcpiEcDecodeMode.ToshibaTvalzFan,
                ushort.MaxValue,
                1,
                HardwareUnits.RevolutionsPerMinute,
                minimumRawValue: 0,
                invalidRawValue: null);
        }

        /// <summary>
        /// Reads a Clevo big-endian tachometer, including its high-byte retry and integer division.
        /// </summary>
        /// <param name="access">The mainboard register access implementation.</param>
        /// <param name="chip">The detected embedded controller.</param>
        /// <param name="descriptor">The sensor register and decoding configuration.</param>
        /// <param name="raw">When this method returns, contains the unmodified sensor word.</param>
        /// <param name="value">When this method returns, contains the fan speed in RPM.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryReadClevoWordFan(
            IMainboardChipAccess access,
            MainboardChipDevice chip,
            AcpiEcDescriptor descriptor,
            out uint raw,
            out double value)
        {
            raw   = 0;
            value = 0;

            if (!access.TryReadRegister(
                chip.Index,
                MainboardChipRegisterSpace.Runtime,
                (byte)descriptor.Register,
                0,
                MainboardChipRegisterAccessFlags.None,
                out var high,
                out _))
            {
                return false;
            }

            if (!access.TryReadRegister(
                chip.Index,
                MainboardChipRegisterSpace.Runtime,
                (byte)(descriptor.Register + 1),
                0,
                MainboardChipRegisterAccessFlags.None,
                out var low,
                out _))
            {
                return false;
            }

            if (high == 0)
            {
                if (!access.TryReadRegister(chip.Index, MainboardChipRegisterSpace.Runtime, (byte)descriptor.Register, 0, MainboardChipRegisterAccessFlags.None, out high, out _))
                {
                    return false;
                }
            }

            raw = (uint)((high << 8) | low);

            if (raw != 0 && raw < ClevoEcFanMinimumRaw)
            {
                return false;
            }

            value = raw == 0 ? 0 : (uint)descriptor.DivisorClock / raw;

            return true;
        }

        /// <summary>
        /// Reads the configured ASUS indexed-EC or indexed-port transport mode.
        /// </summary>
        /// <param name="access">The mainboard register access implementation.</param>
        /// <param name="options">The reader options containing optional external access.</param>
        /// <param name="chip">The detected embedded controller.</param>
        /// <param name="descriptor">The sensor register and decoding configuration.</param>
        /// <param name="raw">When this method returns, contains the unmodified sensor word.</param>
        /// <param name="value">When this method returns, contains the fan speed in RPM.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryReadAsusNotebookWordFan(
            IMainboardChipAccess access,
            EmbeddedControllerReaderOptions options,
            MainboardChipDevice chip,
            AcpiEcDescriptor descriptor,
            out uint raw,
            out double value)
        {
            raw   = 0;
            value = 0;

            byte low;
            byte high;

            if (descriptor.ExternalAccessKind == AcpiEmbeddedControllerExternalAccessKind.IndexedPortIo)
            {
                var externalAccess = GetExternalAccess(access, options);

                if (externalAccess == null
                 || !externalAccess.TryReadEmbeddedControllerByte(
                        chip,
                        ProfileAsusNotebook,
                        descriptor.Register,
                        descriptor.Index,
                        descriptor.ExternalAccessKind,
                        out low)
                 || !externalAccess.TryReadEmbeddedControllerByte(
                        chip,
                        ProfileAsusNotebook,
                        descriptor.Register,
                        (byte)(descriptor.Index + 1),
                        descriptor.ExternalAccessKind,
                        out high))
                {
                    return false;
                }
            }
            else
            {
                if (!access.TryReadRegister(
                    chip.Index,
                    MainboardChipRegisterSpace.Runtime,
                    IndexedEcCommand,
                    descriptor.Index,
                    MainboardChipRegisterAccessFlags.UseIndexByte,
                    out low,
                    out _))
                {
                    return false;
                }

                if (!access.TryReadRegister(
                    chip.Index,
                    MainboardChipRegisterSpace.Runtime,
                    IndexedEcCommand,
                    (byte)(descriptor.Index + 1),
                    MainboardChipRegisterAccessFlags.UseIndexByte,
                    out high,
                    out _))
                {
                    return false;
                }
            }

            raw = (uint)(low | (high << 8));

            // The ASUS notebook EC fan modes are all based on a divisor clock, but the raw value may be inverted or zero/0xFFFF for stopped fans.
            switch (descriptor.DecodeMode)
            {
                case AcpiEcDecodeMode.AsusNotebookWordFan:
                {
                    value = raw == 0 || raw == 0xFF ? 0 : (uint)descriptor.DivisorClock / raw;

                    return true;
                }
                case AcpiEcDecodeMode.AsusNotebookInvertedWordFan:
                {
                    var inverted = (ushort)~raw;

                    value = inverted == 0
                        ? 0
                        : descriptor.DivisorClock / inverted / AsusGl55IndexedInvertedFanPostDivider;

                    return true;
                }
                case AcpiEcDecodeMode.AsusNotebookZeroFFFFWordFan:
                {
                    value = raw == 0 || raw == ushort.MaxValue ? 0 : (uint)descriptor.DivisorClock / raw;

                    return true;
                }
                case AcpiEcDecodeMode.AsusNotebookPortWordFan:
                {
                    value = raw;

                    return raw != 0 && raw != ushort.MaxValue;
                }
                default:
                {
                    return false;
                }
            }
        }

        /// <summary>
        /// Reads a complete TVALZ response in one vendor command.
        /// </summary>
        /// <param name="access">The mainboard register access implementation.</param>
        /// <param name="options">The reader options containing optional external access.</param>
        /// <param name="chip">The detected embedded controller.</param>
        /// <param name="descriptor">The sensor register and decoding configuration.</param>
        /// <param name="raw">When this method returns, contains the unmodified sensor word.</param>
        /// <param name="value">When this method returns, contains the fan speed in RPM.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryReadToshibaTvalzFan(
            IMainboardChipAccess access,
            EmbeddedControllerReaderOptions options,
            MainboardChipDevice chip,
            AcpiEcDescriptor descriptor,
            out uint raw,
            out double value)
        {
            raw   = 0;
            value = 0;

            if (!(GetExternalAccess(access, options) is IToshibaTvalzFanAccess toshibaAccess)
             || !toshibaAccess.TryReadFan(descriptor.Index, out var rpm))
            {
                return false;
            }

            raw   = rpm;
            value = rpm;

            return true;
        }

        #endregion
    }
}
