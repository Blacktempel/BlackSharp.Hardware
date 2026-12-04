// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Driver.Interop.Enums;
using BlackSharp.Hardware.SuperIO.BoardProfiles.Nuvoton;
using BlackSharp.Hardware.SuperIO.Identity;
using BlackSharp.Hardware.SuperIO.Models;

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Diebold
{
    /// <summary>
    /// Provides a base implementation for diebold Nuvoton exact board profile.
    /// </summary>
    public abstract class DieboldNuvotonExactBoardProfileBase : NuvotonExactProductBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="DieboldNuvotonExactBoardProfileBase"/> class.
        /// </summary>
        /// <param name="productName">The product name used by the operation.</param>
        /// <param name="supportedChips">The supported chips used by the operation.</param>
        /// <param name="mappings">The mappings used by the operation.</param>
        protected DieboldNuvotonExactBoardProfileBase(
            string productName,
            IReadOnlyCollection<MainboardChipModel> supportedChips,
            params SuperIOSensorMapping[] mappings)
            : base(ProfileVendorName, productName, supportedChips, mappings)
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed profile vendor name value used by this component.
        /// </summary>
        const string ProfileVendorName = "DIEBOLD";

        #endregion

        #region Protected

        /// <inheritdoc/>
        protected override bool IsSupportedVendor(MainboardIdentity mainboard)
        {
            return IsDiebold(mainboard);
        }

        #endregion
    }
}
