// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Storage.Devices;
using BlackSharp.Hardware.Storage.Partitions;
using BlackSharp.Hardware.Storage.Probes;
using BlackSharp.Hardware.Storage.Smart;

namespace BlackSharp.Hardware.Storage.Monitoring
{
    /// <summary>
    /// Provides reusable operations for storage device clone.
    /// </summary>
    internal static class StorageDeviceCloneHelper
    {
        #region Public

        /// <summary>
        /// Processes clone list for the storage device clone component.
        /// </summary>
        /// <param name="devices">The devices involved in the operation.</param>
        /// <returns>The clone list entries.</returns>
        public static List<StorageDevice> CloneList(IEnumerable<StorageDevice> devices)
        {
            var result = new List<StorageDevice>();

            if (devices == null)
            {
                return result;
            }

            foreach (var device in devices)
            {
                result.Add(Clone(device));
            }

            return result;
        }

        /// <summary>
        /// Processes clone for the storage device clone component.
        /// </summary>
        /// <param name="source">The source object or buffer from which data is copied.</param>
        /// <returns>The value produced by clone.</returns>
        public static StorageDevice Clone(StorageDevice source)
        {
            var clone = new StorageDevice();

            CopyCore(source, clone);

            return clone;
        }

        /// <summary>
        /// Copies into.
        /// </summary>
        /// <param name="source">The source object or buffer from which data is copied.</param>
        /// <param name="target">The logical processor targeted by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        public static bool CopyInto(StorageDevice source, StorageDevice target)
        {
            if (source == null || target == null)
            {
                return false;
            }

            const string Same = "same";

            var before = StorageDeviceSnapshotComparer.AreDifferent(target, source) ? string.Empty : Same;

            CopyCore(source, target);

            return before != Same;
        }

        #endregion

        #region Private

        /// <summary>
        /// Copies core.
        /// </summary>
        /// <param name="source">The source object or buffer from which data is copied.</param>
        /// <param name="target">The logical processor targeted by the operation.</param>
        private static void CopyCore(StorageDevice source, StorageDevice target)
        {
            // Scalar identity and probe metadata can be copied directly.
            target.DevicePath               = source.DevicePath;
            target.AlternateDevicePath      = source.AlternateDevicePath;
            target.DeviceInstanceID         = source.DeviceInstanceID;
            target.ParentInstanceID         = source.ParentInstanceID;
            target.DisplayName              = source.DisplayName;
            target.DeviceDescription        = source.DeviceDescription;
            target.DeviceTypeLabel          = source.DeviceTypeLabel;

            // Nested objects and collections are cloned so a refresh cannot mutate an earlier snapshot.
            target.Controller               = (StorageControllerInfo)ClonePropertyValue(source.Controller);
            target.VendorName               = source.VendorName;
            target.ProductName              = source.ProductName;
            target.ProductRevision          = source.ProductRevision;
            target.SerialNumber             = source.SerialNumber;
            target.SdProtocolName           = source.SdProtocolName;
            target.TransportKind            = source.TransportKind;
            target.ProbeStrategy            = source.ProbeStrategy;
            target.BusType                  = source.BusType;
            target.IsUsbConnected           = source.IsUsbConnected;
            target.SdProtocolType           = source.SdProtocolType;
            target.IsRemovable              = source.IsRemovable;
            target.IsFiltered               = source.IsFiltered;
            target.SupportsSmart            = source.SupportsSmart;
            target.FilterReason             = source.FilterReason;
            target.Scsi                     = (StorageScsiInfo)ClonePropertyValue(source.Scsi);
            target.SmartVersionRaw          = source.SmartVersionRaw;
            target.Usb                      = (StorageUsbInfo)ClonePropertyValue(source.Usb);
            target.StorageDeviceNumber      = source.StorageDeviceNumber;
            target.DiskSizeBytes            = source.DiskSizeBytes;
            target.CapacitySource           = source.CapacitySource;
            target.PredictsFailure          = source.PredictsFailure;
            target.PredictFailureVendorData = (byte[])ClonePropertyValue(source.PredictFailureVendorData);
            target.SmartAttributes          = (List<SmartAttributeEntry>)ClonePropertyValue(source.SmartAttributes);
            target.SmartAttributeProfile    = source.SmartAttributeProfile;
            target.UsageValidation          = source.UsageValidation;
            target.AuthenticityValidation   = source.AuthenticityValidation;
            target.UsageValidationTimestamp = source.UsageValidationTimestamp;
            target.ProbeTrace               = (List<string>)ClonePropertyValue(source.ProbeTrace);
            target.ProbePlan                = (StorageProbePlan)ClonePropertyValue(source.ProbePlan);
            target.Nvme                     = (StorageNvmeInfo)ClonePropertyValue(source.Nvme);
            target.Csmi                     = (StorageCsmiInfo)ClonePropertyValue(source.Csmi);
            target.LastUpdatedUtc           = source.LastUpdatedUtc;
            target.LastProbeInterrupted     = source.LastProbeInterrupted;
            target.Partitions               = (List<StoragePartitionInfo>)ClonePropertyValue(source.Partitions);
            target.PartitionsLastReadUtc    = source.PartitionsLastReadUtc;
            target.PartitionsLastCheckedUtc = source.PartitionsLastCheckedUtc;
            target.PartitionsAreStale       = source.PartitionsAreStale;
        }

        /// <summary>
        /// Processes clone property value for the storage device clone component.
        /// </summary>
        /// <param name="value">The value to use for clone property value.</param>
        /// <returns>The value produced by clone property value.</returns>
        private static object ClonePropertyValue(object value)
        {
            if (value == null)
            {
                return null;
            }

            if (value is string)
            {
                return value;
            }

            if (value is byte[] bytes)
            {
                var clone = new byte[bytes.Length];

                Buffer.BlockCopy(bytes, 0, clone, 0, bytes.Length);

                return clone;
            }

            if (value is List<string> strings)
            {
                return new List<string>(strings);
            }

            if (value is List<SmartAttributeEntry> attributes)
            {
                var clone = new List<SmartAttributeEntry>(attributes.Count);

                // Copy each SMART entry so refresh mutations cannot leak into a previously published snapshot.
                foreach (var item in attributes)
                {
                    var clonedItem = new SmartAttributeEntry
                    {
                        ID             = item.ID,
                        StatusFlags    = item.StatusFlags,
                        CurrentValue   = item.CurrentValue,
                        WorstValue     = item.WorstValue,
                        RawValue       = item.RawValue,
                        ThresholdValue = item.ThresholdValue,
                        AttributeKey   = item.AttributeKey,
                    };

                    clonedItem.CopyNameMetadataFrom(item);

                    clone.Add(clonedItem);
                }

                return clone;
            }

            if (value is List<StoragePartitionInfo> partitions)
            {
                var clone = new List<StoragePartitionInfo>(partitions.Count);

                // Clone partition records so callers never observe a list being refreshed in place.
                foreach (var item in partitions)
                {
                    clone.Add(new StoragePartitionInfo
                    {
                        PartitionStyle          = item.PartitionStyle,
                        StartingOffset          = item.StartingOffset,
                        PartitionLength         = item.PartitionLength,
                        PartitionNumber         = item.PartitionNumber,
                        RewritePartition        = item.RewritePartition,
                        IsServicePartition      = item.IsServicePartition,
                        IsDynamicDiskPartition  = item.IsDynamicDiskPartition,
                        DriveLetter             = item.DriveLetter,
                        VolumePath              = item.VolumePath,
                        AvailableFreeSpaceBytes = item.AvailableFreeSpaceBytes,
                        HasSharedVolumeExtents  = item.HasSharedVolumeExtents,
                        MbrPartitionType        = item.MbrPartitionType,
                        MbrBootIndicator        = item.MbrBootIndicator,
                        MbrRecognizedPartition  = item.MbrRecognizedPartition,
                        MbrPartitionID          = item.MbrPartitionID,
                        GptPartitionType        = item.GptPartitionType,
                        GptPartitionID          = item.GptPartitionID,
                        GptAttributes           = item.GptAttributes,
                        GptName                 = item.GptName
                    });
                }

                return clone;
            }

            if (value is StorageControllerInfo controller)
            {
                return new StorageControllerInfo
                {
                    Name                 = controller.Name,
                    Service              = controller.Service,
                    Class                = controller.Class,
                    Kind                 = controller.Kind,
                    Identifier           = controller.Identifier,
                    Family               = controller.Family,
                    VendorName           = controller.VendorName,
                    DeviceName           = controller.DeviceName,
                    HardwareID           = controller.HardwareID,
                    VendorID             = controller.VendorID,
                    DeviceID             = controller.DeviceID,
                    Revision             = controller.Revision,
                    IsUsbStyleHardwareID = controller.IsUsbStyleHardwareID,
                    HasIntelRaidAncestor = controller.HasIntelRaidAncestor
                };
            }

            if (value is StorageUsbInfo usb)
            {
                return new StorageUsbInfo
                {
                    BridgeFamily            = usb.BridgeFamily,
                    MassStorageProtocolName = usb.MassStorageProtocolName,
                    IsMassStorageLike       = usb.IsMassStorageLike,
                    NvmeSetupMode           = usb.NvmeSetupMode
                };
            }

            if (value is StorageScsiInfo scsi)
            {
                return new StorageScsiInfo
                {
                    PortNumber              = scsi.PortNumber,
                    PathID                  = scsi.PathID,
                    TargetID                = scsi.TargetID,
                    Lun                     = scsi.Lun,
                    LastLogicalBlockAddress = scsi.LastLogicalBlockAddress,
                    LogicalBlockLength      = scsi.LogicalBlockLength,
                    PeripheralDeviceType    = scsi.PeripheralDeviceType,
                    RemovableMedia          = scsi.RemovableMedia,
                    InquiryVendorID         = scsi.InquiryVendorID,
                    InquiryProductID        = scsi.InquiryProductID,
                    InquiryProductRevision  = scsi.InquiryProductRevision,
                    DeviceIdentifier        = scsi.DeviceIdentifier
                };
            }

            if (value is StorageNvmeInfo nvme)
            {
                return new StorageNvmeInfo
                {
                    IdentifyControllerData      = CloneByteArray(nvme.IdentifyControllerData),
                    IdentifyNamespaceData       = CloneByteArray(nvme.IdentifyNamespaceData),
                    SmartLogData                = CloneByteArray(nvme.SmartLogData),
                    NamespaceSize               = nvme.NamespaceSize,
                    NamespaceCapacity           = nvme.NamespaceCapacity,
                    NamespaceUtilization        = nvme.NamespaceUtilization,
                    NamespaceLbaDataSize        = nvme.NamespaceLbaDataSize,
                    NamespaceFormattedLbaIndex  = nvme.NamespaceFormattedLbaIndex,
                    IntelIdentifyControllerData = CloneByteArray(nvme.IntelIdentifyControllerData),
                    IntelSmartLogData           = CloneByteArray(nvme.IntelSmartLogData)
                };
            }

            if (value is StorageProbePlan probePlan)
            {
                return new StorageProbePlan
                {
                    IsInitialized                  = probePlan.IsInitialized,
                    Strategy                       = probePlan.Strategy,
                    ControllerFamily               = probePlan.ControllerFamily,
                    DevicePath                     = probePlan.DevicePath,
                    DeviceInstanceID               = probePlan.DeviceInstanceID,
                    ControllerService              = probePlan.ControllerService,
                    ControllerIdentifier           = probePlan.ControllerIdentifier,
                    AtaSmartReadPath               = probePlan.AtaSmartReadPath,
                    SatSmartFlavor                 = probePlan.SatSmartFlavor,
                    SatSmartTarget                 = probePlan.SatSmartTarget,
                    ConsecutiveRefreshFailureCount = probePlan.ConsecutiveRefreshFailureCount,
                    DeferredRefreshOperation       = probePlan.DeferredRefreshOperation,
                    SuccessfulOperations           = probePlan.SuccessfulOperations != null
                        ? new List<StorageProbeOperation>(probePlan.SuccessfulOperations)
                        : new List<StorageProbeOperation>(),
                    CachedSmartThresholds          = probePlan.CachedSmartThresholds != null
                        ? new Dictionary<byte, byte>(probePlan.CachedSmartThresholds)
                        : new Dictionary<byte, byte>()
                };
            }

            if (value is StorageCsmiInfo csmi)
            {
                return new StorageCsmiInfo
                {
                    PhyCount               = csmi.PhyCount,
                    PortIdentifier         = csmi.PortIdentifier,
                    AttachedPhyIdentifier  = csmi.AttachedPhyIdentifier,
                    NegotiatedLinkRate     = csmi.NegotiatedLinkRate,
                    NegotiatedLinkRateName = csmi.NegotiatedLinkRateName,
                    AttachedSasAddress     = csmi.AttachedSasAddress,
                    TargetProtocol         = csmi.TargetProtocol
                };
            }

            return value;
        }

        /// <summary>
        /// Processes clone byte array for the storage device clone component.
        /// </summary>
        /// <param name="source">The source object or buffer from which data is copied.</param>
        /// <returns>The clone byte array entries.</returns>
        private static byte[] CloneByteArray(byte[] source)
        {
            if (source == null)
            {
                return null;
            }

            var clone = new byte[source.Length];

            Buffer.BlockCopy(source, 0, clone, 0, source.Length);

            return clone;
        }

        #endregion
    }
}
