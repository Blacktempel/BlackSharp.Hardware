// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Display.Enums;
using BlackSharp.Hardware.Display.Models;

namespace BlackSharp.Hardware.Display.Parsing
{
    /// <summary>
    /// Resolves display panel technology metadata from the available identifiers.
    /// </summary>
    internal static class DisplayPanelTechnologyResolver
    {
        #region Public

        /// <summary>
        /// Processes resolve for the display panel technology component.
        /// </summary>
        /// <param name="edid">The EDID used by the operation.</param>
        public static void Resolve(EdidData edid)
        {
            if (edid == null || edid.PanelTechnology != DisplayPanelTechnology.Unknown)
            {
                return;
            }

            var displayName = (edid.DisplayName ?? string.Empty).ToUpperInvariant();

            if (ContainsOledMarker(displayName))
            {
                edid.PanelTechnology       = DisplayPanelTechnology.OrganicLightEmittingDiode;
                edid.PanelTechnologySource = "EDID display model";
            }
        }

        #endregion

        #region Private

        /// <summary>
        /// Determines whether oled marker.
        /// </summary>
        /// <param name="displayName">The display name used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool ContainsOledMarker(string displayName)
        {
            return displayName.Contains("OLED"   )
                || displayName.Contains("QD-OLED")
                || displayName.Contains("QD OLED")
                || displayName.Contains("QDOLED" )
                || displayName.Contains("WOLED"  )
                || displayName.Contains("AMOLED" );
        }

        #endregion
    }
}
