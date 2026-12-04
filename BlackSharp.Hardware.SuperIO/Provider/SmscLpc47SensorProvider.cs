// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Driver.Interop.Enums;
using BlackSharp.Hardware.Abstractions.Units;
using BlackSharp.Hardware.SuperIO.Access;
using BlackSharp.Hardware.SuperIO.Models;

namespace BlackSharp.Hardware.SuperIO.Provider
{
    /// <summary>
    /// Provides SMSC LPC47 sensor services to the hardware monitoring pipeline.
    /// </summary>
    public sealed class SmscLpc47SensorProvider : ISuperIOSensorProvider
    {
        #region Fields

        /// <summary>
        /// Defines the fixed SMSC47M1 fan RPM base value used by this component.
        /// </summary>
        private const int Smsc47M1FanRpmBase   = 983040;

        /// <summary>
        /// Defines the fixed SMSC47B397 fan RPM base value used by this component.
        /// </summary>
        private const int Smsc47B397FanRpmBase = 5400000;

        /// <summary>
        /// Defines the fixed SMSC47M1 fan divider register 12 value used by this component.
        /// </summary>
        private const byte Smsc47M1FanDividerRegister12 = 0x58;

        /// <summary>
        /// Defines the fixed SMSC47M1 fan divider register 3 value used by this component.
        /// </summary>
        private const byte Smsc47M1FanDividerRegister3  = 0x6A;

        /// <summary>
        /// Defines the fixed SMSC47M1 fan divider high 3 value used by this component.
        /// </summary>
        private const byte Smsc47M1FanDividerHigh3      = 0x09;

        /// <summary>
        /// Stores the known SMSC47M1 fans entries used by this component.
        /// </summary>
        private static readonly FanDescriptor[] s_smsc47M1Fans =
        {
            new FanDescriptor(1, 0x59, 0x5B),
            new FanDescriptor(2, 0x5A, 0x5C),
            new FanDescriptor(3, 0x6B, 0x6C),
        };

        /// <summary>
        /// Stores the known SMSC47B397 temperatures entries used by this component.
        /// </summary>
        private static readonly TemperatureDescriptor[] s_smsc47B397Temperatures =
        {
            new TemperatureDescriptor(0, 0x25),
            new TemperatureDescriptor(1, 0x26),
            new TemperatureDescriptor(2, 0x27),
            new TemperatureDescriptor(3, 0x80),
        };

        /// <summary>
        /// Stores the known SMSC47B397 fans entries used by this component.
        /// </summary>
        private static readonly FanDescriptor[] s_smsc47B397Fans =
        {
            new FanDescriptor(1, 0x28, highRegister: 0x29),
            new FanDescriptor(2, 0x2A, highRegister: 0x2B),
            new FanDescriptor(3, 0x2C, highRegister: 0x2D),
            new FanDescriptor(4, 0x2E, highRegister: 0x2F),
        };

        #endregion

        #region Public

        /// <inheritdoc/>
        public bool Supports(MainboardChipDevice chip)
        {
            return IsSmsc47M1FanChip(chip.Identity.Chip)
                || IsSmsc47B397CompatibleChip(chip.Identity.Chip);
        }

        /// <inheritdoc/>
        public IReadOnlyList<MainboardSensorReading> ReadSensors(IMainboardChipAccess access, MainboardChipDevice chip)
        {
            var sensors = new List<MainboardSensorReading>();

            if (IsSmsc47M1FanChip(chip.Identity.Chip))
            {
                ReadSmsc47M1Fans(access, chip, sensors);
            }

            if (IsSmsc47B397CompatibleChip(chip.Identity.Chip))
            {
                ReadSmsc47B397Temperatures(access, chip, sensors);

                ReadSmsc47B397Fans(access, chip, sensors);
            }

            return sensors;
        }

        #endregion

        #region Private

        /// <summary>
        /// Determines whether SMSC47M1 fan chip.
        /// </summary>
        /// <param name="model">The model used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool IsSmsc47M1FanChip(MainboardChipModel model)
        {
            return model == MainboardChipModel.SmscLpc47b27x
                || model == MainboardChipModel.SmscLpc47m112
                || model == MainboardChipModel.SmscLpc47m120
                || model == MainboardChipModel.SmscLpc47m14x
                || model == MainboardChipModel.SmscLpc47m192
                || model == MainboardChipModel.SmscLpc47m292;
        }

        /// <summary>
        /// Determines whether SMSC47B397 compatible chip.
        /// </summary>
        /// <param name="model">The model used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool IsSmsc47B397CompatibleChip(MainboardChipModel model)
        {
            return model == MainboardChipModel.SmscLpc47b397
                || model == MainboardChipModel.SmscSch5307
                || model == MainboardChipModel.SmscSch5317
                || model == MainboardChipModel.SmscSch5327;
        }

        /// <summary>
        /// Retrieves SMSC47M1 fan count.
        /// </summary>
        /// <param name="model">The model used by the operation.</param>
        /// <returns>The requested SMSC47M1 fan count.</returns>
        private static int GetSmsc47M1FanCount(MainboardChipModel model)
        {
            return model == MainboardChipModel.SmscLpc47m292 ? 3 : 2;
        }

        /// <summary>
        /// Reads SMSC47M1 fans from the underlying device or platform.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <param name="sensors">The sensors used by the operation.</param>
        private static void ReadSmsc47M1Fans(IMainboardChipAccess access, MainboardChipDevice chip, IList<MainboardSensorReading> sensors)
        {
            var fanCount          = GetSmsc47M1FanCount(chip.Identity.Chip);
            var dividerRegister12 = TryReadRuntimeByte(access, chip, Smsc47M1FanDividerRegister12);
            var dividerRegister3  = TryReadRuntimeByte(access, chip, Smsc47M1FanDividerRegister3 );
            var dividerHigh3      = TryReadRuntimeByte(access, chip, Smsc47M1FanDividerHigh3     );

            // Decode every fan counter exposed by the SMSC47M1 register layout.
            for (int index = 0; index < fanCount; ++index)
            {
                var descriptor = s_smsc47M1Fans[index];
                var raw        = TryReadRuntimeByte(access, chip, descriptor.Register);
                var preload    = descriptor.PreloadRegister.HasValue ? TryReadRuntimeByte(access, chip, descriptor.PreloadRegister.Value) : null;

                if (!raw.HasValue || !preload.HasValue)
                {
                    continue;
                }

                var divider = GetSmsc47M1FanDivider(descriptor.Channel, dividerRegister12, dividerRegister3, dividerHigh3);
                var rpm     = DecodeSmsc47M1FanRpm(raw.Value, preload.Value, divider);

                AddFanReading(chip, sensors, descriptor.Channel, descriptor.Register, raw.Value, rpm);
            }
        }

        /// <summary>
        /// Reads SMSC47B397 temperatures from the underlying device or platform.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <param name="sensors">The sensors used by the operation.</param>
        private static void ReadSmsc47B397Temperatures(IMainboardChipAccess access, MainboardChipDevice chip, IList<MainboardSensorReading> sensors)
        {
            // Read every SMSC47B397 temperature channel and reject invalid raw values.
            foreach (var descriptor in s_smsc47B397Temperatures)
            {
                var raw = TryReadRuntimeByte(access, chip, descriptor.Register);

                if (!raw.HasValue)
                {
                    continue;
                }

                // The controller stores Celsius directly as a signed byte.
                var temperature = unchecked((sbyte)raw.Value);

                // Reject out-of-range sentinels and bus noise before exposing a sensor.
                if (temperature < -55 || temperature > 125)
                {
                    continue;
                }

                sensors.Add(new MainboardSensorReading
                {
                    ChipIndex  = chip.Index,
                    Vendor     = chip.Identity.Vendor,
                    Chip       = chip.Identity.Chip,
                    VendorName = chip.Identity.VendorName,
                    ChipName   = chip.Identity.ChipName,
                    SensorType = MainboardSensorType.Temperature,
                    SensorID   = $"SMSC.LPC47.TEMP{descriptor.Channel}",
                    Name       = $"Temperature {descriptor.Channel + 1}",
                    Register   = descriptor.Register,
                    RawValue   = raw.Value,
                    Value      = temperature,
                    Unit       = HardwareUnits.Celsius,
                });
            }
        }

        /// <summary>
        /// Reads SMSC47B397 fans from the underlying device or platform.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <param name="sensors">The sensors used by the operation.</param>
        private static void ReadSmsc47B397Fans(IMainboardChipAccess access, MainboardChipDevice chip, IList<MainboardSensorReading> sensors)
        {
            // Decode every SMSC47B397 fan channel using its counter and divisor registers.
            foreach (var descriptor in s_smsc47B397Fans)
            {
                if (!descriptor.HighRegister.HasValue)
                {
                    continue;
                }

                var low  = TryReadRuntimeByte(access, chip, descriptor.Register          );
                var high = TryReadRuntimeByte(access, chip, descriptor.HighRegister.Value);

                if (!low.HasValue || !high.HasValue)
                {
                    continue;
                }

                var raw = (ushort)(low.Value | (high.Value << 8));
                var rpm = DecodeSmsc47B397FanRpm(raw);

                AddFanReading(chip, sensors, descriptor.Channel, descriptor.Register, raw, rpm);
            }
        }

        /// <summary>
        /// Retrieves SMSC47M1 fan divider.
        /// </summary>
        /// <param name="channel">The channel used by the operation.</param>
        /// <param name="register12">The register 12 used by the operation.</param>
        /// <param name="register3">The register 3 used by the operation.</param>
        /// <param name="high3">The high 3 used by the operation.</param>
        /// <returns>The requested SMSC47M1 fan divider.</returns>
        private static int GetSmsc47M1FanDivider(int channel, byte? register12, byte? register3, byte? high3)
        {
            // Channels one and two store two divider bits in register 0x12. Channel three splits a
            // wider divider across the base and extension registers.
            switch (channel)
            {
                case 1:
                    return register12.HasValue ? (register12.Value >> 4) & 0x03 : 0;
                case 2:
                    return register12.HasValue ? (register12.Value >> 6) & 0x03 : 0;
                case 3:
                {
                    var lowBits  = register3.HasValue ? (register3.Value >> 4) & 0x03 : 0;
                    var highBits = high3.HasValue ? (high3.Value >> 4) & 0x04 : 0;

                    return lowBits | highBits;
                }
                default:
                    return 0;
            }
        }

        /// <summary>
        /// Processes decode SMSC47M1 fan RPM for the SMSC LPC47 sensor component.
        /// </summary>
        /// <param name="raw">The raw used by the operation.</param>
        /// <param name="preload">The preload used by the operation.</param>
        /// <param name="divider">The divider used by the operation.</param>
        /// <returns>The value produced by decode SMSC47M1 fan RPM.</returns>
        private static int? DecodeSmsc47M1FanRpm(byte raw, byte preload, int divider)
        {
            if ((preload & 0x7F) == 0 || raw == 0xFF || raw <= preload)
            {
                return null;
            }

            var divisor = (raw - preload) << divider;

            if (divisor <= 0)
            {
                return null;
            }

            return Smsc47M1FanRpmBase / divisor;
        }

        /// <summary>
        /// Processes decode SMSC47B397 fan RPM for the SMSC LPC47 sensor component.
        /// </summary>
        /// <param name="raw">The raw used by the operation.</param>
        /// <returns>The value produced by decode SMSC47B397 fan RPM.</returns>
        private static int? DecodeSmsc47B397FanRpm(ushort raw)
        {
            if (raw == 0 || raw == 0xFFFF)
            {
                return null;
            }

            return Smsc47B397FanRpmBase / raw;
        }

        /// <summary>
        /// Adds fan reading.
        /// </summary>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <param name="sensors">The sensors used by the operation.</param>
        /// <param name="channel">The channel used by the operation.</param>
        /// <param name="register">The hardware register addressed by the operation.</param>
        /// <param name="rawValue">The raw value used by the operation.</param>
        /// <param name="rpm">The RPM used by the operation.</param>
        private static void AddFanReading(MainboardChipDevice chip, IList<MainboardSensorReading> sensors, int channel, ushort register, uint rawValue, int? rpm)
        {
            sensors.Add(new MainboardSensorReading
            {
                ChipIndex  = chip.Index,
                Vendor     = chip.Identity.Vendor,
                Chip       = chip.Identity.Chip,
                VendorName = chip.Identity.VendorName,
                ChipName   = chip.Identity.ChipName,
                SensorType = MainboardSensorType.Fan,
                SensorID   = $"SMSC.LPC47.FAN{channel}",
                Name       = $"Fan {channel}",
                Register   = register,
                RawValue   = rawValue,
                Value      = rpm,
                Unit       = HardwareUnits.RevolutionsPerMinute,
            });
        }

        /// <summary>
        /// Attempts to read runtime byte.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <param name="register">The hardware register addressed by the operation.</param>
        /// <returns>The value produced by try read runtime byte.</returns>
        private static byte? TryReadRuntimeByte(IMainboardChipAccess access, MainboardChipDevice chip, byte register)
        {
            return access.TryReadRegister(chip.Index, MainboardChipRegisterSpace.Runtime, register, 0, MainboardChipRegisterAccessFlags.None, out var value, out _)
                 ? value
                 : null;
        }

        #endregion

        #region Nested Types

        /// <summary>
        /// Represents fan descriptor data.
        /// </summary>
        readonly struct FanDescriptor
        {
            #region Constructor

            /// <summary>
            /// Initializes a new instance of the <see cref="FanDescriptor"/> class.
            /// </summary>
            /// <param name="channel">The channel used by the operation.</param>
            /// <param name="register">The hardware register addressed by the operation.</param>
            /// <param name="preloadRegister">The preload register used by the operation.</param>
            /// <param name="highRegister">The high register used by the operation.</param>
            public FanDescriptor(int channel, byte register, byte? preloadRegister = null, byte? highRegister = null)
            {
                Channel         = channel;
                Register        = register;
                PreloadRegister = preloadRegister;
                HighRegister    = highRegister;
            }

            #endregion

            #region Properties

            /// <summary>
            /// Gets the channel.
            /// </summary>
            public int   Channel         { get; }

            /// <summary>
            /// Gets the register.
            /// </summary>
            public byte  Register        { get; }

            /// <summary>
            /// Gets the preload register.
            /// </summary>
            public byte? PreloadRegister { get; }

            /// <summary>
            /// Gets the high register.
            /// </summary>
            public byte? HighRegister    { get; }

            #endregion
        }

        /// <summary>
        /// Represents temperature descriptor data.
        /// </summary>
        readonly struct TemperatureDescriptor
        {
            #region Constructor

            /// <summary>
            /// Initializes a new instance of the <see cref="TemperatureDescriptor"/> class.
            /// </summary>
            /// <param name="channel">The channel used by the operation.</param>
            /// <param name="register">The hardware register addressed by the operation.</param>
            public TemperatureDescriptor(int channel, byte register)
            {
                Channel  = channel;
                Register = register;
            }

            #endregion

            #region Properties

            /// <summary>
            /// Gets the channel.
            /// </summary>
            public int  Channel  { get; }

            /// <summary>
            /// Gets the register.
            /// </summary>
            public byte Register { get; }

            #endregion
        }

        #endregion
    }
}
