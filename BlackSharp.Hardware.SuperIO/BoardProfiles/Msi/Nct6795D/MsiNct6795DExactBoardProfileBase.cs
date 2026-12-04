// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SuperIO.Access;
using BlackSharp.Hardware.SuperIO.Identity;
using BlackSharp.Hardware.SuperIO.Models;
using BlackSharp.Hardware.SuperIO.Profiles;

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Msi.Nct6795D
{
    /// <summary>
    /// Provides a base implementation for MSI NCT6795D exact board profile.
    /// </summary>
    public abstract class MsiNct6795DExactBoardProfileBase : SuperIOBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MsiNct6795DExactBoardProfileBase"/> class.
        /// </summary>
        /// <param name="productName">The product name used by the operation.</param>
        /// <param name="mappings">The mappings used by the operation.</param>
        protected MsiNct6795DExactBoardProfileBase(string productName, params SuperIOSensorMapping[] mappings)
            : this(productName, Array.Empty<string>(), mappings)
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="MsiNct6795DExactBoardProfileBase"/> class.
        /// </summary>
        /// <param name="productName">The product name used by the operation.</param>
        /// <param name="productAlias">The product alias used by the operation.</param>
        /// <param name="mappings">The mappings used by the operation.</param>
        protected MsiNct6795DExactBoardProfileBase(string productName, string productAlias, params SuperIOSensorMapping[] mappings)
            : this(productName, new[] { productAlias }, mappings)
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="MsiNct6795DExactBoardProfileBase"/> class.
        /// </summary>
        /// <param name="productName">The product name used by the operation.</param>
        /// <param name="productAliases">The product aliases used by the operation.</param>
        /// <param name="mappings">The mappings used by the operation.</param>
        protected MsiNct6795DExactBoardProfileBase(string productName, string[] productAliases, params SuperIOSensorMapping[] mappings)
            : base(mappings)
        {
            _ProductName    = productName;
            _ProductAliases = productAliases ?? Array.Empty<string>();
        }

        #endregion

        #region Fields

        /// <summary>
        /// Stores the product name state associated with this instance.
        /// </summary>
        private readonly string   _ProductName;

        /// <summary>
        /// Stores the known product aliases entries used by this component.
        /// </summary>
        private readonly string[] _ProductAliases;

        #endregion

        #region Properties

        /// <inheritdoc/>
        public override string Name => "MSI " + BoardName + " NCT6795D";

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
                && IsNct679xChip(chip)
                && (
                    ProductContains(mainboard, _ProductName)
                 || SupportsAnyProductAlias(mainboard)
                 || ProductContainsWithoutPrefix(mainboard, _ProductName, "MS-")
                 || SupportsAnyMsCodeAliasWithoutPrefix(mainboard)
                );
        }

        #endregion

        #region Private

        /// <summary>
        /// Determines whether any product alias.
        /// </summary>
        /// <param name="mainboard">The mainboard used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private bool SupportsAnyProductAlias(MainboardIdentity mainboard)
        {
            foreach (var productAlias in _ProductAliases)
            {
                if (ProductContains(mainboard, productAlias))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Determines whether the mainboard matches an MS code alias by its suffix.
        /// </summary>
        /// <param name="mainboard">The mainboard used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private bool SupportsAnyMsCodeAliasWithoutPrefix(MainboardIdentity mainboard)
        {
            foreach (var productAlias in _ProductAliases)
            {
                if (ProductContainsWithoutPrefix(mainboard, productAlias, "MS-"))
                {
                    return true;
                }
            }

            return false;
        }

        #endregion
    }
}
