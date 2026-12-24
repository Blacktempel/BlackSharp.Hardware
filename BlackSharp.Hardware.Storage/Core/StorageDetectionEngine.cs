// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Extensions;
using BlackSharp.Core.Interop.Windows.Enums;
using BlackSharp.Core.Utilities;
using BlackSharp.Hardware.Storage.Constants;
using BlackSharp.Hardware.Storage.Devices;
using BlackSharp.Hardware.Storage.PCI;
using BlackSharp.Hardware.Storage.Pnp;
using BlackSharp.Hardware.Storage.Probes;
using BlackSharp.Hardware.Storage.Usb;
using BlackSharp.Hardware.Storage.Utilities;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using PlatformOperatingSystem = BlackSharp.Core.Platform.OperatingSystem;

#if DEBUG

using BlackSharp.Core.Logging;
using HardwareLog = BlackSharp.Hardware.Abstractions.Logging.HardwareAssemblyLog<BlackSharp.Hardware.Storage.Provider.StorageHardwareProvider>;

#endif

namespace BlackSharp.Hardware.Storage.Core
{
    /// <summary>
    /// Provides the storage detection engine implementation used by the hardware monitoring system.
    /// </summary>
    public sealed class StorageDetectionEngine
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="StorageDetectionEngine"/> class.
        /// </summary>
        /// <param name="ioControl">The I/O control used by the operation.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="ioControl"/> is <see langword="null"/>.
        /// </exception>
        public StorageDetectionEngine(IStorageIoControl ioControl)
        {
            if (ioControl == null)
                throw new ArgumentNullException(nameof(ioControl));

            _ioControl = ioControl;
        }

        #endregion

        #region Fields

        /// <summary>
        /// Stores the I/O control state associated with this instance.
        /// </summary>
        private readonly IStorageIoControl _ioControl;

        #endregion

        #region Public

        /// <summary>
        /// Retrieves disks.
        /// </summary>
        /// <returns>The requested disks entries.</returns>
        [ExcludeFromCodeCoverage]
        public List<StorageDevice> GetDisks()
        {
            return GetDisks(Storage.ExcludeUsbDevices);
        }

        #endregion

        #region Internal

        /// <summary>
        /// Discovers disks with the USB-exclusion setting captured before enumeration begins.
        /// </summary>
        /// <param name="excludeUsbDevices">Whether USB-backed disks must be excluded.</param>
        /// <returns>The disks permitted by this scan's setting.</returns>
        [ExcludeFromCodeCoverage]
        internal List<StorageDevice> GetDisks(bool excludeUsbDevices)
        {
            return GetDisks(excludeUsbDevices, PnpDiskEnumerator.EnumerateCandidates);
        }

        /// <summary>
        /// Classifies supplied interfaces and probes only disks allowed by the captured scan setting.
        /// </summary>
        /// <param name="excludeUsbDevices">Whether USB-backed disks must be excluded.</param>
        /// <param name="enumerateDiskInterfaces">Enumerates the disk interfaces to classify.</param>
        /// <returns>The classified and probed disks.</returns>
        internal List<StorageDevice> GetDisks(bool excludeUsbDevices, Func<List<PnpDiskNode>> enumerateDiskInterfaces)
        {
            var result = new List<StorageDevice>();

#if DEBUG
            var sw = Stopwatch.StartNew();
#endif

            // Start from PnP disk interfaces because they provide the stable device path and parent-controller
            // relationship needed by every later transport-specific probe.
            var diskNodes = enumerateDiskInterfaces();

            bool hasExcludedModel = false;

#if DEBUG
            sw.Stop();

            HardwareLog.Logger.Log(LogLevel.Trace, nameof(StorageDetectionEngine),
                $"{nameof(PnpDiskEnumerator.EnumerateDiskInterfaces)} completed in {sw.ElapsedMilliseconds} ms.");
#endif

            // Exclude blocked models and classify the remaining disk interfaces.
            foreach (var node in diskNodes)
            {
                if (StorageDeviceFilter.IsExcluded(node))
                {
                    hasExcludedModel = true;
                    continue;
                }

                if (excludeUsbDevices && UsbStorageDeviceIdentifier.IsUsbDevice(node))
                {
                    continue;
                }

                var device = CreateDevice(node);

                if (excludeUsbDevices && UsbStorageDeviceIdentifier.IsUsbDevice(device))
                {
                    continue;
                }

                // Standard descriptors refine identity and bus type. Apply name-based filters only
                // after that refinement so a Storage Space remains visible as a virtual disk.
                AttachStandardStorageProperties(device, _ioControl);

                if (excludeUsbDevices && UsbStorageDeviceIdentifier.IsUsbDevice(device))
                {
                    continue;
                }

                ApplyDeviceFilters(device);

                SelectProbeStrategy(device);

                result.Add(device);
            }

            if (PlatformOperatingSystem.IsWindows())
            {
                // Windows exposes some RAID members only through their controller miniport. Expand those members
                // before probing and remove aggregate volumes that would otherwise duplicate physical devices.
                IntelRstSataMemberEnumerator.Enumerate(result, _ioControl, out var detectedRstSataMembers);

                foreach (var member in detectedRstSataMembers)
                {
                    result.AddRange(member.Volumes);
                }

                IntelRstSataMemberEnumerator.RemoveAggregateVolumes(result, detectedRstSataMembers);

                // Keep the PnP virtual disk alongside physical members. It supplies standard
                // disk geometry and partitions but receives no physical SMART/protocol probes.
                // The fallback opens PhysicalDrive paths with unknown identities.
                if (!excludeUsbDevices && !hasExcludedModel)
                {
                    MicrosoftStorageSpacesEnumerator.Enumerate(result, _ioControl, out var detectedMSStorageSpaces);

                    // Include each discovered virtual disk after the Storage Spaces fallback is allowed.
                    foreach (var storageSpacesDevice in detectedMSStorageSpaces)
                    {
                        result.Add(storageSpacesDevice);
                    }
                }
            }

            if (excludeUsbDevices)
            {
                result.RemoveAll(UsbStorageDeviceIdentifier.IsUsbDevice);
            }

            // Deep-probe each surviving physical device and collect timing diagnostics for its
            // selected route. The dispatcher skips virtual Spaces disks.
            foreach (var device in result)
            {
#if DEBUG
                sw.Restart();
#endif

                if (!device.IsFiltered)
                {
                    // Run deep probing only after the topology has been de-duplicated. Several miniports address a
                    // member by controller coordinates, so probing an aggregate could target the wrong disk.
                    StorageProbeDispatcher.Probe(device, _ioControl);
                }

#if DEBUG
                sw.Stop();

                HardwareLog.Logger.Log(LogLevel.Trace, nameof(StorageDetectionEngine),
                    $"Processed device '{device.DisplayName}' in {sw.ElapsedMilliseconds} ms.");
#endif
            }

            return result;
        }

        /// <summary>
        /// Creates device.
        /// </summary>
        /// <param name="node">The node used by the operation.</param>
        /// <returns>A new device instance.</returns>
        internal static StorageDevice CreateDevice(PnpDiskNode node)
        {
            // Controller IDs must exist before name lookup, and transport classification must
            // finish before the descriptor and filters decide whether deep probing is permitted.
            var device = CreateBaseDevice(node);

            MapParentControllerProperties(device, node);

            ApplyControllerIDNames(device);

            ClassifyController(device);

            return device;
        }

        /// <summary>
        /// Processes select probe strategy for the storage detection engine component.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        internal static void SelectProbeStrategy(StorageDevice device)
        {
            if (device.BusType == StorageBusType.Spaces)
            {
                device.TransportKind = StorageTransportKind.Virtual;
                device.ProbeStrategy = ProbeStrategy.None;
                return;
            }

            var service         = device.Controller.Service ?? string.Empty;
            var controllerClass = device.Controller.Class   ?? string.Empty;

            // Prefer explicit USB evidence over generic SCSI class information. USB bridges commonly present as
            // SCSI devices but require bridge-specific SAT/NVMe pass-through commands.
            if (service.Any(ControllerServiceGroups.UsbMassStorageServices, StringComparer.OrdinalIgnoreCase)
             || controllerClass.Equals(ControllerClassNames.Usb, StringComparison.OrdinalIgnoreCase)
             || device.TransportKind == StorageTransportKind.Usb
             || device.BusType == StorageBusType.Usb)
            {
                device.ProbeStrategy = ProbeStrategy.UsbProbe;

                return;
            }

            if (service.Any(ControllerServiceGroups.SdControllerServices, StringComparer.OrdinalIgnoreCase)
             || device.TransportKind == StorageTransportKind.Sd
             || device.TransportKind == StorageTransportKind.Mmc
             || device.BusType == StorageBusType.Sd
             || device.BusType == StorageBusType.Mmc)
            {
                // SD/MMC uses a dedicated property path and does not implement the ATA/NVMe command families.
                device.ProbeStrategy = ProbeStrategy.SdMmcProbe;

                return;
            }

            if (ControllerServiceProbeRules.IsHighPointRocketRaidController(device))
            {
                // Controller-specific RAID checks precede broad service-prefix rules because their request layouts
                // are not compatible with the generic SCSI miniport path.
                device.Controller.Family = StorageControllerFamily.RocketRaid;
                device.ProbeStrategy     = ProbeStrategy.RaidProbe;

                return;
            }

            if (ControllerServiceProbeRules.IsMegaRaidController(device))
            {
                device.Controller.Family = StorageControllerFamily.MegaRaid;
                device.ProbeStrategy     = ProbeStrategy.RaidProbe;

                return;
            }

            // Intel RST / VROC controller stacks can sit in front of both NVMe and SATA media.
            // The RAID dispatcher already contains the Intel miniport, VROC, NVMe pass-through,
            // and CSMI/SATA paths, so routing these services directly to the NVMe dispatcher is too early.
            if (service.Any(ControllerServiceGroups.IntelRstControllerServices, StringComparer.OrdinalIgnoreCase)
             || service.Any(ControllerServiceGroups.IntelRaidProbeServices, StringComparer.OrdinalIgnoreCase)
             || device.Controller.Family == StorageControllerFamily.IntelRst
             || device.Controller.Family == StorageControllerFamily.IntelVroc)
            {
                device.ProbeStrategy = ProbeStrategy.RaidProbe;

                return;
            }

            if (service.StartsWithAny(StringComparison.OrdinalIgnoreCase, ControllerServiceGroups.SasServicePrefixes)
             || service.Equals(ControllerServiceNames.MegaSas, StringComparison.OrdinalIgnoreCase)
             || controllerClass.Equals(ControllerClassNames.Raid, StringComparison.OrdinalIgnoreCase)
             || controllerClass.Equals(ControllerClassNames.Sas, StringComparison.OrdinalIgnoreCase)
             || device.TransportKind == StorageTransportKind.Raid
             || device.TransportKind == StorageTransportKind.Sas
             || device.BusType == StorageBusType.RAID
             || device.BusType == StorageBusType.Sas)
            {
                // SAS and generic RAID devices may still contain SATA or NVMe members; the RAID dispatcher performs
                // that second-stage decision after it has controller addressing information.
                device.ProbeStrategy = ProbeStrategy.RaidProbe;

                return;
            }

            if (service.Any(ControllerServiceGroups.NvmeControllerServices, StringComparer.OrdinalIgnoreCase)
             || device.TransportKind == StorageTransportKind.Nvme
             || device.BusType == StorageBusType.Nvme)
            {
                // A direct NVMe route is safe only after RAID-backed NVMe services have been handled above.
                device.ProbeStrategy = ProbeStrategy.PciNvmeProbe;

                return;
            }

            device.ProbeStrategy = ProbeStrategy.GenericStorageProbe;
        }

        /// <summary>
        /// Processes attach standard storage properties for the storage detection engine component.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="ioControl">The I/O control used by the operation.</param>
        internal static void AttachStandardStorageProperties(StorageDevice device, IStorageIoControl ioControl)
        {
            AttachStandardStorageProperties(device, ioControl, true);
        }

        /// <summary>
        /// Processes attach standard storage properties for the storage detection engine component.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="ioControl">The I/O control used by the operation.</param>
        /// <param name="refreshSmartData">The refresh SMART data used by the operation.</param>
        internal static void AttachStandardStorageProperties(StorageDevice device, IStorageIoControl ioControl, bool refreshSmartData)
        {
            // A missing path is not a failed device: controller enumerators can create member records that are
            // addressable only through a miniport and therefore deliberately have no standalone handle.
            if (string.IsNullOrWhiteSpace(device.DevicePath))
            {
                return;
            }

            if (ShouldSkipStandardPropertyProbing(device))
            {
                // A compatible persisted probe plan can state that none of the standard IOCTLs were useful. Avoid
                // repeating those timeouts during every refresh.
                return;
            }

            var sw = new Stopwatch();

            sw.Start();

            var handle = ioControl.OpenDevice(
                device.DevicePath,
                DesiredAccess.None,
                FileShareMode.All,
                FileCreationDisposition.OpenExisting,
                FileFlagsAndAttributes.Normal);

            // Property queries use a metadata-only handle. Full sharing permits other components to keep the disk open.
            sw.Stop();

            if (handle == null || handle.IsInvalid)
            {
                if (PlatformOperatingSystem.IsWindows())
                {
                    if (WindowsStorageIoControl.OpenDeviceTimeoutMilliseconds > 0
                     && sw.ElapsedMilliseconds >= WindowsStorageIoControl.OpenDeviceTimeoutMilliseconds)
                    {
                        // Preserve timeout evidence in the report; a normal access-denied result is intentionally
                        // silent because a later controller-specific route may still succeed.
                        device.ProbeTrace.Add($"Standard property open skipped after {sw.ElapsedMilliseconds} ms.");
                    }
                }

                return;
            }

            // Scope the native or stream resource to the operation that owns its lifetime.
            using (handle)
            {
                // Each operation is independently gated by the learned plan. A failed descriptor must not suppress
                // unrelated geometry, protocol or SMART requests that the same transport supports.
                if (ShouldExecuteStandardPropertyOperation(device, StorageProbeOperation.StorageDeviceDescriptor)
                 && ioControl.TryGetStorageDeviceDescriptor(handle, out var descriptor))
                {
                    RecordStandardPropertyOperationSuccess(device, StorageProbeOperation.StorageDeviceDescriptor);

                    device.VendorName      = StringUtilities.FirstNonEmpty(descriptor.VendorID       , device.VendorName     , string.Empty);
                    device.ProductName     = StringUtilities.FirstNonEmpty(descriptor.ProductID      , device.ProductName    , string.Empty);
                    device.ProductRevision = StringUtilities.FirstNonEmpty(descriptor.ProductRevision, device.ProductRevision, string.Empty);
                    device.SerialNumber    = StringUtilities.FirstNonEmpty(descriptor.SerialNumber   , device.SerialNumber   , string.Empty);
                    device.BusType         = descriptor.BusType != StorageBusType.Unknown ? descriptor.BusType : device.BusType;
                    device.IsRemovable     = descriptor.RemovableMedia;
                }

                if (device.BusType == StorageBusType.Unknown
                 && ShouldExecuteStandardPropertyOperation(device, StorageProbeOperation.StorageAdapterDescriptor)
                 && ioControl.TryGetStorageAdapterDescriptor(handle, out var adapterDescriptor))
                {
                    RecordStandardPropertyOperationSuccess(device, StorageProbeOperation.StorageAdapterDescriptor);

                    device.BusType = adapterDescriptor.BusType;
                }

                if (device.BusType != StorageBusType.Spaces
                 && ShouldExecuteStandardPropertyOperation(device, StorageProbeOperation.ScsiAddress)
                 && ioControl.TryGetScsiAddress(handle, out var scsiAddress))
                {
                    RecordStandardPropertyOperationSuccess(device, StorageProbeOperation.ScsiAddress);

                    device.Scsi.PortNumber = scsiAddress.PortNumber;
                    device.Scsi.PathID     = scsiAddress.PathID;
                    device.Scsi.TargetID   = scsiAddress.TargetID;
                    device.Scsi.Lun        = scsiAddress.Lun;
                }

                if (device.BusType != StorageBusType.Spaces
                 && refreshSmartData
                 && ShouldExecuteStandardPropertyOperation(device, StorageProbeOperation.SmartVersion)
                 && ioControl.TryGetSmartVersion(handle, out var smartVersionInfo))
                {
                    RecordStandardPropertyOperationSuccess(device, StorageProbeOperation.SmartVersion);

                    device.SupportsSmart   = true;
                    device.SmartVersionRaw = smartVersionInfo.Capabilities;
                }

                if (ShouldExecuteStandardPropertyOperation(device, StorageProbeOperation.StorageDeviceNumber)
                 && ioControl.TryGetStorageDeviceNumber(handle, out var deviceNumberInfo))
                {
                    RecordStandardPropertyOperationSuccess(device, StorageProbeOperation.StorageDeviceNumber);

                    device.StorageDeviceNumber = deviceNumberInfo.DeviceNumber;
                }

                if (ShouldExecuteStandardPropertyOperation(device, StorageProbeOperation.DriveGeometryEx)
                 && ioControl.TryGetDriveGeometryEx(handle, out var geometryInfo))
                {
                    RecordStandardPropertyOperationSuccess(device, StorageProbeOperation.DriveGeometryEx);

                    device.DiskSizeBytes = geometryInfo.DiskSize;
                }

                if (device.BusType != StorageBusType.Spaces
                 && refreshSmartData
                 && ShouldExecuteStandardPropertyOperation(device, StorageProbeOperation.PredictFailure)
                 && ioControl.TryGetPredictFailure(handle, out var predictFailureInfo))
                {
                    RecordStandardPropertyOperationSuccess(device, StorageProbeOperation.PredictFailure);

                    device.PredictsFailure          = predictFailureInfo.PredictsFailure;
                    device.PredictFailureVendorData = predictFailureInfo.VendorSpecificData ?? Array.Empty<byte>();
                }

                if (device.BusType != StorageBusType.Spaces
                 && ShouldExecuteStandardPropertyOperation(device, StorageProbeOperation.SffDiskDeviceProtocol)
                 && ioControl.TryGetSffDiskDeviceProtocol(handle, out var protocolType))
                {
                    RecordStandardPropertyOperationSuccess(device, StorageProbeOperation.SffDiskDeviceProtocol);

                    device.SdProtocolType = protocolType;

                    if (protocolType == StorageProtocolType.MultiMediaCard)
                    {
                        device.SdProtocolName = StorageTextConstants.Mmc;

                        if (device.TransportKind == StorageTransportKind.Sd)
                        {
                            device.TransportKind = StorageTransportKind.Mmc;
                        }
                    }
                    else if (protocolType == StorageProtocolType.SecureDigital)
                    {
                        device.SdProtocolName = StorageTextConstants.Sd;
                    }
                }
            }
        }

        /// <summary>
        /// Processes should skip standard property probing for the storage detection engine component.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        internal static bool ShouldSkipStandardPropertyProbing(StorageDevice device)
        {
            var plan = device?.ProbePlan;

            // Reuse only initialized plans with a matching device transport fingerprint.
            if (plan == null || !plan.IsInitialized || !plan.IsStandardPropertyCompatibleWith(device))
            {
                return false;
            }

            if (plan.SuccessfulOperations == null || plan.SuccessfulOperations.Count == 0)
            {
                // An initialized empty plan records that standard property probing produced no useful operation.
                return true;
            }

            foreach (var operation in plan.SuccessfulOperations)
            {
                if (StorageProbePlan.IsStandardPropertyOperation(operation))
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// Processes should execute standard property operation for the storage detection engine component.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="operation">The operation used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        internal static bool ShouldExecuteStandardPropertyOperation(StorageDevice device, StorageProbeOperation operation)
        {
            var plan = device?.ProbePlan;

            if (plan == null || !plan.IsInitialized)
            {
                return true;
            }

            if (!plan.IsStandardPropertyCompatibleWith(device))
            {
                // Hardware or transport changed since the plan was learned; probe normally and build new evidence.
                return true;
            }

            return plan.Contains(operation);
        }

        /// <summary>
        /// Processes record standard property operation success for the storage detection engine component.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="operation">The operation used by the operation.</param>
        internal static void RecordStandardPropertyOperationSuccess(StorageDevice device, StorageProbeOperation operation)
        {
            if (device == null)
            {
                return;
            }

            if (device.ProbePlan == null)
            {
                device.ProbePlan = new StorageProbePlan();
            }

            if (!device.ProbePlan.IsInitialized)
            {
                // Once finalized, the plan describes a previous complete discovery pass and must stay immutable
                // until the caller explicitly replaces it.
                device.ProbePlan.RecordSuccess(operation);
            }
        }

        /// <summary>
        /// Applies device filters.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        internal static void ApplyDeviceFilters(StorageDevice device)
        {
            if (device.BusType == StorageBusType.Spaces)
            {
                return;
            }

            var display = device.DisplayName ?? string.Empty;

            // Filtering is intentionally narrow and name-based only for devices with known harmful or misleading
            // behavior. Unknown devices continue through conservative probe fallbacks.
            if (display.StartsWith(StorageDetectionFilter.Drobo5D, StringComparison.OrdinalIgnoreCase))
            {
                device.IsFiltered   = true;
                device.FilterReason = "Known SMART-incompatible USB bridge.";

                return;
            }

            if (display.StartsWith(StorageDetectionFilter.VirtualDisk, StringComparison.OrdinalIgnoreCase))
            {
                device.IsFiltered        = true;
                device.FilterReason      = "Virtual disk filtered.";
                device.Controller.Family = StorageControllerFamily.VirtualDisk;
                device.TransportKind     = StorageTransportKind.Virtual;
            }
        }

        #endregion

        #region Private

        /// <summary>
        /// Creates base device.
        /// </summary>
        /// <param name="node">The node used by the operation.</param>
        /// <returns>A new base device instance.</returns>
        private static StorageDevice CreateBaseDevice(PnpDiskNode node)
        {
            var device = new StorageDevice();

            // PnP strings are optional and vendor-dependent. Populate deterministic fallbacks here so all later
            // classification and reporting code can work with non-null values.
            device.DevicePath            = node.DevicePath       ?? string.Empty;
            device.AlternateDevicePath   = node.DevicePath       ?? string.Empty;
            device.DeviceInstanceID      = node.DeviceInstanceID ?? string.Empty;
            device.ParentInstanceID      = node.ParentInstanceID ?? string.Empty;
            device.DisplayName           = StringUtilities.FirstNonEmpty(node.FriendlyName, node.DeviceDescription, node.DevicePath, StorageTextConstants.UnknownDisk);
            device.DeviceDescription     = node.DeviceDescription ?? string.Empty;
            device.DeviceTypeLabel       = StringUtilities.FirstNonEmpty(node.DeviceDescription, StorageTextConstants.DiskDrive      );
            device.Controller.Name       = StringUtilities.FirstNonEmpty(node.ParentDisplayName, StorageTextConstants.DriveController);
            device.Controller.HardwareID = StringUtilities.FirstNonEmpty(node.ParentHardwareID, node.HardwareID, string.Empty);
            device.Controller.Identifier = node.ControllerIdentifier ?? string.Empty;
            device.IsUsbConnected        = node.IsUsbConnected;

            // The instance ID is available before the descriptor. Preserve virtual classification
            // if that descriptor read temporarily fails, so hardware probes remain disabled.
            string instanceID   = device.DeviceInstanceID;
            string spacesPrefix = WindowsStorageSpaceVolumeReader.StorageSpaceInstancePrefix;

            if (instanceID.StartsWith(spacesPrefix, StringComparison.OrdinalIgnoreCase)
             && Guid.TryParse(instanceID.Substring(spacesPrefix.Length), out _))
            {
                device.BusType       = StorageBusType.Spaces;
                device.TransportKind = StorageTransportKind.Virtual;
            }

            VendorIDParser.TryParse(device.Controller.HardwareID, out var vendorID, out var deviceID, out var revision, out var isUsbStyle);

            // Keep the USB-vs-PCI encoding alongside the numeric IDs; both namespaces reuse four-digit values.
            device.Controller.VendorID             = vendorID;
            device.Controller.DeviceID             = deviceID;
            device.Controller.Revision             = revision;
            device.Controller.IsUsbStyleHardwareID = isUsbStyle;

            return device;
        }

        /// <summary>
        /// Maps parent controller properties.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="node">The node used by the operation.</param>
        private static void MapParentControllerProperties(StorageDevice device, PnpDiskNode node)
        {
            // Parent data is more authoritative than disk-interface data for selecting a controller protocol.
            device.Controller.Class                = node.ParentClass   ?? string.Empty;
            device.Controller.Service              = node.ParentService ?? string.Empty;
            device.Controller.Name                 = StringUtilities.FirstNonEmpty(node.ParentDisplayName, device.Controller.Name, StorageTextConstants.DriveController);
            device.Controller.HasIntelRaidAncestor = node.HasIntelRaidAncestor;

            if (string.IsNullOrWhiteSpace(device.Controller.HardwareID))
            {
                // Retain the child fallback for platforms that do not expose a complete parent devnode.
                device.Controller.HardwareID = node.ParentHardwareID ?? string.Empty;
            }

            if (string.IsNullOrWhiteSpace(device.Controller.Identifier))
            {
                device.Controller.Identifier = node.ControllerIdentifier ?? string.Empty;
            }
        }

        /// <summary>
        /// Processes classify controller for the storage detection engine component.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        private static void ClassifyController(StorageDevice device)
        {
            // Match specific controller signatures first. Windows can classify NVMe, RAID, or USB devices as SCSIAdapter.
            var service         = device.Controller.Service ?? string.Empty;
            var controllerClass = device.Controller.Class   ?? string.Empty;

            if (ControllerServiceProbeRules.IsMegaRaidController(device))
            {
                device.TransportKind     = StorageTransportKind.Raid;
                device.Controller.Family = StorageControllerFamily.MegaRaid;
                device.Controller.Kind   = ControllerKindNames.MegaRaid;

                if (string.IsNullOrWhiteSpace(device.Controller.Class))
                {
                    device.Controller.Class = ControllerClassNames.ScsiAdapter;
                }

                return;
            }

            if (ControllerServiceProbeRules.IsHighPointRocketRaidController(device))
            {
                device.TransportKind     = StorageTransportKind.Raid;
                device.Controller.Family = StorageControllerFamily.RocketRaid;
                device.Controller.Kind   = ControllerKindNames.RocketRaid;

                if (string.IsNullOrWhiteSpace(device.Controller.Class))
                {
                    device.Controller.Class = ControllerClassNames.ScsiAdapter;
                }

                return;
            }

            if (service.Any(ControllerServiceGroups.NvmeControllerServices, StringComparer.OrdinalIgnoreCase))
            {
                // StorNVMe presents through SCSIAdapter in PnP, but the media accepts direct NVMe protocol queries.
                device.TransportKind     = StorageTransportKind.Nvme;
                device.Controller.Family = StorageControllerFamily.StorNvme;
                device.Controller.Kind   = ControllerKindNames.NvmePci;

                if (string.IsNullOrWhiteSpace(device.Controller.Class))
                {
                    device.Controller.Class = ControllerClassNames.ScsiAdapter;
                }

                return;
            }

            if (service.Any(ControllerServiceGroups.IntelRstControllerServices, StringComparer.OrdinalIgnoreCase))
            {
                // RST can front SATA and NVMe simultaneously; defer the member protocol decision to RAID probing.
                device.TransportKind     = StorageTransportKind.Raid;
                device.Controller.Family = StorageControllerFamily.IntelRst;
                device.Controller.Kind   = ControllerKindNames.Raid;

                return;
            }

            if (service.Equals(ControllerServiceNames.IaVroc, StringComparison.OrdinalIgnoreCase))
            {
                device.TransportKind     = StorageTransportKind.Raid;
                device.Controller.Family = StorageControllerFamily.IntelVroc;
                device.Controller.Kind   = ControllerKindNames.Raid;

                return;
            }

            if (service.Any(ControllerServiceGroups.UsbMassStorageServices, StringComparer.OrdinalIgnoreCase))
            {
                device.TransportKind = StorageTransportKind.Usb;

                if (service.Equals(ControllerServiceNames.UaspStor, StringComparison.OrdinalIgnoreCase))
                {
                    device.Controller.Family = StorageControllerFamily.UaspStor;
                }
                else if (service.Equals(ControllerServiceNames.AsusStpt, StringComparison.OrdinalIgnoreCase))
                {
                    device.Controller.Family = StorageControllerFamily.AsusBridge;
                }
                else
                {
                    device.Controller.Family = StorageControllerFamily.UsbStor;
                }

                if (string.IsNullOrWhiteSpace(device.Controller.Class))
                {
                    device.Controller.Class = ControllerClassNames.Usb;
                }

                return;
            }

            if (service.Any(ControllerServiceGroups.SdControllerServices, StringComparer.OrdinalIgnoreCase))
            {
                device.TransportKind     = StorageTransportKind.Sd;
                device.Controller.Family = StorageControllerFamily.RealtekSd;

                return;
            }

            if (service.StartsWithAny(StringComparison.OrdinalIgnoreCase, ControllerServiceGroups.SasServicePrefixes)
             || service.Equals(ControllerServiceNames.MegaSas, StringComparison.OrdinalIgnoreCase))
            {
                device.TransportKind = StorageTransportKind.Raid;

                device.Controller.Family = service.Equals(ControllerServiceNames.MegaSas, StringComparison.OrdinalIgnoreCase)
                    ? StorageControllerFamily.MegaRaid
                    : StorageControllerFamily.LsiSas;

                device.Controller.Kind = ControllerKindNames.Raid;

                return;
            }

            if (service.Any(ControllerServiceGroups.AhciControllerServices, StringComparer.OrdinalIgnoreCase))
            {
                device.TransportKind     = StorageTransportKind.Ahci;
                device.Controller.Family = StorageControllerFamily.Ahci;

                return;
            }

            if (service.Any(ControllerServiceGroups.AmdSataControllerServices, StringComparer.OrdinalIgnoreCase))
            {
                device.TransportKind     = StorageTransportKind.Ahci;
                device.Controller.Family = StorageControllerFamily.AmdSata;

                return;
            }

            if (controllerClass.Equals(ControllerClassNames.Usb, StringComparison.OrdinalIgnoreCase))
            {
                device.TransportKind     = StorageTransportKind.Usb;
                device.Controller.Family = StorageControllerFamily.Generic;

                return;
            }

            if (controllerClass.Equals(ControllerClassNames.Sas, StringComparison.OrdinalIgnoreCase))
            {
                device.TransportKind     = StorageTransportKind.Sas;
                device.Controller.Family = StorageControllerFamily.LsiSas;

                return;
            }

            if (controllerClass.Equals(ControllerClassNames.Raid, StringComparison.OrdinalIgnoreCase))
            {
                device.TransportKind     = StorageTransportKind.Raid;
                device.Controller.Family = StorageControllerFamily.Generic;
                device.Controller.Kind   = ControllerKindNames.Raid;

                return;
            }

            if (controllerClass.Equals(ControllerClassNames.ScsiAdapter, StringComparison.OrdinalIgnoreCase))
            {
                device.TransportKind     = StorageTransportKind.Scsi;
                device.Controller.Family = StorageControllerFamily.Generic;
            }
        }

        /// <summary>
        /// Applies controller ID names.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        private static void ApplyControllerIDNames(StorageDevice device)
        {
            // Name lookup enriches reports but must never replace a more specific name supplied by PnP or a probe.
            if (device == null || device.Controller == null || !device.Controller.VendorID.HasValue)
            {
                return;
            }

            if (device.Controller.IsUsbStyleHardwareID)
            {
                // USB hardware IDs use a separate vendor/product database even though the numeric layout resembles
                // PCI VEN/DEV identifiers.
                if (USBIDReader.TryGetVendorAndDeviceName(
                    device.Controller.VendorID.Value,
                    device.Controller.DeviceID.GetValueOrDefault(),
                    out var vendorName,
                    out var deviceName))
                {
                    if (string.IsNullOrWhiteSpace(device.Controller.VendorName) && !string.IsNullOrWhiteSpace(vendorName))
                    {
                        device.Controller.VendorName = vendorName;
                    }

                    if (string.IsNullOrWhiteSpace(device.Controller.DeviceName) && !string.IsNullOrWhiteSpace(deviceName))
                    {
                        device.Controller.DeviceName = deviceName;
                    }
                }

                return;
            }

            if (PCIIDReader.TryGetVendorAndDeviceName(
                device.Controller.VendorID.Value,
                device.Controller.DeviceID.GetValueOrDefault(),
                out var pciVendorName,
                out var pciDeviceName))
            {
                if (string.IsNullOrWhiteSpace(device.Controller.VendorName) && !string.IsNullOrWhiteSpace(pciVendorName))
                {
                    device.Controller.VendorName = pciVendorName;
                }

                if (string.IsNullOrWhiteSpace(device.Controller.DeviceName) && !string.IsNullOrWhiteSpace(pciDeviceName))
                {
                    device.Controller.DeviceName = pciDeviceName;
                }
            }
        }

        #endregion
    }
}
