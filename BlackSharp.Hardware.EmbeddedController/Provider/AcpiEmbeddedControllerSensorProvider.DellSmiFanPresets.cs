// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions.Units;
using BlackSharp.Hardware.EmbeddedController.Access;
using BlackSharp.Hardware.EmbeddedController.Reader;
using BlackSharp.Hardware.Localization;
using BlackSharp.Hardware.SuperIO.Access;
using BlackSharp.Hardware.SuperIO.Models;

namespace BlackSharp.Hardware.EmbeddedController.Provider
{
    /// <summary>
    /// Reads nominal speed and tolerance for Dell SMI fan presets.
    /// </summary>
    public sealed partial class AcpiEmbeddedControllerSensorProvider
    {
        #region Fields

        /// <summary>
        /// Selects the Dell SMI command that returns nominal fan speed in AX.
        /// </summary>
        private const ushort SmiFanNominalSpeedCommand = 0x04A3;

        /// <summary>
        /// Selects the Dell SMI command that returns fan speed tolerance in AL.
        /// </summary>
        private const ushort SmiFanSpeedToleranceCommand = 0x05A3;

        /// <summary>
        /// Defines the last standard fan preset. Some firmware uses the next value for automatic control.
        /// </summary>
        private const byte SmiFanLastStandardPreset = 2;

        /// <summary>
        /// Stores the nominal speed and tolerance queried for each chip, fan and preset.
        /// </summary>
        private readonly Dictionary<uint, SmiFanPresetData[,]> _smiFanPresetsByChip = new();

        #endregion

        #region Private

        /// <summary>
        /// Adds the nominal speed and raw tolerance readings available for the current fan preset.
        /// </summary>
        /// <param name="access">The mainboard access implementation.</param>
        /// <param name="options">The reader options containing optional SMI access.</param>
        /// <param name="fanIndex">The zero-based Dell fan index.</param>
        /// <param name="fanReading">The actual fan speed reading and its source identity.</param>
        /// <param name="readings">The destination for the supplemental readings.</param>
        private void AddSmiFanPresetReadings(
            IMainboardChipAccess access,
            EmbeddedControllerReaderOptions options,
            byte fanIndex,
            MainboardSensorReading fanReading,
            List<MainboardSensorReading> readings)
        {
            if (!AcpiEmbeddedControllerAccessUtilities.TryGetSmiAccess(access, options?.SmiAccess, out var smiAccess)
             || !smiAccess.TryExecuteSmiCall(SmiFanAvailabilityCommand, fanIndex, out var state))
            {
                return;
            }

            var preset = (byte)state;

            if (preset > SmiFanLastStandardPreset)
            {
                return;
            }

            if (!_smiFanPresetsByChip.TryGetValue(fanReading.ChipIndex, out var presets))
            {
                presets = new SmiFanPresetData[SmiFanChannelCount, SmiFanLastStandardPreset + 1];
                _smiFanPresetsByChip.Add(fanReading.ChipIndex, presets);
            }

            var data = presets[fanIndex, preset];

            if (data == null)
            {
                data = ReadSmiFanPreset(smiAccess, fanIndex, preset);
                presets[fanIndex, preset] = data;
            }

            if (data.NominalSpeed.HasValue)
            {
                readings.Add(CreateSmiFanPresetReading(fanReading, ".NOMINAL_SPEED", SensorNameKey.FanNominalSpeedFormat,
                    MainboardSensorType.Fan, SmiFanNominalSpeedCommand, data.NominalSpeed.Value, HardwareUnits.RevolutionsPerMinute));
            }

            if (data.Tolerance.HasValue)
            {
                readings.Add(CreateSmiFanPresetReading(fanReading, ".SPEED_TOLERANCE", SensorNameKey.FanSpeedToleranceRawFormat,
                    MainboardSensorType.Other, SmiFanSpeedToleranceCommand, data.Tolerance.Value, string.Empty));
            }
        }

        /// <summary>
        /// Reads the nominal speed and tolerance for a fan preset.
        /// </summary>
        /// <param name="smiAccess">The firmware SMI transport.</param>
        /// <param name="fanIndex">The zero-based Dell fan index.</param>
        /// <param name="preset">The fan speed preset.</param>
        /// <returns>The firmware values, with absent or rejected responses represented by null.</returns>
        private static SmiFanPresetData ReadSmiFanPreset(ISmiCallAccess smiAccess, byte fanIndex, byte preset)
        {
            // Both queries take the fan index in BL and the speed preset in BH.
            var argument = (ushort)(fanIndex | (preset << 8));

            ushort? nominalSpeed = null;
            byte?   tolerance    = null;

            if (smiAccess.TryExecuteSmiCall(SmiFanNominalSpeedCommand, argument, out var speedResult) && speedResult != ushort.MaxValue)
            {
                nominalSpeed = speedResult;
            }

            if (smiAccess.TryExecuteSmiCall(SmiFanSpeedToleranceCommand, argument, out var toleranceResult) && toleranceResult != ushort.MaxValue)
            {
                tolerance = (byte)toleranceResult;
            }

            return new SmiFanPresetData(nominalSpeed, tolerance);
        }

        /// <summary>
        /// Creates a supplemental reading with the source fan's chip and board identity.
        /// </summary>
        /// <param name="fanReading">The source fan reading.</param>
        /// <param name="idSuffix">The suffix appended to the source fan's sensor ID.</param>
        /// <param name="nameKey">The format key for the localized reading name.</param>
        /// <param name="type">The supplemental sensor type.</param>
        /// <param name="command">The Dell SMI command that supplied the value.</param>
        /// <param name="value">The value returned by the firmware.</param>
        /// <param name="unit">The value unit, or an empty string for a raw reading.</param>
        /// <returns>A separate reading with the specified name, command, and value.</returns>
        private static MainboardSensorReading CreateSmiFanPresetReading(
            MainboardSensorReading fanReading,
            string idSuffix,
            SensorNameKey nameKey,
            MainboardSensorType type,
            ushort command,
            ushort value,
            string unit)
        {
            var reading = fanReading.Clone();

            reading.SensorType    = type;
            reading.SensorID      = fanReading.SensorID + idSuffix;
            reading.LocalizedName = new LocalizedSensorName(nameKey, fanReading.LocalizedName);
            reading.Register      = command;
            reading.RawValue      = value;
            reading.Value         = value;
            reading.Unit          = unit;

            return reading;
        }

        #endregion

        #region Nested Types

        /// <summary>
        /// Holds the nominal speed and raw tolerance returned for one fan preset.
        /// </summary>
        private sealed class SmiFanPresetData
        {
            #region Constructor

            /// <summary>
            /// Initializes the stored preset values.
            /// </summary>
            /// <param name="nominalSpeed">The nominal speed in RPM, or null if unavailable.</param>
            /// <param name="tolerance">The raw tolerance byte, or null if unavailable.</param>
            internal SmiFanPresetData(ushort? nominalSpeed, byte? tolerance)
            {
                NominalSpeed = nominalSpeed;
                Tolerance    = tolerance;
            }

            #endregion

            #region Properties

            /// <summary>
            /// Gets the nominal fan speed in RPM, or null if unavailable.
            /// </summary>
            internal ushort? NominalSpeed { get; }

            /// <summary>
            /// Gets the raw fan speed tolerance byte, or null if unavailable.
            /// </summary>
            internal byte?   Tolerance    { get; }

            #endregion
        }

        #endregion
    }
}
