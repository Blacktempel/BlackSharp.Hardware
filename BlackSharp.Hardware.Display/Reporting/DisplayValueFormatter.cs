// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Display.Enums;
using BlackSharp.Hardware.Display.Localization;

namespace BlackSharp.Hardware.Display.Reporting
{
    /// <summary>
    /// Provides the display value formatter implementation used by the hardware monitoring system.
    /// </summary>
    internal static class DisplayValueFormatter
    {
        #region Public

        /// <summary>
        /// Formats connection type.
        /// </summary>
        /// <param name="connectionType">The connection type used by the operation.</param>
        /// <param name="localizeText">The localize text used by the operation.</param>
        /// <returns>The formatted connection type text.</returns>
        public static string FormatConnectionType(DisplayConnectionType connectionType, bool localizeText = false)
        {
            // Industry acronyms remain invariant; only descriptive connection names use localized
            // resources.
            switch (connectionType)
            {
                case DisplayConnectionType.VGA:                 return "VGA";
                case DisplayConnectionType.SVideo:              return "S-Video";
                case DisplayConnectionType.CompositeVideo:      return GetText(DisplayTextKey.CompositeVideo     , localizeText);
                case DisplayConnectionType.ComponentVideo:      return GetText(DisplayTextKey.ComponentVideo     , localizeText);
                case DisplayConnectionType.DVI:                 return "DVI";
                case DisplayConnectionType.HDMI:                return "HDMI";
                case DisplayConnectionType.LVDS:                return "LVDS";
                case DisplayConnectionType.DisplayPort:         return "DisplayPort";
                case DisplayConnectionType.EmbeddedDisplayPort: return GetText(DisplayTextKey.EmbeddedDisplayPort, localizeText);
                case DisplayConnectionType.Wireless:            return GetText(DisplayTextKey.Wireless           , localizeText);
                case DisplayConnectionType.Internal:            return GetText(DisplayTextKey.Internal           , localizeText);
                case DisplayConnectionType.Virtual:             return GetText(DisplayTextKey.Virtual            , localizeText);
                case DisplayConnectionType.USB:                 return "USB";
                default:                                        return GetText(DisplayTextKey.Unknown            , localizeText);
            }
        }

        /// <summary>
        /// Formats mode source.
        /// </summary>
        /// <param name="source">The source object or buffer from which data is copied.</param>
        /// <param name="localizeText">The localize text used by the operation.</param>
        /// <returns>The formatted mode source text.</returns>
        public static string FormatModeSource(DisplayModeSource source, bool localizeText = false)
        {
            switch (source)
            {
                case DisplayModeSource.EDID:                 return "EDID";
                case DisplayModeSource.OperatingSystem:      return GetText(DisplayTextKey.OperatingSystem     , localizeText);
                case DisplayModeSource.CurrentConfiguration: return GetText(DisplayTextKey.CurrentConfiguration, localizeText);
                default:                                     return GetText(DisplayTextKey.Unknown             , localizeText);
            }
        }

        /// <summary>
        /// Formats panel technology.
        /// </summary>
        /// <param name="technology">The technology used by the operation.</param>
        /// <param name="localizeText">The localize text used by the operation.</param>
        /// <returns>The formatted panel technology text.</returns>
        public static string FormatPanelTechnology(DisplayPanelTechnology technology, bool localizeText = false)
        {
            // Standard panel acronyms are already locale-neutral; only the unknown fallback needs a
            // translated resource.
            switch (technology)
            {
                case DisplayPanelTechnology.CathodeRayTube:            return "CRT";
                case DisplayPanelTechnology.LiquidCrystal:             return "LCD";
                case DisplayPanelTechnology.OrganicLightEmittingDiode: return "OLED";
                case DisplayPanelTechnology.Plasma:                    return "Plasma";
                case DisplayPanelTechnology.LiquidCrystalOnSilicon:    return "LCoS";
                case DisplayPanelTechnology.MicroElectromechanical:    return "MEMS";
                case DisplayPanelTechnology.FieldEmission:             return "FED";
                case DisplayPanelTechnology.MicroLED:                  return "MicroLED";
                case DisplayPanelTechnology.MiniLED:                   return "MiniLED";
                case DisplayPanelTechnology.ThinFilmTransistor:        return "TFT";
                default:                                               return GetText(DisplayTextKey.Unknown, localizeText);
            }
        }

        #endregion

        #region Private

        /// <summary>
        /// Retrieves text.
        /// </summary>
        /// <param name="key">The key used by the operation.</param>
        /// <param name="localizeText">The localize text used by the operation.</param>
        /// <returns>The requested text.</returns>
        private static string GetText(DisplayTextKey key, bool localizeText)
        {
            if (localizeText)
            {
                return DisplayTextTranslation.GetText(key);
            }

            return DisplayTextTranslation.GetInvariantText(key);
        }

        #endregion
    }
}
