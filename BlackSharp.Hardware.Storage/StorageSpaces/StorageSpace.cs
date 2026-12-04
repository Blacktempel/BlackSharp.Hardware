// SPDX-License-Identifier: MPL-2.0

using System.Collections.ObjectModel;

namespace BlackSharp.Hardware.Storage.StorageSpaces
{
    /// <summary>
    /// A virtual disk (storage space) created within a Microsoft Storage Spaces pool.
    /// </summary>
    public sealed class StorageSpace
    {
        #region Constructor

        /// <summary>
        /// Initializes a storage space from a validated Spaceport response.
        /// </summary>
        /// <param name="poolID">The identifier of the containing pool.</param>
        /// <param name="spaceID">The identifier of this storage space.</param>
        /// <param name="name">The friendly name of this storage space.</param>
        /// <param name="description">The description of this storage space.</param>
        /// <param name="sizeBytes">The virtual capacity in bytes.</param>
        /// <param name="allocatedBytes">The logical capacity provisioned for this space.</param>
        /// <param name="footprintOnPoolBytes">The physical pool capacity consumed by this space.</param>
        internal StorageSpace(Guid poolID, Guid spaceID, string name, string description, ulong sizeBytes,
            ulong? allocatedBytes = null, ulong? footprintOnPoolBytes = null)
        {
            PoolID               = poolID;
            ID                   = spaceID;
            Name                 = name;
            Description          = description;
            SizeBytes            = sizeBytes;
            AllocatedBytes       = allocatedBytes;
            FootprintOnPoolBytes = footprintOnPoolBytes;
            OperationalStatus    = new ReadOnlyCollection<StorageSpaceOperationalStatus>(new List<StorageSpaceOperationalStatus>());
            RawOperationalStatus = new ReadOnlyCollection<uint>(new List<uint>());
        }

        #endregion

        #region Properties

        /// <summary>
        /// Gets the identifier of the containing pool.
        /// </summary>
        public Guid PoolID { get; }

        /// <summary>
        /// Gets the storage space identifier reported by Spaceport.
        /// </summary>
        public Guid ID { get; }

        /// <summary>
        /// Gets the friendly name reported by Spaceport.
        /// </summary>
        public string Name { get; }

        /// <summary>
        /// Gets the description reported by Spaceport.
        /// </summary>
        public string Description { get; }

        /// <summary>
        /// Gets the virtual capacity in bytes reported by Spaceport.
        /// </summary>
        public ulong SizeBytes { get; }

        /// <summary>
        /// Gets the logical bytes provisioned for this space. This is not file-system usage.
        /// </summary>
        public ulong? AllocatedBytes { get; }

        /// <summary>
        /// Gets the physical bytes consumed by this space's data slabs, including redundancy.
        /// The write-back cache and journal are excluded. This value can therefore be lower
        /// than the space's footprint shown by Windows.
        /// </summary>
        public ulong? FootprintOnPoolBytes { get; }

        /// <summary>
        /// Gets the combined capacity of readable file-system volumes on this space, including
        /// volumes accessible only by a volume GUID path. Unmounted and unformatted virtual
        /// capacity is excluded.
        /// </summary>
        public ulong? MountedVolumeSizeBytes { get; private set; }

        /// <summary>
        /// Gets the combined free bytes on readable file-system volumes on this space.
        /// </summary>
        public ulong? MountedVolumeFreeBytes { get; private set; }

        /// <summary>
        /// Gets the combined used bytes on readable file-system volumes on this space.
        /// </summary>
        public ulong? MountedVolumeUsedBytes
        {
            get
            {
                if (MountedVolumeSizeBytes.HasValue && MountedVolumeFreeBytes.HasValue)
                {
                    return MountedVolumeSizeBytes.Value - MountedVolumeFreeBytes.Value;
                }
                else
                {
                    return null;
                }
            }
        }

        /// <summary>
        /// Gets the number of readable volumes included in the file-system capacity values.
        /// </summary>
        public int MountedVolumeCount { get; private set; }

        /// <summary>
        /// Gets the active repair task's byte counters and calculated progress or null when
        /// Spaceport reports no running repair task.
        /// </summary>
        public StorageRepairProgress RepairProgress { get; private set; }

        /// <summary>
        /// Gets health from the verified Spaceport value. A space can be degraded while its pool
        /// reports healthy, for example while repair is pending after a disk returns.
        /// </summary>
        public StorageSpacesHealthStatus HealthStatus => RawHealthStatus switch
        {
            3 => StorageSpacesHealthStatus.Healthy,
            2 => StorageSpacesHealthStatus.Warning,
            1 => StorageSpacesHealthStatus.Unhealthy,
            _ => StorageSpacesHealthStatus.Unknown
        };

        /// <summary>
        /// Gets all operational statuses in the order reported by Spaceport, most significant first.
        /// Multiple states can describe the same space at once.
        /// </summary>
        public IReadOnlyList<StorageSpaceOperationalStatus> OperationalStatus { get; private set; }

        /// <summary>
        /// Gets the raw Spaceport health code for diagnosis.
        /// </summary>
        internal uint RawHealthStatus { get; private set; }

        /// <summary>
        /// Gets the raw operational codes in their original order.
        /// </summary>
        internal IReadOnlyList<uint> RawOperationalStatus { get; private set; }

        #endregion

        #region Internal

        /// <summary>
        /// Stores capacity read from file-system volumes of the matching virtual disk.
        /// </summary>
        /// <param name="totalBytes">Combined file-system capacity.</param>
        /// <param name="freeBytes">Combined free file-system capacity.</param>
        /// <param name="volumeCount">Number of included mounted volumes.</param>
        internal void SetMountedVolumeCapacity(ulong totalBytes, ulong freeBytes, int volumeCount)
        {
            if (freeBytes > totalBytes || volumeCount < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(freeBytes));
            }

            MountedVolumeSizeBytes = totalBytes;
            MountedVolumeFreeBytes = freeBytes;
            MountedVolumeCount     = volumeCount;
        }

        /// <summary>
        /// Stores the raw health and operational status values read from Spaceport.
        /// </summary>
        /// <param name="health">The raw health code.</param>
        /// <param name="operationalStatus">The raw operational codes, most significant first.</param>
        internal void SetStatus(uint health, List<uint> operationalStatus)
        {
            RawHealthStatus      = health;
            RawOperationalStatus = new ReadOnlyCollection<uint>(new List<uint>(operationalStatus));
            OperationalStatus    = new ReadOnlyCollection<StorageSpaceOperationalStatus>(
                operationalStatus.Select(ToOperationalStatus).ToList());
        }

        /// <summary>
        /// Stores the validated progress snapshot of a running repair task.
        /// </summary>
        /// <param name="progress">The repair progress snapshot.</param>
        internal void SetRepairProgress(StorageRepairProgress progress)
        {
            RepairProgress = progress;
        }

        #endregion

        #region Private

        /// <summary>
        /// Maps operational codes verified against Windows status reporting.
        /// </summary>
        /// <param name="value">The raw Spaceport code.</param>
        /// <returns>The mapped status, or Unknown for an unverified code.</returns>
        private static StorageSpaceOperationalStatus ToOperationalStatus(uint value)
        {
            return value switch
            {
                7 => StorageSpaceOperationalStatus.OK,
                5 => StorageSpaceOperationalStatus.InService,
                4 => StorageSpaceOperationalStatus.Incomplete,
                3 => StorageSpaceOperationalStatus.Degraded,
                1 => StorageSpaceOperationalStatus.Detached,
                _ => StorageSpaceOperationalStatus.Unknown
            };
        }

        #endregion
    }
}
