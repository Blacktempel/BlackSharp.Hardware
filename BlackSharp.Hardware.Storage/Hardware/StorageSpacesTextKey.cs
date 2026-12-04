// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.Storage.Hardware
{
    /// <summary>
    /// Identifies localized Storage Spaces hardware labels and status values.
    /// </summary>
    internal enum StorageSpacesTextKey
    {
        /// <summary>
        /// The display type of a Storage Spaces pool.
        /// </summary>
        PoolModel,

        /// <summary>
        /// The display type of a storage space.
        /// </summary>
        SpaceModel,

        /// <summary>
        /// The pool identifier label.
        /// </summary>
        PoolID,

        /// <summary>
        /// The storage space identifier label.
        /// </summary>
        SpaceID,

        /// <summary>
        /// The description label.
        /// </summary>
        Description,

        /// <summary>
        /// The pool health label.
        /// </summary>
        PoolHealth,

        /// <summary>
        /// The storage space health label.
        /// </summary>
        SpaceHealth,

        /// <summary>
        /// The pool's physical capacity label.
        /// </summary>
        PhysicalCapacity,

        /// <summary>
        /// The allocated pool capacity label.
        /// </summary>
        AllocatedCapacity,

        /// <summary>
        /// The unallocated pool capacity label.
        /// </summary>
        UnallocatedCapacity,

        /// <summary>
        /// A member disk identifier label.
        /// </summary>
        MemberID,

        /// <summary>
        /// The reported member identifiers label.
        /// </summary>
        ReportedMemberIDs,

        /// <summary>
        /// The matched member disks label.
        /// </summary>
        DetectedMemberDisks,

        /// <summary>
        /// The virtual capacity label.
        /// </summary>
        VirtualCapacity,

        /// <summary>
        /// The provisioned virtual capacity label.
        /// </summary>
        ProvisionedVirtualCapacity,

        /// <summary>
        /// The physical pool footprint label.
        /// </summary>
        PoolFootprint,

        /// <summary>
        /// The file-system volume capacity label.
        /// </summary>
        MountedVolumeCapacity,

        /// <summary>
        /// The used file-system volume capacity label.
        /// </summary>
        MountedVolumeUsed,

        /// <summary>
        /// The free file-system volume capacity label.
        /// </summary>
        MountedVolumeFree,

        /// <summary>
        /// One operational status label.
        /// </summary>
        OperationalStatus,

        /// <summary>
        /// The operational status list label.
        /// </summary>
        OperationalStatuses,

        /// <summary>
        /// The processed repair bytes label.
        /// </summary>
        RepairProcessedBytes,

        /// <summary>
        /// The total repair bytes label.
        /// </summary>
        RepairTotalBytes,

        /// <summary>
        /// The repair progress label.
        /// </summary>
        RepairProgress,

        /// <summary>
        /// The healthy state value.
        /// </summary>
        HealthHealthy,

        /// <summary>
        /// The warning state value.
        /// </summary>
        HealthWarning,

        /// <summary>
        /// The unhealthy state value.
        /// </summary>
        HealthUnhealthy,

        /// <summary>
        /// The unknown health state value.
        /// </summary>
        HealthUnknown,

        /// <summary>
        /// The normal operational state value.
        /// </summary>
        OperationalOK,

        /// <summary>
        /// The in-service operational state value.
        /// </summary>
        OperationalInService,

        /// <summary>
        /// The incomplete operational state value.
        /// </summary>
        OperationalIncomplete,

        /// <summary>
        /// The degraded operational state value.
        /// </summary>
        OperationalDegraded,

        /// <summary>
        /// The detached operational state value.
        /// </summary>
        OperationalDetached,

        /// <summary>
        /// The unknown operational state value.
        /// </summary>
        OperationalUnknown,
    }
}
