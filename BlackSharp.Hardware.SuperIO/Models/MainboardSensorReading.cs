// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Interfaces;
using BlackSharp.Driver.Interop.Enums;
using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Abstractions.Interfaces;
using BlackSharp.Hardware.Localization;
using BlackSharp.Hardware.SuperIO.Access;
using HW = BlackSharp.Hardware.Abstractions.Enums;

namespace BlackSharp.Hardware.SuperIO.Models
{
    /// <summary>
    /// Provides the mainboard sensor reading implementation used by the hardware monitoring system.
    /// </summary>
    public sealed class MainboardSensorReading : ICloneable<MainboardSensorReading>, ISensor
    {
        #region Fields

        private string _unit = string.Empty;

        #endregion

        #region Properties

        /// <summary>
        /// Gets or sets the chip index.
        /// </summary>
        public uint                 ChipIndex   { get; set; }

        /// <summary>
        /// Gets or sets the vendor.
        /// </summary>
        public MainboardChipVendor  Vendor      { get; set; }

        /// <summary>
        /// Gets or sets the chip.
        /// </summary>
        public MainboardChipModel   Chip        { get; set; }

        /// <summary>
        /// Gets or sets the vendor name.
        /// </summary>
        public string               VendorName  { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the chip name.
        /// </summary>
        public string               ChipName    { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the board vendor.
        /// </summary>
        public string               BoardVendor { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the board name.
        /// </summary>
        public string               BoardName   { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the profile name.
        /// </summary>
        public string               ProfileName { get; set; } = string.Empty;

        /// <inheritdoc/>
        public MainboardSensorType  SensorType  { get; set; }

        /// <summary>
        /// Gets or sets the sensor identifier.
        /// </summary>
        public string               SensorID    { get; set; } = string.Empty;

        /// <inheritdoc/>
        public string Name
        {
            get => LocalizedName?.Text ?? string.Empty;
            set => LocalizedName = LocalizedSensorName.FromDefaultText(value);
        }

        /// <summary>
        /// Gets or sets the name reference resolved for the current hardware culture.
        /// </summary>
        public LocalizedSensorName LocalizedName { get; set; }

        /// <summary>
        /// Gets or sets the register.
        /// </summary>
        public ushort               Register    { get; set; }

        /// <summary>
        /// Gets or sets the raw value.
        /// </summary>
        public uint                 RawValue    { get; set; }

        /// <inheritdoc/>
        public double?              Value       { get; set; }

        /// <inheritdoc/>
        public string Unit
        {
            get => UnitKey.HasValue ? HardwareTextTranslation.GetText(UnitKey.Value) : _unit;
            set
            {
                _unit   = value;
                UnitKey = null;
            }
        }

        /// <summary>
        /// Gets or sets the resource key for a translated unit.
        /// </summary>
        public HardwareTextKey? UnitKey { get; set; }

        /// <inheritdoc/>
        string ISensor.ID => SensorID;

        /// <inheritdoc/>
        SensorType ISensor.SensorType => GetSensorType(SensorType);

        #endregion

        #region Public

        /// <summary>
        /// Creates a sensor reading populated with the identity of its source chip.
        /// </summary>
        /// <param name="chip">The source chip.</param>
        /// <param name="sensorType">The type of measured value.</param>
        /// <param name="sensorID">The stable sensor identifier.</param>
        /// <param name="name">The name reference for the sensor channel.</param>
        /// <param name="register">The source register or encoded command.</param>
        /// <param name="rawValue">The raw value returned by the chip.</param>
        /// <param name="value">The decoded sensor value.</param>
        /// <param name="unit">The decoded value unit.</param>
        /// <returns>A populated sensor reading.</returns>
        public static MainboardSensorReading Create(
            MainboardChipDevice chip,
            MainboardSensorType sensorType,
            string sensorID,
            LocalizedSensorName name,
            ushort register,
            uint rawValue,
            double? value,
            string unit)
        {
            if (chip == null)
            {
                throw new ArgumentNullException(nameof(chip));
            }

            return new MainboardSensorReading
            {
                ChipIndex     = chip.Index,
                Vendor        = chip.Identity.Vendor,
                Chip          = chip.Identity.Chip,
                VendorName    = chip.Identity.VendorName,
                ChipName      = chip.Identity.ChipName,
                SensorType    = sensorType,
                SensorID      = sensorID,
                LocalizedName = name,
                Register      = register,
                RawValue      = rawValue,
                Value         = value,
                Unit          = unit,
            };
        }

        /// <inheritdoc/>
        public MainboardSensorReading Clone()
        {
            return (MainboardSensorReading)MemberwiseClone();
        }

        #endregion

        #region Private

        /// <summary>
        /// Retrieves sensor type.
        /// </summary>
        /// <param name="sensorType">The sensor type used by the operation.</param>
        /// <returns>The requested sensor type.</returns>
        private static SensorType GetSensorType(MainboardSensorType sensorType)
        {
            // Translate the mainboard-specific enumeration into the shared hardware sensor model;
            // unknown future values remain Other instead of throwing during discovery.
            switch (sensorType)
            {
                case MainboardSensorType.Voltage:
                    return HW.SensorType.Voltage;
                case MainboardSensorType.Fan:
                    return HW.SensorType.Fan;
                case MainboardSensorType.Temperature:
                    return HW.SensorType.Temperature;
                case MainboardSensorType.Flow:
                    return HW.SensorType.Flow;
                case MainboardSensorType.Power:
                    return HW.SensorType.Power;
                case MainboardSensorType.Current:
                    return HW.SensorType.Current;
                case MainboardSensorType.Other:
                    return HW.SensorType.Other;
                default:
                    return HW.SensorType.Unknown;
            }
        }

        #endregion
    }
}
