// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SuperIO.BoardProfiles.Legacy;
using BlackSharp.Hardware.SuperIO.Identity;

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Sapphire
{
    /// <summary>
    /// Provides a base implementation for sapphire Winbond exact board profile.
    /// </summary>
    public abstract class SapphireWinbondExactBoardProfileBase : LegacyExactProductBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="SapphireWinbondExactBoardProfileBase"/> class.
        /// </summary>
        /// <param name="productName">The product name used by the operation.</param>
        protected SapphireWinbondExactBoardProfileBase(string productName)
            : base(ProfileVendorName, productName, LegacyBoardProfileChipSets.Winbond, LegacyBoardProfileMappings.CreateGenericWinbondMappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed profile vendor name value used by this component.
        /// </summary>
        const string ProfileVendorName = "Sapphire";

        #endregion

        #region Protected

        /// <inheritdoc/>
        protected override bool IsSupportedVendor(MainboardIdentity mainboard)
        {
            return IsSapphire(mainboard);
        }

        #endregion
    }
}
