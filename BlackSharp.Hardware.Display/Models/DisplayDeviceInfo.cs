// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Extensions;
using BlackSharp.Hardware.Display.Enums;
using BlackSharp.Hardware.Localization;
using System.Globalization;

namespace BlackSharp.Hardware.Display.Models
{
    /// <summary>
    /// Provides the display device info implementation used by the hardware monitoring system.
    /// </summary>
    public sealed class DisplayDeviceInfo
    {
        #region Fields

        private string _name                      = string.Empty;
        private string _panelTechnologySourceText = string.Empty;

        #endregion

        #region Properties

        /// <summary>
        /// Gets or sets the stable identifier associated with this instance.
        /// </summary>
        public string ID { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the display name. A model code can supply a localized fallback name.
        /// </summary>
        public string Name
        {
            get
            {
                if (string.IsNullOrWhiteSpace(_name) && FallbackNameModelCode.HasValue)
                {
                    return SensorNameTranslation.GetText(SensorNameKey.Display) + " 0x"
                         + FallbackNameModelCode.Value.ToString("X4", CultureInfo.InvariantCulture);
                }

                return _name;
            }
            set => _name = value;
        }

        /// <summary>
        /// Gets or sets the manufacturer identifier.
        /// </summary>
        public string ManufacturerID { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the manufacturer name.
        /// </summary>
        public string ManufacturerName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the product code.
        /// </summary>
        public ushort? ProductCode { get; set; }

        /// <summary>
        /// Gets or sets the serial number.
        /// </summary>
        public string SerialNumber { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the manufacture week.
        /// </summary>
        public int? ManufactureWeek { get; set; }

        /// <summary>
        /// Gets or sets the manufacture year.
        /// </summary>
        public int? ManufactureYear { get; set; }

        /// <summary>
        /// Gets or sets the manufacture year is model year.
        /// </summary>
        public bool ManufactureYearIsModelYear { get; set; }

        /// <summary>
        /// Gets or sets the maximum horizontal size millimeters.
        /// </summary>
        public int? MaximumHorizontalSizeMillimeters { get; set; }

        /// <summary>
        /// Gets or sets the maximum vertical size millimeters.
        /// </summary>
        public int? MaximumVerticalSizeMillimeters { get; set; }

        /// <summary>
        /// Gets or sets the chromaticity coordinates.
        /// </summary>
        public DisplayChromaticityCoordinates ChromaticityCoordinates { get; set; }

        /// <summary>
        /// Gets or sets the color gamut coverage associated with this instance.
        /// </summary>
        public IReadOnlyList<DisplayColorGamutCoverage> ColorGamutCoverage { get; set; } = Array.Empty<DisplayColorGamutCoverage>();

        /// <summary>
        /// Gets or sets the frequency range.
        /// </summary>
        public DisplayFrequencyRange FrequencyRange { get; set; }

        /// <summary>
        /// Gets or sets the advertised modes associated with this instance.
        /// </summary>
        public IReadOnlyList<DisplayMode> AdvertisedModes { get; set; } = Array.Empty<DisplayMode>();

        /// <summary>
        /// Gets or sets the operating system modes associated with this instance.
        /// </summary>
        public IReadOnlyList<DisplayMode> OperatingSystemModes { get; set; } = Array.Empty<DisplayMode>();

        /// <summary>
        /// Gets or sets the current mode.
        /// </summary>
        public DisplayMode CurrentMode { get; set; }

        /// <summary>
        /// Gets or sets the current horizontal frequency hz.
        /// </summary>
        public double? CurrentHorizontalFrequencyHz { get; set; }

        /// <summary>
        /// Gets or sets the current vertical frequency hz.
        /// </summary>
        public double? CurrentVerticalFrequencyHz { get; set; }

        /// <summary>
        /// Gets or sets the current DDC/CI VCP brightness value, when supported by the monitor.
        /// </summary>
        public uint? VCPBrightness { get; set; }

        /// <summary>
        /// Gets or sets the maximum DDC/CI VCP brightness value, when supported by the monitor.
        /// </summary>
        public uint? VCPBrightnessMaximum { get; set; }

        /// <summary>
        /// Gets or sets the raw DDC/CI VCP power-mode code, when supported by the monitor.
        /// </summary>
        public uint? VCPPowerMode { get; set; }

        /// <summary>
        /// Gets or sets the panel technology.
        /// </summary>
        public DisplayPanelTechnology PanelTechnology { get; set; }

        /// <summary>
        /// Gets or sets the panel technology source.
        /// </summary>
        public string PanelTechnologySource
        {
            get => SensorNameTranslation.GetTextByDefaultText(_panelTechnologySourceText);
            set => _panelTechnologySourceText = value ?? string.Empty;
        }

        /// <summary>
        /// Gets or sets the connection type.
        /// </summary>
        public DisplayConnectionType ConnectionType { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the internal condition is present.
        /// </summary>
        public bool IsInternal { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the primary condition is present.
        /// </summary>
        public bool IsPrimary { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the active condition is present.
        /// </summary>
        public bool IsActive { get; set; } = true;

        /// <summary>
        /// Gets or sets the device path.
        /// </summary>
        public string DevicePath { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the connector name.
        /// </summary>
        public string ConnectorName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the ED identifier.
        /// </summary>
        public EdidData EDID { get; set; }

        /// <summary>
        /// Gets the diagonal size inches.
        /// </summary>
        public double? DiagonalSizeInches
        {
            get
            {
                if (!MaximumHorizontalSizeMillimeters.HasValue
                 || !MaximumVerticalSizeMillimeters.HasValue)
                {
                    return null;
                }

                var width  = MaximumHorizontalSizeMillimeters.Value;
                var height = MaximumVerticalSizeMillimeters.Value;

                return Math.Sqrt(width * width + height * height) / 25.4;
            }
        }

        /// <summary>
        /// Gets the panel technology source text.
        /// </summary>
        internal string PanelTechnologySourceText => _panelTechnologySourceText;

        /// <summary>
        /// Gets or sets the model code used to format a fallback display name.
        /// </summary>
        internal uint? FallbackNameModelCode { get; set; }

        #endregion

        #region Internal

        /// <summary>
        /// Applies EDID.
        /// </summary>
        /// <param name="edid">The EDID used by the operation.</param>
        internal void ApplyEDID(EdidData edid)
        {
            // Merge parsed EDID data conservatively so transport or registry metadata remains available when an optional EDID field is absent.
            if (edid == null)
            {
                return;
            }

            EDID = edid;

            if (!string.IsNullOrWhiteSpace(edid.ManufacturerID))
            {
                ManufacturerID   = edid.ManufacturerID;
                ManufacturerName = edid.ManufacturerName;
            }

            ProductCode                        = edid.ProductCode;
            SerialNumber                       = StringExtensions.FirstNotNullOrWhiteSpace(SerialNumber, edid.SerialNumber);
            ManufactureWeek                  ??= edid.ManufactureWeek;
            ManufactureYear                  ??= edid.ManufactureYear;
            ManufactureYearIsModelYear        |= edid.ManufactureYearIsModelYear;
            MaximumHorizontalSizeMillimeters ??= edid.MaximumHorizontalSizeMillimeters;
            MaximumVerticalSizeMillimeters   ??= edid.MaximumVerticalSizeMillimeters;
            ChromaticityCoordinates          ??= edid.ChromaticityCoordinates;
            ColorGamutCoverage                 = edid.ColorGamutCoverage;
            FrequencyRange                   ??= edid.FrequencyRange;
            AdvertisedModes                    = edid.AdvertisedModes;

            if (edid.PanelTechnology != DisplayPanelTechnology.Unknown)
            {
                PanelTechnology       = edid.PanelTechnology;
                PanelTechnologySource = edid.PanelTechnologySourceText;
            }

            if (string.IsNullOrWhiteSpace(Name))
            {
                Name = edid.DisplayName;
            }

            if (ConnectionType == DisplayConnectionType.Unknown)
            {
                ConnectionType = edid.DigitalInterface;
            }
        }

        #endregion
    }
}
