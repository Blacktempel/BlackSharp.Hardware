// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Storage.Constants;
using BlackSharp.Hardware.Storage.Devices;
using BlackSharp.Hardware.Storage.Probes;
using BlackSharp.Hardware.Storage.Smart;
using BlackSharp.Hardware.Storage.Utilities;

namespace BlackSharp.Hardware.Storage.Core
{
    /// <summary>
    /// Provides the storage probe dispatcher implementation used by the hardware monitoring system.
    /// </summary>
    public static class StorageProbeDispatcher
    {
        #region Public

        /// <summary>
        /// Processes probe for the storage probe dispatcher component.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="ioControl">The I/O control used by the operation.</param>
        public static void Probe(StorageDevice device, IStorageIoControl ioControl)
        {
            Probe(device, ioControl, true);
        }

        #endregion

        #region Internal

        /// <summary>
        /// Processes probe for the storage probe dispatcher component.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="ioControl">The I/O control used by the operation.</param>
        /// <param name="refreshSmartData">The refresh SMART data used by the operation.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="device"/> is <see langword="null"/>.
        /// </exception>
        internal static void Probe(StorageDevice device, IStorageIoControl ioControl, bool refreshSmartData)
        {
            if (device == null)
            {
                throw new ArgumentNullException(nameof(device));
            }

            if (StorageDeviceFilter.IsExcluded(device) || StorageProbeIoScope.ShouldStop(ioControl))
            {
                return;
            }

            if (device.BusType == StorageBusType.Spaces)
            {
                // A virtual disk has no individual SMART or transport-protocol state.
                // Its descriptor, disk number, geometry and partitions are read separately.
                ProbeTraceRecorder.Add(device, "Storage Spaces virtual disk: hardware probes skipped.");
                return;
            }

            ProbeTraceRecorder.Add(device, $"Probe start: strategy={device.ProbeStrategy}, service={device.Controller.Service}, class={device.Controller.Class}");

            if (!refreshSmartData)
            {
                // Identity and capacity were already collected by standard-property discovery. Callers can suppress
                // volatile commands while still receiving the same final normalization and display fields.
                ProbeTraceRecorder.Add(device, "Probe refresh: SMART data refresh skipped by caller.");

                ProbeGlueLogic.FinalizeDevice(device);

                return;
            }

            using var ioScope = StorageProbeIoScope.Begin(device, ioControl);

            bool createdNewProbePlan = false;

            // A learned plan replays only operations that previously succeeded. Storage miniport failures can take
            // seconds, so repeating every fallback on each monitoring interval is both slow and disruptive.
            if (!TryProbeWithCachedPlan(device, ioControl))
            {
                var previousPlan = device.ProbePlan;

                var deferredOperation = previousPlan?.IsCompatibleWith(device) == true
                    ? previousPlan.DeferredRefreshOperation
                    : null;

                if (previousPlan?.IsInitialized == true)
                {
                    // Cached refreshes may have partially changed live data. Clear strategy-owned fields before a
                    // full probe so results from incompatible paths are not combined.
                    ResetStrategyProbeDataForFullProbe(device);
                }

                device.ProbePlan                          = StorageProbePlan.CreateForFullProbe(device, previousPlan);
                device.ProbePlan.DeferredRefreshOperation = deferredOperation;
                createdNewProbePlan = true;

                // The coarse strategy is selected from PnP/controller evidence. Each strategy still owns an ordered
                // fallback chain because bridges and RAID drivers frequently expose more than one protocol.
                switch (device.ProbeStrategy)
                {
                    case ProbeStrategy.PciNvmeProbe:
                    {
                        ProbeNvmeLikeDevice(device, ioControl);
                    } break;
                    case ProbeStrategy.UsbProbe:
                    {
                        ProbeUsbLikeDevice(device, ioControl);
                    } break;
                    case ProbeStrategy.SdMmcProbe:
                    {
                        ProbeSdMmcLikeDevice(device, ioControl);
                    } break;
                    case ProbeStrategy.RaidProbe:
                    {
                        ProbeRaidLikeDevice(device, ioControl);
                    } break;
                    default:
                    {
                        ProbeGenericDevice(device, ioControl);
                    } break;
                }
            }

            // Normalize data assembled by different protocols only after the selected chain has finished.
            ProbeGlueLogic.FinalizeDevice(device);

            // Validation probes could block USB mass storage devices.
            // Skip them when the transport is known to be USB.
            if (!StorageProbeIoScope.ShouldStop(ioControl) && !UsbStorageDeviceIdentifier.IsUsbDevice(device))
            {
                StorageUsageValidationProbe.Refresh(device, ioControl);
            }

            if (device.ProbeStrategy == ProbeStrategy.PciNvmeProbe)
            {
                device.AuthenticityValidation = StorageNvmeAuthenticityProbe.Evaluate(device);
            }

            if (createdNewProbePlan && device.ProbePlan != null)
            {
                var deferredOperation = device.ProbePlan.DeferredRefreshOperation;
                device.ProbePlan.DeferredRefreshOperation = null;

                // Retry a deferred route later, if this pass did not discover a refreshable operation.
                if (StorageProbeIoScope.ShouldStop(ioControl)
                 || (deferredOperation.HasValue && !device.ProbePlan.SuccessfulOperations.Any(IsCachedRefreshOperation)))
                {
                    return;
                }

                // Capture the post-normalization transport fingerprint. Future refreshes may reuse this plan only
                // while the device/controller state remains compatible.
                device.ProbePlan.CaptureDeviceState(device);

                device.ProbePlan.IsInitialized = true;

                int successfulOperationCount = device.ProbePlan.SuccessfulOperations != null ? device.ProbePlan.SuccessfulOperations.Count : 0;

                ProbeTraceRecorder.Add(device, $"Probe cache: initialized with {successfulOperationCount} successful operation(s).");
            }
        }

        /// <summary>
        /// Determines whether cached refresh operation.
        /// </summary>
        /// <param name="operation">The operation used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        internal static bool IsCachedRefreshOperation(StorageProbeOperation operation)
        {
            if (StorageProbePlan.IsStandardPropertyOperation(operation))
            {
                return false;
            }

            // Identity, topology and capacity are stable for a device session. Exclude them from periodic refreshes
            // even when they were useful during initial discovery.
            switch (operation)
            {
                case StorageProbeOperation.StandardAtaIdentify:
                case StorageProbeOperation.ScsiSatIdentify:
                case StorageProbeOperation.ScsiInquiry:
                case StorageProbeOperation.ScsiCapacity:
                case StorageProbeOperation.UsbBridge:
                case StorageProbeOperation.UsbMassStorage:
                case StorageProbeOperation.CsmiDriverInfo:
                case StorageProbeOperation.CsmiTopology:
                    return false;
                default:
                    return true;
            }
        }

        /// <summary>
        /// Processes should try direct sat raid fallback for the storage probe dispatcher component.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        internal static bool ShouldTryDirectSatRaidFallback(StorageDevice device)
        {
            if (device == null)
            {
                return false;
            }

            bool scsiLikeTransport = device.BusType == StorageBusType.Scsi
                                  || device.BusType == StorageBusType.Sas
                                  || device.BusType == StorageBusType.RAID
                                  || device.TransportKind == StorageTransportKind.Scsi
                                  || device.TransportKind == StorageTransportKind.Sas
                                  || device.TransportKind == StorageTransportKind.Raid;

            if (!scsiLikeTransport)
            {
                return false;
            }

            // SAT passthrough is useful only when identity strings indicate an ATA member behind the SCSI surface.
            // Blind SAT commands against native SAS media create unnecessary timeouts.
            return IsAtaPresentedThroughScsi(device);
        }

        /// <summary>
        /// Determines whether sufficient generic data.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        internal static bool HasSufficientGenericData(StorageDevice device)
        {
            // Any strong identity, health or capacity result is enough to stop broad generic fallbacks. Continuing
            // after this point risks overwriting better data with a weaker protocol translation.
            if (HasUsefulIdentity(device))
            {
                return true;
            }

            if (device.SupportsSmart)
            {
                return true;
            }

            if (device.DiskSizeBytes.GetValueOrDefault() > 0 || device.Scsi.LastLogicalBlockAddress > 0)
            {
                return true;
            }

            return false;
        }

        /// <summary>
        /// Determines whether sufficient USB data.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        internal static bool HasSufficientUsbData(StorageDevice device)
        {
            if (HasSufficientGenericData(device))
            {
                return true;
            }

            if (!string.IsNullOrWhiteSpace(device.Scsi.DeviceIdentifier))
            {
                return true;
            }

            if (!string.IsNullOrWhiteSpace(device.Usb.BridgeFamily))
            {
                // A classified bridge is itself useful diagnostic data even if media commands are blocked.
                return true;
            }

            return false;
        }

        /// <summary>
        /// Determines whether sufficient raid data.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        internal static bool HasSufficientRaidData(StorageDevice device)
        {
            // RAID miniports expose different subsets of identity, health, and capacity data. Any one useful category is
            // enough to avoid repeating lower-value fallback commands on the same controller path.
            if (HasUsefulIdentity(device))
            {
                return true;
            }

            if (device.SupportsSmart)
            {
                return true;
            }

            if (device.Scsi.LastLogicalBlockAddress > 0 || device.DiskSizeBytes.GetValueOrDefault() > 0)
            {
                return true;
            }

            return false;
        }

        /// <summary>
        /// Processes should prefer csmi ATA raid path for the storage probe dispatcher component.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        internal static bool ShouldPreferCsmiAtaRaidPath(StorageDevice device)
        {
            if (device == null)
            {
                return false;
            }

            bool isIntelController = device.Controller.Family == StorageControllerFamily.IntelRst
                                  || device.Controller.Family == StorageControllerFamily.IntelVroc;

            if (!isIntelController)
            {
                return false;
            }

            bool hasConcreteCsmiMemberIdentity = device.Csmi.PortIdentifier.HasValue
                                              && device.Csmi.AttachedPhyIdentifier.HasValue;

            // Never issue member-targeted ATA commands from controller-level CSMI metadata alone. Both port and PHY are
            // required to prove that the path identifies one physical disk.
            if (!hasConcreteCsmiMemberIdentity)
            {
                return false;
            }

            bool isAtaTarget = (device.Csmi.TargetProtocol.GetValueOrDefault() & CsmiProbe.CsmiProtocolSata) != 0
                            || (device.Csmi.TargetProtocol.GetValueOrDefault() & CsmiProbe.CsmiProtocolStp) != 0
                            || device.BusType == StorageBusType.Sata
                            || device.BusType == StorageBusType.Ata
                            || device.TransportKind == StorageTransportKind.Ata;

            return isAtaTarget;
        }

        /// <summary>
        /// Determines whether ATA presented through SCSI.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        internal static bool IsAtaPresentedThroughScsi(StorageDevice device)
        {
            if (device == null)
            {
                return false;
            }

            if (string.Equals(device.VendorName, "ATA", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            return StartsWithAtaMarker(device.DisplayName)
                || StartsWithAtaMarker(device.DeviceTypeLabel)
                || ContainsAtaVendorMarker(device.DevicePath)
                || ContainsAtaVendorMarker(device.AlternateDevicePath)
                || ContainsAtaVendorMarker(device.DeviceInstanceID);
        }

        /// <summary>
        /// Starts s with ATA marker.
        /// </summary>
        /// <param name="value">The value to use for starts with ATA marker.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        internal static bool StartsWithAtaMarker(string value)
        {
            return !string.IsNullOrWhiteSpace(value)
                && value.TrimStart().StartsWith("ATA ", StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Determines whether ATA vendor marker.
        /// </summary>
        /// <param name="value">The value to use for contains ATA vendor marker.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        internal static bool ContainsAtaVendorMarker(string value)
        {
            return !string.IsNullOrWhiteSpace(value)
                && (value.IndexOf("VEN_ATA", StringComparison.OrdinalIgnoreCase) >= 0
                 || value.IndexOf("VEN&ATA", StringComparison.OrdinalIgnoreCase) >= 0);
        }

        /// <summary>
        /// Determines whether useful identity.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        internal static bool HasUsefulIdentity(StorageDevice device)
        {
            return !string.IsNullOrWhiteSpace(device.ProductName)
                || !string.IsNullOrWhiteSpace(device.SerialNumber)
                || !string.IsNullOrWhiteSpace(device.VendorName)
                || (device.Nvme.IdentifyControllerData != null && device.Nvme.IdentifyControllerData.Length > 0)
                || device.SmartAttributes.Count > 0;
        }

        #endregion

        #region Private

        /// <summary>
        /// Executes cached refresh operation.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="ioControl">The I/O control used by the operation.</param>
        /// <param name="operation">The operation used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool ExecuteCachedRefreshOperation(
            StorageDevice device,
            IStorageIoControl ioControl,
            StorageProbeOperation operation)
        {
            // SMART/NVMe operations have refresh-specific entry points that avoid repeating stable identify data.
            // Remaining operations are safe to replay through their normal probe implementation.
            switch (operation)
            {
                case StorageProbeOperation.AtaSmart:
                    return SmartProbe.TryRefreshSmartData(device, ioControl);
                case StorageProbeOperation.ScsiSatSmart:
                    return ScsiSatProbe.TryRefreshSmartData(device, ioControl);
                case StorageProbeOperation.UsbVendorScsiSmart:
                    return UsbVendorScsiSmartProbe.TryRefreshSmartData(device, ioControl);
                case StorageProbeOperation.StandardNvme:
                    return NvmeProbe.TryRefreshStandardNvmeSmartLog(device, ioControl);
                case StorageProbeOperation.IntelNvme:
                    return IntelNvmeProbe.TryRefreshIntelNvmeSmartLog(device, ioControl);
                case StorageProbeOperation.VrocNvmePassThrough:
                    return VrocNvmePassThroughProbe.TryRefreshSmartLog(device, ioControl);
                default:
                    return ExecuteProbeOperation(device, ioControl, operation);
            }
        }

        /// <summary>
        /// Executes probe operation.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="ioControl">The I/O control used by the operation.</param>
        /// <param name="operation">The operation used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool ExecuteProbeOperation(
            StorageDevice device,
            IStorageIoControl ioControl,
            StorageProbeOperation operation)
        {
            // Centralize operation-to-probe mapping so cached replay uses exactly the implementation that recorded
            // the original success.
            switch (operation)
            {
                case StorageProbeOperation.StandardAtaIdentify:
                    return StandardAtaProbe.TryPopulateIdentifyData(device, ioControl);
                case StorageProbeOperation.AtaSmart:
                    return SmartProbe.TryPopulateSmartData(device, ioControl);
                case StorageProbeOperation.ScsiSatIdentify:
                    return ScsiSatProbe.TryPopulateIdentifyData(device, ioControl);
                case StorageProbeOperation.ScsiSatSmart:
                    return ScsiSatProbe.TryPopulateSmartData(device, ioControl);
                case StorageProbeOperation.ScsiInquiry:
                    return ScsiInquiryProbe.TryPopulateData(device, ioControl);
                case StorageProbeOperation.ScsiCapacity:
                    return ScsiCapacityProbe.TryPopulateData(device, ioControl);
                case StorageProbeOperation.VrocNvmePassThrough:
                    return VrocNvmePassThroughProbe.TryPopulateData(device, ioControl);
                case StorageProbeOperation.IntelRaidMiniport:
                    return IntelRaidMiniportProbe.TryPopulateData(device, ioControl);
                case StorageProbeOperation.IntelRaidMiniportSignatureSweep:
                    return IntelRaidMiniportProbe.TryPopulateDataWithSignatureSweep(device, ioControl);
                case StorageProbeOperation.StandardNvme:
                    return NvmeProbe.TryPopulateStandardNvmeData(device, ioControl);
                case StorageProbeOperation.IntelNvme:
                    return IntelNvmeProbe.TryPopulateIntelNvmeData(device, ioControl);
                case StorageProbeOperation.SamsungNvmeScsi:
                    return SamsungNvmeScsiProbe.TryPopulateData(device, ioControl);
                case StorageProbeOperation.UsbBridge:
                    return UsbBridgeProbe.TryPopulateData(device, ioControl);
                case StorageProbeOperation.UsbMassStorage:
                    return UsbMassStorageProbe.TryPopulateData(device, ioControl);
                case StorageProbeOperation.UsbVendorScsiSmart:
                    return UsbVendorScsiSmartProbe.TryPopulateData(device, ioControl);
                case StorageProbeOperation.MegaRaidMiniport:
                    return MegaRaidMiniportProbe.TryPopulate(device, ioControl);
                case StorageProbeOperation.HighPointMiniport:
                    return HighPointMiniportProbe.TryPopulate(device, ioControl);
                case StorageProbeOperation.CsmiDriverInfo:
                    return CsmiProbe.TryPopulateDriverInfo(device, ioControl);
                case StorageProbeOperation.CsmiTopology:
                    return CsmiProbe.TryPopulateTopologyData(device, ioControl);
                case StorageProbeOperation.CsmiAta:
                    return CsmiProbe.TryPopulateAtaData(device, ioControl);
                case StorageProbeOperation.CsmiPortComposite:
                    return CsmiPortCompositeProbe.TryPopulateData(device, ioControl);
                case StorageProbeOperation.RaidMasterPortComposite:
                    return RaidMasterPortCompositeProbe.TryPopulateData(device, ioControl);
                case StorageProbeOperation.RaidPortComposite:
                    return RaidPortCompositeProbe.TryPopulateData(device, ioControl);
                case StorageProbeOperation.ScsiMiniportPort:
                    return ScsiMiniportPortProbe.TryPopulateData(device, ioControl);
                case StorageProbeOperation.RaidScsiPort:
                    return RaidScsiPortProbe.TryPopulateData(device, ioControl);
                case StorageProbeOperation.RaidSatPort:
                    return RaidSatPortProbe.TryPopulateData(device, ioControl);
                case StorageProbeOperation.RaidControllerPort:
                    return RaidControllerPortProbe.TryPopulateData(device, ioControl);
                default:
                    return false;
            }
        }

        /// <summary>
        /// Attempts to probe with cached plan.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="ioControl">The I/O control used by the operation.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryProbeWithCachedPlan(StorageDevice device, IStorageIoControl ioControl)
        {
            var plan = device.ProbePlan;

            if (plan == null || !plan.IsInitialized)
            {
                return false;
            }

            var maxFailureCount = Math.Max(1, Storage.MaxConsecutiveRefreshFailureCount);
            if (plan.ConsecutiveRefreshFailureCount >= maxFailureCount)
            {
                ProbeTraceRecorder.Add(device, "Probe cache: replacing the plan after repeated interrupted refreshes.");

                return false;
            }

            // Device paths can be recycled after hotplug. Require the captured transport/controller fingerprint to
            // match before sending cached low-level commands to the current handle.
            if (!plan.IsCompatibleWith(device))
            {
                ProbeTraceRecorder.Add(device, "Probe cache: cached probe plan is no longer compatible with the current device/controller state; running a full probe.");

                return false;
            }

            ApplyCachedProbePreamble(device);

            var cachedRefreshOperations = new List<StorageProbeOperation>();

            if (plan.SuccessfulOperations != null)
            {
                // Standard property IOCTLs are managed by StorageDetectionEngine and must not be duplicated here.
                foreach (var operation in plan.SuccessfulOperations)
                {
                    if (IsCachedRefreshOperation(operation))
                    {
                        cachedRefreshOperations.Add(operation);
                    }
                }
            }

            if (cachedRefreshOperations.Count == 0)
            {
                // SMART data without a recorded refresh operation indicates an older or incomplete plan. Repair it
                // with a full probe instead of silently freezing the previous health values.
                if (device.SupportsSmart || (device.SmartAttributes != null && device.SmartAttributes.Count > 0))
                {
                    ProbeTraceRecorder.Add(device, "Probe cache: previous full probe reported SMART data but no refreshable SMART operation was cached; running a full probe to repair the cache.");

                    return false;
                }

                plan.ResetRefreshFailures();

                ProbeTraceRecorder.Add(device, "Probe cache: previous full probe did not find any refreshable strategy-specific operation; skipping strategy-specific probe calls.");

                return true;
            }

            ProbeTraceRecorder.Add(device, $"Probe cache: executing {cachedRefreshOperations.Count} previously successful refresh operation(s) only.");

            bool anyOperationSucceeded = false;

            // Execute only previously successful volatile operations. One success is sufficient to retain the plan;
            // optional secondary paths may disappear temporarily on multi-protocol bridges.
            foreach (var operation in cachedRefreshOperations)
            {
                var previousSmartLog = device.Nvme.SmartLogData;

                var operationOk = ExecuteCachedRefreshOperation(device, ioControl, operation);

                if (StorageProbeIoScope.ShouldStop(ioControl))
                {
                    // Retire this path after repeated failures.
                    ++plan.ConsecutiveRefreshFailureCount;

                    if (plan.ConsecutiveRefreshFailureCount >= maxFailureCount)
                    {
                        plan.DeferredRefreshOperation = operation;
                    }

                    return true;
                }

                if (operationOk && HasRequiredProbeData(device, operation, previousSmartLog))
                {
                    anyOperationSucceeded = true;

                    ApplyCachedOperationSideEffects(device, operation);

                    ProbeTraceRecorder.Add(device, $"Probe cache: {operation} succeeded.");
                }
                else
                {
                    ProbeTraceRecorder.Add(device, $"Probe cache: {operation} failed during refresh.");
                }
            }

            if (anyOperationSucceeded)
            {
                // A successful refresh breaks the consecutive-failure streak and keeps the inexpensive plan active.
                plan.ResetRefreshFailures();

                if (device.ProbeStrategy == ProbeStrategy.UsbProbe)
                {
                    UsbBridgeClassifier.ApplyInquiryHeuristics(device);
                }

                return true;
            }

            ++plan.ConsecutiveRefreshFailureCount;

            if (plan.ConsecutiveRefreshFailureCount >= maxFailureCount)
            {
                // Require repeated total failure before discarding a plan. USB sleep, controller resets and device
                // wake-up races routinely cause a single missed monitoring interval.
                ProbeTraceRecorder.Add(device, $"Probe cache: all cached refresh operations failed {maxFailureCount} times in a row; running a full probe.");

                plan.ResetRefreshFailures();

                return false;
            }

            ProbeTraceRecorder.Add(device, $"Probe cache: all cached refresh operations failed; keeping cached plan until failure threshold is reached ({plan.ConsecutiveRefreshFailureCount}/{maxFailureCount}).");

            return true;
        }

        /// <summary>
        /// Resets strategy probe data for full probe.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        private static void ResetStrategyProbeDataForFullProbe(StorageDevice device)
        {
            // Preserve PnP/controller identity but clear fields owned by protocol-specific probes.
            device.SupportsSmart         = false;
            device.SmartAttributes       = new List<SmartAttributeEntry>();
            device.SmartAttributeProfile = SmartAttributeProfile.Unknown;
            device.Nvme                  = new StorageNvmeInfo();
            device.CapacitySource        = string.Empty;
        }

        /// <summary>
        /// Applies cached operation side effects.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="operation">The operation used by the operation.</param>
        private static void ApplyCachedOperationSideEffects(StorageDevice device, StorageProbeOperation operation)
        {
            if ((operation == StorageProbeOperation.CsmiAta || operation == StorageProbeOperation.CsmiDriverInfo)
             && string.IsNullOrWhiteSpace(device.Controller.Kind))
            {
                // Initial CSMI discovery normally sets this label; restore it when a cached refresh starts from a
                // partially reconstructed device object.
                device.Controller.Kind = ControllerKindNames.Csmi;
            }
        }

        /// <summary>
        /// Applies cached probe preamble.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        private static void ApplyCachedProbePreamble(StorageDevice device)
        {
            // Cached refresh operations assume the transport state normally established during full strategy dispatch.
            // Reconstruct only that inexpensive classification before replaying them.
            if (device.ProbeStrategy == ProbeStrategy.PciNvmeProbe && device.BusType == StorageBusType.Unknown)
            {
                device.BusType = StorageBusType.Nvme;

                return;
            }

            if (device.ProbeStrategy == ProbeStrategy.UsbProbe)
            {
                if (device.BusType == StorageBusType.Unknown)
                {
                    device.BusType = StorageBusType.Usb;
                }

                UsbBridgeClassifier.Apply(device);

                if (ControllerServiceProbeRules.ShouldFilterNoSmartSupport(device))
                {
                    ProbeTraceRecorder.Add(device, "USB path: known no-SMART profile matched.");

                    if (string.IsNullOrWhiteSpace(device.FilterReason))
                    {
                        device.FilterReason = "Known no-SMART USB storage profile.";
                    }
                }

                return;
            }

            if (device.ProbeStrategy == ProbeStrategy.SdMmcProbe)
            {
                ApplySdMmcProtocolData(device);
            }
        }

        /// <summary>
        /// Attempts to probe operation.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="ioControl">The I/O control used by the operation.</param>
        /// <param name="operation">The operation used by the operation.</param>
        /// <param name="probe">The probe used by the operation.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryProbeOperation(StorageDevice device, IStorageIoControl ioControl, StorageProbeOperation operation, Func<StorageDevice, IStorageIoControl, bool> probe)
        {
            if (StorageProbeIoScope.ShouldStop(ioControl))
            {
                return false;
            }

            if (device.ProbePlan?.IsDeferred(operation) == true)
            {
                ProbeTraceRecorder.Add(device, $"Probe: skipping {operation} for this pass after repeated I/O failures.");

                return false;
            }

            var previousSmartLog = device.Nvme.SmartLogData;
            var succeeded        = probe(device, ioControl) && HasRequiredProbeData(device, operation, previousSmartLog);

            if (succeeded && device.ProbePlan != null && !device.ProbePlan.IsInitialized)
            {
                device.ProbePlan.RecordSuccess(operation);

                RecordNestedRefreshOperations(device, operation);
            }

            return succeeded;
        }

        /// <summary>
        /// Processes record nested refresh operations for the storage probe dispatcher component.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="operation">The operation used by the operation.</param>
        private static void RecordNestedRefreshOperations(StorageDevice device, StorageProbeOperation operation)
        {
            if (device == null || device.ProbePlan == null || !device.SupportsSmart)
            {
                return;
            }

            if (device.ProbePlan.SatSmartFlavor.HasValue && device.ProbePlan.SatSmartTarget.HasValue)
            {
                // A composite probe may discover its successful inner SMART transport. Record that concrete operation so
                // refreshes can bypass the outer discovery sequence.
                device.ProbePlan.RecordSuccess(StorageProbeOperation.ScsiSatSmart);
            }

            if (device.ProbePlan.AtaSmartReadPath != SmartProbeReadPath.Unknown)
            {
                device.ProbePlan.RecordSuccess(StorageProbeOperation.AtaSmart);
            }

            if (device.TransportKind == StorageTransportKind.Nvme
             || (device.Nvme != null && device.Nvme.SmartLogData != null && device.Nvme.SmartLogData.Length > 0))
            {
                return;
            }

            if ((operation == StorageProbeOperation.UsbBridge || operation == StorageProbeOperation.UsbMassStorage)
             && !device.ProbePlan.Contains(StorageProbeOperation.ScsiSatSmart)
             && !device.ProbePlan.Contains(StorageProbeOperation.AtaSmart))
            {
                // If a USB composite produced SMART data without identifying SAT or ATA, the vendor-SCSI path is the only
                // refreshable inner operation left to cache.
                device.ProbePlan.RecordSuccess(StorageProbeOperation.UsbVendorScsiSmart);
            }
        }

        /// <summary>
        /// Probes generic device.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="ioControl">The I/O control used by the operation.</param>
        private static void ProbeGenericDevice(StorageDevice device, IStorageIoControl ioControl)
        {
            ProbeTraceRecorder.Add(device, "Generic path: ATA identify / SMART -> SAT identify / SMART -> SCSI inquiry / capacity.");

            // Native ATA provides the richest identity and SMART attributes, so try it before translated protocols.
            var ataIdentifyOk = TryProbeOperation(device, ioControl, StorageProbeOperation.StandardAtaIdentify, StandardAtaProbe.TryPopulateIdentifyData);

            if (ataIdentifyOk)
            {
                ProbeTraceRecorder.Add(device, "Generic path: ATA identify succeeded.");
            }

            // Probe SMART even when the identify support bit is missing; several bridge and firmware implementations
            // accept the command despite advertising incomplete capability data.
            var ataSmartOk = TryProbeOperation(device, ioControl, StorageProbeOperation.AtaSmart, SmartProbe.TryPopulateSmartData);

            if (ataSmartOk)
            {
                ProbeTraceRecorder.Add(device, "Generic path: ATA SMART succeeded.");
            }

            // Stop once useful data exists to avoid issuing translated commands to a confirmed native ATA device.
            if (HasSufficientGenericData(device))
            {
                ProbeTraceRecorder.Add(device, "Generic path: ATA phase produced sufficient data.");

                return;
            }

            // SAT wraps ATA commands in SCSI CDBs and is the next-lowest-loss path for USB/SAS translations.
            var satIdentifyOk = TryProbeOperation(device, ioControl, StorageProbeOperation.ScsiSatIdentify, ScsiSatProbe.TryPopulateIdentifyData);

            if (satIdentifyOk)
            {
                ProbeTraceRecorder.Add(device, "Generic path: SAT identify succeeded.");
            }

            // Try health independently of identify because some SAT layers permit one command family but not both.
            var satSmartOk = TryProbeOperation(device, ioControl, StorageProbeOperation.ScsiSatSmart, ScsiSatProbe.TryPopulateSmartData);

            if (satSmartOk)
            {
                ProbeTraceRecorder.Add(device, "Generic path: SAT SMART succeeded.");
            }

            if (HasSufficientGenericData(device))
            {
                ProbeTraceRecorder.Add(device, "Generic path: SAT phase produced sufficient data.");

                return;
            }

            // Fall back to native SCSI metadata. It is less detailed but broadly supported and side-effect free.
            var inquiryOk = TryProbeOperation(device, ioControl, StorageProbeOperation.ScsiInquiry, ScsiInquiryProbe.TryPopulateData);

            if (inquiryOk)
            {
                ProbeTraceRecorder.Add(device, "Generic path: SCSI inquiry fallback succeeded.");
            }

            // Capacity is independent of inquiry and remains useful when a device redacts its identity strings.
            var capacityOk = TryProbeOperation(device, ioControl, StorageProbeOperation.ScsiCapacity, ScsiCapacityProbe.TryPopulateData);

            if (capacityOk)
            {
                ProbeTraceRecorder.Add(device, "Generic path: SCSI capacity fallback succeeded.");
            }

            if (HasSufficientGenericData(device))
            {
                ProbeTraceRecorder.Add(device, "Generic path: SCSI fallback phase produced sufficient data.");
            }
            else
            {
                ProbeTraceRecorder.Add(device, "Generic path: all implemented generic probe attempts finished without sufficient data.");
            }
        }

        /// <summary>
        /// Probes NVMe like device.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="ioControl">The I/O control used by the operation.</param>
        private static void ProbeNvmeLikeDevice(StorageDevice device, IStorageIoControl ioControl)
        {
            if (device.BusType == StorageBusType.Unknown)
            {
                // Strategy selection already established NVMe-like transport; fill only an unknown bus value so a
                // more authoritative descriptor is never overwritten.
                device.BusType = StorageBusType.Nvme;
            }

            ProbeTraceRecorder.Add(device, "NVMe path: VROC pass-through -> standard query -> Intel pass-through -> Intel RAID miniport -> Intel signature sweep -> Samsung SCSI fallback -> generic SCSI fallback.");

            // VROC members are addressed through the RAID controller and may not accept standard disk IOCTLs.
            if (device.Controller.Family == StorageControllerFamily.IntelVroc)
            {
                if (TryProbeOperation(device, ioControl, StorageProbeOperation.VrocNvmePassThrough, VrocNvmePassThroughProbe.TryPopulateData))
                {
                    ProbeTraceRecorder.Add(device, "NVMe path: Intel VROC pass-through succeeded.");

                    return;
                }
            }

            // Intel RAID miniports may expose NVMe identify and health through their private SRB interface.
            if (device.Controller.Family == StorageControllerFamily.IntelRst || device.Controller.Family == StorageControllerFamily.IntelVroc)
            {
                // Use the expected signature first; it is one request and avoids an unnecessary compatibility sweep.
                if (TryProbeOperation(device, ioControl, StorageProbeOperation.IntelRaidMiniport, IntelRaidMiniportProbe.TryPopulateData))
                {
                    ProbeTraceRecorder.Add(device, "NVMe path: Intel RAID/VROC miniport succeeded.");

                    return;
                }

                // Driver branches use different SRB signatures. Sweep the known set only after the normal signature
                // fails because each rejected miniport request may wait for a controller timeout.
                if (TryProbeOperation(device, ioControl, StorageProbeOperation.IntelRaidMiniportSignatureSweep, IntelRaidMiniportProbe.TryPopulateDataWithSignatureSweep))
                {
                    ProbeTraceRecorder.Add(device, "NVMe path: Intel RAID/VROC multi-signature sweep succeeded.");

                    return;
                }
            }

            // Direct devices normally support the documented storage protocol query and need no vendor fallback.
            if (TryProbeOperation(device, ioControl, StorageProbeOperation.StandardNvme, NvmeProbe.TryPopulateStandardNvmeData))
            {
                ProbeTraceRecorder.Add(device, "NVMe path: standard NVMe query succeeded.");

                return;
            }

            // Intel's legacy pass-through remains necessary on older inbox/vendor drivers.
            if (TryProbeOperation(device, ioControl, StorageProbeOperation.IntelNvme, IntelNvmeProbe.TryPopulateIntelNvmeData))
            {
                ProbeTraceRecorder.Add(device, "NVMe path: Intel NVMe pass-through succeeded.");

                return;
            }

            // Samsung's SCSI presentation is checked late because it is device-specific and uses vendor commands.
            if (TryProbeOperation(device, ioControl, StorageProbeOperation.SamsungNvmeScsi, SamsungNvmeScsiProbe.TryPopulateData))
            {
                ProbeTraceRecorder.Add(device, "NVMe path: Samsung SCSI fallback succeeded.");

                return;
            }

            var inquiryOk  = TryProbeOperation(device, ioControl, StorageProbeOperation.ScsiInquiry , ScsiInquiryProbe.TryPopulateData );
            var capacityOk = TryProbeOperation(device, ioControl, StorageProbeOperation.ScsiCapacity, ScsiCapacityProbe.TryPopulateData);

            if (inquiryOk)
            {
                ProbeTraceRecorder.Add(device, "NVMe path: generic SCSI inquiry fallback succeeded.");
            }

            if (capacityOk)
            {
                ProbeTraceRecorder.Add(device, "NVMe path: generic SCSI capacity fallback succeeded.");
            }

            if (!HasUsefulIdentity(device) && !HasSufficientGenericData(device))
            {
                ProbeTraceRecorder.Add(device, "NVMe path: all implemented NVMe probe attempts failed.");
            }
        }

        /// <summary>
        /// Probes USB like device.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="ioControl">The I/O control used by the operation.</param>
        private static void ProbeUsbLikeDevice(StorageDevice device, IStorageIoControl ioControl)
        {
            if (device.BusType == StorageBusType.Unknown)
            {
                device.BusType = StorageBusType.Usb;
            }

            ProbeTraceRecorder.Add(device, "USB path: classify bridge -> bridge-specific probing -> generic mass-storage fallbacks.");

            UsbBridgeClassifier.Apply(device);

            // Known no-SMART profiles are filtered before any vendor command. Those bridges are documented to hang,
            // disconnect or return unrelated data for pass-through requests.
            if (ControllerServiceProbeRules.ShouldFilterNoSmartSupport(device))
            {
                ProbeTraceRecorder.Add(device, "USB path: known no-SMART profile matched.");

                if (string.IsNullOrWhiteSpace(device.FilterReason))
                {
                    device.FilterReason = "Known no-SMART USB storage profile.";
                }

                return;
            }

            if (TryProbeOperation(device, ioControl, StorageProbeOperation.UsbBridge, UsbBridgeProbe.TryPopulateData))
            {
                ProbeTraceRecorder.Add(device, "USB path: bridge-specific probing succeeded.");

                return;
            }

            if (UsbBridgeProbe.ShouldStopAfterSevereUsbIoError(device, ioControl, "bridge-specific probing"))
            {
                // A severe transport error means the bridge may be resetting. Continuing the fallback chain would
                // amplify disconnects and produce misleading secondary failures.
                return;
            }

            bool any = false;

            // Confirm a mass-storage presentation before sending SAT or vendor storage commands to a generic USB
            // device that happened to inherit the USB controller classification.
            if (ControllerServiceProbeRules.IsUsbMassStorageService(device.Controller.Service)
             || string.Equals(device.Controller.Class, ControllerClassNames.Usb, StringComparison.OrdinalIgnoreCase)
             || device.Usb.IsMassStorageLike)
            {
                // Start with the generic mass-storage implementation, which chooses the least vendor-specific CDBs.
                if (TryProbeOperation(device, ioControl, StorageProbeOperation.UsbMassStorage, UsbMassStorageProbe.TryPopulateData))
                {
                    ProbeTraceRecorder.Add(device, "USB path: generic USB mass-storage fallback succeeded.");

                    any = true;
                }
                else if (UsbBridgeProbe.ShouldStopAfterSevereUsbIoError(device, ioControl, "generic USB mass-storage fallback"))
                {
                    return;
                }

                // Vendor SMART is needed only if the generic path did not already produce health data.
                if (!device.SupportsSmart && TryProbeOperation(device, ioControl, StorageProbeOperation.UsbVendorScsiSmart, UsbVendorScsiSmartProbe.TryPopulateData))
                {
                    ProbeTraceRecorder.Add(device, "USB path: vendor-specific USB SMART fallback succeeded.");

                    any = true;
                }
                else if (!device.SupportsSmart && UsbBridgeProbe.ShouldStopAfterSevereUsbIoError(device, ioControl, "vendor-specific USB SMART fallback"))
                {
                    return;
                }

                // Use SAT only while identity remains insufficient; it can recover the ATA model behind the bridge.
                if (!HasSufficientUsbData(device) && TryProbeOperation(device, ioControl, StorageProbeOperation.ScsiSatIdentify, ScsiSatProbe.TryPopulateIdentifyData))
                {
                    ProbeTraceRecorder.Add(device, "USB path: SAT identify fallback succeeded.");

                    any = true;
                }
                else if (!HasSufficientUsbData(device) && UsbBridgeProbe.ShouldStopAfterSevereUsbIoError(device, ioControl, "SAT identify fallback"))
                {
                    return;
                }

                // Health and identity support can differ, so gate the SAT SMART attempt on health state separately.
                if (!device.SupportsSmart && TryProbeOperation(device, ioControl, StorageProbeOperation.ScsiSatSmart, ScsiSatProbe.TryPopulateSmartData))
                {
                    ProbeTraceRecorder.Add(device, "USB path: SAT SMART fallback succeeded.");

                    any = true;
                }
                else if (!device.SupportsSmart && UsbBridgeProbe.ShouldStopAfterSevereUsbIoError(device, ioControl, "SAT SMART fallback"))
                {
                    return;
                }

                // A small subset of USB drivers forwards native ATA requests without SAT encapsulation.
                if (!HasUsefulIdentity(device) && TryProbeOperation(device, ioControl, StorageProbeOperation.StandardAtaIdentify, StandardAtaProbe.TryPopulateIdentifyData))
                {
                    ProbeTraceRecorder.Add(device, "USB path: ATA identify fallback succeeded.");

                    any = true;
                }
                else if (!HasUsefulIdentity(device) && UsbBridgeProbe.ShouldStopAfterSevereUsbIoError(device, ioControl, "ATA identify fallback"))
                {
                    return;
                }

                if (!device.SupportsSmart && TryProbeOperation(device, ioControl, StorageProbeOperation.AtaSmart, SmartProbe.TryPopulateSmartData))
                {
                    ProbeTraceRecorder.Add(device, "USB path: ATA SMART fallback succeeded.");

                    any = true;
                }
                else if (!device.SupportsSmart && UsbBridgeProbe.ShouldStopAfterSevereUsbIoError(device, ioControl, "ATA SMART fallback"))
                {
                    return;
                }
            }

            // Generic SCSI inquiry is the safest final identity fallback and works on bridges without ATA media.
            if (!HasUsefulIdentity(device) && TryProbeOperation(device, ioControl, StorageProbeOperation.ScsiInquiry, ScsiInquiryProbe.TryPopulateData))
            {
                ProbeTraceRecorder.Add(device, "USB path: final SCSI inquiry fallback succeeded.");

                any = true;
            }
            else if (!HasUsefulIdentity(device) && UsbBridgeProbe.ShouldStopAfterSevereUsbIoError(device, ioControl, "final SCSI inquiry fallback"))
            {
                return;
            }

            // Never overwrite an existing size with bridge capacity data: several USB firmware revisions truncate or
            // wrap the reported last LBA on large disks.
            if ((device.DiskSizeBytes.GetValueOrDefault() == 0 && device.Scsi.LastLogicalBlockAddress == 0) && TryProbeOperation(device, ioControl, StorageProbeOperation.ScsiCapacity, ScsiCapacityProbe.TryPopulateData))
            {
                ProbeTraceRecorder.Add(device, "USB path: final SCSI capacity fallback succeeded.");

                any = true;
            }
            else if ((device.DiskSizeBytes.GetValueOrDefault() == 0 && device.Scsi.LastLogicalBlockAddress == 0) && UsbBridgeProbe.ShouldStopAfterSevereUsbIoError(device, ioControl, "final SCSI capacity fallback"))
            {
                return;
            }

            if (any)
            {
                // Re-run classification with inquiry/identify strings collected by the fallbacks.
                UsbBridgeClassifier.ApplyInquiryHeuristics(device);

                ProbeTraceRecorder.Add(device, "USB path: generic USB/UASP fallback sequence completed with usable data.");
            }
            else
            {
                ProbeTraceRecorder.Add(device, "USB path: all implemented USB bridge probe attempts finished without sufficient data.");
            }
        }

        /// <summary>
        /// Probes sd mmc like device.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="ioControl">The I/O control used by the operation.</param>
        private static void ProbeSdMmcLikeDevice(StorageDevice device, IStorageIoControl ioControl)
        {
            ProbeTraceRecorder.Add(device, "SD/MMC path: protocol query already performed in standard properties.");

            ApplySdMmcProtocolData(device);
        }

        /// <summary>
        /// Applies sd mmc protocol data.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        private static void ApplySdMmcProtocolData(StorageDevice device)
        {
            // The protocol query reports a shared SD/MMC bus type. Resolve it into the public transport and label only
            // when the subtype is explicit.
            if (device.SdProtocolType.HasValue)
            {
                if (device.SdProtocolType.Value == StorageProtocolType.MultiMediaCard)
                {
                    device.TransportKind  = StorageTransportKind.Mmc;
                    device.SdProtocolName = StorageTextConstants.Mmc;

                    ProbeTraceRecorder.Add(device, "SD/MMC path: protocol resolved to MMC.");
                }
                else if (device.SdProtocolType.Value == StorageProtocolType.SecureDigital)
                {
                    device.TransportKind  = StorageTransportKind.Sd;
                    device.SdProtocolName = StorageTextConstants.Sd;

                    ProbeTraceRecorder.Add(device, "SD/MMC path: protocol resolved to SD.");
                }
            }
        }

        /// <summary>
        /// Probes raid like device.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="ioControl">The I/O control used by the operation.</param>
        private static void ProbeRaidLikeDevice(StorageDevice device, IStorageIoControl ioControl)
        {
            ProbeTraceRecorder.Add(device, "RAID path: controller miniport probes -> Intel/VROC -> CSMI -> composite port probing -> controller-specific ATA/SAT/SCSI fallbacks -> generic SCSI fallback.");

            // Controller-specific miniport protocols come first because they can address physical members hidden behind
            // the aggregate RAID disk exposed by the operating system.
            if (device.Controller.Family == StorageControllerFamily.MegaRaid || ControllerServiceProbeRules.IsMegaRaidController(device))
            {
                ProbeTraceRecorder.Add(device, "MegaRAID path: trying CDI-compatible SCSI miniport pass-through.");

                if (TryProbeOperation(device, ioControl, StorageProbeOperation.MegaRaidMiniport, MegaRaidMiniportProbe.TryPopulate))
                {
                    ProbeTraceRecorder.Add(device, "RAID path: MegaRAID miniport pass-through succeeded.");

                    return;
                }

                ProbeTraceRecorder.Add(device, "MegaRAID path: miniport pass-through did not return ATA identity or SMART data.");
            }

            // HighPoint uses a distinct direct miniport contract and therefore cannot share the MegaRAID attempt above.
            if (device.Controller.Family == StorageControllerFamily.RocketRaid || ControllerServiceProbeRules.IsHighPointRocketRaidController(device))
            {
                ProbeTraceRecorder.Add(device, "HighPoint path: trying direct SCSI miniport IOCTL pass-through.");

                if (TryProbeOperation(device, ioControl, StorageProbeOperation.HighPointMiniport, HighPointMiniportProbe.TryPopulate))
                {
                    ProbeTraceRecorder.Add(device, "RAID path: HighPoint direct miniport IOCTL succeeded.");

                    return;
                }

                ProbeTraceRecorder.Add(device, "HighPoint path: direct miniport IOCTL did not return matching controller/device data.");
            }

            var preferCsmiAtaPath = ShouldPreferCsmiAtaRaidPath(device);

            // For synthetic CSMI SATA members we must prefer the CSMI ATA/STP path before any Intel NVMe-style RAID
            // probing
            if (preferCsmiAtaPath)
            {
                if (TryCsmiRaidControllerPaths(device, ioControl))
                {
                    return;
                }

                if (TryIntelRaidControllerPaths(device, ioControl))
                {
                    return;
                }
            }
            else
            {
                //Try various RAID-specific paths for Intel RAID/VROC controllers
                if (TryIntelRaidControllerPaths(device, ioControl))
                {
                    return;
                }

                //Try CSMI paths, which can work on a variety of RAID controllers that support the CSMI interface
                if (TryCsmiRaidControllerPaths(device, ioControl))
                {
                    return;
                }
            }

            //Some SATA/ATA drives behind SAS HBAs or Storage Spaces are reported as BusTypeSas and
            //already have descriptor identity before the RAID path starts. They still need SAT over the
            //original disk handle (for example \\.\PhysicalDriveX) to read ATA SMART data.
            //This must run before the composite RAID-port probes because those can succeed on controller
            //metadata only and may switch the effective path to \\.\SCSIx:, which is not the disk handle
            //that worked for direct SAT SMART on these devices.
            if (TryDirectSatRaidFallback(device, ioControl))
            {
                return;
            }

            // Try composite SCSI port paths, which can work on some RAID controllers that expose RAID metadata through
            // SCSI port queries
            if (TryCompositeRaidPortPaths(device, ioControl))
            {
                return;
            }

            //Try any controller-specific fallbacks based on the controller's characteristics
            if (TryRaidControllerSpecificFallbacks(device, ioControl))
            {
                return;
            }

            // Try the Samsung NVMe SCSI fallback, which can work on some RAID configurations that present as NVMe
            // devices but support a special SCSI command set for identity and SMART data
            if (TryProbeOperation(device, ioControl, StorageProbeOperation.SamsungNvmeScsi, SamsungNvmeScsiProbe.TryPopulateData))
            {
                ProbeTraceRecorder.Add(device, "RAID path: Samsung NVMe SCSI fallback succeeded.");

                return;
            }

            //Try generic SCSI inquiry and capacity fallback for RAID controllers
            var inquiryOk = TryProbeOperation(device, ioControl, StorageProbeOperation.ScsiInquiry, ScsiInquiryProbe.TryPopulateData);

            if (inquiryOk)
            {
                ProbeTraceRecorder.Add(device, "RAID path: SCSI inquiry fallback succeeded.");
            }

            var capacityOk = TryProbeOperation(device, ioControl, StorageProbeOperation.ScsiCapacity, ScsiCapacityProbe.TryPopulateData);

            if (capacityOk)
            {
                ProbeTraceRecorder.Add(device, "RAID path: SCSI capacity fallback succeeded.");
            }

            //For RAID controllers we consider the fallback successful if we get any useful identity data
            if (ControllerServiceProbeRules.IsScsiRaidController(device) && HasUsefulIdentity(device))
            {
                ProbeTraceRecorder.Add(device, "RAID path: SCSI RAID controller identity is sufficient after inquiry/capacity fallback.");

                return;
            }

            if (HasSufficientRaidData(device))
            {
                ProbeTraceRecorder.Add(device, "RAID path: final RAID fallback sequence produced sufficient data.");

                return;
            }

            ProbeTraceRecorder.Add(device, "RAID path: all implemented RAID probe attempts finished without a definitive controller-specific success.");
        }

        /// <summary>
        /// Attempts to Intel raid controller paths.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="ioControl">The I/O control used by the operation.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryIntelRaidControllerPaths(StorageDevice device, IStorageIoControl ioControl)
        {
            //If the controller is not an Intel RST or VROC family we skip these paths entirely
            //to save time and avoid unnecessary attempts that are unlikely to succeed
            if (device.Controller.Family != StorageControllerFamily.IntelRst && device.Controller.Family != StorageControllerFamily.IntelVroc)
            {
                return false;
            }

            //Try Intel VROC pass-through on VROC controllers
            if (device.Controller.Family == StorageControllerFamily.IntelVroc)
            {
                var vrocPassThroughOk = TryProbeOperation(device, ioControl, StorageProbeOperation.VrocNvmePassThrough, VrocNvmePassThroughProbe.TryPopulateData);

                if (vrocPassThroughOk)
                {
                    ProbeTraceRecorder.Add(device, "RAID path: Intel VROC pass-through succeeded.");

                    return true;
                }
            }

            // Try Intel RAID/VROC miniport probing, which can work on some RAID configurations where NVMe pass-through
            // does not work
            var intelMiniportOk = TryProbeOperation(device, ioControl, StorageProbeOperation.IntelRaidMiniport, IntelRaidMiniportProbe.TryPopulateData);

            if (intelMiniportOk)
            {
                ProbeTraceRecorder.Add(device, "RAID path: Intel RAID/VROC miniport succeeded.");

                return true;
            }

            //If the normal miniport probing fails, try the more aggressive signature sweep method
            //which tries multiple signatures to account for different RAID configurations and driver versions
            var intelMiniportSweepOk = TryProbeOperation(device, ioControl, StorageProbeOperation.IntelRaidMiniportSignatureSweep, IntelRaidMiniportProbe.TryPopulateDataWithSignatureSweep);

            if (intelMiniportSweepOk)
            {
                ProbeTraceRecorder.Add(device, "RAID path: Intel RAID/VROC multi-signature miniport sweep succeeded.");

                return true;
            }

            // Read standard NVMe SMART data when the controller exposes it.
            var standardNvmeOk = TryProbeOperation(device, ioControl, StorageProbeOperation.StandardNvme, NvmeProbe.TryPopulateStandardNvmeData);

            if (standardNvmeOk)
            {
                ProbeTraceRecorder.Add(device, "RAID path: standard NVMe storage query succeeded.");

                return true;
            }

            return false;
        }

        /// <summary>
        /// Requires a new SMART log for the standard and Intel NVMe probe operations.
        /// </summary>
        /// <param name="device">The disk that received the probe data.</param>
        /// <param name="operation">The completed operation.</param>
        /// <param name="previousSmartLog">The log held before the operation.</param>
        /// <returns>Whether the operation supplied the required data.</returns>
        private static bool HasRequiredProbeData(StorageDevice device, StorageProbeOperation operation, byte[] previousSmartLog)
        {
            return operation is not (StorageProbeOperation.StandardNvme
                                  or StorageProbeOperation.IntelNvme
                                  or StorageProbeOperation.VrocNvmePassThrough
                                  or StorageProbeOperation.IntelRaidMiniport
                                  or StorageProbeOperation.IntelRaidMiniportSignatureSweep)
                || (device.Nvme.SmartLogData?.Length > 0 && !ReferenceEquals(previousSmartLog, device.Nvme.SmartLogData));
        }

        /// <summary>
        /// Attempts to csmi raid controller paths.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="ioControl">The I/O control used by the operation.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryCsmiRaidControllerPaths(StorageDevice device, IStorageIoControl ioControl)
        {
            //Try CSMI driver info, which can give us details about the RAID controller and its capabilities if it works
            var driverInfoOk = TryProbeOperation(device, ioControl, StorageProbeOperation.CsmiDriverInfo, CsmiProbe.TryPopulateDriverInfo);

            if (driverInfoOk)
            {
                ProbeTraceRecorder.Add(device, "RAID path: CSMI driver info succeeded.");
            }

            // Try CSMI topology data, which can give us information about the physical layout of the RAID array and the
            // devices connected to it
            var topologyOk = TryProbeOperation(device, ioControl, StorageProbeOperation.CsmiTopology, CsmiProbe.TryPopulateTopologyData);

            if (topologyOk)
            {
                ProbeTraceRecorder.Add(device, "RAID path: CSMI topology info succeeded.");
            }

            //Try CSMI ATA pass-through, which can work on some RAID controllers that support passing ATA commands
            //through the CSMI interface to get identity and SMART data from the drives in the array
            var ataOk = TryProbeOperation(device, ioControl, StorageProbeOperation.CsmiAta, CsmiProbe.TryPopulateAtaData);

            if (ataOk)
            {
                ProbeTraceRecorder.Add(device, "RAID path: CSMI ATA/STP probing succeeded.");

                if (string.IsNullOrWhiteSpace(device.Controller.Kind))
                {
                    device.Controller.Kind = ControllerKindNames.Csmi;
                }

                return true;
            }

            // Try CSMI composite port probing, which can work on some RAID controllers that expose RAID metadata
            // through SCSI port queries on the CSMI interface
            var compositeOk = TryProbeOperation(device, ioControl, StorageProbeOperation.CsmiPortComposite, CsmiPortCompositeProbe.TryPopulateData);

            if (compositeOk)
            {
                ProbeTraceRecorder.Add(device, "RAID path: CSMI composite SCSI port probing succeeded.");

                if (!ShouldTryDirectSatRaidFallback(device) || device.SupportsSmart)
                {
                    return true;
                }

                ProbeTraceRecorder.Add(device, "RAID path: CSMI composite probing did not produce SMART data for an ATA device on SCSI/SAS transport; continuing to direct SAT fallback.");
            }

            if (driverInfoOk && string.IsNullOrWhiteSpace(device.Controller.Kind))
            {
                device.Controller.Kind = ControllerKindNames.Csmi;
            }

            //CSMI driver/topology metadata alone is not a definitive disk data probe.
            //Most devices already have descriptor identity before this method runs, so returning true
            //for existing identity would skip the SAT fallbacks needed by ATA disks behind SAS/RAID HBAs.
            return false;
        }

        /// <summary>
        /// Attempts to composite raid port paths.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="ioControl">The I/O control used by the operation.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryCompositeRaidPortPaths(StorageDevice device, IStorageIoControl ioControl)
        {
            //Try master port composite probing, which can work on some RAID controllers that expose RAID metadata
            //through a special "master" SCSI port with composite data for all drives in the array
            var masterPortCompositeOk = TryProbeOperation(device, ioControl, StorageProbeOperation.RaidMasterPortComposite, RaidMasterPortCompositeProbe.TryPopulateData);

            if (masterPortCompositeOk)
            {
                ProbeTraceRecorder.Add(device, "RAID path: master composite SCSI port probing succeeded.");

                if (HasSufficientRaidData(device) && (!ShouldTryDirectSatRaidFallback(device) || device.SupportsSmart))
                {
                    return true;
                }

                if (ShouldTryDirectSatRaidFallback(device) && !device.SupportsSmart)
                {
                    ProbeTraceRecorder.Add(device, "RAID path: master composite probing did not produce SMART data for an ATA device on SCSI/SAS transport; continuing with remaining fallbacks.");
                }
            }

            //Try regular composite port probing, which can work on some RAID controllers that expose RAID metadata
            //through a special SCSI port with composite data for all drives in the array
            var compositePortOk = TryProbeOperation(device, ioControl, StorageProbeOperation.RaidPortComposite, RaidPortCompositeProbe.TryPopulateData);

            if (compositePortOk)
            {
                ProbeTraceRecorder.Add(device, "RAID path: composite SCSI port probing succeeded.");

                if (HasSufficientRaidData(device) && (!ShouldTryDirectSatRaidFallback(device) || device.SupportsSmart))
                {
                    return true;
                }

                if (ShouldTryDirectSatRaidFallback(device) && !device.SupportsSmart)
                {
                    ProbeTraceRecorder.Add(device, "RAID path: composite probing did not produce SMART data for an ATA device on SCSI/SAS transport; continuing with remaining fallbacks.");
                }
            }

            //Try SCSI miniport port probing, which can work on some RAID controllers that expose RAID metadata
            //through SCSI port queries on the miniport interface rather than the regular storage port interface
            var miniportPortOk = TryProbeOperation(device, ioControl, StorageProbeOperation.ScsiMiniportPort, ScsiMiniportPortProbe.TryPopulateData);

            if (miniportPortOk)
            {
                ProbeTraceRecorder.Add(device, "RAID path: SCSI miniport port probing succeeded.");

                return true;
            }

            //Try regular SCSI port probing, which can work on some RAID controllers that allow SCSI commands
            //to be sent to the RAID port to get identity and SMART data for the drives in the array
            var raidPortScsiOk = TryProbeOperation(device, ioControl, StorageProbeOperation.RaidScsiPort, RaidScsiPortProbe.TryPopulateData);

            if (raidPortScsiOk)
            {
                ProbeTraceRecorder.Add(device, "RAID path: SCSI port inquiry/capacity probing succeeded.");

                if (HasSufficientRaidData(device))
                {
                    return true;
                }
            }

            //Try SAT over SCSI port probing, which can work on some RAID controllers that support the SAT command
            //set over their RAID SCSI port to get identity and SMART data from the drives in the array
            var raidSatPortOk = TryProbeOperation(device, ioControl, StorageProbeOperation.RaidSatPort, RaidSatPortProbe.TryPopulateData);

            if (raidSatPortOk)
            {
                ProbeTraceRecorder.Add(device, "RAID path: SAT over SCSI port probing succeeded.");

                return true;
            }

            //Try regular SCSI port probing, which can work on some RAID controllers that allow SCSI commands
            //to be sent to the RAID port to get identity and SMART data for the drives in the array
            var raidControllerPortOk = TryProbeOperation(device, ioControl, StorageProbeOperation.RaidControllerPort, RaidControllerPortProbe.TryPopulateData);

            if (raidControllerPortOk)
            {
                ProbeTraceRecorder.Add(device, "RAID path: controller port descriptor probing succeeded.");

                if (HasSufficientRaidData(device))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Attempts to raid controller specific fallbacks.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="ioControl">The I/O control used by the operation.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryRaidControllerSpecificFallbacks(StorageDevice device, IStorageIoControl ioControl)
        {
            //Checks if the controller matches known characteristics for certain RAID controllers
            var ataLikeController = ControllerServiceProbeRules.IsAtaLikeScsiController(device);

            //Checks if the controller matches known characteristics for SCSI RAID controllers
            var scsiRaidController = ControllerServiceProbeRules.IsScsiRaidController(device);

            if (ataLikeController)
            {
                ProbeTraceRecorder.Add(device, "RAID path: controller matches ATA-like SCSI fallback rules.");

                //Try SAT over SCSI identify and SMART, which can work on some RAID controllers that
                //don't support standard ATA commands but do support the SAT command set over SCSI
                bool changed = false;

                if (TryProbeOperation(device, ioControl, StorageProbeOperation.ScsiSatIdentify, ScsiSatProbe.TryPopulateIdentifyData))
                {
                    ProbeTraceRecorder.Add(device, "RAID path: SAT identify succeeded.");

                    changed = true;
                }

                //Try SAT SMART if the device doesn't support SMART but might support it through SAT,
                //which can work on some RAID controllers that present as ATA-like SCSI devices
                if (TryProbeOperation(device, ioControl, StorageProbeOperation.ScsiSatSmart, ScsiSatProbe.TryPopulateSmartData))
                {
                    ProbeTraceRecorder.Add(device, "RAID path: SAT SMART succeeded.");

                    changed = true;
                }

                //Try standard ATA identify and SMART as some RAID controllers that present as
                //ATA-like SCSI devices might still support these commands through the right pass-through method
                if (TryProbeOperation(device, ioControl, StorageProbeOperation.StandardAtaIdentify, StandardAtaProbe.TryPopulateIdentifyData))
                {
                    ProbeTraceRecorder.Add(device, "RAID path: ATA identify succeeded.");

                    changed = true;
                }

                //Try SMART probing for devices that don't report SMART support but might have it accessible
                //through ATA commands, which can work on some RAID controllers that present as ATA-like SCSI devices
                if (TryProbeOperation(device, ioControl, StorageProbeOperation.AtaSmart, SmartProbe.TryPopulateSmartData))
                {
                    ProbeTraceRecorder.Add(device, "RAID path: ATA SMART succeeded.");

                    changed = true;
                }

                return changed && HasSufficientRaidData(device);
            }

            if (scsiRaidController)
            {
                ProbeTraceRecorder.Add(device, "RAID path: controller matches SCSI RAID fallback rules.");

                var inquiryOk = TryProbeOperation(device, ioControl, StorageProbeOperation.ScsiInquiry, ScsiInquiryProbe.TryPopulateData);

                if (inquiryOk)
                {
                    ProbeTraceRecorder.Add(device, "RAID path: controller-specific SCSI inquiry succeeded.");
                }

                var capacityOk = TryProbeOperation(device, ioControl, StorageProbeOperation.ScsiCapacity, ScsiCapacityProbe.TryPopulateData);

                if (capacityOk)
                {
                    ProbeTraceRecorder.Add(device, "RAID path: controller-specific SCSI capacity succeeded.");
                }

                return (inquiryOk || capacityOk) && HasUsefulIdentity(device);
            }

            return false;
        }

        /// <summary>
        /// Attempts to direct sat raid fallback.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="ioControl">The I/O control used by the operation.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryDirectSatRaidFallback(StorageDevice device, IStorageIoControl ioControl)
        {
            if (!ShouldTryDirectSatRaidFallback(device))
            {
                return false;
            }

            ProbeTraceRecorder.Add(device, "RAID path: ATA device on SCSI/SAS transport; trying direct SAT fallback.");

            bool identifyOk = false;
            bool smartOk    = false;

            // Identity is useful for subsequent fallbacks, but only live SMART data makes this path suitable for cached
            // monitoring refreshes.
            if (TryProbeOperation(device, ioControl, StorageProbeOperation.ScsiSatIdentify, ScsiSatProbe.TryPopulateIdentifyData))
            {
                ProbeTraceRecorder.Add(device, "RAID path: direct SAT identify succeeded.");

                identifyOk = true;
            }

            if (TryProbeOperation(device, ioControl, StorageProbeOperation.ScsiSatSmart, ScsiSatProbe.TryPopulateSmartData))
            {
                ProbeTraceRecorder.Add(device, "RAID path: direct SAT SMART succeeded.");

                smartOk = true;
            }

            if (identifyOk && !smartOk)
            {
                ProbeTraceRecorder.Add(device, "RAID path: direct SAT identify succeeded, but direct SAT SMART did not return data; continuing with remaining RAID fallbacks.");
            }

            return smartOk;
        }

        #endregion
    }
}
