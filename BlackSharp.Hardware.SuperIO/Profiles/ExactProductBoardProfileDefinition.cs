// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Extensions;
using BlackSharp.Driver.Interop.Enums;
using BlackSharp.Hardware.SuperIO.Access;
using BlackSharp.Hardware.SuperIO.Identity;

namespace BlackSharp.Hardware.SuperIO.Profiles
{
    /// <summary>
    /// Provides the exact product board profile definition implementation used by the hardware monitoring system.
    /// </summary>
    sealed class ExactProductBoardProfileDefinition
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="ExactProductBoardProfileDefinition"/> class.
        /// </summary>
        /// <param name="profileVendorName">The profile vendor name used by the operation.</param>
        /// <param name="productName">The product name used by the operation.</param>
        /// <param name="supportedChips">The supported chips used by the operation.</param>
        public ExactProductBoardProfileDefinition(
            string profileVendorName,
            string productName,
            IReadOnlyCollection<MainboardChipModel> supportedChips)
        {
            Name           = profileVendorName + " " + productName;
            ProductName    = productName;
            SupportedChips = supportedChips;
        }

        #endregion

        #region Properties

        /// <summary>
        /// Gets the name.
        /// </summary>
        public string Name { get; }

        /// <summary>
        /// Gets the product name.
        /// </summary>
        public string ProductName { get; }

        /// <summary>
        /// Gets the supported chips associated with this instance.
        /// </summary>
        public IReadOnlyCollection<MainboardChipModel> SupportedChips { get; }

        #endregion

        #region Public

        /// <summary>
        /// Processes supports for the exact product board profile definition component.
        /// </summary>
        /// <param name="mainboard">The mainboard used by the operation.</param>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        public bool Supports(MainboardIdentity mainboard, MainboardChipDevice chip)
        {
            return SupportedChips.Contains(chip.Identity.Chip)
                && mainboard.ProductName.ContainsAny(StringComparison.OrdinalIgnoreCase, ProductName);
        }

        #endregion
    }
}
