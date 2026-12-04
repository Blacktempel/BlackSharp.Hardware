// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Storage.Devices;
using System.Collections.ObjectModel;

namespace BlackSharp.Hardware.Storage.StorageSpaces
{
    /// <summary>
    /// A summary of the complete, on-demand extent table of a storage space.
    /// Disk objects reference already detected pool members.
    /// </summary>
    public sealed class StorageSpaceExtentInfo
    {
        #region Constructor

        /// <summary>
        /// Initializes a validated extent snapshot.
        /// </summary>
        /// <param name="extentCount">Total number of extent records.</param>
        /// <param name="diskIDs">Distinct disk identifiers found in the records.</param>
        /// <param name="disks">Already detected disks matched to those identifiers.</param>
        internal StorageSpaceExtentInfo(uint extentCount, List<Guid> diskIDs, List<StorageDevice> disks)
        {
            ExtentCount = extentCount;
            DiskIDs     = new ReadOnlyCollection<Guid>(new List<Guid>(diskIDs));
            Disks       = new ReadOnlyCollection<StorageDevice>(new List<StorageDevice>(disks));
        }

        #endregion

        #region Properties

        /// <summary>
        /// Gets the total number of extent records in the Spaceport response.
        /// </summary>
        public uint ExtentCount { get; }

        /// <summary>
        /// Gets the distinct physical disk identifiers referenced by extents in this space.
        /// </summary>
        public IReadOnlyList<Guid> DiskIDs { get; }

        /// <summary>
        /// Gets references to already detected disks matched to extent identifiers.
        /// An unresolved or disconnected disk has no object here.
        /// </summary>
        public IReadOnlyList<StorageDevice> Disks { get; }

        #endregion
    }
}
