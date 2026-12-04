// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.EmbeddedController.Profiles
{
    /// <summary>
    /// Creates embedded controller profile instances from the available platform data.
    /// </summary>
    static class EmbeddedControllerProfileFactory
    {
        #region Public

        /// <summary>
        /// Processes board profile for the embedded controller profile component.
        /// </summary>
        /// <typeparam name="TDescriptor">The descriptor type.</typeparam>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <param name="vendorPatterns">The vendor patterns used by the operation.</param>
        /// <param name="productPatterns">The product patterns used by the operation.</param>
        /// <param name="descriptors">The descriptors used by the operation.</param>
        /// <returns>The value produced by board profile.</returns>
        public static EmbeddedControllerProfile<TDescriptor> BoardProfile<TDescriptor>(
            string name,
            IReadOnlyList<string> vendorPatterns,
            IReadOnlyList<string> productPatterns,
            params TDescriptor[] descriptors)
        {
            return new EmbeddedControllerProfile<TDescriptor>(
                name,
                Array.Empty<uint>(),
                vendorPatterns,
                productPatterns,
                descriptors);
        }

        /// <summary>
        /// Processes raw chip profile for the embedded controller profile component.
        /// </summary>
        /// <typeparam name="TDescriptor">The descriptor type.</typeparam>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <param name="rawChipID">The raw chip identifier.</param>
        /// <param name="descriptors">The descriptors used by the operation.</param>
        /// <returns>The value produced by raw chip profile.</returns>
        public static EmbeddedControllerProfile<TDescriptor> RawChipProfile<TDescriptor>(
            string name,
            uint rawChipID,
            params TDescriptor[] descriptors)
        {
            return RawChipProfile(name, rawChipID, true, descriptors);
        }

        /// <summary>
        /// Processes raw chip profile for the embedded controller profile component.
        /// </summary>
        /// <typeparam name="TDescriptor">The descriptor type.</typeparam>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <param name="rawChipID">The raw chip identifier.</param>
        /// <param name="allowExplicitSelection">The allow explicit selection used by the operation.</param>
        /// <param name="descriptors">The descriptors used by the operation.</param>
        /// <returns>The value produced by raw chip profile.</returns>
        public static EmbeddedControllerProfile<TDescriptor> RawChipProfile<TDescriptor>(
            string name,
            uint rawChipID,
            bool allowExplicitSelection,
            params TDescriptor[] descriptors)
        {
            return new EmbeddedControllerProfile<TDescriptor>(
                name,
                new[] { rawChipID },
                Array.Empty<string>(),
                Array.Empty<string>(),
                descriptors,
                allowExplicitSelection);
        }

        /// <summary>
        /// Processes raw chip profile for the embedded controller profile component.
        /// </summary>
        /// <typeparam name="TDescriptor">The descriptor type.</typeparam>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <param name="rawChipIDs">The raw chip IDs used by the operation.</param>
        /// <param name="descriptors">The descriptors used by the operation.</param>
        /// <returns>The value produced by raw chip profile.</returns>
        public static EmbeddedControllerProfile<TDescriptor> RawChipProfile<TDescriptor>(
            string name,
            IReadOnlyList<uint> rawChipIDs,
            params TDescriptor[] descriptors)
        {
            return new EmbeddedControllerProfile<TDescriptor>(
                name,
                rawChipIDs,
                Array.Empty<string>(),
                Array.Empty<string>(),
                descriptors);
        }

        #endregion
    }
}
