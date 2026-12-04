// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Driver.Interop.Enums;
using BlackSharp.Hardware.SuperIO.Access;
using BlackSharp.Hardware.SuperIO.Identity;
using BlackSharp.Hardware.SuperIO.Models;
using BlackSharp.Hardware.SuperIO.Profiles;

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Msi.Nct6687D
{
    /// <summary>
    /// Provides a base implementation for MSI NCT6687D product board profile.
    /// </summary>
    public abstract class MsiNct6687DProductBoardProfileBase : SuperIOBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MsiNct6687DProductBoardProfileBase"/> class.
        /// </summary>
        /// <param name="productName">The product name used by the operation.</param>
        /// <param name="mappings">The mappings used by the operation.</param>
        protected MsiNct6687DProductBoardProfileBase(string productName, params SuperIOSensorMapping[] mappings)
            : base(mappings)
        {
            _ProductName = productName;
        }

        #endregion

        #region Fields

        /// <summary>
        /// Stores the product name state associated with this instance.
        /// </summary>
        readonly string _ProductName;

        #endregion

        #region Properties

        /// <inheritdoc/>
        public override string Name => "MSI " + BoardName + " NCT6687D";

        /// <summary>
        /// Gets the board name.
        /// </summary>
        protected abstract string BoardName { get; }

        /// <inheritdoc/>
        protected override bool KeepUnmappedSensors => false;

        #endregion

        #region Public

        /// <inheritdoc/>
        public override bool Supports(MainboardIdentity mainboard, MainboardChipDevice chip)
        {
            return IsMsi(mainboard)
                && (IsChip(chip, MainboardChipModel.NuvotonNCT6687D) || IsChip(chip, MainboardChipModel.NuvotonNCT6687DR))
                && ProductContains(mainboard, _ProductName);
        }

        #endregion
    }
}
