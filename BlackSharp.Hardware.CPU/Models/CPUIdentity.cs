// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.CPU.Models
{
    /// <summary>
    /// Provides the CPU identity implementation used by the hardware monitoring system.
    /// </summary>
    public sealed class CPUIdentity
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="CPUIdentity"/> class.
        /// </summary>
        /// <param name="vendor">The detected hardware vendor.</param>
        /// <param name="vendorID">The vendor identifier.</param>
        /// <param name="brand">The brand used by the operation.</param>
        /// <param name="signature">The signature used by the operation.</param>
        /// <param name="family">The family used by the operation.</param>
        /// <param name="model">The model used by the operation.</param>
        /// <param name="stepping">The stepping used by the operation.</param>
        /// <param name="packageID">The package identifier.</param>
        /// <param name="platformID">The platform identifier.</param>
        /// <param name="brandID">The brand identifier.</param>
        /// <param name="ppin">The protected processor inventory number, when available.</param>
        /// <param name="features">The features used by the operation.</param>
        /// <param name="commonFeatures">The common features used by the operation.</param>
        /// <param name="modelInformation">The model information used by the operation.</param>
        /// <param name="caches">The caches used by the operation.</param>
        /// <param name="logicalProcessors">The logical processors used by the operation.</param>
        /// <param name="maximumBasicLeaf">The maximum basic leaf used by the operation.</param>
        /// <param name="maximumExtendedLeaf">The maximum extended leaf used by the operation.</param>
        internal CPUIdentity(
            CPUVendor vendor,
            string vendorID,
            string brand,
            uint signature,
            int family,
            int model,
            int stepping,
            int packageID,
            int platformID,
            int brandID,
            ulong? ppin,
            CPUFeature features,
            CPUFeature commonFeatures,
            CPUModelInformation modelInformation,
            IReadOnlyList<CPUCacheInfo> caches,
            IReadOnlyList<CPULogicalProcessor> logicalProcessors,
            uint maximumBasicLeaf,
            uint maximumExtendedLeaf)
        {
            Vendor               = vendor;
            VendorID             = vendorID ?? string.Empty;
            Brand                = brand    ?? string.Empty;
            Signature            = signature;
            Family               = family;
            Model                = model;
            Stepping             = stepping;
            PackageID            = packageID;
            PlatformID           = platformID;
            BrandID              = brandID;
            PPIN                 = ppin;
            Features             = features;
            CommonFeatures       = commonFeatures;
            ModelInformation     = modelInformation;
            Caches               = caches            ?? Array.Empty<CPUCacheInfo>();
            LogicalProcessors    = logicalProcessors ?? Array.Empty<CPULogicalProcessor>();
            MaximumBasicLeaf     = maximumBasicLeaf;
            MaximumExtendedLeaf  = maximumExtendedLeaf;
            PhysicalCoreCount    = LogicalProcessors.Select(processor => processor.CoreID).Distinct().Count();
            PerformanceCoreCount = LogicalProcessors.Where(processor => processor.CoreType == CPUCoreType.Performance).Select(processor => processor.CoreID).Distinct().Count();
            EfficiencyCoreCount  = LogicalProcessors.Where(processor => processor.CoreType == CPUCoreType.Efficiency ).Select(processor => processor.CoreID).Distinct().Count();
            DieCount             = CountDomains(LogicalProcessors.Select(processor => processor.DieID));
            TileCount            = CountDomains(LogicalProcessors.Select(processor => processor.TileID));
            ModuleCount          = CountDomains(LogicalProcessors.Select(processor => processor.ModuleID));
            NodeCount            = CountDomains(LogicalProcessors.Select(processor => processor.NodeID));
        }

        #endregion

        #region Properties

        /// <summary>
        /// Gets the vendor.
        /// </summary>
        public CPUVendor Vendor { get; }

        /// <summary>
        /// Gets the vendor identifier.
        /// </summary>
        public string VendorID { get; }

        /// <summary>
        /// Gets the brand.
        /// </summary>
        public string Brand { get; }

        /// <summary>
        /// Gets the signature.
        /// </summary>
        public uint Signature { get; }

        /// <summary>
        /// Gets the family.
        /// </summary>
        public int Family { get; }

        /// <summary>
        /// Gets the model.
        /// </summary>
        public int Model { get; }

        /// <summary>
        /// Gets the stepping.
        /// </summary>
        public int Stepping { get; }

        /// <summary>
        /// Gets the package identifier.
        /// </summary>
        public int PackageID { get; }

        /// <summary>
        /// Gets the platform identifier.
        /// </summary>
        public int PlatformID { get; }

        /// <summary>
        /// Gets the brand identifier.
        /// </summary>
        public int BrandID { get; }

        /// <summary>
        /// Gets the package's protected processor inventory number, or <see langword="null"/> when unavailable.
        /// </summary>
        public ulong? PPIN { get; }

        /// <summary>
        /// Gets the physical core count.
        /// </summary>
        public int PhysicalCoreCount { get; }

        /// <summary>
        /// Gets the performance core count.
        /// </summary>
        public int PerformanceCoreCount { get; }

        /// <summary>
        /// Gets the efficiency core count.
        /// </summary>
        public int EfficiencyCoreCount { get; }

        /// <summary>
        /// Gets the logical processor count.
        /// </summary>
        public int LogicalProcessorCount => LogicalProcessors.Count;

        /// <summary>
        /// Gets the die count.
        /// </summary>
        public int DieCount { get; }

        /// <summary>
        /// Gets the tile count.
        /// </summary>
        public int TileCount { get; }

        /// <summary>
        /// Gets the module count.
        /// </summary>
        public int ModuleCount { get; }

        /// <summary>
        /// Gets the node count.
        /// </summary>
        public int NodeCount { get; }

        /// <summary>
        /// Gets the features.
        /// </summary>
        public CPUFeature Features { get; }

        /// <summary>
        /// Gets the common features.
        /// </summary>
        public CPUFeature CommonFeatures { get; }

        /// <summary>
        /// Gets the model information.
        /// </summary>
        public CPUModelInformation ModelInformation { get; }

        /// <summary>
        /// Gets the caches associated with this instance.
        /// </summary>
        public IReadOnlyList<CPUCacheInfo> Caches { get; }

        /// <summary>
        /// Gets the logical processors associated with this instance.
        /// </summary>
        public IReadOnlyList<CPULogicalProcessor> LogicalProcessors { get; }

        /// <summary>
        /// Gets the maximum basic leaf.
        /// </summary>
        public uint MaximumBasicLeaf { get; }

        /// <summary>
        /// Gets the maximum extended leaf.
        /// </summary>
        public uint MaximumExtendedLeaf { get; }

        #endregion

        #region Private

        /// <summary>
        /// Processes count domains for the CPU identity component.
        /// </summary>
        /// <param name="values">The values used by the operation.</param>
        /// <returns>The value produced by count domains.</returns>
        private static int CountDomains(IEnumerable<int> values)
        {
            return values.Where(value => value >= 0).Distinct().Count();
        }

        #endregion
    }
}
