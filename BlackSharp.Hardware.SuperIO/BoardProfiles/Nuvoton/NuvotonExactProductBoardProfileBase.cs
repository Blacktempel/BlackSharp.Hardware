// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Driver.Interop.Enums;
using BlackSharp.Hardware.SuperIO.Access;
using BlackSharp.Hardware.SuperIO.Identity;
using BlackSharp.Hardware.SuperIO.Models;
using BlackSharp.Hardware.SuperIO.Profiles;

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Nuvoton
{
    /// <summary>
    /// Provides a base implementation for Nuvoton exact product board profile.
    /// </summary>
    public abstract class NuvotonExactProductBoardProfileBase : NuvotonBoardProfileVendorHelpers
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="NuvotonExactProductBoardProfileBase"/> class.
        /// </summary>
        /// <param name="profileVendorName">The profile vendor name used by the operation.</param>
        /// <param name="productName">The product name used by the operation.</param>
        /// <param name="supportedChips">The supported chips used by the operation.</param>
        /// <param name="mappings">The mappings used by the operation.</param>
        protected NuvotonExactProductBoardProfileBase(
            string profileVendorName,
            string productName,
            IReadOnlyCollection<MainboardChipModel> supportedChips,
            params SuperIOSensorMapping[] mappings)
            : base(mappings)
        {
            _definition = new ExactProductBoardProfileDefinition(profileVendorName, productName, supportedChips);
        }

        #endregion

        #region Fields

        /// <summary>
        /// Stores the definition state associated with this instance.
        /// </summary>
        private readonly ExactProductBoardProfileDefinition _definition;

        #endregion

        #region Properties

        /// <inheritdoc/>
        public override string Name => _definition.Name;

        /// <inheritdoc/>
        public override int SelectionScore => SuperIOBoardProfileSelectionScores.Exact;

        /// <inheritdoc/>
        protected override bool KeepUnmappedSensors => false;

        #endregion

        #region Public

        /// <inheritdoc/>
        public override bool Supports(MainboardIdentity mainboard, MainboardChipDevice chip)
        {
            return IsSupportedVendor(mainboard)
                && _definition.Supports(mainboard, chip);
        }

        #endregion

        #region Protected

        /// <summary>
        /// Determines whether supported vendor.
        /// </summary>
        /// <param name="mainboard">The mainboard used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        protected abstract bool IsSupportedVendor(MainboardIdentity mainboard);

        #endregion
    }
}
