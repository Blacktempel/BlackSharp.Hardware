// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Driver.Interop.Enums;
using BlackSharp.Hardware.SuperIO.BoardProfiles.Legacy;
using BlackSharp.Hardware.SuperIO.Identity;
using BlackSharp.Hardware.SuperIO.Models;
using BlackSharp.Hardware.SuperIO.Profiles;

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Asus
{
    /// <summary>
    /// Provides a base implementation for ASUS ITE exact board profile.
    /// </summary>
    public abstract class AsusIteExactBoardProfileBase : LegacyExactProductBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="AsusIteExactBoardProfileBase"/> class.
        /// </summary>
        /// <param name="displayName">The display name used by the operation.</param>
        /// <param name="productName">The product name used by the operation.</param>
        /// <param name="mappings">The mappings used by the operation.</param>
        protected AsusIteExactBoardProfileBase(string displayName, string productName, params SuperIOSensorMapping[] mappings)
            : this(displayName, productName, MainboardChipModel.IteIT8771F, mappings)
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="AsusIteExactBoardProfileBase"/> class.
        /// </summary>
        /// <param name="displayName">The display name used by the operation.</param>
        /// <param name="productName">The product name used by the operation.</param>
        /// <param name="supportedChip">The supported chip used by the operation.</param>
        /// <param name="mappings">The mappings used by the operation.</param>
        protected AsusIteExactBoardProfileBase(string displayName, string productName, MainboardChipModel supportedChip, params SuperIOSensorMapping[] mappings)
            : this(displayName, productName, new[] { supportedChip }, mappings)
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="AsusIteExactBoardProfileBase"/> class.
        /// </summary>
        /// <param name="displayName">The display name used by the operation.</param>
        /// <param name="productName">The product name used by the operation.</param>
        /// <param name="supportedChips">The supported chips used by the operation.</param>
        /// <param name="mappings">The mappings used by the operation.</param>
        protected AsusIteExactBoardProfileBase(string displayName, string productName, MainboardChipModel[] supportedChips, params SuperIOSensorMapping[] mappings)
            : base(ProfileVendorName, productName, supportedChips, mappings)
        {
            _DisplayName = displayName;
            _ProductName = productName;
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed profile vendor name value used by this component.
        /// </summary>
        const string ProfileVendorName = "ASUS";

        /// <summary>
        /// Stores the display name state associated with this instance.
        /// </summary>
        readonly string _DisplayName;

        /// <summary>
        /// Stores the product name state associated with this instance.
        /// </summary>
        readonly string _ProductName;

        /// <summary>
        /// Defines the fixed ITE IT8665E value used by this component.
        /// </summary>
        protected const MainboardChipModel IteIT8665E = MainboardChipModel.IteIT8665E;

        /// <summary>
        /// Stores the known ITE IT8603F and IT8623E entries used by this component.
        /// </summary>
        protected static readonly MainboardChipModel[] IteIT8603FAndIT8623E =
        {
            MainboardChipModel.IteIT8603F,
            MainboardChipModel.IteIT8623E,
        };

        /// <summary>
        /// Stores the known ITE IT8655E and IT8665E entries used by this component.
        /// </summary>
        protected static readonly MainboardChipModel[] IteIT8655EAndIT8665E =
        {
            MainboardChipModel.IteIT8655E,
            MainboardChipModel.IteIT8665E,
        };

        #endregion

        #region Properties

        /// <inheritdoc/>
        public override string Name => ProfileVendorName + " " + _DisplayName;

        /// <inheritdoc/>
        public override int SelectionScore => SuperIOBoardProfileSelectionScores.Exact + _ProductName.Length;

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
