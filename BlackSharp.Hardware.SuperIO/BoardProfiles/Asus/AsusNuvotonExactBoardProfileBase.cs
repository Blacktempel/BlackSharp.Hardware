// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SuperIO.Access;
using BlackSharp.Hardware.SuperIO.BoardProfiles.Nuvoton;
using BlackSharp.Hardware.SuperIO.Identity;
using BlackSharp.Hardware.SuperIO.Profiles;

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Asus
{
    /// <summary>
    /// Provides a base implementation for ASUS Nuvoton exact board profile.
    /// </summary>
    public abstract class AsusNuvotonExactBoardProfileBase : NuvotonBoardProfileVendorHelpers
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="AsusNuvotonExactBoardProfileBase"/> class.
        /// </summary>
        /// <param name="displayName">The display name used by the operation.</param>
        /// <param name="productName">The product name used by the operation.</param>
        protected AsusNuvotonExactBoardProfileBase(string displayName, string productName)
            : base(NuvotonExactBoardProfileSupport.CreateAsusNct67xxAndNct668xMappings(productName))
        {
            _DisplayName = displayName;
            _ProductName = productName;
        }

        #endregion

        #region Fields

        /// <summary>
        /// Stores the display name state associated with this instance.
        /// </summary>
        readonly string _DisplayName;

        /// <summary>
        /// Stores the product name state associated with this instance.
        /// </summary>
        readonly string _ProductName;

        #endregion

        #region Properties

        /// <inheritdoc/>
        public override string Name => "ASUS " + _DisplayName;

        /// <inheritdoc/>
        public override int SelectionScore => SuperIOBoardProfileSelectionScores.Exact + _ProductName.Length;

        /// <inheritdoc/>
        protected override bool KeepUnmappedSensors => false;

        #endregion

        #region Public

        /// <inheritdoc/>
        public override bool Supports(MainboardIdentity mainboard, MainboardChipDevice chip)
        {
            return NuvotonExactBoardProfileSupport.Nct67xxAndNct668x.Contains(chip.Identity.Chip)
                && IsAsus(mainboard)
                && ProductContains(mainboard, _ProductName);
        }

        #endregion
    }
}
