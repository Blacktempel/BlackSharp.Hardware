// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions;
using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Abstractions.Interfaces;
using BlackSharp.Hardware.Abstractions.Models;
using BlackSharp.Hardware.Abstractions.Units;
using BlackSharp.Hardware.Storage.StorageSpaces;
using System.Globalization;

namespace BlackSharp.Hardware.Storage.Hardware
{
    /// <summary>
    /// Exposes one virtual disk inside a Storage Spaces pool. Its allocation extents are
    /// queried on demand through <see cref="Storage.TryGetStorageSpaceExtentDisks"/> and
    /// are not part of the regularly refreshed hardware state.
    /// </summary>
    /// <remarks>
    /// Storage Spaces enumeration has not been tested with every version of the Spaceport driver.
    /// Depending on your system, support may be experimental.
    /// As this accesses a kernel driver, there is a risk of causing a system crash.
    /// </remarks>
    public sealed class StorageSpaceHardware : IHardware, IHardwareStateProvider
    {
        #region Constructor

        /// <summary>
        /// Initializes a virtual disk hardware node.
        /// </summary>
        /// <param name="space">The Spaceport snapshot.</param>
        /// <param name="pool">The containing pool that owns refreshes.</param>
        internal StorageSpaceHardware(StorageSpace space, StoragePoolHardware pool)
        {
            if (space == null)
            {
                throw new ArgumentNullException(nameof(space));
            }

            _pool = pool ?? throw new ArgumentNullException(nameof(pool));
            _id   = HardwareIDUtilities.CombineSegments(HardwareIDSegments.Storage, "Pool", space.PoolID.ToString("D"), "Space", space.ID.ToString("D"));

            ApplySnapshot(space);
        }

        #endregion

        #region Fields

        /// <summary>
        /// Synchronizes access to the current virtual disk snapshot.
        /// </summary>
        private readonly object _syncRoot = new();

        /// <summary>
        /// Stable hardware identifier of this virtual disk.
        /// </summary>
        private readonly string _id;

        /// <summary>
        /// The containing pool.
        /// </summary>
        private readonly StoragePoolHardware _pool;

        /// <summary>
        /// The most recent virtual disk snapshot.
        /// </summary>
        private StorageSpace _space;

        /// <summary>
        /// Numeric sensors derived from the current snapshot.
        /// </summary>
        private IReadOnlyList<ISensor> _sensors = Array.Empty<ISensor>();

        #endregion

        #region Properties

        /// <inheritdoc/>
        public string ID => _id;

        /// <inheritdoc/>
        public string Name
        {
            get
            {
                lock (_syncRoot)
                {
                    return _space.Name;
                }
            }
        }

        /// <inheritdoc/>
        public HardwareType HardwareType => HardwareType.Storage;

        /// <inheritdoc/>
        public string Manufacturer => "Microsoft";

        /// <inheritdoc/>
        public string Model => StorageSpacesTextTranslation.GetText(StorageSpacesTextKey.SpaceModel);

        /// <inheritdoc/>
        public string SerialNumber => string.Empty;

        /// <summary>
        /// Gets the Spaceport virtual disk identifier.
        /// </summary>
        public Guid SpaceID
        {
            get
            {
                lock (_syncRoot)
                {
                    return _space.ID;
                }
            }
        }

        /// <summary>
        /// Gets the last Spaceport snapshot.
        /// </summary>
        public StorageSpace Snapshot
        {
            get
            {
                lock (_syncRoot)
                {
                    return _space;
                }
            }
        }

        /// <inheritdoc/>
        public IReadOnlyList<ISensor> Sensors
        {
            get
            {
                lock (_syncRoot)
                {
                    return _sensors;
                }
            }
        }

        /// <inheritdoc/>
        public IReadOnlyList<IHardware> SubHardware => Array.Empty<IHardware>();

        /// <inheritdoc/>
        public IReadOnlyList<IControl> Controls => Array.Empty<IControl>();

        /// <inheritdoc/>
        public IReadOnlyList<IHardwareInformation> Information
        {
            get
            {
                lock (_syncRoot)
                {
                    var root = HardwareIDUtilities.CreatePrefix(_id, HardwareIDSegments.Information);
                    var items = new List<IHardwareInformation>
                    {
                        StoragePoolHardware.TextInformation(root, "SpaceID",
                            StorageSpacesTextTranslation.GetText(StorageSpacesTextKey.SpaceID),
                            _space.ID.ToString("D"), HardwareInformationKind.Identifier),
                        StoragePoolHardware.TextInformation(root, "PoolID",
                            StorageSpacesTextTranslation.GetText(StorageSpacesTextKey.PoolID),
                            _space.PoolID.ToString("D"), HardwareInformationKind.Identifier),

                    };

                    if (!string.IsNullOrWhiteSpace(_space.Description))
                    {
                        items.Add(StoragePoolHardware.TextInformation(root, "Description",
                            StorageSpacesTextTranslation.GetText(StorageSpacesTextKey.Description), _space.Description));
                    }

                    return items;
                }
            }
        }

        /// <inheritdoc/>
        public IReadOnlyList<IHardwareState> State
        {
            get
            {
                lock (_syncRoot)
                {
                    var root = HardwareIDUtilities.CreatePrefix(_id, "State");

                    var items = new List<IHardwareState>
                    {
                        new HardwareState(root + "Health",
                            StorageSpacesTextTranslation.GetText(StorageSpacesTextKey.SpaceHealth),
                            HardwareStateKind.Enumeration, StorageSpacesTextTranslation.GetHealthStatus(_space.HealthStatus)),
                        new HardwareState(root + "Capacity",
                            StorageSpacesTextTranslation.GetText(StorageSpacesTextKey.VirtualCapacity), HardwareStateKind.Number,
                            StoragePoolHardware.FormatGigabytes(_space.SizeBytes) + " " + HardwareUnits.Gigabytes,
                            StoragePoolHardware.FormatGigabytes(_space.SizeBytes)),
                    };

                    if (_space.AllocatedBytes.HasValue)
                    {
                        items.Add(new HardwareState(root + "Allocated",
                            StorageSpacesTextTranslation.GetText(StorageSpacesTextKey.ProvisionedVirtualCapacity), HardwareStateKind.Number,
                            StoragePoolHardware.FormatGigabytes(_space.AllocatedBytes.Value) + " " + HardwareUnits.Gigabytes,
                            StoragePoolHardware.FormatGigabytes(_space.AllocatedBytes.Value)));
                    }

                    if (_space.FootprintOnPoolBytes.HasValue)
                    {
                        items.Add(new HardwareState(root + "Footprint",
                            StorageSpacesTextTranslation.GetText(StorageSpacesTextKey.PoolFootprint), HardwareStateKind.Number,
                            StoragePoolHardware.FormatGigabytes(_space.FootprintOnPoolBytes.Value) + " " + HardwareUnits.Gigabytes,
                            StoragePoolHardware.FormatGigabytes(_space.FootprintOnPoolBytes.Value)));
                    }

                    if (_space.MountedVolumeSizeBytes.HasValue)
                    {
                        items.Add(new HardwareState(root + "MountedVolumeSize",
                            StorageSpacesTextTranslation.GetText(StorageSpacesTextKey.MountedVolumeCapacity), HardwareStateKind.Number,
                            StoragePoolHardware.FormatGigabytes(_space.MountedVolumeSizeBytes.Value) + " " + HardwareUnits.Gigabytes,
                            StoragePoolHardware.FormatGigabytes(_space.MountedVolumeSizeBytes.Value)));

                        items.Add(new HardwareState(root + "MountedVolumeUsed",
                            StorageSpacesTextTranslation.GetText(StorageSpacesTextKey.MountedVolumeUsed), HardwareStateKind.Number,
                            StoragePoolHardware.FormatGigabytes(_space.MountedVolumeUsedBytes.Value) + " " + HardwareUnits.Gigabytes,
                            StoragePoolHardware.FormatGigabytes(_space.MountedVolumeUsedBytes.Value)));

                        items.Add(new HardwareState(root + "MountedVolumeFree",
                            StorageSpacesTextTranslation.GetText(StorageSpacesTextKey.MountedVolumeFree), HardwareStateKind.Number,
                            StoragePoolHardware.FormatGigabytes(_space.MountedVolumeFreeBytes.Value) + " " + HardwareUnits.Gigabytes,
                            StoragePoolHardware.FormatGigabytes(_space.MountedVolumeFreeBytes.Value)));
                    }

                    if (_space.OperationalStatus.Count > 0)
                    {
                        var statuses = _space.OperationalStatus.Select((status, index) =>
                            (IHardwareState)new HardwareState(root + "OperationalStatus/" + index.ToString(CultureInfo.InvariantCulture),
                                StorageSpacesTextTranslation.GetText(StorageSpacesTextKey.OperationalStatus),
                                HardwareStateKind.Enumeration,
                                StorageSpacesTextTranslation.GetOperationalStatus(status))).ToArray();

                        items.Add(new HardwareState(root + "OperationalStatuses",
                            StorageSpacesTextTranslation.GetText(StorageSpacesTextKey.OperationalStatuses), statuses,
                            statuses.Length.ToString(CultureInfo.InvariantCulture)));
                    }

                    if (_space.RepairProgress != null)
                    {
                        var progress = _space.RepairProgress;

                        items.Add(new HardwareState(root + "ProcessedBytes",
                            StorageSpacesTextTranslation.GetText(StorageSpacesTextKey.RepairProcessedBytes), HardwareStateKind.Number,
                            progress.ProcessedBytes.ToString(CultureInfo.InvariantCulture), progress.ProcessedBytes.ToString(CultureInfo.InvariantCulture)));

                        items.Add(new HardwareState(root + "TotalBytes",
                            StorageSpacesTextTranslation.GetText(StorageSpacesTextKey.RepairTotalBytes), HardwareStateKind.Number,
                            progress.TotalBytes.ToString(CultureInfo.InvariantCulture), progress.TotalBytes.ToString(CultureInfo.InvariantCulture)));
                    }

                    return items;
                }
            }
        }

        #endregion

        #region Public

        /// <inheritdoc/>
        public void Refresh() => _pool.Refresh();

        #endregion

        #region Internal

        /// <summary>
        /// Updates the virtual disk while preserving its stable hardware ID.
        /// </summary>
        /// <param name="space">The new snapshot from the same pool and space.</param>
        internal void ApplySnapshot(StorageSpace space)
        {
            if (space == null)
            {
                throw new ArgumentNullException(nameof(space));
            }

            lock (_syncRoot)
            {
                if (_space != null && (_space.ID != space.ID || _space.PoolID != space.PoolID))
                {
                    throw new ArgumentException("The snapshot belongs to a different storage space.", nameof(space));
                }

                _space = space;

                var sensors = new List<ISensor>
                {
                    CreateCapacitySensor("Capacity", StorageSpacesTextKey.VirtualCapacity, space.SizeBytes)
                };

                if (space.AllocatedBytes.HasValue)
                {
                    sensors.Add(CreateCapacitySensor("Allocated", StorageSpacesTextKey.ProvisionedVirtualCapacity,
                        space.AllocatedBytes.Value));
                }

                if (space.FootprintOnPoolBytes.HasValue)
                {
                    sensors.Add(CreateCapacitySensor("Footprint", StorageSpacesTextKey.PoolFootprint,
                        space.FootprintOnPoolBytes.Value));
                }

                if (space.MountedVolumeSizeBytes.HasValue)
                {
                    sensors.Add(CreateCapacitySensor("MountedVolumeSize", StorageSpacesTextKey.MountedVolumeCapacity, space.MountedVolumeSizeBytes.Value));
                    sensors.Add(CreateCapacitySensor("MountedVolumeUsed", StorageSpacesTextKey.MountedVolumeUsed    , space.MountedVolumeUsedBytes.Value));
                    sensors.Add(CreateCapacitySensor("MountedVolumeFree", StorageSpacesTextKey.MountedVolumeFree    , space.MountedVolumeFreeBytes.Value));
                }

                if (space.RepairProgress != null)
                {
                    sensors.Add(StorageSensor.CreateLocalized(HardwareIDUtilities.CombineSegments(_id, HardwareIDSegments.Sensor, "RepairProgress"),
                        StorageSpacesTextKey.RepairProgress,
                        SensorType.Level, HardwareUnits.Percent, space.RepairProgress.PercentComplete));
                }

                _sensors = sensors.AsReadOnly();
            }
        }

        #endregion

        #region Private

        /// <summary>
        /// Creates a capacity sensor in bytes.
        /// </summary>
        /// <param name="suffix">The stable sensor ID suffix.</param>
        /// <param name="nameKey">The localized display name key.</param>
        /// <param name="bytes">The capacity in bytes.</param>
        /// <returns>The localized capacity sensor.</returns>
        private StorageSensor CreateCapacitySensor(string suffix, StorageSpacesTextKey nameKey, ulong bytes)
        {
            return StorageSensor.CreateLocalized(HardwareIDUtilities.CombineSegments(_id, HardwareIDSegments.Sensor, suffix),
                nameKey, SensorType.Capacity, HardwareUnits.Bytes, bytes);
        }

        #endregion
    }
}
