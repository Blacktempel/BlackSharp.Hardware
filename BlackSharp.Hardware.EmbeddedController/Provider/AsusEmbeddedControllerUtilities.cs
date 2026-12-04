// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Driver.Interop.Enums;
using BlackSharp.Hardware.SuperIO.Access;

namespace BlackSharp.Hardware.EmbeddedController.Provider
{
    /// <summary>
    /// Provides reusable operations for ASUS embedded controller.
    /// </summary>
    static class AsusEmbeddedControllerUtilities
    {
        #region Public

        /// <summary>
        /// Processes supports for the ASUS embedded controller component.
        /// </summary>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        public static bool Supports(MainboardChipDevice chip)
        {
            return chip.Identity.Vendor == MainboardChipVendor.AsusEmbeddedController
                && SupportsLegacyChip(chip.Identity.Chip);
        }

        /// <summary>
        /// Determines whether legacy chip.
        /// </summary>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        public static bool SupportsLegacyChip(MainboardChipModel chip)
        {
            switch (chip)
            {
                case MainboardChipModel.AsusAS99127F:
                case MainboardChipModel.AsusAS99127:
                    return true;
                default:
                    return false;
            }
        }

        #endregion
    }
}
