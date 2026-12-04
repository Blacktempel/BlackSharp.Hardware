// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Display.Enums;
using BlackSharp.Hardware.Localization;

namespace BlackSharp.Hardware.Display.Models
{
    /// <summary>
    /// Provides the EDID data implementation used by the hardware monitoring system.
    /// </summary>
    public sealed class EdidData
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="EdidData"/> class.
        /// </summary>
        /// <param name="rawData">The raw data used by the operation.</param>
        /// <param name="hasValidHeader">The has valid header used by the operation.</param>
        /// <param name="blockChecksumValidity">The block checksum validity used by the operation.</param>
        /// <param name="declaredExtensionCount">The declared extension count used by the operation.</param>
        /// <param name="parsedExtensionCount">The parsed extension count used by the operation.</param>
        internal EdidData(
            byte[] rawData,
            bool hasValidHeader,
            IReadOnlyList<bool> blockChecksumValidity,
            int declaredExtensionCount,
            int parsedExtensionCount)
        {
            RawData                = Array.AsReadOnly(rawData ?? Array.Empty<byte>());
            HasValidHeader         = hasValidHeader;
            BlockChecksumValidity  = blockChecksumValidity ?? Array.Empty<bool>();
            DeclaredExtensionCount = declaredExtensionCount;
            ParsedExtensionCount   = parsedExtensionCount;
        }

        #endregion

        #region Fields

        private string _panelTechnologySourceText = string.Empty;

        #endregion

        #region Properties

        /// <summary>
        /// Gets the raw data associated with this instance.
        /// </summary>
        public IReadOnlyList<byte> RawData { get; }

        /// <summary>
        /// Gets a value indicating whether this instance has valid header.
        /// </summary>
        public bool HasValidHeader { get; }

        /// <summary>
        /// Gets the block checksum validity associated with this instance.
        /// </summary>
        public IReadOnlyList<bool> BlockChecksumValidity { get; }

        /// <summary>
        /// Gets the declared extension count.
        /// </summary>
        public int DeclaredExtensionCount { get; }

        /// <summary>
        /// Gets the parsed extension count.
        /// </summary>
        public int ParsedExtensionCount { get; }

        /// <summary>
        /// Gets a value indicating whether the complete condition is present.
        /// </summary>
        public bool IsComplete => ParsedExtensionCount == DeclaredExtensionCount;

        /// <summary>
        /// Gets a value indicating whether the valid condition is present.
        /// </summary>
        public bool IsValid => HasValidHeader
                            && IsComplete
                            && BlockChecksumValidity.Count > 0
                            && BlockChecksumValidity.All(value => value);

        /// <summary>
        /// Gets or sets the version.
        /// </summary>
        public string Version { get; internal set; } = string.Empty;

        /// <summary>
        /// Gets or sets the manufacturer identifier.
        /// </summary>
        public string ManufacturerID { get; internal set; } = string.Empty;

        /// <summary>
        /// Gets or sets the manufacturer name.
        /// </summary>
        public string ManufacturerName { get; internal set; } = string.Empty;

        /// <summary>
        /// Gets or sets the product code.
        /// </summary>
        public ushort ProductCode { get; internal set; }

        /// <summary>
        /// Gets or sets the numeric serial number.
        /// </summary>
        public uint? NumericSerialNumber { get; internal set; }

        /// <summary>
        /// Gets or sets the serial number.
        /// </summary>
        public string SerialNumber { get; internal set; } = string.Empty;

        /// <summary>
        /// Gets or sets the display name.
        /// </summary>
        public string DisplayName { get; internal set; } = string.Empty;

        /// <summary>
        /// Gets or sets the manufacture week.
        /// </summary>
        public int? ManufactureWeek { get; internal set; }

        /// <summary>
        /// Gets or sets the manufacture year.
        /// </summary>
        public int? ManufactureYear { get; internal set; }

        /// <summary>
        /// Gets or sets the manufacture year is model year.
        /// </summary>
        public bool ManufactureYearIsModelYear { get; internal set; }

        /// <summary>
        /// Gets or sets a value indicating whether the digital condition is present.
        /// </summary>
        public bool IsDigital { get; internal set; }

        /// <summary>
        /// Gets or sets the bit depth.
        /// </summary>
        public int? BitDepth { get; internal set; }

        /// <summary>
        /// Gets or sets the digital interface.
        /// </summary>
        public DisplayConnectionType DigitalInterface { get; internal set; }

        /// <summary>
        /// Gets or sets the maximum horizontal size millimeters.
        /// </summary>
        public int? MaximumHorizontalSizeMillimeters { get; internal set; }

        /// <summary>
        /// Gets or sets the maximum vertical size millimeters.
        /// </summary>
        public int? MaximumVerticalSizeMillimeters { get; internal set; }

        /// <summary>
        /// Gets or sets the gamma.
        /// </summary>
        public double? Gamma { get; internal set; }

        /// <summary>
        /// Gets or sets the chromaticity coordinates.
        /// </summary>
        public DisplayChromaticityCoordinates ChromaticityCoordinates { get; internal set; }

        /// <summary>
        /// Gets or sets the color gamut coverage associated with this instance.
        /// </summary>
        public IReadOnlyList<DisplayColorGamutCoverage> ColorGamutCoverage { get; internal set; } = Array.Empty<DisplayColorGamutCoverage>();

        /// <summary>
        /// Gets or sets the panel technology.
        /// </summary>
        public DisplayPanelTechnology PanelTechnology { get; internal set; }

        /// <summary>
        /// Gets or sets the panel technology source.
        /// </summary>
        public string PanelTechnologySource
        {
            get => SensorNameTranslation.GetTextByDefaultText(_panelTechnologySourceText);
            internal set => _panelTechnologySourceText = value ?? string.Empty;
        }

        /// <summary>
        /// Gets or sets the frequency range.
        /// </summary>
        public DisplayFrequencyRange FrequencyRange { get; internal set; }

        /// <summary>
        /// Gets or sets the advertised modes associated with this instance.
        /// </summary>
        public IReadOnlyList<DisplayMode> AdvertisedModes { get; internal set; } = Array.Empty<DisplayMode>();

        /// <summary>
        /// Gets or sets the unknown extension count.
        /// </summary>
        public int UnknownExtensionCount { get; internal set; }

        /// <summary>
        /// Gets the panel technology source text.
        /// </summary>
        internal string PanelTechnologySourceText => _panelTechnologySourceText;

        #endregion
    }
}
