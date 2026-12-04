// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions;
using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Abstractions.Interfaces;
using BlackSharp.Hardware.Abstractions.Models;
using BlackSharp.Hardware.Abstractions.Units;
using BlackSharp.Hardware.Display.Localization;
using BlackSharp.Hardware.Display.Models;
using BlackSharp.Hardware.Localization;
using System.Globalization;

namespace BlackSharp.Hardware.Display.Reporting
{
    /// <summary>
    /// Creates display information instances from the available platform data.
    /// </summary>
    internal static class DisplayInformationFactory
    {
        #region Public

        /// <summary>
        /// Processes create for the display information component.
        /// </summary>
        /// <param name="hardwareID">The hardware identifier.</param>
        /// <param name="display">The display used by the operation.</param>
        /// <param name="includeRawEDIDInformation">The include raw EDID information used by the operation.</param>
        /// <returns>The create entries.</returns>
        public static IReadOnlyList<IHardwareInformation> Create(
            string hardwareID,
            DisplayDeviceInfo display,
            bool includeRawEDIDInformation)
        {
            var information = new List<IHardwareInformation>();

            // Preserve raw EDID identifiers alongside friendly text so reports remain useful when
            // a manufacturer or product is absent from the local lookup database.
            AddText(information, hardwareID, DisplayTextKey.MonitorName     , DisplayTextKey.CategoryDisplay, display.Name            );
            AddText(information, hardwareID, DisplayTextKey.ManufacturerName, DisplayTextKey.CategoryDisplay, display.ManufacturerName);

            AddText(
                information,
                hardwareID,
                DisplayTextKey.ManufacturerID,
                DisplayTextKey.CategoryEDID,
                display.ManufacturerID,
                HardwareInformationKind.Identifier);

            AddText(information, hardwareID, DisplayTextKey.SerialNumber, DisplayTextKey.CategoryDisplay, display.SerialNumber);

            if (display.ProductCode.HasValue)
            {
                AddText(
                    information,
                    hardwareID,
                    DisplayTextKey.ProductCode,
                    DisplayTextKey.CategoryEDID,
                    display.ProductCode.Value.ToString(CultureInfo.InvariantCulture),
                    HardwareInformationKind.Identifier,
                    "0x" + display.ProductCode.Value.ToString("X4", CultureInfo.InvariantCulture));
            }

            AddManufactureDate(information, hardwareID, display);

            AddNullableMeasurement(
                information,
                hardwareID,
                DisplayTextKey.MaximumHorizontalSize,
                DisplayTextKey.CategoryDisplay,
                display.MaximumHorizontalSizeMillimeters,
                HardwareUnits.Millimeters);

            AddNullableMeasurement(
                information,
                hardwareID,
                DisplayTextKey.MaximumVerticalSize,
                DisplayTextKey.CategoryDisplay,
                display.MaximumVerticalSizeMillimeters,
                HardwareUnits.Millimeters);

            if (display.DiagonalSizeInches.HasValue)
            {
                var rawValue = display.DiagonalSizeInches.Value.ToString(CultureInfo.InvariantCulture);

                AddText(
                    information,
                    hardwareID,
                    DisplayTextKey.DiagonalSize,
                    DisplayTextKey.CategoryDisplay,
                    display.DiagonalSizeInches.Value.ToString("0.##", CultureInfo.InvariantCulture) + " " + HardwareUnits.Inches,
                    HardwareInformationKind.Number,
                    rawValue);
            }

            AddFrequencyRange(information, hardwareID, display.FrequencyRange);

            // Panel and connection types are localized for display but retain their source or
            // enumeration identity as machine-readable metadata.
            AddText(
                information,
                hardwareID,
                DisplayTextKey.PanelType,
                DisplayTextKey.CategoryDisplay,
                DisplayValueFormatter.FormatPanelTechnology(display.PanelTechnology, true),
                HardwareInformationKind.Enumeration,
                display.PanelTechnologySource);

            AddText(
                information,
                hardwareID,
                DisplayTextKey.ConnectionType,
                DisplayTextKey.CategoryDisplay,
                DisplayValueFormatter.FormatConnectionType(display.ConnectionType, true),
                HardwareInformationKind.Enumeration);

            AddText(
                information,
                hardwareID,
                DisplayTextKey.InternalDisplay,
                DisplayTextKey.CategoryDisplay,
                HardwareTextTranslation.GetBoolean(display.IsInternal),
                HardwareInformationKind.Boolean);

            AddText(
                information,
                hardwareID,
                DisplayTextKey.PrimaryDisplay,
                DisplayTextKey.CategoryDisplay,
                HardwareTextTranslation.GetBoolean(display.IsPrimary),
                HardwareInformationKind.Boolean);

            AddText(information, hardwareID, DisplayTextKey.Connector, DisplayTextKey.CategoryDisplay, display.ConnectorName);

            if (display.VCPBrightness.HasValue)
            {
                var brightness = display.VCPBrightness.Value.ToString(CultureInfo.InvariantCulture);
                var maximum    = display.VCPBrightnessMaximum?.ToString(CultureInfo.InvariantCulture);

                AddText(
                    information,
                    hardwareID,
                    DisplayTextKey.VCPBrightness,
                    DisplayTextKey.CategoryDisplay,
                    string.IsNullOrEmpty(maximum) ? brightness : brightness + " / " + maximum,
                    HardwareInformationKind.Number,
                    brightness);
            }

            if (display.VCPPowerMode.HasValue)
            {
                var powerMode = display.VCPPowerMode.Value.ToString("X2", CultureInfo.InvariantCulture);

                AddText(
                    information,
                    hardwareID,
                    DisplayTextKey.VCPPowerMode,
                    DisplayTextKey.CategoryDisplay,
                    "0x" + powerMode,
                    HardwareInformationKind.Enumeration,
                    display.VCPPowerMode.Value.ToString(CultureInfo.InvariantCulture));
            }

            AddText(
                information,
                hardwareID,
                DisplayTextKey.DevicePath,
                DisplayTextKey.CategoryDisplay,
                display.DevicePath,
                HardwareInformationKind.Identifier);

            if (display.CurrentMode != null)
            {
                // Current timing is reported separately from the complete supported-mode list.
                AddText(
                    information,
                    hardwareID,
                    DisplayTextKey.CurrentDisplayMode,
                    DisplayTextKey.CategoryDisplayModes,
                    display.CurrentMode.ToString());
            }

            AddNullableMeasurement(
                information,
                hardwareID,
                DisplayTextKey.CurrentHorizontalFrequency,
                DisplayTextKey.CategoryDisplayModes,
                display.CurrentHorizontalFrequencyHz / 1000.0,
                HardwareUnits.Kilohertz);

            AddNullableMeasurement(
                information,
                hardwareID,
                DisplayTextKey.CurrentVerticalFrequency,
                DisplayTextKey.CategoryDisplayModes,
                display.CurrentVerticalFrequencyHz,
                HardwareUnits.Hertz);

            AddModeList(information, hardwareID, DisplayTextKey.AdvertisedDisplayModes     , display.AdvertisedModes     );
            AddModeList(information, hardwareID, DisplayTextKey.OperatingSystemDisplayModes, display.OperatingSystemModes);

            AddColorGamutInformation(information, hardwareID, display);

            AddEDIDInformation(information, hardwareID, display.EDID, includeRawEDIDInformation);

            return information;
        }

        /// <summary>
        /// Formats modes.
        /// </summary>
        /// <param name="modes">The modes used by the operation.</param>
        /// <returns>The formatted modes text.</returns>
        public static string FormatModes(IReadOnlyList<DisplayMode> modes)
        {
            if (modes == null || modes.Count == 0)
            {
                return string.Empty;
            }

            return string.Join(", ", modes.Select(mode => mode.ToInvariantString()).ToArray());
        }

        #endregion

        #region Private

        /// <summary>
        /// Adds color gamut information.
        /// </summary>
        /// <param name="information">The information used by the operation.</param>
        /// <param name="hardwareID">The hardware identifier.</param>
        /// <param name="display">The display used by the operation.</param>
        private static void AddColorGamutInformation(
            ICollection<IHardwareInformation> information,
            string hardwareID,
            DisplayDeviceInfo display)
        {
            // Publish each calculated reference-gamut coverage value as a separate report entry.
            foreach (var gamut in display.ColorGamutCoverage ?? Array.Empty<DisplayColorGamutCoverage>())
            {
                var rawValue = gamut.CoveragePercent.ToString(CultureInfo.InvariantCulture);

                AddText(
                    information,
                    hardwareID,
                    gamut.Name + "Coverage",
                    gamut.Name + " " + DisplayTextTranslation.GetText(DisplayTextKey.Coverage),
                    DisplayTextKey.CategoryColorGamut,
                    gamut.CoveragePercent.ToString("0.##", CultureInfo.InvariantCulture) + " " + HardwareUnits.Percent,
                    HardwareInformationKind.Number,
                    rawValue);
            }

            var coordinates = display.ChromaticityCoordinates;

            if (coordinates == null)
            {
                return;
            }

            AddChromaticityCoordinate(information, hardwareID, DisplayTextKey.RedPrimary  , coordinates.Red  );
            AddChromaticityCoordinate(information, hardwareID, DisplayTextKey.GreenPrimary, coordinates.Green);
            AddChromaticityCoordinate(information, hardwareID, DisplayTextKey.BluePrimary , coordinates.Blue );
            AddChromaticityCoordinate(information, hardwareID, DisplayTextKey.WhitePoint  , coordinates.White);
        }

        /// <summary>
        /// Adds chromaticity coordinate.
        /// </summary>
        /// <param name="information">The information used by the operation.</param>
        /// <param name="hardwareID">The hardware identifier.</param>
        /// <param name="nameKey">The name key used by the operation.</param>
        /// <param name="coordinate">The coordinate used by the operation.</param>
        private static void AddChromaticityCoordinate(
            ICollection<IHardwareInformation> information,
            string hardwareID,
            DisplayTextKey nameKey,
            ChromaticityCoordinate coordinate)
        {
            var rawValue = "x="   + coordinate.X.ToString(CultureInfo.InvariantCulture)
                         + ", y=" + coordinate.Y.ToString(CultureInfo.InvariantCulture);

            AddText(
                information,
                hardwareID,
                nameKey,
                DisplayTextKey.CategoryColorGamut,
                "x="   + coordinate.X.ToString("0.####", CultureInfo.InvariantCulture)
              + ", y=" + coordinate.Y.ToString("0.####", CultureInfo.InvariantCulture),
                HardwareInformationKind.Number,
                rawValue);
        }

        /// <summary>
        /// Adds EDID information.
        /// </summary>
        /// <param name="information">The information used by the operation.</param>
        /// <param name="hardwareID">The hardware identifier.</param>
        /// <param name="edid">The EDID used by the operation.</param>
        /// <param name="includeRawEDIDInformation">The include raw EDID information used by the operation.</param>
        private static void AddEDIDInformation(
            ICollection<IHardwareInformation> information,
            string hardwareID,
            EdidData edid,
            bool includeRawEDIDInformation)
        {
            if (edid == null)
            {
                return;
            }

            // Validity and completeness are reported independently: a captured prefix can have valid checksums while
            // still missing extension blocks declared by the base EDID.
            AddText(
                information,
                hardwareID,
                DisplayTextKey.EDIDVersion,
                DisplayTextKey.CategoryEDID,
                edid.Version,
                HardwareInformationKind.Version);

            AddText(
                information,
                hardwareID,
                DisplayTextKey.EDIDValid,
                DisplayTextKey.CategoryEDID,
                HardwareTextTranslation.GetBoolean(edid.IsValid),
                HardwareInformationKind.Boolean);

            AddText(
                information,
                hardwareID,
                DisplayTextKey.EDIDComplete,
                DisplayTextKey.CategoryEDID,
                HardwareTextTranslation.GetBoolean(edid.IsComplete),
                HardwareInformationKind.Boolean);

            AddText(
                information,
                hardwareID,
                DisplayTextKey.EDIDBlockChecksums,
                DisplayTextKey.CategoryEDID,
                string.Join(
                    ", ",
                    edid.BlockChecksumValidity
                        .Select(value => HardwareTextTranslation.GetBoolean(value))
                        .ToArray()),
                HardwareInformationKind.Flags);

            if (edid.BitDepth.HasValue)
            {
                AddText(
                    information,
                    hardwareID,
                    DisplayTextKey.ColorBitDepth,
                    DisplayTextKey.CategoryEDID,
                    edid.BitDepth.Value.ToString(CultureInfo.InvariantCulture) + " " + HardwareUnits.Bits,
                    HardwareInformationKind.Integer,
                    edid.BitDepth.Value.ToString(CultureInfo.InvariantCulture));
            }

            if (edid.Gamma.HasValue)
            {
                AddText(
                    information,
                    hardwareID,
                    DisplayTextKey.Gamma,
                    DisplayTextKey.CategoryEDID,
                    edid.Gamma.Value.ToString("0.##", CultureInfo.InvariantCulture),
                    HardwareInformationKind.Number,
                    edid.Gamma.Value.ToString(CultureInfo.InvariantCulture));
            }

            if (includeRawEDIDInformation)
            {
                // Raw bytes are intentionally opt-in because they can dominate ordinary reports, but they remain useful
                // for reproducing parser and monitor-firmware issues.
                AddText(
                    information,
                    hardwareID,
                    DisplayTextKey.RawEDID,
                    DisplayTextKey.CategoryEDID,
                    BitConverter.ToString(edid.RawData.ToArray()).Replace('-', ' '),
                    HardwareInformationKind.Bytes);
            }
        }

        /// <summary>
        /// Adds frequency range.
        /// </summary>
        /// <param name="information">The information used by the operation.</param>
        /// <param name="hardwareID">The hardware identifier.</param>
        /// <param name="range">The range used by the operation.</param>
        private static void AddFrequencyRange(
            ICollection<IHardwareInformation> information,
            string hardwareID,
            DisplayFrequencyRange range)
        {
            if (range == null)
            {
                return;
            }

            AddRange(
                information,
                hardwareID,
                DisplayTextKey.HorizontalFrequency,
                range.MinimumHorizontalKHz,
                range.MaximumHorizontalKHz,
                HardwareUnits.Kilohertz);

            AddRange(
                information,
                hardwareID,
                DisplayTextKey.VerticalFrequency,
                range.MinimumVerticalHz,
                range.MaximumVerticalHz,
                HardwareUnits.Hertz);

            AddNullableMeasurement(
                information,
                hardwareID,
                DisplayTextKey.MaximumPixelClock,
                DisplayTextKey.CategoryEDID,
                range.MaximumPixelClockMHz,
                HardwareUnits.Megahertz);
        }

        /// <summary>
        /// Adds manufacture date.
        /// </summary>
        /// <param name="information">The information used by the operation.</param>
        /// <param name="hardwareID">The hardware identifier.</param>
        /// <param name="display">The display used by the operation.</param>
        private static void AddManufactureDate(
            ICollection<IHardwareInformation> information,
            string hardwareID,
            DisplayDeviceInfo display)
        {
            if (!display.ManufactureYear.HasValue)
            {
                return;
            }

            string value;

            // EDID reuses the date fields for either an ISO-style production week or a model year. Preserve that
            // distinction in the human-readable value instead of inventing a week for model-year records.
            if (display.ManufactureYearIsModelYear)
            {
                value = DisplayTextTranslation.GetText(DisplayTextKey.ModelYear)
                    + " "
                    + display.ManufactureYear.Value.ToString(CultureInfo.InvariantCulture);
            }
            else if (display.ManufactureWeek.HasValue)
            {
                value = DisplayTextTranslation.GetText(DisplayTextKey.Week)
                    + " "
                    + display.ManufactureWeek.Value.ToString(CultureInfo.InvariantCulture)
                    + ", "
                    + display.ManufactureYear.Value.ToString(CultureInfo.InvariantCulture);
            }
            else
            {
                value = display.ManufactureYear.Value.ToString(CultureInfo.InvariantCulture);
            }

            AddText(
                information,
                hardwareID,
                DisplayTextKey.ManufactureDate,
                DisplayTextKey.CategoryDisplay,
                value,
                HardwareInformationKind.DateTime);
        }

        /// <summary>
        /// Adds mode list.
        /// </summary>
        /// <param name="information">The information used by the operation.</param>
        /// <param name="hardwareID">The hardware identifier.</param>
        /// <param name="nameKey">The name key used by the operation.</param>
        /// <param name="modes">The modes used by the operation.</param>
        private static void AddModeList(
            ICollection<IHardwareInformation> information,
            string hardwareID,
            DisplayTextKey nameKey,
            IReadOnlyList<DisplayMode> modes)
        {
            if (modes == null || modes.Count == 0)
            {
                return;
            }

            var informationID = HardwareIDUtilities.CombineSegments(hardwareID, HardwareIDSegments.Information, nameKey.ToString());
            var children      = modes
                .Select(
                    (mode, index) =>
                        (IHardwareInformation)new HardwareInformation(
                            HardwareIDUtilities.CombineSegments(informationID, (index + 1).ToString("D3", CultureInfo.InvariantCulture)),
                            mode.ToString(),
                            string.Empty,
                            HardwareInformationKind.Text,
                            DisplayValueFormatter.FormatModeSource(mode.Source, true)))
                .ToArray();

            var modeKey = children.Length == 1
                        ? DisplayTextKey.ModeSingular
                        : DisplayTextKey.ModePlural;

            var value   = children.Length.ToString(CultureInfo.InvariantCulture) + " " + DisplayTextTranslation.GetText(modeKey);

            information.Add(
                new HardwareInformation(
                    informationID,
                    DisplayTextTranslation.GetText(nameKey),
                    DisplayTextTranslation.GetText(DisplayTextKey.CategoryDisplayModes),
                    children,
                    value));
        }

        /// <summary>
        /// Adds nullable measurement.
        /// </summary>
        /// <typeparam name="T">The T type.</typeparam>
        /// <param name="information">The information used by the operation.</param>
        /// <param name="hardwareID">The hardware identifier.</param>
        /// <param name="nameKey">The name key used by the operation.</param>
        /// <param name="categoryKey">The category key used by the operation.</param>
        /// <param name="value">The value to use for add nullable measurement.</param>
        /// <param name="unit">The unit used by the operation.</param>
        private static void AddNullableMeasurement<T>(
            ICollection<IHardwareInformation> information,
            string hardwareID,
            DisplayTextKey nameKey,
            DisplayTextKey categoryKey,
            T? value,
            string unit)
            where T : struct, IFormattable
        {
            if (!value.HasValue)
            {
                return;
            }

            var rawValue = value.Value.ToString(null, CultureInfo.InvariantCulture);

            AddText(
                information,
                hardwareID,
                nameKey,
                categoryKey,
                value.Value.ToString("0.###", CultureInfo.InvariantCulture) + " " + unit,
                HardwareInformationKind.Number,
                rawValue);
        }

        /// <summary>
        /// Adds range.
        /// </summary>
        /// <param name="information">The information used by the operation.</param>
        /// <param name="hardwareID">The hardware identifier.</param>
        /// <param name="nameKey">The name key used by the operation.</param>
        /// <param name="minimum">The minimum used by the operation.</param>
        /// <param name="maximum">The maximum used by the operation.</param>
        /// <param name="unit">The unit used by the operation.</param>
        private static void AddRange(
            ICollection<IHardwareInformation> information,
            string hardwareID,
            DisplayTextKey nameKey,
            double? minimum,
            double? maximum,
            string unit)
        {
            if (!minimum.HasValue && !maximum.HasValue)
            {
                return;
            }

            var value = minimum.HasValue && maximum.HasValue
                      ? minimum.Value.ToString("0.###", CultureInfo.InvariantCulture) + " - " + maximum.Value.ToString("0.###", CultureInfo.InvariantCulture)
                      : (minimum ?? maximum).Value.ToString("0.###", CultureInfo.InvariantCulture);

            var rawValue = minimum.HasValue && maximum.HasValue
                         ? minimum.Value.ToString(CultureInfo.InvariantCulture) + " - " + maximum.Value.ToString(CultureInfo.InvariantCulture)
                         : (minimum ?? maximum).Value.ToString(CultureInfo.InvariantCulture);

            AddText(
                information,
                hardwareID,
                nameKey,
                DisplayTextKey.CategoryEDID,
                value + " " + unit,
                HardwareInformationKind.Number,
                rawValue);
        }

        /// <summary>
        /// Adds text.
        /// </summary>
        /// <param name="information">The information used by the operation.</param>
        /// <param name="hardwareID">The hardware identifier.</param>
        /// <param name="nameKey">The name key used by the operation.</param>
        /// <param name="categoryKey">The category key used by the operation.</param>
        /// <param name="value">The value to use for add text.</param>
        private static void AddText(
            ICollection<IHardwareInformation> information,
            string hardwareID,
            DisplayTextKey nameKey,
            DisplayTextKey categoryKey,
            string value)
        {
            AddText(information, hardwareID, nameKey, categoryKey, value, HardwareInformationKind.Text, string.Empty);
        }

        /// <summary>
        /// Adds text.
        /// </summary>
        /// <param name="information">The information used by the operation.</param>
        /// <param name="hardwareID">The hardware identifier.</param>
        /// <param name="nameKey">The name key used by the operation.</param>
        /// <param name="categoryKey">The category key used by the operation.</param>
        /// <param name="value">The value to use for add text.</param>
        /// <param name="kind">The kind used by the operation.</param>
        private static void AddText(
            ICollection<IHardwareInformation> information,
            string hardwareID,
            DisplayTextKey nameKey,
            DisplayTextKey categoryKey,
            string value,
            HardwareInformationKind kind)
        {
            AddText(information, hardwareID, nameKey, categoryKey, value, kind, string.Empty);
        }

        /// <summary>
        /// Adds text.
        /// </summary>
        /// <param name="information">The information used by the operation.</param>
        /// <param name="hardwareID">The hardware identifier.</param>
        /// <param name="nameKey">The name key used by the operation.</param>
        /// <param name="categoryKey">The category key used by the operation.</param>
        /// <param name="value">The value to use for add text.</param>
        /// <param name="kind">The kind used by the operation.</param>
        /// <param name="rawValue">The raw value used by the operation.</param>
        private static void AddText(
            ICollection<IHardwareInformation> information,
            string hardwareID,
            DisplayTextKey nameKey,
            DisplayTextKey categoryKey,
            string value,
            HardwareInformationKind kind,
            string rawValue)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return;
            }

            information.Add(
                new HardwareInformation(
                    HardwareIDUtilities.CombineSegments(hardwareID, HardwareIDSegments.Information, nameKey.ToString()),
                    DisplayTextTranslation.GetText(nameKey),
                    DisplayTextTranslation.GetText(categoryKey),
                    kind,
                    value,
                    rawValue));
        }

        /// <summary>
        /// Adds text.
        /// </summary>
        /// <param name="information">The information used by the operation.</param>
        /// <param name="hardwareID">The hardware identifier.</param>
        /// <param name="informationIDSuffix">The information ID suffix used by the operation.</param>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <param name="categoryKey">The category key used by the operation.</param>
        /// <param name="value">The value to use for add text.</param>
        /// <param name="kind">The kind used by the operation.</param>
        /// <param name="rawValue">The raw value used by the operation.</param>
        private static void AddText(
            ICollection<IHardwareInformation> information,
            string hardwareID,
            string informationIDSuffix,
            string name,
            DisplayTextKey categoryKey,
            string value,
            HardwareInformationKind kind,
            string rawValue)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return;
            }

            information.Add(
                new HardwareInformation(
                    HardwareIDUtilities.CombineSegments(hardwareID, HardwareIDSegments.Information, HardwareIDUtilities.SanitizeSegment(informationIDSuffix, HardwareIDSegments.Display)),
                    name,
                    DisplayTextTranslation.GetText(categoryKey),
                    kind,
                    value,
                    rawValue));
        }

        #endregion
    }
}
