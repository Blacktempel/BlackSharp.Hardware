// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SuperIO.BoardProfiles.Nuvoton;
using BlackSharp.Hardware.SuperIO.Identity;

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Maxsun
{
    /// <summary>
    /// Provides a base implementation for maxsun Nuvoton exact board profile.
    /// </summary>
    public abstract class MaxsunNuvotonExactBoardProfileBase : NuvotonExactProductBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MaxsunNuvotonExactBoardProfileBase"/> class.
        /// </summary>
        /// <param name="productName">The product name used by the operation.</param>
        protected MaxsunNuvotonExactBoardProfileBase(string productName)
            : base(ProfileVendorName, productName, NuvotonExactBoardProfileSupport.Nct67xxAndNct668x, NuvotonExactBoardProfileSupport.CreateColorfulNct67xxAndNct668xMappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed profile vendor name value used by this component.
        /// </summary>
        const string ProfileVendorName = "Maxsun";

        #endregion

        #region Protected

        /// <inheritdoc/>
        protected override bool IsSupportedVendor(MainboardIdentity mainboard)
        {
            return Contains(mainboard.Manufacturer, "Maxsun")
                || Contains(mainboard.ProductName, "Maxsun");
        }

        #endregion
    }
}
