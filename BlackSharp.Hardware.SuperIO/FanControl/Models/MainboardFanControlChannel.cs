// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Driver.Interop.Enums;
using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Abstractions.Interfaces;
using BlackSharp.Hardware.Localization;

namespace BlackSharp.Hardware.SuperIO.FanControl.Models
{
    /// <summary>
    /// Provides the mainboard fan control channel implementation used by the hardware monitoring system.
    /// </summary>
    public sealed class MainboardFanControlChannel : IFanControl
    {
        #region Properties

        /// <summary>
        /// Gets or sets the chip index.
        /// </summary>
        public uint ChipIndex { get; set; }

        /// <summary>
        /// Gets or sets the vendor.
        /// </summary>
        public MainboardChipVendor Vendor { get; set; }

        /// <summary>
        /// Gets or sets the chip.
        /// </summary>
        public MainboardChipModel Chip { get; set; }

        /// <summary>
        /// Gets or sets the vendor name.
        /// </summary>
        public string VendorName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the chip name.
        /// </summary>
        public string ChipName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the profile name.
        /// </summary>
        public string ProfileName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the board vendor.
        /// </summary>
        public string BoardVendor { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the board name.
        /// </summary>
        public string BoardName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the raw chip identifier.
        /// </summary>
        public uint RawChipID { get; set; }

        /// <summary>
        /// Gets or sets the required raw chip identifier.
        /// </summary>
        public uint RequiredRawChipID { get; set; }

        /// <summary>
        /// Gets or sets the fan control write kind.
        /// </summary>
        public string FanControlWriteKind { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the fan control transport.
        /// </summary>
        public string FanControlTransport { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the channel identifier.
        /// </summary>
        public string ChannelID { get; set; } = string.Empty;

        /// <inheritdoc/>
        public string SensorID { get; set; } = string.Empty;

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
        /// Gets or sets the control family.
        /// </summary>
        public string ControlFamily { get; set; } = string.Empty;

        /// <inheritdoc/>
        public string WriteSafetyNote { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the channel index.
        /// </summary>
        public int ChannelIndex { get; set; }

        /// <summary>
        /// Gets or sets the current duty register.
        /// </summary>
        public ushort? CurrentDutyRegister { get; set; }

        /// <summary>
        /// Gets or sets the manual duty register.
        /// </summary>
        public ushort? ManualDutyRegister { get; set; }

        /// <summary>
        /// Gets or sets the mode register.
        /// </summary>
        public ushort? ModeRegister { get; set; }

        /// <summary>
        /// Gets or sets the temperature source register.
        /// </summary>
        public ushort? TemperatureSourceRegister { get; set; }

        /// <summary>
        /// Gets or sets the target temperature register.
        /// </summary>
        public ushort? TargetTemperatureRegister { get; set; }

        /// <summary>
        /// Gets or sets the step up time register.
        /// </summary>
        public ushort? StepUpTimeRegister { get; set; }

        /// <summary>
        /// Gets or sets the step down time register.
        /// </summary>
        public ushort? StepDownTimeRegister { get; set; }

        /// <summary>
        /// Gets or sets the stop output register.
        /// </summary>
        public ushort? StopOutputRegister { get; set; }

        /// <summary>
        /// Gets or sets the start output register.
        /// </summary>
        public ushort? StartOutputRegister { get; set; }

        /// <summary>
        /// Gets or sets the stop time register.
        /// </summary>
        public ushort? StopTimeRegister { get; set; }

        /// <summary>
        /// Gets or sets the critical temperature register.
        /// </summary>
        public ushort? CriticalTemperatureRegister { get; set; }

        /// <summary>
        /// Gets or sets the current duty raw.
        /// </summary>
        public byte? CurrentDutyRaw { get; set; }

        /// <summary>
        /// Gets or sets the manual duty raw.
        /// </summary>
        public byte? ManualDutyRaw { get; set; }

        /// <inheritdoc/>
        public double? CurrentDutyPercent { get; set; }

        /// <summary>
        /// Gets or sets the manual duty percent.
        /// </summary>
        public double? ManualDutyPercent { get; set; }

        /// <summary>
        /// Gets or sets the temperature source raw.
        /// </summary>
        public byte? TemperatureSourceRaw { get; set; }

        /// <summary>
        /// Gets or sets the temperature source name.
        /// </summary>
        public string TemperatureSourceName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the target temperature raw.
        /// </summary>
        public byte? TargetTemperatureRaw { get; set; }

        /// <summary>
        /// Gets or sets the target temperature celsius.
        /// </summary>
        public double? TargetTemperatureCelsius { get; set; }

        /// <summary>
        /// Gets or sets the step up time raw.
        /// </summary>
        public byte? StepUpTimeRaw { get; set; }

        /// <summary>
        /// Gets or sets the step down time raw.
        /// </summary>
        public byte? StepDownTimeRaw { get; set; }

        /// <summary>
        /// Gets or sets the stop output raw.
        /// </summary>
        public byte? StopOutputRaw { get; set; }

        /// <summary>
        /// Gets or sets the start output raw.
        /// </summary>
        public byte? StartOutputRaw { get; set; }

        /// <summary>
        /// Gets or sets the stop time raw.
        /// </summary>
        public byte? StopTimeRaw { get; set; }

        /// <summary>
        /// Gets or sets the critical temperature raw.
        /// </summary>
        public byte? CriticalTemperatureRaw { get; set; }

        /// <summary>
        /// Gets or sets the critical temperature celsius.
        /// </summary>
        public double? CriticalTemperatureCelsius { get; set; }

        /// <inheritdoc/>
        public MainboardFanControlMode CurrentMode { get; set; }

        /// <inheritdoc/>
        public IReadOnlyList<MainboardFanControlMode> SupportedModes { get; set; } = Array.Empty<MainboardFanControlMode>();

        /// <summary>
        /// Gets or sets the registers associated with this instance.
        /// </summary>
        public IReadOnlyList<MainboardFanControlRegister> Registers { get; set; } = Array.Empty<MainboardFanControlRegister>();

        /// <summary>
        /// Gets or sets the curve points associated with this instance.
        /// </summary>
        public IReadOnlyList<MainboardFanControlCurvePoint> CurvePoints { get; set; } = Array.Empty<MainboardFanControlCurvePoint>();

        /// <inheritdoc/>
        public bool IsWriteRestricted { get; set; }

        /// <inheritdoc/>
        public bool CanSetManualDuty { get; set; }

        /// <inheritdoc/>
        public bool CanSetAutomaticMode { get; set; }

        /// <inheritdoc/>
        public bool CanSetCurvePoints { get; set; }

        /// <inheritdoc/>
        public bool CanSetConfiguration { get; set; }

        /// <summary>
        /// Gets a value indicating whether this instance has write path.
        /// </summary>
        public bool HasWritePath =>
            CanSetManualDuty
         || CanSetAutomaticMode
         || CanSetCurvePoints
         || CanSetConfiguration;

        /// <inheritdoc/>
        string IControl.ID => ChannelID;

        /// <inheritdoc/>
        ControlType IControl.ControlType => ControlType.Fan;

        /// <inheritdoc/>
        bool IControl.CanWrite =>
            !IsWriteRestricted
         && HasWritePath;

        /// <inheritdoc/>
        string IFanControl.SensorID => SensorID;

        /// <inheritdoc/>
        FanControlMode IFanControl.CurrentMode => GetFanControlMode(CurrentMode);

        /// <inheritdoc/>
        IReadOnlyList<FanControlMode> IFanControl.SupportedModes => GetFanControlModes(SupportedModes);

        #endregion

        #region Private

        /// <summary>
        /// Retrieves fan control mode.
        /// </summary>
        /// <param name="mode">The mode used by the operation.</param>
        /// <returns>The requested fan control mode.</returns>
        private static FanControlMode GetFanControlMode(MainboardFanControlMode mode)
        {
            switch (mode)
            {
                case MainboardFanControlMode.ManualDuty:
                    return FanControlMode.ManualDuty;
                case MainboardFanControlMode.AutomaticTemperature:
                case MainboardFanControlMode.AutomaticSpeed:
                    return FanControlMode.Automatic;
                case MainboardFanControlMode.SmartFanIII:
                case MainboardFanControlMode.SmartFanIV:
                    return FanControlMode.Curve;
                case MainboardFanControlMode.Off:
                    return FanControlMode.Off;
                default:
                    return FanControlMode.Unknown;
            }
        }

        /// <summary>
        /// Retrieves fan control modes.
        /// </summary>
        /// <param name="modes">The modes used by the operation.</param>
        /// <returns>The requested fan control modes entries.</returns>
        private static IReadOnlyList<FanControlMode> GetFanControlModes(IReadOnlyList<MainboardFanControlMode> modes)
        {
            if (modes == null || modes.Count == 0)
            {
                return Array.Empty<FanControlMode>();
            }

            var result = new List<FanControlMode>();

            foreach (var mode in modes)
            {
                var hardwareMode = GetFanControlMode(mode);

                if (!result.Contains(hardwareMode))
                {
                    result.Add(hardwareMode);
                }
            }

            return result;
        }

        #endregion
    }
}
