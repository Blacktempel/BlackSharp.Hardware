// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Converters;
using BlackSharp.Core.Converters.Enums;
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
    /// Exposes one concrete Storage Spaces pool and its virtual disks to hardware monitoring.
    /// Member disks remain references in <see cref="StoragePool"/>; they are never probed again here.
    /// </summary>
    /// <remarks>
    /// Storage Spaces enumeration has not been tested with every version of the Spaceport driver.
    /// Depending on your system, support may be experimental.
    /// As this accesses a kernel driver, there is a risk of causing a system crash.
    /// </remarks>
    public sealed class StoragePoolHardware : IHardware, IHardwareStateProvider, IHardwareRefreshStatus
    {
        #region Constructor

        /// <summary>
        /// Initializes a pool hardware node from a validated Spaceport snapshot.
        /// </summary>
        /// <param name="pool">The pool snapshot.</param>
        /// <param name="snapshotSource">The source of fresh pool snapshots, or <see langword="null"/> for a fixed snapshot.</param>
        internal StoragePoolHardware(StoragePool pool, IStoragePoolSnapshotSource snapshotSource = null)
        {
            if (pool == null)
            {
                throw new ArgumentNullException(nameof(pool));
            }

            _snapshotSource = snapshotSource;
            _id             = HardwareIDUtilities.CombineSegments(HardwareIDSegments.Storage, "Pool", pool.ID.ToString("D"));

            ApplySnapshot(pool);
        }

        #endregion

        #region Fields

        /// <summary>
        /// Synchronizes snapshot, sensor, and child-node updates.
        /// </summary>
        private readonly object _syncRoot = new();

        /// <summary>
        /// Supplies fresh Spaceport snapshots.
        /// </summary>
        private readonly IStoragePoolSnapshotSource _snapshotSource;

        /// <summary>
        /// The stable hardware identifier of this pool.
        /// </summary>
        private readonly string _id;

        /// <summary>
        /// The most recently validated pool snapshot.
        /// </summary>
        private StoragePool _pool;

        /// <summary>
        /// Storage-space nodes keyed by their Spaceport identifiers.
        /// </summary>
        private IReadOnlyList<IHardware> _spaces = Array.Empty<IHardware>();

        /// <summary>
        /// Numeric sensors created from the current pool snapshot.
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
                    return _pool.Name;
                }
            }
        }

        /// <inheritdoc/>
        public HardwareType HardwareType => HardwareType.Storage;

        /// <inheritdoc/>
        public string Manufacturer => "Microsoft";

        /// <inheritdoc/>
        public string Model => StorageSpacesTextTranslation.GetText(StorageSpacesTextKey.PoolModel);

        /// <inheritdoc/>
        public string SerialNumber => string.Empty;

        /// <summary>
        /// Gets the Spaceport pool identifier.
        /// </summary>
        public Guid PoolID
        {
            get
            {
                lock (_syncRoot)
                {
                    return _pool.ID;
                }
            }
        }

        /// <summary>
        /// Gets the last pool snapshot, including references to already detected member disks.
        /// </summary>
        public StoragePool Snapshot
        {
            get
            {
                lock (_syncRoot)
                {
                    return _pool;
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
        public IReadOnlyList<IHardware> SubHardware
        {
            get
            {
                lock (_syncRoot)
                {
                    return _spaces;
                }
            }
        }

        /// <inheritdoc/>
        public IReadOnlyList<IControl> Controls => Array.Empty<IControl>();

        /// <inheritdoc/>
        public bool LastRefreshSucceeded { get; private set; } = true;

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
                        TextInformation(root, "PoolID", StorageSpacesTextTranslation.GetText(StorageSpacesTextKey.PoolID),
                            _pool.ID.ToString("D"), HardwareInformationKind.Identifier),

                    };

                    if (!string.IsNullOrWhiteSpace(_pool.Description))
                    {
                        items.Add(TextInformation(root, "Description",
                            StorageSpacesTextTranslation.GetText(StorageSpacesTextKey.Description), _pool.Description));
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
                            StorageSpacesTextTranslation.GetText(StorageSpacesTextKey.PoolHealth),
                            HardwareStateKind.Enumeration, StorageSpacesTextTranslation.GetHealthStatus(_pool.HealthStatus)),
                        new HardwareState(root + "Capacity",
                            StorageSpacesTextTranslation.GetText(StorageSpacesTextKey.PhysicalCapacity), HardwareStateKind.Number,
                            FormatGigabytes(_pool.SizeBytes) + " " + HardwareUnits.Gigabytes, FormatGigabytes(_pool.SizeBytes)),
                        new HardwareState(root + "Allocated",
                            StorageSpacesTextTranslation.GetText(StorageSpacesTextKey.AllocatedCapacity), HardwareStateKind.Number,
                            FormatGigabytes(_pool.AllocatedBytes) + " " + HardwareUnits.Gigabytes, FormatGigabytes(_pool.AllocatedBytes)),
                    };

                    if (_pool.FreeBytes.HasValue)
                    {
                        items.Add(new HardwareState(root + "FreeBytes",
                            StorageSpacesTextTranslation.GetText(StorageSpacesTextKey.UnallocatedCapacity), HardwareStateKind.Number,
                            FormatGigabytes(_pool.FreeBytes.Value) + " " + HardwareUnits.Gigabytes,
                            FormatGigabytes(_pool.FreeBytes.Value)));
                    }

                    // A disconnected member can be absent from the current Spaceport list.
                    // Keep the reported IDs separate from resolved StorageDevice references.
                    if (_pool.MemberInformationAvailable)
                    {
                        var memberIDs = _pool.MemberDiskIDs.Select(memberID =>
                            (IHardwareState)new HardwareState(root + "MemberID/" + memberID.ToString("D"),
                                StorageSpacesTextTranslation.GetText(StorageSpacesTextKey.MemberID),
                                HardwareStateKind.Identifier, memberID.ToString("D"))).ToArray();

                        items.Add(new HardwareState(root + "MemberIDs",
                            StorageSpacesTextTranslation.GetText(StorageSpacesTextKey.ReportedMemberIDs), memberIDs,
                            memberIDs.Length.ToString(CultureInfo.InvariantCulture)));

                        // A failed serial match leaves no StorageDevice reference. The model does not
                        // pair unresolved IDs with objects, so never infer a pair by list position.
                        var members = _pool.Members.Select((disk, index) =>
                            (IHardwareState)new HardwareState(root + "DetectedMember/" + index.ToString(CultureInfo.InvariantCulture),
                                disk.DisplayName, HardwareStateKind.Text,
                                disk.SerialNumber ?? string.Empty)).ToArray();

                        items.Add(new HardwareState(root + "Members",
                            StorageSpacesTextTranslation.GetText(StorageSpacesTextKey.DetectedMemberDisks), members,
                            members.Length.ToString(CultureInfo.InvariantCulture)));
                    }

                    return items;
                }
            }
        }

        #endregion

        #region Public

        /// <inheritdoc/>
        public void Refresh()
        {
            if (_snapshotSource == null)
            {
                return;
            }

            try
            {
                var pool = _snapshotSource.ReadCurrentPools().FirstOrDefault(item => item.ID == PoolID);

                if (pool == null)
                {
                    MarkUnavailable();
                    return;
                }

                ApplySnapshot(pool);
            }
            catch
            {
                MarkUnavailable();
            }
        }

        #endregion

        #region Internal

        /// <summary>
        /// Applies one validated pool result while preserving stable child hardware IDs.
        /// </summary>
        /// <param name="pool">The new pool snapshot.</param>
        internal void ApplySnapshot(StoragePool pool)
        {
            if (pool == null)
            {
                throw new ArgumentNullException(nameof(pool));
            }

            lock (_syncRoot)
            {
                if (_pool != null && _pool.ID != pool.ID)
                {
                    throw new ArgumentException("The snapshot belongs to a different pool.", nameof(pool));
                }

                _pool = pool;
                LastRefreshSucceeded = true;

                // A failed virtual-disk list must not erase previously discovered space nodes.
                if (pool.SpaceInformationAvailable)
                {
                    var existing = _spaces.OfType<StorageSpaceHardware>().ToDictionary(item => item.SpaceID);
                    var spaces = new List<IHardware>();

                    foreach (var space in pool.Spaces)
                    {
                        if (existing.TryGetValue(space.ID, out var hardware))
                        {
                            hardware.ApplySnapshot(space);
                        }
                        else
                        {
                            hardware = new StorageSpaceHardware(space, this);
                        }

                        spaces.Add(hardware);
                    }

                    _spaces = spaces.AsReadOnly();
                }

                var sensors = new List<ISensor>
                {
                    CreateCapacitySensor("Capacity", StorageSpacesTextKey.PhysicalCapacity, pool.SizeBytes),
                    CreateCapacitySensor("Allocated", StorageSpacesTextKey.AllocatedCapacity, pool.AllocatedBytes),
                };

                if (pool.FreeBytes.HasValue)
                {
                    sensors.Add(CreateCapacitySensor("Free", StorageSpacesTextKey.UnallocatedCapacity, pool.FreeBytes.Value));
                }

                if (pool.RepairProgressPercent.HasValue)
                {
                    sensors.Add(StorageSensor.CreateLocalized(HardwareIDUtilities.CombineSegments(_id, HardwareIDSegments.Sensor, "RepairProgress"),
                        StorageSpacesTextKey.RepairProgress,
                        SensorType.Level, HardwareUnits.Percent, pool.RepairProgressPercent));
                }

                _sensors = sensors.AsReadOnly();
            }
        }

        /// <summary>
        /// Clears volatile values when the pool could not be read.
        /// </summary>
        internal void MarkUnavailable()
        {
            lock (_syncRoot)
            {
                LastRefreshSucceeded = false;
                _sensors = Array.Empty<ISensor>();
            }
        }

        /// <summary>
        /// Formats a capacity as a decimal gigabyte value.
        /// </summary>
        /// <param name="bytes">The capacity in bytes.</param>
        /// <returns>The formatted decimal gigabyte value.</returns>
        internal static string FormatGigabytes(ulong bytes)
        {
            return DataUnitConverter.ToGigaByte(bytes, DataUnit.Byte).ToString("0.##", CultureInfo.InvariantCulture);
        }

        /// <summary>
        /// Creates a text information entry.
        /// </summary>
        internal static IHardwareInformation TextInformation(string root, string suffix, string name, string value,
            HardwareInformationKind kind = HardwareInformationKind.Text) =>
                new HardwareInformation(root + suffix, name, "", kind, value);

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
