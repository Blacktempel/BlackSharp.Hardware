// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Driver.Interop.Enums;
using BlackSharp.Hardware.Abstractions.Units;
using BlackSharp.Hardware.SuperIO.Access;
using BlackSharp.Hardware.SuperIO.Models;

namespace BlackSharp.Hardware.SuperIO.Provider
{
    /// <summary>
    /// Provides national PC87x sensor services to the hardware monitoring pipeline.
    /// </summary>
    public sealed class NationalPc873xxSensorProvider : ISuperIOSensorProvider
    {
        #region Fields

        /// <summary>
        /// Defines the fixed logical device fan value used by this component.
        /// </summary>
        const byte LogicalDeviceFan         = 0x09;

        /// <summary>
        /// Defines the fixed logical device voltage value used by this component.
        /// </summary>
        const byte LogicalDeviceVoltage     = 0x0D;

        /// <summary>
        /// Defines the fixed logical device temperature value used by this component.
        /// </summary>
        const byte LogicalDeviceTemperature = 0x0E;

        /// <summary>
        /// Defines the fixed register fan value used by this component.
        /// </summary>
        const byte RegisterFan               = 0x07;

        /// <summary>
        /// Defines the fixed register fan status value used by this component.
        /// </summary>
        const byte RegisterFanStatus         = 0x08;

        /// <summary>
        /// Defines the fixed register voltage value used by this component.
        /// </summary>
        const byte RegisterVoltage           = 0x0B;

        /// <summary>
        /// Defines the fixed register voltage status value used by this component.
        /// </summary>
        const byte RegisterVoltageStatus     = 0x0A;

        /// <summary>
        /// Defines the fixed register temperature value used by this component.
        /// </summary>
        const byte RegisterTemperature       = 0x0B;

        /// <summary>
        /// Defines the fixed register temperature status value used by this component.
        /// </summary>
        const byte RegisterTemperatureStatus = 0x0A;

        /// <summary>
        /// Defines the fixed register monitor config value used by this component.
        /// </summary>
        const byte RegisterMonitorConfig     = 0x08;

        /// <summary>
        /// Defines the fixed fan register stride value used by this component.
        /// </summary>
        const byte FanRegisterStride  = 3;

        /// <summary>
        /// Defines the fixed fan invalid raw value value used by this component.
        /// </summary>
        const byte FanInvalidRawValue = 0xFF;

        /// <summary>
        /// Defines the bit shift applied when decoding fan divider shift.
        /// </summary>
        const byte FanDividerShift    = 5;

        /// <summary>
        /// Defines the bit mask used to extract fan divider mask.
        /// </summary>
        const byte FanDividerMask     = 0x03;

        /// <summary>
        /// Defines the fixed fan clock hz value used by this component.
        /// </summary>
        const int FanClockHz          = 480000;

        /// <summary>
        /// Defines the bit mask used to extract monitor external reference mask.
        /// </summary>
        const byte MonitorExternalReferenceMask = 0x02;

        /// <summary>
        /// Defines the bit mask used to extract channel ready mask.
        /// </summary>
        const byte ChannelReadyMask             = 0x81;

        /// <summary>
        /// Defines the fixed internal reference millivolts value used by this component.
        /// </summary>
        const int InternalReferenceMillivolts   = 2966;

        /// <summary>
        /// Defines the fixed external reference millivolts value used by this component.
        /// </summary>
        const int ExternalReferenceMillivolts   = 3025;

        /// <summary>
        /// Defines the fixed voltage scale divisor value used by this component.
        /// </summary>
        const double VoltageScaleDivisor        = 256000.0;

        /// <summary>
        /// Defines the stable prefix used when creating sensor ID prefix identifiers.
        /// </summary>
        const string SensorIDPrefix = "NATIONAL.PC873XX";

        #endregion

        #region Public

        /// <inheritdoc/>
        public bool Supports(MainboardChipDevice chip)
        {
            return chip.Identity.Vendor == MainboardChipVendor.National
                && IsSupportedModel(chip.Identity.Chip)
                && IsSupportedLogicalDevice(chip.Info.LogicalDeviceNumber);
        }

        /// <inheritdoc/>
        public IReadOnlyList<MainboardSensorReading> ReadSensors(IMainboardChipAccess access, MainboardChipDevice chip)
        {
            return chip.Info.LogicalDeviceNumber switch
            {
                LogicalDeviceFan         => ReadFans(access, chip),
                LogicalDeviceVoltage     => ReadVoltages(access, chip),
                LogicalDeviceTemperature => ReadTemperatures(access, chip),
                _                        => Array.Empty<MainboardSensorReading>(),
            };
        }

        #endregion

        #region Private

        /// <summary>
        /// Reads fans from the underlying device or platform.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <returns>The fans entries read from the underlying device or platform.</returns>
        private static IReadOnlyList<MainboardSensorReading> ReadFans(IMainboardChipAccess access, MainboardChipDevice chip)
        {
            var readings = new List<MainboardSensorReading>();

            var fanCount = GetFanCount(chip.Identity.Chip);

            // Decode every PC873xx fan channel from its status, divisor and counter registers.
            for (int index = 0; index < fanCount; ++index)
            {
                // Each channel occupies the same stride in both the counter and status register banks.
                var fanRegister    = (byte)(RegisterFan + index * FanRegisterStride);
                var statusRegister = (byte)(RegisterFanStatus + index * FanRegisterStride);

                if (!TryReadRuntimeByte(access, chip, statusRegister, 0, MainboardChipRegisterAccessFlags.None, out var status)
                 || !TryReadRuntimeByte(access, chip, fanRegister   , 0, MainboardChipRegisterAccessFlags.None, out var raw   ))
                {
                    continue;
                }

                if (raw == 0 || raw == FanInvalidRawValue)
                {
                    continue;
                }

                // The status bits encode a power-of-two prescaler applied to the shared fan clock.
                var divider = 1 << ((status >> FanDividerShift) & FanDividerMask);
                var rpm     = (double)FanClockHz / (raw * divider);

                readings.Add(MainboardSensorReading.Create(
                    chip,
                    MainboardSensorType.Fan,
                    $"{SensorIDPrefix}.FAN{index + 1}",
                    $"Fan #{index + 1}",
                    fanRegister,
                    raw,
                    rpm,
                    HardwareUnits.RevolutionsPerMinute));
            }

            return readings;
        }

        /// <summary>
        /// Reads voltages from the underlying device or platform.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <returns>The voltages entries read from the underlying device or platform.</returns>
        private static IReadOnlyList<MainboardSensorReading> ReadVoltages(IMainboardChipAccess access, MainboardChipDevice chip)
        {
            var readings = new List<MainboardSensorReading>();

            var voltageCount = GetVoltageCount(chip.Identity.Chip);

            if (voltageCount == 0)
            {
                return readings;
            }

            // Every raw channel is scaled against the chip's measured reference voltage.
            var referenceMillivolts = ReadVoltageReference(access, chip);

            // Read and scale every PC873xx voltage input while preserving invalid-channel state.
            for (int index = 0; index < voltageCount; ++index)
            {
                var bank = (byte)index;

                // Each voltage channel occupies a bank and is valid only after the ready bit is asserted.
                if (!TryReadRuntimeByte(access, chip, RegisterVoltageStatus, bank, MainboardChipRegisterAccessFlags.UseBank, out var status)
                 || (status & ChannelReadyMask) != ChannelReadyMask
                 || !TryReadRuntimeByte(access, chip, RegisterVoltage, bank, MainboardChipRegisterAccessFlags.UseBank, out var raw))
                {
                    continue;
                }

                var volts = raw * referenceMillivolts / VoltageScaleDivisor;

                readings.Add(MainboardSensorReading.Create(
                    chip,
                    MainboardSensorType.Voltage,
                    $"{SensorIDPrefix}.VIN{index + 1}",
                    $"Voltage #{index + 1}",
                    CreateBankedRegisterID(bank, RegisterVoltage),
                    raw,
                    volts,
                    HardwareUnits.Volts));
            }

            return readings;
        }

        /// <summary>
        /// Reads temperatures from the underlying device or platform.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <returns>The temperatures entries read from the underlying device or platform.</returns>
        private static IReadOnlyList<MainboardSensorReading> ReadTemperatures(IMainboardChipAccess access, MainboardChipDevice chip)
        {
            var readings = new List<MainboardSensorReading>();

            var temperatureCount = GetTemperatureCount(chip.Identity.Chip);

            // Decode every PC873xx temperature input and its channel status flags.
            for (int index = 0; index < temperatureCount; ++index)
            {
                var bank = (byte)index;

                if (!TryReadRuntimeByte(access, chip, RegisterTemperatureStatus, bank, MainboardChipRegisterAccessFlags.UseBank, out var status)
                 || (status & ChannelReadyMask) != ChannelReadyMask
                 || !TryReadRuntimeByte(access, chip, RegisterTemperature, bank, MainboardChipRegisterAccessFlags.UseBank, out var raw))
                {
                    continue;
                }

                var temperature = unchecked((sbyte)raw);

                readings.Add(MainboardSensorReading.Create(
                    chip,
                    MainboardSensorType.Temperature,
                    $"{SensorIDPrefix}.TEMP{index + 1}",
                    $"Temperature #{index + 1}",
                    CreateBankedRegisterID(bank, RegisterTemperature),
                    raw,
                    temperature,
                    HardwareUnits.Celsius));
            }

            return readings;
        }

        /// <summary>
        /// Reads voltage reference from the underlying device or platform.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <returns>The voltage reference value read from the underlying device or platform.</returns>
        private static int ReadVoltageReference(IMainboardChipAccess access, MainboardChipDevice chip)
        {
            if (TryReadRuntimeByte(access, chip, RegisterMonitorConfig, 0, MainboardChipRegisterAccessFlags.None, out var config)
             && (config & MonitorExternalReferenceMask) != 0)
            {
                return ExternalReferenceMillivolts;
            }

            return InternalReferenceMillivolts;
        }

        /// <summary>
        /// Attempts to read runtime byte.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <param name="registerIndex">The register index used by the operation.</param>
        /// <param name="bank">The bank used by the operation.</param>
        /// <param name="flags">The flags used by the operation.</param>
        /// <param name="value">When this method returns, contains the value result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryReadRuntimeByte(
            IMainboardChipAccess access,
            MainboardChipDevice chip,
            byte registerIndex,
            byte bank,
            MainboardChipRegisterAccessFlags flags,
            out byte value)
        {
            return access.TryReadRegister(chip.Index, MainboardChipRegisterSpace.Runtime, registerIndex, bank, flags, out value, out _);
        }

        /// <summary>
        /// Determines whether supported model.
        /// </summary>
        /// <param name="model">The model used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool IsSupportedModel(MainboardChipModel model)
        {
            switch (model)
            {
                case MainboardChipModel.NationalPC87360:
                case MainboardChipModel.NationalPC87363:
                case MainboardChipModel.NationalPC87364:
                case MainboardChipModel.NationalPC87365:
                case MainboardChipModel.NationalPC87366:
                    return true;

                default:
                    return false;
            }
        }

        /// <summary>
        /// Determines whether supported logical device.
        /// </summary>
        /// <param name="logicalDeviceNumber">The logical device number involved in the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool IsSupportedLogicalDevice(byte logicalDeviceNumber)
        {
            return logicalDeviceNumber == LogicalDeviceFan
                || logicalDeviceNumber == LogicalDeviceVoltage
                || logicalDeviceNumber == LogicalDeviceTemperature;
        }

        /// <summary>
        /// Retrieves fan count.
        /// </summary>
        /// <param name="model">The model used by the operation.</param>
        /// <returns>The requested fan count.</returns>
        private static int GetFanCount(MainboardChipModel model)
        {
            return model == MainboardChipModel.NationalPC87360
                || model == MainboardChipModel.NationalPC87363 ? 2 : 3;
        }

        /// <summary>
        /// Retrieves voltage count.
        /// </summary>
        /// <param name="model">The model used by the operation.</param>
        /// <returns>The requested voltage count.</returns>
        private static int GetVoltageCount(MainboardChipModel model)
        {
            if (model == MainboardChipModel.NationalPC87365)
            {
                return 11;
            }

            return model == MainboardChipModel.NationalPC87366 ? 14 : 0;
        }

        /// <summary>
        /// Retrieves temperature count.
        /// </summary>
        /// <param name="model">The model used by the operation.</param>
        /// <returns>The requested temperature count.</returns>
        private static int GetTemperatureCount(MainboardChipModel model)
        {
            if (model == MainboardChipModel.NationalPC87365)
            {
                return 2;
            }

            return model == MainboardChipModel.NationalPC87366 ? 3 : 0;
        }

        /// <summary>
        /// Creates banked register ID.
        /// </summary>
        /// <param name="bank">The bank used by the operation.</param>
        /// <param name="register">The hardware register addressed by the operation.</param>
        /// <returns>A new banked register ID instance.</returns>
        private static ushort CreateBankedRegisterID(byte bank, byte register)
        {
            return (ushort)((bank << 8) | register);
        }

        #endregion
    }
}
