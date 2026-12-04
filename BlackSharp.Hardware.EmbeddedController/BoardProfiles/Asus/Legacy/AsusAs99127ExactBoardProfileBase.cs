// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SuperIO.BoardProfiles.Legacy;
using BlackSharp.Hardware.SuperIO.Identity;

namespace BlackSharp.Hardware.EmbeddedController.BoardProfiles.Asus.Legacy
{
    /// <summary>
    /// Provides a base implementation for ASUS AS99127 exact board profile.
    /// </summary>
    public abstract class AsusAs99127ExactBoardProfileBase : LegacyExactProductBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="AsusAs99127ExactBoardProfileBase"/> class.
        /// </summary>
        /// <param name="productName">The product name used by the operation.</param>
        protected AsusAs99127ExactBoardProfileBase(string productName)
            : base(ProfileVendorName, productName, AsusAs99127BoardProfileData.SupportedChips, AsusAs99127BoardProfileData.CreateMappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed profile vendor name value used by this component.
        /// </summary>
        const string ProfileVendorName = "ASUS";

        #endregion

        #region Protected

        /// <inheritdoc/>
        protected override bool IsSupportedVendor(MainboardIdentity mainboard)
        {
            return IsAsus(mainboard);
        }

        #endregion
    }
}
