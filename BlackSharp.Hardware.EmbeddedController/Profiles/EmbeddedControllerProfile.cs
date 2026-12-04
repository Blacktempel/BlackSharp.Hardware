// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Extensions;
using BlackSharp.Hardware.SuperIO.Access;
using BlackSharp.Hardware.SuperIO.Identity;

namespace BlackSharp.Hardware.EmbeddedController.Profiles
{
    /// <summary>
    /// Provides the embedded controller profile implementation used by the hardware monitoring system.
    /// </summary>
    /// <typeparam name="TDescriptor">The descriptor type.</typeparam>
    class EmbeddedControllerProfile<TDescriptor> : IEmbeddedControllerProfile
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="EmbeddedControllerProfile{TDescriptor}"/> class.
        /// </summary>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <param name="rawChipIDs">The raw chip IDs used by the operation.</param>
        /// <param name="vendorPatterns">The vendor patterns used by the operation.</param>
        /// <param name="productPatterns">The product patterns used by the operation.</param>
        /// <param name="descriptors">The descriptors used by the operation.</param>
        /// <param name="allowExplicitSelection">The allow explicit selection used by the operation.</param>
        public EmbeddedControllerProfile(
            string name,
            IReadOnlyList<uint> rawChipIDs,
            IReadOnlyList<string> vendorPatterns,
            IReadOnlyList<string> productPatterns,
            IReadOnlyList<TDescriptor> descriptors,
            bool allowExplicitSelection = true)
        {
            Name                   = name;
            RawChipIDs             = rawChipIDs;
            VendorPatterns         = vendorPatterns;
            ProductPatterns        = productPatterns;
            Descriptors            = descriptors;
            AllowExplicitSelection = allowExplicitSelection;
        }

        #endregion

        #region Properties

        /// <summary>
        /// Gets the name.
        /// </summary>
        public string Name { get; }

        /// <summary>
        /// Gets the raw chip IDs associated with this instance.
        /// </summary>
        public IReadOnlyList<uint> RawChipIDs { get; }

        /// <summary>
        /// Gets the vendor patterns associated with this instance.
        /// </summary>
        public IReadOnlyList<string> VendorPatterns { get; }

        /// <summary>
        /// Gets the product patterns associated with this instance.
        /// </summary>
        public IReadOnlyList<string> ProductPatterns { get; }

        /// <summary>
        /// Gets the descriptors associated with this instance.
        /// </summary>
        public IReadOnlyList<TDescriptor> Descriptors { get; }

        /// <inheritdoc/>
        public bool AllowExplicitSelection { get; }

        #endregion

        #region Public

        /// <inheritdoc/>
        public bool MatchesProfileID(uint profileID)
        {
            foreach (var rawChipID in RawChipIDs)
            {
                if (rawChipID == profileID)
                {
                    return true;
                }
            }

            return false;
        }

        /// <inheritdoc/>
        public bool Supports(MainboardIdentity mainboard, MainboardChipDevice chip)
        {
            // A raw profile ID is authoritative and does not require SMBIOS strings, which are often missing or generic.
            if (MatchesProfileID(chip.Info.RawChipID))
            {
                return true;
            }

            if (VendorPatterns.Count == 0 && ProductPatterns.Count == 0)
            {
                return false;
            }

            return (VendorPatterns .Count == 0 || MatchesAny(mainboard, VendorPatterns ))
                && (ProductPatterns.Count == 0 || MatchesAny(mainboard, ProductPatterns));
        }

        #endregion

        #region Private

        /// <summary>
        /// Processes matches any for the embedded controller profile component.
        /// </summary>
        /// <param name="mainboard">The mainboard used by the operation.</param>
        /// <param name="patterns">The patterns used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool MatchesAny(MainboardIdentity mainboard, IReadOnlyList<string> patterns)
        {
            // Compare every profile pattern with all stable mainboard identity strings until one matches.
            foreach (var pattern in patterns)
            {
                if (mainboard.Manufacturer.ContainsAny(StringComparison.OrdinalIgnoreCase, pattern)
                 || mainboard.ProductName .ContainsAny(StringComparison.OrdinalIgnoreCase, pattern))
                {
                    return true;
                }
            }

            return false;
        }

        #endregion
    }
}
