// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Extensions;
using BlackSharp.Driver.Interop.Enums;
using BlackSharp.Driver.Mainboard;
using BlackSharp.Hardware.SuperIO.Access;
using BlackSharp.Hardware.SuperIO.Identity;

namespace BlackSharp.Hardware.SuperIO
{
    /// <summary>
    /// Provides the NCT6687D layout implementation used by the hardware monitoring system.
    /// </summary>
    internal static class Nct6687DLayout
    {
        #region Fields

        /// <summary>
        /// Stores the known MSI NCT6687DR board markers entries used by this component.
        /// </summary>
        private static readonly string[] s_msiNct6687DRBoardMarkers =
        {
            "B840",
            "B850",
            "B860",
            "X870",
            "Z890",
            "MS-7E17",
            "MS-7E20",
            "MS-7E21",
            "MS-7E22",
            "MS-7E32",
            "MS-7E34",
            "MS-7E39",
            "MS-7E40",
            "MS-7E41",
            "MS-7E42",
            "MS-7E43",
            "MS-7E47",
            "MS-7E48",
            "MS-7E49",
            "MS-7E50",
            "MS-7E51",
            "MS-7E53",
            "MS-7E54",
            "MS-7E56",
            "MS-7E57",
            "MS-7E58",
            "MS-7E59",
            "MS-7E61",
            "MS-7E62",
            "MS-7E65",
            "MS-7E66",
            "MS-7E68",
            "MS-7E70",
            "MS-7E71",
            "MS-7E73",
            "MS-7E74",
            "MS-7E75",
            "MS-7E76",
            "MS-7E77",
            "MS-7E78",
            "MS-7E79",
            "MS-7E80",
            "MS-7E81",
            "MS-7E82",
            "MS-7E83",
            "MS-7E84",
            "MS-7E85",
            "MS-7E86",
            "MS-7E88",
            "MS-7E89",
            "MS-7E91",
            "MS-7E93",
            "MS-7E97",
            "MS-7F01"
        };

        #endregion

        #region Public

        /// <summary>
        /// Processes uses MSI NCT6687DR layout for the NCT6687D layout component.
        /// </summary>
        /// <param name="mainboard">The mainboard used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        public static bool UsesMsiNct6687DRLayout(MainboardIdentity mainboard)
        {
            if (!IsMsiMainboard(mainboard))
            {
                return false;
            }

            foreach (var marker in s_msiNct6687DRBoardMarkers)
            {
                if (StringExtensions.Contains(mainboard.ProductName, marker, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Processes normalize for the NCT6687D layout component.
        /// </summary>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <param name="mainboard">The mainboard used by the operation.</param>
        /// <returns>The value produced by normalize.</returns>
        public static MainboardChipDevice Normalize(MainboardChipDevice chip, MainboardIdentity mainboard)
        {
            if (chip == null)
            {
                return null;
            }

            var usesDrLayout = UsesMsiNct6687DRLayout(mainboard);

            if (chip.Identity.Chip == MainboardChipModel.NuvotonNCT6687D && usesDrLayout)
            {
                return WithChipModel(chip, MainboardChipModel.NuvotonNCT6687DR);
            }

            if (chip.Identity.Chip == MainboardChipModel.NuvotonNCT6687DR && !usesDrLayout)
            {
                return WithChipModel(chip, MainboardChipModel.NuvotonNCT6687D);
            }

            return chip;
        }

        #endregion

        #region Private

        /// <summary>
        /// Processes with chip model for the NCT6687D layout component.
        /// </summary>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <param name="model">The model used by the operation.</param>
        /// <returns>The value produced by with chip model.</returns>
        private static MainboardChipDevice WithChipModel(MainboardChipDevice chip, MainboardChipModel model)
        {
            var chipName = MainboardChipNameResolver.GetChipName(model, chip.Info.RawChipID);

            var identity = new MainboardChipIdentity(chip.Identity.Vendor, model, chip.Identity.VendorName, chipName);

            return new MainboardChipDevice(chip.Index, chip.Info, identity);
        }

        /// <summary>
        /// Determines whether MSI mainboard.
        /// </summary>
        /// <param name="mainboard">The mainboard used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool IsMsiMainboard(MainboardIdentity mainboard)
        {
            return mainboard != null
                && (
                    StringExtensions.Contains(mainboard.Manufacturer, "MSI"       , StringComparison.OrdinalIgnoreCase)
                 || StringExtensions.Contains(mainboard.Manufacturer, "Micro-Star", StringComparison.OrdinalIgnoreCase)
                 || StringExtensions.Contains(mainboard.ProductName , "MSI"       , StringComparison.OrdinalIgnoreCase)
                 || StringExtensions.Contains(mainboard.ProductName , "MEG"       , StringComparison.OrdinalIgnoreCase)
                 || StringExtensions.Contains(mainboard.ProductName , "MPG"       , StringComparison.OrdinalIgnoreCase)
                 || StringExtensions.Contains(mainboard.ProductName , "MAG"       , StringComparison.OrdinalIgnoreCase));
        }

        #endregion
    }
}
