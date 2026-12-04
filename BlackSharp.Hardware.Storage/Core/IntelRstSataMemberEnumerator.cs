// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Extensions;
using BlackSharp.Core.Interop.Windows.Enums;
using BlackSharp.Hardware.Storage.Constants;
using BlackSharp.Hardware.Storage.Devices;
using BlackSharp.Hardware.Storage.Models;
using BlackSharp.Hardware.Storage.Probes;

namespace BlackSharp.Hardware.Storage.Core
{
    /// <summary>
    /// Discovers Intel rst SATA member entries exposed by the system.
    /// </summary>
    internal static class IntelRstSataMemberEnumerator
    {
        #region Public

        /// <summary>
        /// Processes enumerate for the Intel rst SATA member component.
        /// </summary>
        /// <param name="devices">The devices involved in the operation.</param>
        /// <param name="ioControl">The I/O control used by the operation.</param>
        /// <param name="detectedDevices">When this method returns, contains the detected devices result.</param>
        public static void Enumerate(List<StorageDevice> devices, IStorageIoControl ioControl, out List<IntelRstSataMember> detectedDevices)
        {
            detectedDevices = new List<IntelRstSataMember>();

            if (devices == null || ioControl == null || devices.Count == 0)
            {
                return;
            }

            var existingMemberKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            //Build a set of existing member keys to avoid duplicates
            foreach (var device in devices)
            {
                if (!ShouldReserveExistingMemberKey(device))
                {
                    continue;
                }

                var existingMemberKey = BuildMemberKey(device.Scsi.PortNumber, device.Scsi.TargetID);

                if (!string.IsNullOrWhiteSpace(existingMemberKey))
                {
                    existingMemberKeys.Add(existingMemberKey);
                }
            }

            //Group devices by controller and SCSI port number so the CSMI topology is queried only once per controller path
            var controllerGroups = devices
                .Where(IsControllerCandidate)
                .GroupBy(BuildControllerGroupKey)
                .Where(group => !string.IsNullOrWhiteSpace(group.Key));

            // Probe each RST controller group once and synthesize the distinct SATA members reported by its PHY table.
            foreach (var controllerGroup in controllerGroups)
            {
                var controllerDevices = controllerGroup.ToList();
                var representative    = controllerDevices.FirstOrDefault();

                if (representative == null || !representative.Scsi.PortNumber.HasValue)
                {
                    continue;
                }

                var scsiPortPath = StoragePathBuilder.BuildScsiPortPath(representative.Scsi.PortNumber.Value);
                var handle = ioControl.OpenDevice(
                    scsiPortPath,
                    DesiredAccess.GenericRead | DesiredAccess.GenericWrite,
                    FileShareMode.ReadWrite,
                    FileCreationDisposition.OpenExisting,
                    FileFlagsAndAttributes.Normal);

                if (handle == null || handle.IsInvalid)
                {
                    continue;
                }

                using (handle)
                {
                    //Attempt to retrieve CSMI phy information for the controller
                    //If this fails, we won't be able to synthesize member devices, so we skip it
                    if (!CsmiProbe.TryGetPhyInfoFromHandle(ioControl, handle, out var phyInfoBuffer))
                    {
                        continue;
                    }

                    var members = new List<StorageDevice>();
                    var count   = phyInfoBuffer.Information.bNumberOfPhys;

                    // Convert every ATA-capable PHY into a unique member device when it is not already known.
                    for (int i = 0; i < count && i < phyInfoBuffer.Information.Phy.Length; ++i)
                    {
                        var phy = phyInfoBuffer.Information.Phy[i];

                        if (!CsmiProbe.IsAtaCapablePhy(phy))
                        {
                            continue;
                        }

                        var memberKey = BuildMemberKey(representative.Scsi.PortNumber, phy.bPortIdentifier);

                        if (string.IsNullOrWhiteSpace(memberKey) || existingMemberKeys.Contains(memberKey))
                        {
                            continue;
                        }

                        if (!CsmiProbe.TryReadAtaIdentifyFromHandle(ioControl, handle, phy, out var identifyData))
                        {
                            ProbeTraceRecorder.Add(representative, $"Skipping synthetic Intel RST SATA member for CSMI phy {phy.bPortIdentifier} on port {representative.Scsi.PortNumber.Value} because ATA IDENTIFY did not succeed.");
                            continue;
                        }

                        var memberDevice = CreateMemberDevice(representative, phy.bPortIdentifier, scsiPortPath);

                        CsmiProbe.ApplyPhyInfo(memberDevice, phy);

                        CsmiProbe.ApplyAtaIdentify(memberDevice, identifyData);

                        if (MatchesExistingVisibleAtaDevice(controllerDevices, memberDevice))
                        {
                            ProbeTraceRecorder.Add(memberDevice, $"Skipping synthetic Intel RST SATA member for CSMI phy {phy.bPortIdentifier} on port {representative.Scsi.PortNumber.Value} because an equivalent visible ATA device is already present in the result list.");
                            existingMemberKeys.Add(memberKey);
                            continue;
                        }

                        ProbeTraceRecorder.Add(memberDevice, $"Synthetic Intel RST SATA member created from CSMI phy {phy.bPortIdentifier} on port {representative.Scsi.PortNumber.Value} after ATA IDENTIFY validation.");

                        members.Add(memberDevice);
                        existingMemberKeys.Add(memberKey);
                    }

                    if (members.Count <= 0)
                    {
                        continue;
                    }

                    var aggregateVolume = SelectAggregateVolumeCandidate(controllerDevices, members);

                    if (aggregateVolume == null)
                    {
                        ProbeTraceRecorder.Add(representative, $"Intel RST SATA member synthesis found {members.Count} hidden ATA member(s), but no unique aggregate RAID volume candidate could be selected on controller port {representative.Scsi.PortNumber.Value}.");
                    }
                    else
                    {
                        ProbeTraceRecorder.Add(aggregateVolume, $"Intel RST SATA member synthesis associated {members.Count} hidden ATA member(s) with aggregate candidate '{aggregateVolume.DisplayName}'.");
                    }

                    detectedDevices.Add(new IntelRstSataMember
                    {
                        AggregateVolume = aggregateVolume,
                        Volumes = members
                    });
                }
            }
        }

        /// <summary>
        /// Removes aggregate volumes.
        /// </summary>
        /// <param name="devices">The devices involved in the operation.</param>
        /// <param name="detectedRstSataMembers">The detected rst SATA members used by the operation.</param>
        public static void RemoveAggregateVolumes(List<StorageDevice> devices, List<IntelRstSataMember> detectedRstSataMembers)
        {
            // When individual RAID members are discovered, suppress their aggregate volume from the
            // physical-device list only if the mapping contains multiple concrete member volumes.
            if (devices == null || detectedRstSataMembers?.Count == 0)
            {
                return;
            }

            var devicesToRemove = new HashSet<StorageDevice>();

            // Remove aggregate RAID volumes only when their detected member set proves the aggregate identity.
            foreach (var members in detectedRstSataMembers)
            {
                if (members == null || members.AggregateVolume == null || members.Volumes?.Count <= 1)
                {
                    continue;
                }

                if (!LooksLikeAggregateRaidVolume(members.AggregateVolume, members.Volumes))
                {
                    continue;
                }

                ProbeTraceRecorder.Add(members.AggregateVolume, $"Logical Intel RAID volume removed from result list because {members.Volumes.Count} SATA member disks were synthesized from the CSMI topology.");
                devicesToRemove.Add(members.AggregateVolume);
            }

            devices.RemoveAll(devicesToRemove.Contains);
        }

        #endregion

        #region Private

        /// <summary>
        /// Creates member device.
        /// </summary>
        /// <param name="representative">The representative used by the operation.</param>
        /// <param name="targetID">The target ID used by the operation.</param>
        /// <param name="scsiPortPath">The SCSI port path used by the operation.</param>
        /// <returns>A new member device instance.</returns>
        private static StorageDevice CreateMemberDevice(StorageDevice representative, byte targetID, string scsiPortPath)
        {
            var device = new StorageDevice();

            device.DeviceDescription               = StorageTextConstants.DiskDrive;
            device.DeviceTypeLabel                 = StorageTextConstants.DiskDrive;
            device.DisplayName                     = StorageTextConstants.UnknownDisk;
            device.AlternateDevicePath             = scsiPortPath;
            device.BusType                         = StorageBusType.Sata;
            device.TransportKind                   = StorageTransportKind.Raid;
            device.ProbeStrategy                   = ProbeStrategy.RaidProbe;
            device.Controller.Service              = representative.Controller.Service;
            device.Controller.Class                = representative.Controller.Class;
            device.Controller.Kind                 = representative.Controller.Kind;
            device.Controller.Family               = representative.Controller.Family;
            device.Controller.Name                 = representative.Controller.Name;
            device.Controller.HardwareID           = representative.Controller.HardwareID;
            device.Controller.Identifier           = representative.Controller.Identifier;
            device.Controller.VendorID             = representative.Controller.VendorID;
            device.Controller.DeviceID             = representative.Controller.DeviceID;
            device.Controller.Revision             = representative.Controller.Revision;
            device.Controller.VendorName           = representative.Controller.VendorName;
            device.Controller.DeviceName           = representative.Controller.DeviceName;
            device.Controller.IsUsbStyleHardwareID = representative.Controller.IsUsbStyleHardwareID;
            device.Scsi.PortNumber                 = representative.Scsi.PortNumber;
            device.Scsi.PathID                     = representative.Scsi.PathID ?? 0;
            device.Scsi.TargetID                   = targetID;
            device.Scsi.Lun                        = representative.Scsi.Lun ?? 0;
            device.ParentInstanceID                = representative.ParentInstanceID;

            return device;
        }

        /// <summary>
        /// Determines whether controller candidate.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool IsControllerCandidate(StorageDevice device)
        {
            if (device == null || !device.Scsi.PortNumber.HasValue)
            {
                return false;
            }

            if (device.Controller.Family != StorageControllerFamily.IntelRst && device.Controller.Family != StorageControllerFamily.IntelVroc)
            {
                return false;
            }

            return device.ProbeStrategy == ProbeStrategy.RaidProbe
                || (device.Controller.Service ?? string.Empty).Any(
                    ControllerServiceGroups.IntelRstControllerServices,
                    StringComparer.OrdinalIgnoreCase)
                || (device.Controller.Service ?? string.Empty).Any(
                    ControllerServiceGroups.IntelRaidProbeServices,
                    StringComparer.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Processes should reserve existing member key for the Intel rst SATA member component.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool ShouldReserveExistingMemberKey(StorageDevice device)
        {
            if (device == null || !device.Scsi.PortNumber.HasValue || !device.Scsi.TargetID.HasValue)
            {
                return false;
            }

            if (device.Controller.Family == StorageControllerFamily.IntelRst || device.Controller.Family == StorageControllerFamily.IntelVroc)
            {
                return CanShadowSyntheticAtaMember(device);
            }

            return true;
        }

        /// <summary>
        /// Processes looks like existing aggregate raid volume for the Intel rst SATA member component.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool LooksLikeExistingAggregateRaidVolume(StorageDevice device)
        {
            if (device == null)
            {
                return false;
            }

            var combinedName = BuildCombinedDeviceName(device);

            var hasVolumeHint = HasVolumeHint(combinedName);
            var hasRaidHint   = HasRAIDHint(combinedName);

            return UsesRAIDPath(device) && (hasVolumeHint || hasRaidHint);
        }

        /// <summary>
        /// Processes matches existing visible ATA device for the Intel rst SATA member component.
        /// </summary>
        /// <param name="controllerDevices">The controller devices involved in the operation.</param>
        /// <param name="memberDevice">The member device involved in the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool MatchesExistingVisibleAtaDevice(
            List<StorageDevice> controllerDevices,
            StorageDevice memberDevice)
        {
            // Compare stable ATA identity fields to avoid publishing the same disk once through RST and again through its visible device path.
            if (controllerDevices == null || memberDevice == null)
            {
                return false;
            }

            var memberSerial = NormalizeIdentityToken(memberDevice.SerialNumber);

            // Find an existing synthetic ATA device that represents the same RST member by serial or address.
            foreach (var device in controllerDevices)
            {
                if (!CanShadowSyntheticAtaMember(device))
                {
                    continue;
                }

                var existingSerial = NormalizeIdentityToken(device.SerialNumber);

                if (!string.IsNullOrWhiteSpace(memberSerial)
                 && !string.IsNullOrWhiteSpace(existingSerial)
                 && string.Equals(existingSerial, memberSerial, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }

                if (device      .Scsi.PortNumber.HasValue
                 && memberDevice.Scsi.PortNumber.HasValue
                 && device      .Scsi.TargetID.HasValue
                 && memberDevice.Scsi.TargetID.HasValue
                 && device.Scsi.PortNumber.Value == memberDevice.Scsi.PortNumber.Value
                 && device.Scsi.TargetID.Value   == memberDevice.Scsi.TargetID.Value)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Determines whether shadow synthetic ATA member.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool CanShadowSyntheticAtaMember(StorageDevice device)
        {
            if (device == null)
            {
                return false;
            }

            if (LooksLikeExistingAggregateRaidVolume(device) || LooksLikeNvmeDevice(device))
            {
                return false;
            }

            return device.Scsi.PortNumber.HasValue
                && device.Scsi.TargetID.HasValue;
        }

        /// <summary>
        /// Processes looks like NVMe device for the Intel rst SATA member component.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool LooksLikeNvmeDevice(StorageDevice device)
        {
            if (device == null)
            {
                return false;
            }

            if (device.BusType == StorageBusType.Nvme || device.TransportKind == StorageTransportKind.Nvme)
            {
                return true;
            }

            return BuildCombinedDeviceName(device).IndexOf(StorageTextConstants.Nvme, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        /// <summary>
        /// Normalizes identity token.
        /// </summary>
        /// <param name="value">The value to use for normalize identity token.</param>
        /// <returns>The normalized identity token value.</returns>
        private static string NormalizeIdentityToken(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return string.Empty;
            }

            return new string(value.Where(ch => !char.IsWhiteSpace(ch)).ToArray()).Trim();
        }

        /// <summary>
        /// Processes looks like aggregate raid volume for the Intel rst SATA member component.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="members">The members used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool LooksLikeAggregateRaidVolume(StorageDevice device, List<StorageDevice> members)
        {
            if (device == null || members == null || members.Count <= 1)
            {
                return false;
            }

            return ScoreAggregateRaidVolumeCandidate(device, null) > 0;
        }

        /// <summary>
        /// Processes select aggregate volume candidate for the Intel rst SATA member component.
        /// </summary>
        /// <param name="controllerDevices">The controller devices involved in the operation.</param>
        /// <param name="members">The members used by the operation.</param>
        /// <returns>The value produced by select aggregate volume candidate.</returns>
        private static StorageDevice SelectAggregateVolumeCandidate(
            List<StorageDevice> controllerDevices,
            List<StorageDevice> members)
        {
            // Candidate aggregate volumes must share the member target set; score the remaining
            // controller devices to select the most plausible RAID container.
            if (controllerDevices == null || members == null || members.Count <= 1)
            {
                return null;
            }

            var memberTargets = new HashSet<byte>(members
                .Where(member => member?.Scsi.TargetID.HasValue == true)
                .Select(member => member.Scsi.TargetID.Value));

            var candidates = controllerDevices
                .Select(device => new
                {
                    Device = device,
                    Score = ScoreAggregateRaidVolumeCandidate(device, memberTargets)
                })
                .Where(entry => entry.Score > 0)
                .OrderByDescending(entry => entry.Score)
                .ToList();

            if (candidates.Count == 0)
            {
                return null;
            }

            if (candidates.Count > 1 && candidates[0].Score == candidates[1].Score)
            {
                return null;
            }

            return candidates[0].Device;
        }

        /// <summary>
        /// Processes score aggregate raid volume candidate for the Intel rst SATA member component.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="memberTargets">The member targets used by the operation.</param>
        /// <returns>The value produced by score aggregate raid volume candidate.</returns>
        private static int ScoreAggregateRaidVolumeCandidate(StorageDevice device, HashSet<byte> memberTargets)
        {
            if (device == null)
            {
                return 0;
            }

            var combinedName = BuildCombinedDeviceName(device);

            var hasVolumeHint = HasVolumeHint(combinedName);
            var hasRaidHint   = HasRAIDHint(combinedName);

            // Favor aggregate RAID volumes while penalizing physical-member wording and unrelated controller devices.
            if (!hasVolumeHint && !hasRaidHint)
            {
                return 0;
            }

            int score = 0;

            if (hasVolumeHint)
            {
                score += 10;
            }

            if (hasRaidHint)
            {
                score += 4;
            }

            if (device.ProbeStrategy == ProbeStrategy.RaidProbe)
            {
                score += 3;
            }

            if (device.TransportKind == StorageTransportKind.Raid)
            {
                score += 2;
            }

            if (device.BusType == StorageBusType.RAID || device.BusType == StorageBusType.Scsi)
            {
                score += 1;
            }

            if (device.BusType == StorageBusType.Nvme || device.TransportKind == StorageTransportKind.Nvme)
            {
                score -= 4;
            }

            return score;
        }

        /// <summary>
        /// Determines whether volume hint.
        /// </summary>
        /// <param name="combinedName">The combined name used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool HasVolumeHint(string combinedName)
        {
            return combinedName.IndexOf("volume"      , StringComparison.OrdinalIgnoreCase) >= 0
                || combinedName.IndexOf("array"       , StringComparison.OrdinalIgnoreCase) >= 0
                || combinedName.IndexOf("virtual disk", StringComparison.OrdinalIgnoreCase) >= 0
                || combinedName.IndexOf("logical disk", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        /// <summary>
        /// Determines whether RAID hint.
        /// </summary>
        /// <param name="combinedName">The combined name used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool HasRAIDHint(string combinedName)
        {
            return combinedName.IndexOf("raid", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        /// <summary>
        /// Processes uses RAID path for the Intel rst SATA member component.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool UsesRAIDPath(StorageDevice device)
        {
            return device.ProbeStrategy == ProbeStrategy.RaidProbe
                || device.TransportKind == StorageTransportKind.Raid
                || device.BusType == StorageBusType.RAID
                || device.BusType == StorageBusType.Scsi;
        }

        /// <summary>
        /// Builds combined device name.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <returns>The constructed combined device name value.</returns>
        private static string BuildCombinedDeviceName(StorageDevice device)
        {
            if (device == null)
            {
                return string.Empty;
            }

            return $"{device.DisplayName} {device.ProductName} {device.DeviceDescription} {device.DeviceTypeLabel}";
        }

        /// <summary>
        /// Builds controller group key.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <returns>The constructed controller group key value.</returns>
        private static string BuildControllerGroupKey(StorageDevice device)
        {
            if (device == null || !device.Scsi.PortNumber.HasValue)
            {
                return string.Empty;
            }

            return StoragePathBuilder.BuildScsiPortPath(device.Scsi.PortNumber.Value);
        }

        /// <summary>
        /// Builds member key.
        /// </summary>
        /// <param name="portNumber">The port number used by the operation.</param>
        /// <param name="targetID">The target ID used by the operation.</param>
        /// <returns>The constructed member key value.</returns>
        private static string BuildMemberKey(byte? portNumber, byte? targetID)
        {
            if (!portNumber.HasValue || !targetID.HasValue)
            {
                return string.Empty;
            }

            return $"{portNumber.Value}|{targetID.Value}";
        }

        #endregion
    }
}
