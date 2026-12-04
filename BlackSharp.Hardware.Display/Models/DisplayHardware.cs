// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions;
using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Abstractions.Interfaces;
using BlackSharp.Hardware.Display.Reporting;
using BlackSharp.Hardware.Localization;
using System.Globalization;
using System.Text;

namespace BlackSharp.Hardware.Display.Models
{
    /// <summary>
    /// Provides the display hardware implementation used by the hardware monitoring system.
    /// </summary>
    public sealed class DisplayHardware : IHardware, IHardwareReportProvider
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="DisplayHardware"/> class.
        /// </summary>
        /// <param name="display">The display used by the operation.</param>
        /// <param name="includeRawEDIDInformation">The include raw EDID information used by the operation.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="display"/> is <see langword="null"/>.
        /// </exception>
        internal DisplayHardware(DisplayDeviceInfo display, bool includeRawEDIDInformation)
        {
            _display                   = display ?? throw new ArgumentNullException(nameof(display));
            _includeRawEDIDInformation = includeRawEDIDInformation;

            _id = HardwareIDUtilities.CombineSegments(
                HardwareIDSegments.Display,
                HardwareIDUtilities.SanitizeSegment(GetStableID(display), HardwareIDSegments.Display));

            _information            = DisplayInformationFactory.Create(_id, display, includeRawEDIDInformation);
            _informationCultureName = HardwareLocalization.CurrentCulture.Name;
        }

        #endregion

        #region Fields

        private readonly DisplayDeviceInfo _display;
        private readonly string            _id;

        /// <summary>
        /// Stores the include raw EDID information state associated with this instance.
        /// </summary>
        private readonly bool                       _includeRawEDIDInformation;

        /// <summary>
        /// Synchronizes access to state shared by concurrent operations.
        /// </summary>
        private readonly object                     _informationSyncRoot = new();

        /// <summary>
        /// Stores the known information entries used by this component.
        /// </summary>
        private IReadOnlyList<IHardwareInformation> _information;

        /// <summary>
        /// Stores the information culture name state associated with this instance.
        /// </summary>
        private string                              _informationCultureName;

        #endregion

        #region Properties

        /// <inheritdoc/>
        public string ID   => _id;

        /// <inheritdoc/>
        public string Name => string.IsNullOrWhiteSpace(_display.Name)
            ? SensorNameTranslation.GetText(SensorNameKey.Display)
            : _display.Name;

        /// <inheritdoc/>
        public HardwareType HardwareType => HardwareType.Display;

        /// <inheritdoc/>
        public string Manufacturer => _display.ManufacturerName;

        /// <inheritdoc/>
        public string Model        => Name;

        /// <inheritdoc/>
        public string SerialNumber => _display.SerialNumber;

        /// <inheritdoc/>
        public IReadOnlyList<IHardwareInformation> Information
        {
            get
            {
                lock (_informationSyncRoot)
                {
                    var cultureName = HardwareLocalization.CurrentCulture.Name;

                    if (!StringComparer.Ordinal.Equals(_informationCultureName, cultureName))
                    {
                        _information            = DisplayInformationFactory.Create(_id, _display, _includeRawEDIDInformation);
                        _informationCultureName = cultureName;
                    }

                    return _information;
                }
            }
        }

        /// <inheritdoc/>
        public IReadOnlyList<ISensor>   Sensors     => Array.Empty<ISensor>();

        /// <inheritdoc/>
        public IReadOnlyList<IControl>  Controls    => Array.Empty<IControl>();

        /// <inheritdoc/>
        public IReadOnlyList<IHardware> SubHardware => Array.Empty<IHardware>();

        /// <summary>
        /// Gets the display.
        /// </summary>
        public DisplayDeviceInfo Display => _display;

        #endregion

        #region Public

        /// <inheritdoc/>
        public string GetReport()
        {
            var builder = new StringBuilder();

            // Emit invariant labels and formatting so exported reports remain stable regardless of the UI culture.
            builder.Append("Name: "                   ).AppendLine(string.IsNullOrWhiteSpace(_display.Name) ? SensorNameTranslation.GetInvariantText(SensorNameKey.Display) : _display.Name);
            builder.Append("Manufacturer: "           ).AppendLine(Manufacturer);
            builder.Append("Manufacturer ID: "        ).AppendLine(_display.ManufacturerID);
            builder.Append("Product Code: "           ).AppendLine(_display.ProductCode.HasValue ? "0x" + _display.ProductCode.Value.ToString("X4", CultureInfo.InvariantCulture) : string.Empty);
            builder.Append("Serial Number: "          ).AppendLine(SerialNumber);
            builder.Append("Connection: "             ).AppendLine(DisplayValueFormatter.FormatConnectionType(_display.ConnectionType));
            builder.Append("Panel Technology: "       ).AppendLine(DisplayValueFormatter.FormatPanelTechnology(_display.PanelTechnology));
            builder.Append("Panel Technology Source: ").AppendLine(_display.PanelTechnologySourceText);
            builder.Append("Device Path: "            ).AppendLine(_display.DevicePath);
            builder.Append("EDID: "                   ).AppendLine(_display.EDID == null ? "Unavailable" : "Available");

            if (_display.VCPBrightness.HasValue)
            {
                builder.Append("VCP Brightness: ")
                    .Append(_display.VCPBrightness.Value.ToString(CultureInfo.InvariantCulture))
                    .Append(" / ")
                    .AppendLine(_display.VCPBrightnessMaximum?.ToString(CultureInfo.InvariantCulture) ?? string.Empty);
            }

            if (_display.VCPPowerMode.HasValue)
            {
                builder.Append("VCP Power Mode: 0x")
                    .AppendLine(_display.VCPPowerMode.Value.ToString("X2", CultureInfo.InvariantCulture));
            }

            if (_display.MaximumHorizontalSizeMillimeters.HasValue
             && _display.MaximumVerticalSizeMillimeters.HasValue)
            {
                builder.Append("Physical Size: ")
                    .Append(_display.MaximumHorizontalSizeMillimeters.Value.ToString(CultureInfo.InvariantCulture))
                    .Append(" x ")
                    .Append(_display.MaximumVerticalSizeMillimeters.Value.ToString(CultureInfo.InvariantCulture))
                    .AppendLine(" mm");
            }

            if (_display.CurrentMode != null)
            {
                builder.Append("Current Mode: ").AppendLine(_display.CurrentMode.ToInvariantString());
            }

            var colorGamutCoverage = _display.ColorGamutCoverage ?? Array.Empty<DisplayColorGamutCoverage>();

            if (colorGamutCoverage.Count > 0)
            {
                builder.AppendLine("Color Gamut:");

                // Append one readable coverage line for every evaluated reference color space.
                foreach (var gamut in colorGamutCoverage)
                {
                    builder.Append("  ")
                        .Append(gamut.Name)
                        .Append(" Coverage: ")
                        .Append(gamut.CoveragePercent.ToString("0.##", CultureInfo.InvariantCulture))
                        .AppendLine(" %");
                }
            }

            builder.Append("Advertised Modes: "      ).AppendLine(DisplayInformationFactory.FormatModes(_display.AdvertisedModes     ));
            builder.Append("Operating System Modes: ").AppendLine(DisplayInformationFactory.FormatModes(_display.OperatingSystemModes));

            return builder.ToString();
        }

        /// <inheritdoc/>
        public void Refresh()
        {
            // No refresh operation is required for display hardware.
        }

        #endregion

        #region Private

        /// <summary>
        /// Retrieves stable ID.
        /// </summary>
        /// <param name="display">The display used by the operation.</param>
        /// <returns>The requested stable ID.</returns>
        private static string GetStableID(DisplayDeviceInfo display)
        {
            if (!string.IsNullOrWhiteSpace(display.ID))
            {
                return display.ID;
            }

            if (!string.IsNullOrWhiteSpace(display.DevicePath))
            {
                return display.DevicePath;
            }

            if (!string.IsNullOrWhiteSpace(display.SerialNumber))
            {
                return display.SerialNumber;
            }

            return display.ManufacturerID + "-" + display.ProductCode + "-" + display.Name;
        }

        #endregion
    }
}
