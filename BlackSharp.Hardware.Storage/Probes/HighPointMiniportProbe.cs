// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Extensions;
using BlackSharp.Core.Interop.Windows.Enums;
using BlackSharp.Core.Utilities;
using BlackSharp.Hardware.Storage.Constants;
using BlackSharp.Hardware.Storage.Core;
using BlackSharp.Hardware.Storage.Devices;
using BlackSharp.Hardware.Storage.Interop;
using Microsoft.Win32.SafeHandles;
using System.Runtime.InteropServices;
using System.Text;
using OS = BlackSharp.Core.Platform.OperatingSystem;

namespace BlackSharp.Hardware.Storage.Probes
{
    /// <summary>
    /// Discovers high point miniport entries exposed by the system.
    /// </summary>
    internal static class HighPointMiniportProbe
    {
        #region Public

        /// <summary>
        /// Attempts to populate.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="ioControl">The I/O control used by the operation.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        public static bool TryPopulate(StorageDevice device, IStorageIoControl ioControl)
        {
            if (device == null || ioControl == null || !OS.IsWindows())
            {
                return false;
            }

            using (var session = new HighPointMiniportSession(ioControl))
            {
                return session.TryPopulate(device);
            }
        }

        #endregion

        #region Nested Types

        /// <summary>
        /// Provides the high point miniport session implementation used by the hardware monitoring system.
        /// </summary>
        internal sealed class HighPointMiniportSession : IDisposable
        {
            #region Constructor

            /// <summary>
            /// Initializes a new instance of the <see cref="HighPointMiniportSession"/> class.
            /// </summary>
            /// <param name="ioControl">The I/O control used by the operation.</param>
            public HighPointMiniportSession(IStorageIoControl ioControl)
            {
                _ioControl      = ioControl;
                _directPortPath = string.Empty;
            }

            #endregion

            #region Fields

            /// <summary>
            /// Defines the fixed I/O control SCSI miniport value used by this component.
            /// </summary>
            private const uint IoControlScsiMiniport = 0x0004D008U;

            /// <summary>
            /// Defines the fixed hpt IOCTL base value used by this component.
            /// </summary>
            private const uint HptIoctlBase = 0x03702400U;

            /// <summary>
            /// Defines the fixed hpt IOCTL get version value used by this component.
            /// </summary>
            private const uint HptIoctlGetVersion = HptIoctlBase + 0U * 4U;

            /// <summary>
            /// Defines the expected size of hpt IOCTL get controller count.
            /// </summary>
            private const uint HptIoctlGetControllerCount = HptIoctlBase + 1U * 4U;

            /// <summary>
            /// Defines the fixed hpt IOCTL get controller info value used by this component.
            /// </summary>
            private const uint HptIoctlGetControllerInfo = HptIoctlBase + 2U * 4U;

            /// <summary>
            /// Defines the fixed hpt IOCTL get device info value used by this component.
            /// </summary>
            private const uint HptIoctlGetDeviceInfo = HptIoctlBase + 5U * 4U;

            /// <summary>
            /// Defines the fixed hpt IOCTL ide pass through value used by this component.
            /// </summary>
            private const uint HptIoctlIdePassThrough = HptIoctlBase + 24U * 4U;

            /// <summary>
            /// Defines the fixed hpt IOCTL get device info V 2 value used by this component.
            /// </summary>
            private const uint HptIoctlGetDeviceInfoV2 = HptIoctlBase + 33U * 4U;

            /// <summary>
            /// Defines the fixed hpt IOCTL get device info V 3 value used by this component.
            /// </summary>
            private const uint HptIoctlGetDeviceInfoV3 = HptIoctlBase + 46U * 4U;

            /// <summary>
            /// Defines the fixed hpt IOCTL get controller info V 2 value used by this component.
            /// </summary>
            private const uint HptIoctlGetControllerInfoV2 = HptIoctlBase + 47U * 4U;

            /// <summary>
            /// Defines the fixed hpt IOCTL get controller info V 3 value used by this component.
            /// </summary>
            private const uint HptIoctlGetControllerInfoV3 = HptIoctlBase + 54U * 4U;

            /// <summary>
            /// Defines the fixed hpt IOCTL get device info V 4 value used by this component.
            /// </summary>
            private const uint HptIoctlGetDeviceInfoV4 = HptIoctlBase + 55U * 4U;

            /// <summary>
            /// Defines the fixed hpt IOCTL SCSI pass through value used by this component.
            /// </summary>
            private const uint HptIoctlScsiPassThrough = HptIoctlBase + 59U * 4U;

            /// <summary>
            /// Defines the fixed hpt IOCTL get physical devices value used by this component.
            /// </summary>
            private const uint HptIoctlGetPhysicalDevices = HptIoctlBase + 60U * 4U;

            /// <summary>
            /// Defines the fixed hpt IOCTL ide pass through V 2 value used by this component.
            /// </summary>
            private const uint HptIoctlIdePassThroughV2 = HptIoctlBase + 66U * 4U;

            /// <summary>
            /// Defines the expected size of hpt wrapped header size.
            /// </summary>
            private const int HptWrappedHeaderSize = 36;

            /// <summary>
            /// Defines the expected size of hpt srb header length.
            /// </summary>
            private const int HptSrbHeaderLength = 28;

            /// <summary>
            /// Defines the maximum duration allowed for hpt miniport timeout seconds.
            /// </summary>
            private const int HptMiniportTimeoutSeconds = 20;

            /// <summary>
            /// Defines the fixed hpt max SCSI ports value used by this component.
            /// </summary>
            private const int HptMaxScsiPorts = 128;

            /// <summary>
            /// Defines the fixed hpt srb signature value used by this component.
            /// </summary>
            private const string HptSrbSignature = "HPT-CTRL";

            /// <summary>
            /// Stores the I/O control state associated with this instance.
            /// </summary>
            private readonly IStorageIoControl _ioControl;

            /// <summary>
            /// Stores the direct port handle state associated with this instance.
            /// </summary>
            private SafeFileHandle _directPortHandle;

            /// <summary>
            /// Stores the direct port path state associated with this instance.
            /// </summary>
            private string _directPortPath;

            /// <summary>
            /// Stores the last direct IOCTL error state associated with this instance.
            /// </summary>
            private int _lastDirectIoctlError;

            #endregion

            #region Public

            /// <inheritdoc/>
            public void Dispose()
            {
                CloseDirectPort();
            }

            /// <summary>
            /// Attempts to populate.
            /// </summary>
            /// <param name="device">The device involved in the operation.</param>
            /// <returns>
            /// <see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.
            /// </returns>
            public bool TryPopulate(StorageDevice device)
            {
                if (device == null)
                {
                    return false;
                }

                try
                {
                    // HighPoint management commands use a controller-level direct port rather than the disk handle supplied by enumeration.
                    if (!EnsureDirectPort(device))
                    {
                        device.ProbeTrace.Add($"HighPoint miniport: HighPoint direct IOCTL port is not available (lastError={_lastDirectIoctlError}).");

                        return false;
                    }

                    var version         = DirectGetVersion();
                    var controllerCount = DirectGetControllerCount();

                    device.ProbeTrace.Add($"HighPoint miniport: HighPoint direct IOCTL port='{_directPortPath}', version=0x{version:X8}, controllers={controllerCount}.");

                    if (version == 0U || controllerCount < 0)
                    {
                        device.ProbeTrace.Add("HighPoint miniport: HighPoint direct IOCTL interface was opened, but the runtime command path is not usable for this controller/driver instance.");
                    }

                    bool success = false;

                    // Controller metadata is useful even when subsequent physical-disk commands are unavailable.
                    if (controllerCount > 0)
                    {
                        success |= TryPopulateControllerInfo(device, 0);
                    }

                    var ids = new uint[128];

                    var deviceCount = DirectGetPhysicalDevices(ids, ids.Length);

                    if (deviceCount < 0)
                    {
                        device.ProbeTrace.Add($"HighPoint miniport: HighPoint physical device query failed with {deviceCount}.");
                    }

                    if (deviceCount > 0)
                    {
                        device.ProbeTrace.Add($"HighPoint miniport: HighPoint physical devices reported={deviceCount}.");

                        if (string.IsNullOrWhiteSpace(device.Controller.Kind))
                        {
                            device.Controller.Kind = StorageTextConstants.HighPoint;
                        }

                        if (TryFindDeviceIDForStorageDevice(device, ids, deviceCount, out var selectedDeviceID))
                        {
                            device.ProbeTrace.Add($"HighPoint miniport: HighPoint selected physical device id={selectedDeviceID} for this storage device.");

                            if (TryPopulateDeviceInfo(device, selectedDeviceID))
                            {
                                success = true;
                            }

                            if (!HasUsefulDeviceIdentity(device) || !device.SupportsSmart)
                            {
                                ProbePassThrough(device, new[] { selectedDeviceID }, 1);

                                if (HasUsefulDeviceIdentity(device) || device.SupportsSmart)
                                {
                                    success = true;
                                }
                            }
                        }
                        else
                        {
                            device.ProbeTrace.Add("HighPoint miniport: HighPoint could not map this StorageDevice to one unique physical device; skipping direct identity/SMART assignment to avoid copying the wrong disk data.");
                        }
                    }

                    if (success)
                    {
                        if (device.Controller.Family == StorageControllerFamily.Unknown)
                        {
                            device.Controller.Family = StorageControllerFamily.RocketRaid;
                        }

                        if (device.TransportKind == StorageTransportKind.Unknown)
                        {
                            device.TransportKind = StorageTransportKind.Raid;
                        }

                        device.ProbeTrace.Add("HighPoint miniport: HighPoint probe produced controller data.");

                        return true;
                    }

                    device.ProbeTrace.Add("HighPoint miniport: HighPoint direct IOCTL path resolved but no matching device/controller data was obtained.");

                    return false;
                }
                finally
                {
                    CloseDirectPort();
                }
            }

            #endregion

            #region Internal

            /// <summary>
            /// Determines whether useful device identity.
            /// </summary>
            /// <param name="device">The device involved in the operation.</param>
            /// <returns>
            /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
            /// </returns>
            internal static bool HasUsefulDeviceIdentity(StorageDevice device)
            {
                return !string.IsNullOrWhiteSpace(device.ProductName)
                    || !string.IsNullOrWhiteSpace(device.SerialNumber)
                    || device.DiskSizeBytes.GetValueOrDefault() > 0;
            }

            /// <summary>
            /// Processes decode swapped words for the high point miniport session component.
            /// </summary>
            /// <param name="words">The words used by the operation.</param>
            /// <returns>The value produced by decode swapped words.</returns>
            internal static string DecodeSwappedWords(ushort[] words)
            {
                if (words == null)
                {
                    return string.Empty;
                }

                var bytes = new byte[words.Length * 2];

                for (int i = 0; i < words.Length; ++i)
                {
                    bytes.WriteUInt16BigEndian(i * 2, words[i]);
                }

                return StringUtilities.TrimNullPadding(Encoding.ASCII.GetString(bytes));
            }

            /// <summary>
            /// Processes decode ascii for the high point miniport session component.
            /// </summary>
            /// <param name="data">The raw data to process.</param>
            /// <returns>The value produced by decode ascii.</returns>
            internal static string DecodeAscii(byte[] data)
            {
                if (data == null)
                {
                    return string.Empty;
                }

                int end = 0;

                while (end < data.Length && data[end] != 0)
                {
                    ++end;
                }

                return StringUtilities.TrimNullPadding(Encoding.ASCII.GetString(data, 0, end));
            }

            /// <summary>
            /// Attempts to populate controller info.
            /// </summary>
            /// <param name="device">The device involved in the operation.</param>
            /// <param name="controllerID">The controller ID used by the operation.</param>
            /// <returns>
            /// <see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.
            /// </returns>
            internal bool TryPopulateControllerInfo(StorageDevice device, int controllerID)
            {
                if (DirectGetControllerInfoV3(controllerID, out var infoV3) == 0)
                {
                    ApplyControllerInfo(device, infoV3.ProductID, infoV3.VendorID, infoV3.NumBuses);

                    return true;
                }

                if (DirectGetControllerInfoV2(controllerID, out var infoV2) == 0)
                {
                    ApplyControllerInfo(device, infoV2.ProductID, infoV2.VendorID, 0);

                    return true;
                }

                if (DirectGetControllerInfo(controllerID, out var info) == 0)
                {
                    ApplyControllerInfo(device, info.ProductID, info.VendorID, info.NumBuses);

                    return true;
                }

                return false;
            }

            /// <summary>
            /// Applies controller info.
            /// </summary>
            /// <param name="device">The device involved in the operation.</param>
            /// <param name="productBytes">The product bytes used by the operation.</param>
            /// <param name="vendorBytes">The vendor bytes used by the operation.</param>
            /// <param name="busCount">The bus count used by the operation.</param>
            internal void ApplyControllerInfo(StorageDevice device, byte[] productBytes, byte[] vendorBytes, byte busCount)
            {
                var product = DecodeAscii(productBytes);
                var vendor  = DecodeAscii(vendorBytes);

                // Prefer miniport product data for controller identity but retain metadata discovered earlier.
                if (!string.IsNullOrWhiteSpace(product))
                {
                    device.Controller.Name = product;

                    if (string.IsNullOrWhiteSpace(device.Controller.Kind))
                    {
                        device.Controller.Kind = product;
                    }
                }

                if (!string.IsNullOrWhiteSpace(vendor) && string.IsNullOrWhiteSpace(device.VendorName))
                {
                    device.VendorName = vendor;
                }

                // Record even partial replies because bus count and raw identity help diagnose controller variants.
                if (!string.IsNullOrWhiteSpace(vendor) || !string.IsNullOrWhiteSpace(product))
                {
                    device.ProbeTrace.Add($"HighPoint miniport: HighPoint controller vendor='{vendor}', product='{product}', buses={busCount}.");
                }
            }

            /// <summary>
            /// Attempts to populate device info.
            /// </summary>
            /// <param name="device">The device involved in the operation.</param>
            /// <param name="deviceID">The device ID involved in the operation.</param>
            /// <returns>
            /// <see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.
            /// </returns>
            internal bool TryPopulateDeviceInfo(StorageDevice device, uint deviceID)
            {
                if (!TryGetDeviceInfoSnapshot(deviceID, out var snapshot))
                {
                    return false;
                }

                ApplyLogicalDeviceInfo(device, snapshot);

                return true;
            }

            /// <summary>
            /// Attempts to find device ID for storage device.
            /// </summary>
            /// <param name="device">The device involved in the operation.</param>
            /// <param name="ids">The IDs used by the operation.</param>
            /// <param name="count">The number of entries to process.</param>
            /// <param name="deviceID">When this method returns, contains the device ID result.</param>
            /// <returns>
            /// <see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.
            /// </returns>
            internal bool TryFindDeviceIDForStorageDevice(StorageDevice device, uint[] ids, int count, out uint deviceID)
            {
                deviceID = 0U;

                if (ids == null || count <= 0)
                {
                    return false;
                }

                var snapshots = new List<HighPointDeviceInfoSnapshot>();

                int  nonZeroDeviceIDs = 0;
                uint onlyDeviceID     = 0U;

                // Count nonzero HighPoint device identifiers while retaining the sole member for controllers without slot metadata.
                for (int i = 0; i < count && i < ids.Length; ++i)
                {
                    uint candidateID = ids[i];

                    if (candidateID == 0U)
                    {
                        continue;
                    }

                    ++nonZeroDeviceIDs;
                    onlyDeviceID = candidateID;

                    if (TryGetDeviceInfoSnapshot(candidateID, out var snapshot))
                    {
                        snapshots.Add(snapshot);
                    }
                }

                if (nonZeroDeviceIDs == 1)
                {
                    deviceID = onlyDeviceID;

                    return true;
                }

                if (device != null && snapshots.Count > 0)
                {
                    if (device.Scsi.PathID.HasValue && device.Scsi.TargetID.HasValue)
                    {
                        var pathID   = device.Scsi.PathID.Value;
                        var targetID = device.Scsi.TargetID.Value;

                        if (TryFindUniqueSnapshot(snapshots, s => s.HasLogicalAddress && s.VBusID == pathID && s.LogicalTargetID == targetID, out var matchedByLogicalAddress))
                        {
                            deviceID = matchedByLogicalAddress.DeviceID;

                            return true;
                        }

                        if (TryFindUniqueSnapshot(snapshots, s => s.HasDeviceAddress && s.PathID == pathID && s.TargetID == targetID, out var matchedByPhysicalAddress))
                        {
                            deviceID = matchedByPhysicalAddress.DeviceID;

                            return true;
                        }
                    }

                    if (device.Scsi.TargetID.HasValue)
                    {
                        var targetID = device.Scsi.TargetID.Value;

                        if (TryFindUniqueSnapshot(snapshots, s => s.HasLogicalAddress && s.LogicalTargetID == targetID, out var matchedByLogicalTarget))
                        {
                            deviceID = matchedByLogicalTarget.DeviceID;

                            return true;
                        }

                        if (TryFindUniqueSnapshot(snapshots, s => s.HasDeviceAddress && s.TargetID == targetID, out var matchedByPhysicalTarget))
                        {
                            deviceID = matchedByPhysicalTarget.DeviceID;

                            return true;
                        }
                    }

                    if (!string.IsNullOrWhiteSpace(device.SerialNumber))
                    {
                        var serial = NormalizeIdentityString(device.SerialNumber);

                        if (TryFindUniqueSnapshot(snapshots, s => NormalizeIdentityString(s.Serial).Equals(serial, StringComparison.OrdinalIgnoreCase), out var matchedBySerial))
                        {
                            deviceID = matchedBySerial.DeviceID;

                            return true;
                        }
                    }

                    if (!string.IsNullOrWhiteSpace(device.ProductName))
                    {
                        var product = NormalizeIdentityString(device.ProductName);

                        if (TryFindUniqueSnapshot(snapshots, s => NormalizeIdentityString(s.Model).Equals(product, StringComparison.OrdinalIgnoreCase), out var matchedByModel))
                        {
                            deviceID = matchedByModel.DeviceID;

                            return true;
                        }
                    }
                }

                if (count == 1 && ids[0] != 0U)
                {
                    deviceID = ids[0];

                    return true;
                }

                return false;
            }

            /// <summary>
            /// Attempts to get device info snapshot.
            /// </summary>
            /// <param name="deviceID">The device ID involved in the operation.</param>
            /// <param name="snapshot">When this method returns, contains the snapshot result.</param>
            /// <returns>
            /// <see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.
            /// </returns>
            internal bool TryGetDeviceInfoSnapshot(uint deviceID, out HighPointDeviceInfoSnapshot snapshot)
            {
                // Fetch the controller inventory once and validate every embedded offset before exposing a device record.
                if (DirectGetDeviceInfoV4(deviceID, out var infoV4) == 0)
                {
                    snapshot                   = CreateDeviceInfoSnapshot(deviceID, infoV4.Type, infoV4.Capacity, infoV4.Device);
                    snapshot.HasLogicalAddress = infoV4.TargetID != 0xFF;
                    snapshot.VBusID            = infoV4.VBusID;
                    snapshot.LogicalTargetID   = infoV4.TargetID;

                    return true;
                }

                if (DirectGetDeviceInfoV3(deviceID, out var infoV3) == 0)
                {
                    snapshot                   = CreateDeviceInfoSnapshot(deviceID, infoV3.Type, infoV3.Capacity, infoV3.Device);
                    snapshot.HasLogicalAddress = infoV3.TargetID != 0xFF;
                    snapshot.VBusID            = infoV3.VBusID;
                    snapshot.LogicalTargetID   = infoV3.TargetID;

                    return true;
                }

                if (DirectGetDeviceInfoV2(deviceID, out var infoV2) == 0)
                {
                    snapshot = CreateDeviceInfoSnapshot(deviceID, infoV2.Type, infoV2.Capacity, infoV2.Device);

                    return true;
                }

                if (DirectGetDeviceInfo(deviceID, out var info) == 0)
                {
                    snapshot = CreateDeviceInfoSnapshot(deviceID, info.Type, info.Capacity, info.Device);

                    return true;
                }

                snapshot = default;

                return false;
            }

            /// <summary>
            /// Creates device info snapshot.
            /// </summary>
            /// <param name="deviceID">The device ID involved in the operation.</param>
            /// <param name="type">The type used by the operation.</param>
            /// <param name="capacity">The capacity used by the operation.</param>
            /// <param name="info">The info used by the operation.</param>
            /// <returns>A new device info snapshot instance.</returns>
            internal static HighPointDeviceInfoSnapshot CreateDeviceInfoSnapshot(
                uint deviceID,
                byte type,
                ulong capacity,
                HPT_DEVICE_INFO info)
            {
                return CreateDeviceInfoSnapshot(
                    deviceID,
                    type,
                    capacity,
                    info.ControllerID,
                    info.PathID,
                    info.TargetID,
                    info.IdentifyData);
            }

            /// <summary>
            /// Creates device info snapshot.
            /// </summary>
            /// <param name="deviceID">The device ID involved in the operation.</param>
            /// <param name="type">The type used by the operation.</param>
            /// <param name="capacity">The capacity used by the operation.</param>
            /// <param name="info">The info used by the operation.</param>
            /// <returns>A new device info snapshot instance.</returns>
            internal static HighPointDeviceInfoSnapshot CreateDeviceInfoSnapshot(
                uint deviceID,
                byte type,
                ulong capacity,
                HPT_DEVICE_INFO_V2 info)
            {
                return CreateDeviceInfoSnapshot(
                    deviceID,
                    type,
                    capacity,
                    info.ControllerID,
                    info.PathID,
                    info.TargetID,
                    info.IdentifyData);
            }

            /// <summary>
            /// Normalizes identity string.
            /// </summary>
            /// <param name="value">The value to use for normalize identity string.</param>
            /// <returns>The normalized identity string value.</returns>
            internal static string NormalizeIdentityString(string value)
            {
                if (string.IsNullOrWhiteSpace(value))
                {
                    return string.Empty;
                }

                return StringUtilities.TrimNullPadding(value).Replace(" ", string.Empty);
            }

            /// <summary>
            /// Applies logical device info.
            /// </summary>
            /// <param name="device">The device involved in the operation.</param>
            /// <param name="info">The info used by the operation.</param>
            internal void ApplyLogicalDeviceInfo(StorageDevice device, HighPointDeviceInfoSnapshot info)
            {
                // Logical-device metadata is authoritative for arrays but should not erase identity obtained from a physical disk.
                if (!string.IsNullOrWhiteSpace(info.Model))
                {
                    device.ProductName = info.Model;

                    if (string.IsNullOrWhiteSpace(device.DisplayName) || device.DisplayName.Equals(StorageTextConstants.UnknownDisk, StringComparison.OrdinalIgnoreCase))
                    {
                        device.DisplayName = info.Model;
                    }
                }

                if (!string.IsNullOrWhiteSpace(info.Serial))
                {
                    device.SerialNumber = info.Serial;
                }

                if (!string.IsNullOrWhiteSpace(info.Firmware))
                {
                    device.ProductRevision = info.Firmware;
                }

                if (info.Capacity > 0 && device.DiskSizeBytes.GetValueOrDefault() == 0)
                {
                    device.DiskSizeBytes = info.Capacity;
                }

                if (device.TransportKind == StorageTransportKind.Unknown)
                {
                    device.TransportKind = StorageTransportKind.Raid;
                }

                if (device.Controller.Family == StorageControllerFamily.Unknown)
                {
                    device.Controller.Family = StorageControllerFamily.RocketRaid;
                }

                if (string.IsNullOrWhiteSpace(device.Controller.Kind))
                {
                    device.Controller.Kind = StorageTextConstants.HighPoint;
                }

                device.ProbeTrace.Add($"HighPoint miniport: HighPoint device info id={info.DeviceID}, type={info.Type}, controller={info.ControllerID}, path={info.PathID}, target={info.TargetID}, vbus={info.VBusID}, osTarget={info.LogicalTargetID}, model='{info.Model}', serial='{info.Serial}'.");
            }

            /// <summary>
            /// Probes pass through.
            /// </summary>
            /// <param name="device">The device involved in the operation.</param>
            /// <param name="ids">The IDs used by the operation.</param>
            /// <param name="count">The number of entries to process.</param>
            internal void ProbePassThrough(StorageDevice device, uint[] ids, int count)
            {
                // Try the controller transports in compatibility order and keep the first structurally valid identity response.
                for (int i = 0; i < count; ++i)
                {
                    uint deviceID = ids[i];

                    if (deviceID == 0)
                    {
                        continue;
                    }

                    bool nvme = false;

                    var identified = TryIdentifyViaIdePassThroughV2(device, deviceID)
                                  || TryIdentifyViaIdePassThrough(device, deviceID);

                    var smart = TryReadSmartViaIdePassThroughV2(device, deviceID)
                             || TryReadSmartViaIdePassThrough(device, deviceID);

                    if (!HasUsefulDeviceIdentity(device) || !device.SupportsSmart)
                    {
                        nvme = TryPopulateViaNvmePassThrough(device, deviceID);
                    }

                    var inquiry = TryInquiryViaScsiPassThrough(device, deviceID);

                    inquiry |= TryInquirySerialViaScsiPassThrough(device, deviceID);
                    inquiry |= TryDeviceIDViaScsiPassThrough(device, deviceID);

                    var capacity = TryCapacityViaScsiPassThrough(device, deviceID);

                    if (identified || smart || inquiry || nvme || capacity)
                    {
                        device.ProbeTrace.Add($"HighPoint miniport: HighPoint passthrough probing succeeded for id {deviceID} (identify={identified}, smart={smart}, inquiry={inquiry}, nvme={nvme}, capacity={capacity}).");

                        return;
                    }
                }
            }

            /// <summary>
            /// Processes direct get physical devices for the high point miniport session component.
            /// </summary>
            /// <param name="ids">The IDs used by the operation.</param>
            /// <param name="maxCount">The max count used by the operation.</param>
            /// <returns>The value produced by direct get physical devices.</returns>
            internal int DirectGetPhysicalDevices(uint[] ids, int maxCount)
            {
                // The miniport returns a count followed by 32-bit physical-device IDs. Bound both the
                // requested count and output copy to caller-provided storage.
                if (ids == null || maxCount <= 0 || !EnsureDirectPort(null))
                {
                    return -1;
                }

                var boundedMaxCount = Math.Min(maxCount, ids.Length);

                var input  = BitConverter.GetBytes(boundedMaxCount);
                var output = new byte[4 + boundedMaxCount * 4];

                var status = ExecuteHptMiniportCommand(_directPortHandle, HptIoctlGetPhysicalDevices, input, output);

                if (status != 0 || output.Length < 4)
                {
                    return -1;
                }

                var count = BitConverter.ToInt32(output, 0);

                if (count < 0)
                {
                    return -1;
                }

                var copyCount = Math.Min(count, boundedMaxCount);

                for (int i = 0; i < copyCount; ++i)
                {
                    ids[i] = output.ToUInt32LittleEndian(4 + i * 4);
                }

                return copyCount;
            }

            /// <summary>
            /// Processes direct SCSI pass through for the high point miniport session component.
            /// </summary>
            /// <param name="inBuffer">The in buffer used by the operation.</param>
            /// <param name="inSize">The in size used by the operation.</param>
            /// <param name="outBuffer">The out buffer used by the operation.</param>
            /// <param name="outSize">The out size used by the operation.</param>
            /// <returns>The value produced by direct SCSI pass through.</returns>
            internal int DirectScsiPassThrough(IntPtr inBuffer, uint inSize, IntPtr outBuffer, uint outSize)
            {
                if (inBuffer == IntPtr.Zero || outBuffer == IntPtr.Zero || inSize == 0 || outSize == 0 || inSize > int.MaxValue || outSize > int.MaxValue || !EnsureDirectPort(null))
                {
                    return -1;
                }

                var input  = new byte[(int)inSize];
                var output = new byte[(int)outSize];

                Marshal.Copy(inBuffer, input, 0, input.Length);

                var status = ExecuteHptMiniportCommand(_directPortHandle, HptIoctlScsiPassThrough, input, output);

                if (status != 0)
                {
                    return status;
                }

                Marshal.Copy(output, 0, outBuffer, output.Length);

                return 0;
            }

            /// <summary>
            /// Processes direct NVMe pass through for the high point miniport session component.
            /// </summary>
            /// <param name="inBuffer">The in buffer used by the operation.</param>
            /// <param name="inSize">The in size used by the operation.</param>
            /// <param name="outBuffer">The out buffer used by the operation.</param>
            /// <param name="outSize">The out size used by the operation.</param>
            /// <returns>The value produced by direct NVMe pass through.</returns>
            internal int DirectNvmePassThrough(IntPtr inBuffer, uint inSize, IntPtr outBuffer, uint outSize)
            {
                return -1;
            }

            /// <summary>
            /// Processes direct ide pass through core for the high point miniport session component.
            /// </summary>
            /// <param name="header">The header used by the operation.</param>
            /// <param name="useV2">The use V 2 used by the operation.</param>
            /// <returns>The value produced by direct ide pass through core.</returns>
            internal int DirectIdePassThroughCore(IntPtr header, bool useV2)
            {
                // V1 and V2 headers differ in size but carry the same sector-count semantics. Marshal
                // the selected header together with its 512-byte sectors for the direct miniport call.
                if (header == IntPtr.Zero || !EnsureDirectPort(null))
                {
                    return -1;
                }

                int headerSize = useV2
                    ? Marshal.SizeOf<HPT_IDE_PASS_THROUGH_HEADER_V2>()
                    : Marshal.SizeOf<HPT_IDE_PASS_THROUGH_HEADER>();

                int sectorTransferCount = useV2
                    ? Marshal.PtrToStructure<HPT_IDE_PASS_THROUGH_HEADER_V2>(header).SectorTransferCount
                    : Marshal.PtrToStructure<HPT_IDE_PASS_THROUGH_HEADER>(header).SectorTransferCount;

                int transferLength = Math.Max(0, sectorTransferCount) * 512;
                int bufferLength   = headerSize + transferLength;

                var buffer = new byte[bufferLength];

                Marshal.Copy(header, buffer, 0, buffer.Length);

                var output = new byte[buffer.Length];

                var status = ExecuteHptMiniportCommand(_directPortHandle, useV2 ? HptIoctlIdePassThroughV2 : HptIoctlIdePassThrough, buffer, output);

                if (status != 0)
                {
                    return status;
                }

                Marshal.Copy(output, 0, header, output.Length);

                return 0;
            }

            #endregion

            #region Private

            /// <summary>
            /// Creates device info snapshot.
            /// </summary>
            /// <param name="deviceID">The device identifier.</param>
            /// <param name="type">The type used by the operation.</param>
            /// <param name="capacity">The capacity used by the operation.</param>
            /// <param name="controllerID">The controller identifier.</param>
            /// <param name="pathID">The path identifier.</param>
            /// <param name="targetID">The target identifier.</param>
            /// <param name="identifyData">The identify data used by the operation.</param>
            /// <returns>A new device info snapshot instance.</returns>
            private static HighPointDeviceInfoSnapshot CreateDeviceInfoSnapshot(
                uint deviceID,
                byte type,
                ulong capacity,
                byte controllerID,
                byte pathID,
                byte targetID,
                HPT_IDENTIFY_DATA2 identifyData)
            {
                return new HighPointDeviceInfoSnapshot
                {
                    DeviceID         = deviceID,
                    Type             = type,
                    Capacity         = capacity,
                    HasDeviceAddress = true,
                    ControllerID     = controllerID,
                    PathID           = pathID,
                    TargetID         = targetID,
                    Model            = DecodeSwappedWords(identifyData.ModelNumber),
                    Serial           = DecodeSwappedWords(identifyData.SerialNumber),
                    Firmware         = DecodeSwappedWords(identifyData.FirmwareRevision),
                };
            }

            /// <summary>
            /// Attempts to find unique snapshot.
            /// </summary>
            /// <param name="snapshots">The snapshots used by the operation.</param>
            /// <param name="predicate">The condition used to select matching entries.</param>
            /// <param name="match">When this method returns, contains the match result.</param>
            /// <returns>
            /// <see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.
            /// </returns>
            private static bool TryFindUniqueSnapshot(List<HighPointDeviceInfoSnapshot> snapshots, Func<HighPointDeviceInfoSnapshot, bool> predicate, out HighPointDeviceInfoSnapshot match)
            {
                match = default;

                bool found = false;

                // Search every snapshot and succeed only when exactly one item satisfies the predicate.
                for (int i = 0; i < snapshots.Count; ++i)
                {
                    if (!predicate(snapshots[i]))
                    {
                        continue;
                    }

                    if (found)
                    {
                        match = default;

                        return false;
                    }

                    match = snapshots[i];
                    found = true;
                }

                return found;
            }

            /// <summary>
            /// Attempts to populate VIA NVMe pass through.
            /// </summary>
            /// <param name="device">The device involved in the operation.</param>
            /// <param name="deviceID">The device ID involved in the operation.</param>
            /// <returns>
            /// <see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.
            /// </returns>
            private bool TryPopulateViaNvmePassThrough(StorageDevice device, uint deviceID)
            {
                // Use the HighPoint NVMe path to enrich the device snapshot only after the returned identify payload passes structural checks.
                bool success = false;

                if (TryNvmeIdentifyController(device, deviceID))
                {
                    success = true;
                }

                if (TryNvmeIdentifyNamespace(device, deviceID))
                {
                    success = true;
                }

                if (TryNvmeReadSmartLog(device, deviceID))
                {
                    success = true;
                }

                if (success)
                {
                    if (device.TransportKind == StorageTransportKind.Unknown)
                    {
                        device.TransportKind = StorageTransportKind.Nvme;
                    }

                    if (device.Controller.Family == StorageControllerFamily.Unknown)
                    {
                        device.Controller.Family = StorageControllerFamily.RocketRaid;
                    }

                    if (string.IsNullOrWhiteSpace(device.Controller.Kind))
                    {
                        device.Controller.Kind = "HighPoint NVMe";
                    }
                }

                return success;
            }

            /// <summary>
            /// Attempts to NVMe identify controller.
            /// </summary>
            /// <param name="device">The device involved in the operation.</param>
            /// <param name="deviceID">The device ID involved in the operation.</param>
            /// <returns>
            /// <see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.
            /// </returns>
            private bool TryNvmeIdentifyController(StorageDevice device, uint deviceID)
            {
                return TryNvmeIdentify(
                    device,
                    deviceID,
                    0U,
                    1U,
                    (target, data) =>
                    {
                        target.Nvme.IdentifyControllerData = data;

                        NvmeProbeUtil.ApplyIdentifyControllerStrings(target, data);
                    });
            }

            /// <summary>
            /// Attempts to NVMe identify namespace.
            /// </summary>
            /// <param name="device">The device involved in the operation.</param>
            /// <param name="deviceID">The device ID involved in the operation.</param>
            /// <returns>
            /// <see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.
            /// </returns>
            private bool TryNvmeIdentifyNamespace(StorageDevice device, uint deviceID)
            {
                return TryNvmeIdentify(
                    device,
                    deviceID,
                    1U,
                    0U,
                    (target, data) =>
                    {
                        target.Nvme.IdentifyNamespaceData = data;

                        NvmeNamespaceParser.ApplyNamespaceData(target, data);
                    });
            }

            /// <summary>
            /// Attempts to NVMe identify.
            /// </summary>
            /// <param name="device">The device involved in the operation.</param>
            /// <param name="deviceID">The device identifier.</param>
            /// <param name="namespaceID">The namespace identifier.</param>
            /// <param name="parameter">The parameter used by the operation.</param>
            /// <param name="applyData">The apply data used by the operation.</param>
            /// <returns>
            /// <see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.
            /// </returns>
            private bool TryNvmeIdentify(
                StorageDevice device,
                uint deviceID,
                uint namespaceID,
                uint parameter,
                Action<StorageDevice, byte[]> applyData)
            {
                if (!TryNvmePassThrough(deviceID, namespaceID, 6U, BufferSizeConstants.Size4K, parameter, 0U, out var data))
                {
                    return false;
                }

                applyData(device, data);

                return data != null && data.Length >= BufferSizeConstants.Size4K;
            }

            /// <summary>
            /// Attempts to NVMe read SMART log.
            /// </summary>
            /// <param name="device">The device involved in the operation.</param>
            /// <param name="deviceID">The device ID involved in the operation.</param>
            /// <returns>
            /// <see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.
            /// </returns>
            private bool TryNvmeReadSmartLog(StorageDevice device, uint deviceID)
            {
                if (!TryNvmePassThrough(deviceID, 0xFFFFFFFFU, 2U, 512, 2U, 0U, out var data))
                {
                    return false;
                }

                device.Nvme.SmartLogData = data;

                NvmeSmartLogParser.ApplySmartLog(device, data);

                device.SupportsSmart = data != null && data.Length >= 512;

                return device.SupportsSmart;
            }

            /// <summary>
            /// Attempts to NVMe pass through.
            /// </summary>
            /// <param name="deviceID">The device ID involved in the operation.</param>
            /// <param name="namespaceID">The namespace ID used by the operation.</param>
            /// <param name="operationCode">The operation code used by the operation.</param>
            /// <param name="requestedLength">The requested length used by the operation.</param>
            /// <param name="parameter0">The parameter 0 used by the operation.</param>
            /// <param name="parameter1">The parameter 1 used by the operation.</param>
            /// <param name="data">When this method returns, contains the data result.</param>
            /// <returns>
            /// <see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.
            /// </returns>
            private bool TryNvmePassThrough(uint deviceID, uint namespaceID, uint operationCode, int requestedLength, uint parameter0, uint parameter1, out byte[] data)
            {
                // Construct the vendor NVMe command buffer with controller-specific alignment and accept data only when the miniport reports the full transfer.
                data = null;

                var request = new byte[76];

                request.WriteUInt32LittleEndian(0, deviceID);

                request[4] = 1;
                request[8] = (byte)operationCode;

                request.WriteUInt32LittleEndian(12, namespaceID          );
                request.WriteUInt32LittleEndian(44, (uint)requestedLength);
                request.WriteUInt32LittleEndian(48, parameter0           );
                request.WriteUInt32LittleEndian(52, parameter1           );
                request.WriteUInt32LittleEndian(72, 100U                 );

                var response = new byte[4108];

                var requestHandle  = GCHandle.Alloc(request , GCHandleType.Pinned);
                var responseHandle = GCHandle.Alloc(response, GCHandleType.Pinned);

                try
                {
                    if (DirectNvmePassThrough(requestHandle.AddrOfPinnedObject(), (uint)request.Length, responseHandle.AddrOfPinnedObject(), (uint)response.Length) != 0)
                    {
                        return false;
                    }
                }
                finally
                {
                    responseHandle.Free();
                    requestHandle.Free();
                }

                var copyLength = Math.Min(requestedLength, Math.Max(0, response.Length - 12));

                if (copyLength <= 0)
                {
                    return false;
                }

                data = new byte[copyLength];

                Buffer.BlockCopy(response, 12, data, 0, copyLength);

                return true;
            }

            /// <summary>
            /// Attempts to identify VIA ide pass through.
            /// </summary>
            /// <param name="device">The device involved in the operation.</param>
            /// <param name="deviceID">The device ID involved in the operation.</param>
            /// <returns>
            /// <see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.
            /// </returns>
            private bool TryIdentifyViaIdePassThrough(StorageDevice device, uint deviceID)
            {
                // Build the original HighPoint task-file header and reserve the trailing 512-byte IDENTIFY sector.
                var headerSize = Marshal.SizeOf<HPT_IDE_PASS_THROUGH_HEADER>();
                var buffer     = new byte[headerSize + 512];

                var header = new HPT_IDE_PASS_THROUGH_HEADER();

                header.DeviceID            = deviceID;
                header.SectorCountReg      = 1;
                header.LbaLowReg           = 1;
                header.DriveHeadReg        = 0xA0;
                header.CommandReg          = AtaProtocolConstants.IdentifyDeviceCommand;
                header.SectorTransferCount = 1;
                header.Protocol            = 1;
                header.Reserved            = new byte[3];

                var headerBytes = MarshalExtensions.GetBytes(header);

                Buffer.BlockCopy(headerBytes, 0, buffer, 0, headerBytes.Length);

                var pin = GCHandle.Alloc(buffer, GCHandleType.Pinned);

                try
                {
                    if (DirectIdePassThrough(pin.AddrOfPinnedObject()) != 0)
                    {
                        return false;
                    }
                }
                finally
                {
                    pin.Free();
                }

                var identify = new byte[512];

                Buffer.BlockCopy(buffer, headerSize, identify, 0, identify.Length);

                StandardAtaProbe.ApplyAtaIdentify(device, identify);

                if (device.TransportKind == StorageTransportKind.Unknown)
                {
                    device.TransportKind = StorageTransportKind.Raid;
                }

                if (device.Controller.Family == StorageControllerFamily.Unknown)
                {
                    device.Controller.Family = StorageControllerFamily.RocketRaid;
                }

                return HasUsefulDeviceIdentity(device);
            }

            /// <summary>
            /// Attempts to identify VIA ide pass through V 2.
            /// </summary>
            /// <param name="device">The device involved in the operation.</param>
            /// <param name="deviceID">The device ID involved in the operation.</param>
            /// <returns>
            /// <see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.
            /// </returns>
            private bool TryIdentifyViaIdePassThroughV2(StorageDevice device, uint deviceID)
            {
                // Build the V2 IDE pass-through packet in the layout expected by newer HighPoint miniports before decoding the returned ATA identify sector.
                var headerSize = Marshal.SizeOf<HPT_IDE_PASS_THROUGH_HEADER_V2>();
                var buffer     = new byte[headerSize + 512];

                var header = new HPT_IDE_PASS_THROUGH_HEADER_V2();

                header.DeviceID            = deviceID;
                header.SectorCountReg      = 1;
                header.LbaLowReg           = 1;
                header.DriveHeadReg        = 0xA0;
                header.CommandReg          = AtaProtocolConstants.IdentifyDeviceCommand;
                header.SectorTransferCount = 1;
                header.Protocol            = 1;

                var headerBytes = MarshalExtensions.GetBytes(header);

                Buffer.BlockCopy(headerBytes, 0, buffer, 0, headerBytes.Length);

                var pin = GCHandle.Alloc(buffer, GCHandleType.Pinned);

                try
                {
                    if (DirectIdePassThroughV2(pin.AddrOfPinnedObject()) != 0)
                    {
                        return false;
                    }
                }
                finally
                {
                    pin.Free();
                }

                var identify = new byte[512];

                Buffer.BlockCopy(buffer, headerSize, identify, 0, identify.Length);

                StandardAtaProbe.ApplyAtaIdentify(device, identify);

                if (device.TransportKind == StorageTransportKind.Unknown)
                {
                    device.TransportKind = StorageTransportKind.Raid;
                }

                if (device.Controller.Family == StorageControllerFamily.Unknown)
                {
                    device.Controller.Family = StorageControllerFamily.RocketRaid;
                }

                return HasUsefulDeviceIdentity(device);
            }

            /// <summary>
            /// Attempts to read SMART VIA ide pass through.
            /// </summary>
            /// <param name="device">The device involved in the operation.</param>
            /// <param name="deviceID">The device ID involved in the operation.</param>
            /// <returns>
            /// <see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.
            /// </returns>
            private bool TryReadSmartViaIdePassThrough(StorageDevice device, uint deviceID)
            {
                // Read attributes and thresholds through the original IDE pass-through command before updating SMART state.
                byte[] smartData       = null;
                byte[] smartThresholds = null;

                bool ok =
                    (TrySmartReadViaIdePassThrough(deviceID, false, 0xD0, out smartData)
                  && TrySmartReadViaIdePassThrough(deviceID, false, 0xD1, out smartThresholds))
                 || (TryEnableSmartViaIdePassThrough(deviceID, false)
                  && TrySmartReadViaIdePassThrough(deviceID, false, 0xD0, out smartData)
                  && TrySmartReadViaIdePassThrough(deviceID, false, 0xD1, out smartThresholds));

                if (!ok)
                {
                    return false;
                }

                var attributes = SmartProbe.ParseSmartPages(smartData, smartThresholds);

                if (attributes.Count == 0)
                {
                    return false;
                }

                device.SupportsSmart   = true;
                device.SmartAttributes = attributes;

                if (device.TransportKind == StorageTransportKind.Unknown)
                {
                    device.TransportKind = StorageTransportKind.Raid;
                }

                if (device.Controller.Family == StorageControllerFamily.Unknown)
                {
                    device.Controller.Family = StorageControllerFamily.RocketRaid;
                }

                return true;
            }

            /// <summary>
            /// Attempts to read SMART VIA ide pass through V 2.
            /// </summary>
            /// <param name="device">The device involved in the operation.</param>
            /// <param name="deviceID">The device ID involved in the operation.</param>
            /// <returns>
            /// <see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.
            /// </returns>
            private bool TryReadSmartViaIdePassThroughV2(StorageDevice device, uint deviceID)
            {
                // Use the V2 IDE envelope for both SMART pages so data and thresholds come from the same member disk.
                byte[] smartData       = null;
                byte[] smartThresholds = null;

                var ok =
                    (TrySmartReadViaIdePassThrough(deviceID, true, 0xD0, out smartData)
                  && TrySmartReadViaIdePassThrough(deviceID, true, 0xD1, out smartThresholds))
                 || (TryEnableSmartViaIdePassThrough(deviceID, true)
                  && TrySmartReadViaIdePassThrough(deviceID, true, 0xD0, out smartData)
                  && TrySmartReadViaIdePassThrough(deviceID, true, 0xD1, out smartThresholds));

                if (!ok)
                {
                    return false;
                }

                var attributes = SmartProbe.ParseSmartPages(smartData, smartThresholds);

                if (attributes.Count == 0)
                {
                    return false;
                }

                device.SupportsSmart   = true;
                device.SmartAttributes = attributes;

                if (device.TransportKind == StorageTransportKind.Unknown)
                {
                    device.TransportKind = StorageTransportKind.Raid;
                }

                if (device.Controller.Family == StorageControllerFamily.Unknown)
                {
                    device.Controller.Family = StorageControllerFamily.RocketRaid;
                }

                return true;
            }

            /// <summary>
            /// Attempts to SMART read VIA ide pass through.
            /// </summary>
            /// <param name="deviceID">The device ID involved in the operation.</param>
            /// <param name="useV2">The use V 2 used by the operation.</param>
            /// <param name="feature">The feature used by the operation.</param>
            /// <param name="data">When this method returns, contains the data result.</param>
            /// <returns>
            /// <see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.
            /// </returns>
            private bool TrySmartReadViaIdePassThrough(uint deviceID, bool useV2, byte feature, out byte[] data)
            {
                data = null;

                if (useV2)
                {
                    // Newer HighPoint drivers prepend the V2 task-file header but return the same 512-byte SMART page.
                    var headerSize = Marshal.SizeOf<HPT_IDE_PASS_THROUGH_HEADER_V2>();
                    var buffer     = new byte[headerSize + 512];

                    var header = new HPT_IDE_PASS_THROUGH_HEADER_V2();

                    header.DeviceID            = deviceID;
                    header.FeaturesReg         = feature;
                    header.SectorCountReg      = 1;
                    header.LbaLowReg           = 1;
                    header.LbaMidReg           = 0x4F;
                    header.LbaHighReg          = 0xC2;
                    header.DriveHeadReg        = 0xA0;
                    header.CommandReg          = 0xB0;
                    header.SectorTransferCount = 1;
                    header.Protocol            = 1;

                    var headerBytes = MarshalExtensions.GetBytes(header);

                    Buffer.BlockCopy(headerBytes, 0, buffer, 0, headerBytes.Length);

                    var pin = GCHandle.Alloc(buffer, GCHandleType.Pinned);

                    try
                    {
                        if (DirectIdePassThroughV2(pin.AddrOfPinnedObject()) != 0)
                        {
                            return false;
                        }
                    }
                    finally
                    {
                        pin.Free();
                    }

                    data = new byte[512];

                    Buffer.BlockCopy(buffer, headerSize, data, 0, data.Length);

                    return true;
                }

                var legacyHeaderSize = Marshal.SizeOf<HPT_IDE_PASS_THROUGH_HEADER>();
                var legacyBuffer     = new byte[legacyHeaderSize + 512];

                var legacyHeader = new HPT_IDE_PASS_THROUGH_HEADER();

                legacyHeader.DeviceID            = deviceID;
                legacyHeader.FeaturesReg         = feature;
                legacyHeader.SectorCountReg      = 1;
                legacyHeader.LbaLowReg           = 1;
                legacyHeader.LbaMidReg           = 0x4F;
                legacyHeader.LbaHighReg          = 0xC2;
                legacyHeader.DriveHeadReg        = 0xA0;
                legacyHeader.CommandReg          = 0xB0;
                legacyHeader.SectorTransferCount = 1;
                legacyHeader.Protocol            = 1;
                legacyHeader.Reserved            = new byte[3];

                var legacyHeaderBytes = MarshalExtensions.GetBytes(legacyHeader);

                Buffer.BlockCopy(legacyHeaderBytes, 0, legacyBuffer, 0, legacyHeaderBytes.Length);

                var legacyPin = GCHandle.Alloc(legacyBuffer, GCHandleType.Pinned);

                try
                {
                    if (DirectIdePassThrough(legacyPin.AddrOfPinnedObject()) != 0)
                    {
                        return false;
                    }
                }
                finally
                {
                    legacyPin.Free();
                }

                data = new byte[512];

                Buffer.BlockCopy(legacyBuffer, legacyHeaderSize, data, 0, data.Length);

                return true;
            }

            /// <summary>
            /// Attempts to enable SMART VIA ide pass through.
            /// </summary>
            /// <param name="deviceID">The device ID involved in the operation.</param>
            /// <param name="useV2">The use V 2 used by the operation.</param>
            /// <returns>
            /// <see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.
            /// </returns>
            private bool TryEnableSmartViaIdePassThrough(uint deviceID, bool useV2)
            {
                // Match the SMART-enable header version to the read path selected for this driver generation.
                if (useV2)
                {
                    var header = new HPT_IDE_PASS_THROUGH_HEADER_V2();

                    header.DeviceID            = deviceID;
                    header.FeaturesReg         = 0xD8;
                    header.SectorCountReg      = 1;
                    header.LbaLowReg           = 1;
                    header.LbaMidReg           = 0x4F;
                    header.LbaHighReg          = 0xC2;
                    header.DriveHeadReg        = 0xA0;
                    header.CommandReg          = 0xB0;
                    header.SectorTransferCount = 0;
                    header.Protocol            = 0;

                    var buffer = MarshalExtensions.GetBytes(header);
                    var pin    = GCHandle.Alloc(buffer, GCHandleType.Pinned);

                    try
                    {
                        return DirectIdePassThroughV2(pin.AddrOfPinnedObject()) == 0;
                    }
                    finally
                    {
                        pin.Free();
                    }
                }

                var legacyHeader = new HPT_IDE_PASS_THROUGH_HEADER();

                legacyHeader.DeviceID            = deviceID;
                legacyHeader.FeaturesReg         = 0xD8;
                legacyHeader.SectorCountReg      = 1;
                legacyHeader.LbaLowReg           = 1;
                legacyHeader.LbaMidReg           = 0x4F;
                legacyHeader.LbaHighReg          = 0xC2;
                legacyHeader.DriveHeadReg        = 0xA0;
                legacyHeader.CommandReg          = 0xB0;
                legacyHeader.SectorTransferCount = 0;
                legacyHeader.Protocol            = 0;
                legacyHeader.Reserved            = new byte[3];

                var legacyBuffer = MarshalExtensions.GetBytes(legacyHeader);
                var legacyPin    = GCHandle.Alloc(legacyBuffer, GCHandleType.Pinned);

                try
                {
                    return DirectIdePassThrough(legacyPin.AddrOfPinnedObject()) == 0;
                }
                finally
                {
                    legacyPin.Free();
                }
            }

            /// <summary>
            /// Attempts to inquiry serial VIA SCSI pass through.
            /// </summary>
            /// <param name="device">The device involved in the operation.</param>
            /// <param name="deviceID">The device ID involved in the operation.</param>
            /// <returns>
            /// <see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.
            /// </returns>
            private bool TryInquirySerialViaScsiPassThrough(StorageDevice device, uint deviceID)
            {
                var input = new HPT_SCSI_PASSTHROUGH_IN();

                input.DeviceID   = deviceID;
                input.Protocol   = 1;
                input.CdbLength  = 6;
                input.Cdb        = new byte[16];
                input.Cdb[0]     = 0x12;
                input.Cdb[1]     = 0x01;
                input.Cdb[2]     = 0x80;

                // VPD page 0x80 carries the unit serial separately from the standard inquiry response.
                input.Cdb[4]     = 0x40;
                input.DataLength = 0x40;

                var inBytes  = MarshalExtensions.GetBytes(input);
                var outBytes = new byte[Marshal.SizeOf<HPT_SCSI_PASSTHROUGH_OUT>() + 0x40];

                var inPin  = GCHandle.Alloc(inBytes , GCHandleType.Pinned);
                var outPin = GCHandle.Alloc(outBytes, GCHandleType.Pinned);

                try
                {
                    if (DirectScsiPassThrough(inPin.AddrOfPinnedObject(), (uint)inBytes.Length, outPin.AddrOfPinnedObject(), (uint)outBytes.Length) != 0)
                    {
                        return false;
                    }
                }
                finally
                {
                    inPin.Free();
                    outPin.Free();
                }

                var offset = Marshal.SizeOf<HPT_SCSI_PASSTHROUGH_OUT>();

                if (offset + 4 > outBytes.Length)
                {
                    return false;
                }

                int pageLength   = outBytes[offset + 3];
                var serialLength = Math.Min(pageLength, outBytes.Length - (offset + 4));

                if (serialLength <= 0)
                {
                    return false;
                }

                var serial = Encoding.ASCII.GetString(outBytes, offset + 4, serialLength).Trim('\0', ' ');

                if (string.IsNullOrWhiteSpace(serial))
                {
                    return false;
                }

                if (string.IsNullOrWhiteSpace(device.SerialNumber))
                {
                    device.SerialNumber = serial;
                }

                return true;
            }

            /// <summary>
            /// Attempts to device ID VIA SCSI pass through.
            /// </summary>
            /// <param name="device">The device involved in the operation.</param>
            /// <param name="deviceID">The device ID involved in the operation.</param>
            /// <returns>
            /// <see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.
            /// </returns>
            private bool TryDeviceIDViaScsiPassThrough(StorageDevice device, uint deviceID)
            {
                if (!TryScsiPassThroughDataIn(deviceID, 0x12, new byte[] { 0x01, 0x83, 0x00, 0x00, 0xFC }, 0xFC, out var page))
                {
                    return false;
                }

                ScsiInquiryProbe.ApplyDeviceIdentifier(device, page);

                return !string.IsNullOrWhiteSpace(device.Scsi.DeviceIdentifier);
            }

            /// <summary>
            /// Attempts to capacity VIA SCSI pass through.
            /// </summary>
            /// <param name="device">The device involved in the operation.</param>
            /// <param name="deviceID">The device ID involved in the operation.</param>
            /// <returns>
            /// <see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.
            /// </returns>
            private bool TryCapacityViaScsiPassThrough(StorageDevice device, uint deviceID)
            {
                // Try READ CAPACITY(16) first for large disks, then fall back to the 32-bit READ CAPACITY(10) format.
                if (TryScsiPassThroughDataIn(deviceID, 0x9E, new byte[] { 0x10, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x20, 0x00 }, 32, out var data))
                {
                    if (data != null && data.Length >= 12)
                    {
                        var lastLba     = data.ToUInt64BigEndian(0);
                        var blockLength = data.ToUInt32BigEndian(8);

                        if (blockLength != 0)
                        {
                            device.Scsi.LastLogicalBlockAddress = lastLba;
                            device.Scsi.LogicalBlockLength      = blockLength;

                            if (!device.DiskSizeBytes.HasValue)
                            {
                                device.DiskSizeBytes = (lastLba + 1UL) * blockLength;
                            }

                            if (string.IsNullOrWhiteSpace(device.CapacitySource))
                            {
                                device.CapacitySource = "HighPoint SCSI Read Capacity";
                            }

                            return true;
                        }
                    }
                }

                if (TryScsiPassThroughDataIn(deviceID, 0x25, new byte[] { 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00 }, 8, out data))
                {
                    if (data != null && data.Length >= 8)
                    {
                        var lastLba     = data.ToUInt32BigEndian(0);
                        var blockLength = data.ToUInt32BigEndian(4);

                        if (blockLength != 0)
                        {
                            device.Scsi.LastLogicalBlockAddress = lastLba;
                            device.Scsi.LogicalBlockLength      = blockLength;

                            if (!device.DiskSizeBytes.HasValue)
                            {
                                device.DiskSizeBytes = (lastLba + 1UL) * blockLength;
                            }

                            if (string.IsNullOrWhiteSpace(device.CapacitySource))
                            {
                                device.CapacitySource = "HighPoint SCSI Read Capacity";
                            }

                            return true;
                        }
                    }
                }

                return false;
            }

            /// <summary>
            /// Attempts to SCSI pass through data in.
            /// </summary>
            /// <param name="deviceID">The device ID involved in the operation.</param>
            /// <param name="cdb0">The cdb 0 used by the operation.</param>
            /// <param name="cdbTail">The cdb tail used by the operation.</param>
            /// <param name="dataLength">The data length used by the operation.</param>
            /// <param name="data">When this method returns, contains the data result.</param>
            /// <returns>
            /// <see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.
            /// </returns>
            private bool TryScsiPassThroughDataIn(uint deviceID, byte cdb0, byte[] cdbTail, int dataLength, out byte[] data)
            {
                // Pin the combined request buffer for the native call, then copy only the data range actually returned by the controller.
                data = null;

                var input = new HPT_SCSI_PASSTHROUGH_IN();

                input.DeviceID  = deviceID;
                input.Protocol  = 1;
                input.CdbLength = (byte)(1 + cdbTail.Length);
                input.Cdb       = new byte[16];
                input.Cdb[0]    = cdb0;

                Array.Copy(cdbTail, 0, input.Cdb, 1, Math.Min(cdbTail.Length, 15));

                input.DataLength = (uint)dataLength;

                var inBytes  = MarshalExtensions.GetBytes(input);
                var outBytes = new byte[Marshal.SizeOf<HPT_SCSI_PASSTHROUGH_OUT>() + dataLength];

                var inPin  = GCHandle.Alloc(inBytes , GCHandleType.Pinned);
                var outPin = GCHandle.Alloc(outBytes, GCHandleType.Pinned);

                try
                {
                    if (DirectScsiPassThrough(inPin.AddrOfPinnedObject(), (uint)inBytes.Length, outPin.AddrOfPinnedObject(), (uint)outBytes.Length) != 0)
                    {
                        return false;
                    }
                }
                finally
                {
                    inPin.Free();
                    outPin.Free();
                }

                var offset = Marshal.SizeOf<HPT_SCSI_PASSTHROUGH_OUT>();

                if (offset + dataLength > outBytes.Length)
                {
                    return false;
                }

                data = new byte[dataLength];

                Buffer.BlockCopy(outBytes, offset, data, 0, dataLength);

                return true;
            }

            /// <summary>
            /// Attempts to inquiry VIA SCSI pass through.
            /// </summary>
            /// <param name="device">The device involved in the operation.</param>
            /// <param name="deviceID">The device ID involved in the operation.</param>
            /// <returns>
            /// <see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.
            /// </returns>
            private bool TryInquiryViaScsiPassThrough(StorageDevice device, uint deviceID)
            {
                var input = new HPT_SCSI_PASSTHROUGH_IN();

                input.DeviceID   = deviceID;
                input.Protocol   = 1;
                input.CdbLength  = 6;
                input.Cdb        = new byte[16];
                input.Cdb[0]     = 0x12;
                input.Cdb[4]     = 36;
                input.DataLength = 36;

                // The miniport returns its fixed header and the standard 36-byte SCSI INQUIRY payload in one buffer.
                var inBytes  = MarshalExtensions.GetBytes(input);
                var outBytes = new byte[Marshal.SizeOf<HPT_SCSI_PASSTHROUGH_OUT>() + 36];

                var inPin  = GCHandle.Alloc(inBytes , GCHandleType.Pinned);
                var outPin = GCHandle.Alloc(outBytes, GCHandleType.Pinned);

                try
                {
                    if (DirectScsiPassThrough(inPin.AddrOfPinnedObject(), (uint)inBytes.Length, outPin.AddrOfPinnedObject(), (uint)outBytes.Length) != 0)
                    {
                        return false;
                    }
                }
                finally
                {
                    inPin.Free();
                    outPin.Free();
                }

                var offset = Marshal.SizeOf<HPT_SCSI_PASSTHROUGH_OUT>();

                if (offset + 36 > outBytes.Length)
                {
                    return false;
                }

                var inquiry = new byte[36];

                Buffer.BlockCopy(outBytes, offset, inquiry, 0, inquiry.Length);

                var vendor   = StringUtilities.TrimNullPadding(Encoding.ASCII.GetString(inquiry, 8, 8));
                var product  = StringUtilities.TrimNullPadding(Encoding.ASCII.GetString(inquiry, 16, 16));
                var revision = StringUtilities.TrimNullPadding(Encoding.ASCII.GetString(inquiry, 32, 4));

                if (!string.IsNullOrWhiteSpace(vendor) && string.IsNullOrWhiteSpace(device.VendorName))
                {
                    device.VendorName = vendor;
                }

                if (!string.IsNullOrWhiteSpace(product))
                {
                    device.ProductName = product;

                    if (string.IsNullOrWhiteSpace(device.DisplayName) || device.DisplayName.Equals(StorageTextConstants.UnknownDisk, StringComparison.OrdinalIgnoreCase))
                    {
                        device.DisplayName = product;
                    }
                }

                if (!string.IsNullOrWhiteSpace(revision) && string.IsNullOrWhiteSpace(device.ProductRevision))
                {
                    device.ProductRevision = revision;
                }

                if (device.TransportKind == StorageTransportKind.Unknown)
                {
                    device.TransportKind = StorageTransportKind.Raid;
                }

                if (device.Controller.Family == StorageControllerFamily.Unknown)
                {
                    device.Controller.Family = StorageControllerFamily.RocketRaid;
                }

                return HasUsefulDeviceIdentity(device);
            }

            /// <summary>
            /// Closes direct port.
            /// </summary>
            private void CloseDirectPort()
            {
                if (_directPortHandle != null)
                {
                    _directPortHandle.Dispose();

                    _directPortHandle = null;
                }

                _directPortPath = string.Empty;
            }

            /// <summary>
            /// Ensures direct port.
            /// </summary>
            /// <param name="device">The device involved in the operation.</param>
            /// <returns>
            /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
            /// </returns>
            private bool EnsureDirectPort(StorageDevice device)
            {
                // Reuse a live controller handle; otherwise probe candidate SCSI ports until the version command responds.
                if (_directPortHandle != null)
                {
                    if (!_directPortHandle.IsInvalid && !_directPortHandle.IsClosed)
                    {
                        return true;
                    }

                    _directPortHandle.Dispose();

                    _directPortHandle = null;
                }

                // Open candidate SCSI ports until one accepts the validated HighPoint miniport command path.
                foreach (var portNumber in EnumerateCandidateScsiPorts(device))
                {
                    var path = StoragePathBuilder.BuildScsiPortPath(portNumber);
                    var handle = _ioControl.OpenDevice(
                        path,
                        DesiredAccess.GenericRead | DesiredAccess.GenericWrite,
                        FileShareMode.ReadWrite,
                        FileCreationDisposition.OpenExisting,
                        FileFlagsAndAttributes.Normal);

                    if (handle == null || handle.IsInvalid)
                    {
                        if (handle != null)
                        {
                            handle.Dispose();
                        }

                        _lastDirectIoctlError = Marshal.GetLastWin32Error();
                        continue;
                    }

                    if (TryGetVersionFromHandle(handle, out var version) && version != 0U)
                    {
                        _directPortHandle = handle;
                        _directPortPath   = path;

                        return true;
                    }

                    handle.Dispose();
                }

                return false;
            }

            /// <summary>
            /// Enumerates candidate SCSI ports.
            /// </summary>
            /// <param name="device">The device involved in the operation.</param>
            /// <returns>The enumerate candidate SCSI ports entries.</returns>
            private static IEnumerable<byte> EnumerateCandidateScsiPorts(StorageDevice device)
            {
                var seen = new bool[HptMaxScsiPorts];

                if (device != null && device.Scsi.PortNumber.HasValue)
                {
                    var portNumber = device.Scsi.PortNumber.Value;

                    if (portNumber < HptMaxScsiPorts)
                    {
                        seen[portNumber] = true;
                        yield return portNumber;
                    }
                }

                for (int portNumber = 0; portNumber < HptMaxScsiPorts; ++portNumber)
                {
                    if (!seen[portNumber])
                    {
                        yield return (byte)portNumber;
                    }
                }
            }

            /// <summary>
            /// Processes direct get version for the high point miniport session component.
            /// </summary>
            /// <returns>The value produced by direct get version.</returns>
            private uint DirectGetVersion()
            {
                if (!EnsureDirectPort(null) || !TryGetVersionFromHandle(_directPortHandle, out var version))
                {
                    return 0U;
                }

                return version;
            }

            /// <summary>
            /// Processes direct get controller count for the high point miniport session component.
            /// </summary>
            /// <returns>The value produced by direct get controller count.</returns>
            private int DirectGetControllerCount()
            {
                if (!EnsureDirectPort(null))
                {
                    return -1;
                }

                var output = new byte[4];

                var status = ExecuteHptMiniportCommand(_directPortHandle, HptIoctlGetControllerCount, null, output);

                if (status != 0 || output.Length < 4)
                {
                    return -1;
                }

                return BitConverter.ToInt32(output, 0);
            }

            /// <summary>
            /// Processes direct get controller info for the high point miniport session component.
            /// </summary>
            /// <param name="id">The stable identifier associated with the target object.</param>
            /// <param name="info">When this method returns, contains the info result.</param>
            /// <returns>The value produced by direct get controller info.</returns>
            private int DirectGetControllerInfo(int id, out HPT_CONTROLLER_INFO info)
            {
                return DirectGetStructure(id, HptIoctlGetControllerInfo, out info);
            }

            /// <summary>
            /// Processes direct get controller info V 2 for the high point miniport session component.
            /// </summary>
            /// <param name="id">The stable identifier associated with the target object.</param>
            /// <param name="info">When this method returns, contains the info result.</param>
            /// <returns>The value produced by direct get controller info V 2.</returns>
            private int DirectGetControllerInfoV2(int id, out HPT_CONTROLLER_INFO_V2 info)
            {
                return DirectGetStructure(id, HptIoctlGetControllerInfoV2, out info);
            }

            /// <summary>
            /// Processes direct get controller info V 3 for the high point miniport session component.
            /// </summary>
            /// <param name="id">The stable identifier associated with the target object.</param>
            /// <param name="info">When this method returns, contains the info result.</param>
            /// <returns>The value produced by direct get controller info V 3.</returns>
            private int DirectGetControllerInfoV3(int id, out HPT_CONTROLLER_INFO_V3 info)
            {
                return DirectGetStructure(id, HptIoctlGetControllerInfoV3, out info);
            }

            /// <summary>
            /// Processes direct get device info for the high point miniport session component.
            /// </summary>
            /// <param name="id">The stable identifier associated with the target object.</param>
            /// <param name="info">When this method returns, contains the info result.</param>
            /// <returns>The value produced by direct get device info.</returns>
            private int DirectGetDeviceInfo(uint id, out HPT_LOGICAL_DEVICE_INFO info)
            {
                return DirectGetStructure(id, HptIoctlGetDeviceInfo, out info);
            }

            /// <summary>
            /// Processes direct get device info V 2 for the high point miniport session component.
            /// </summary>
            /// <param name="id">The stable identifier associated with the target object.</param>
            /// <param name="info">When this method returns, contains the info result.</param>
            /// <returns>The value produced by direct get device info V 2.</returns>
            private int DirectGetDeviceInfoV2(uint id, out HPT_LOGICAL_DEVICE_INFO_V2 info)
            {
                return DirectGetStructure(id, HptIoctlGetDeviceInfoV2, out info);
            }

            /// <summary>
            /// Processes direct get device info V 3 for the high point miniport session component.
            /// </summary>
            /// <param name="id">The stable identifier associated with the target object.</param>
            /// <param name="info">When this method returns, contains the info result.</param>
            /// <returns>The value produced by direct get device info V 3.</returns>
            private int DirectGetDeviceInfoV3(uint id, out HPT_LOGICAL_DEVICE_INFO_V3 info)
            {
                return DirectGetStructure(id, HptIoctlGetDeviceInfoV3, out info);
            }

            /// <summary>
            /// Processes direct get device info V 4 for the high point miniport session component.
            /// </summary>
            /// <param name="id">The stable identifier associated with the target object.</param>
            /// <param name="info">When this method returns, contains the info result.</param>
            /// <returns>The value produced by direct get device info V 4.</returns>
            private int DirectGetDeviceInfoV4(uint id, out HPT_LOGICAL_DEVICE_INFO_V4 info)
            {
                return DirectGetStructure(id, HptIoctlGetDeviceInfoV4, out info);
            }

            /// <summary>
            /// Processes direct ide pass through for the high point miniport session component.
            /// </summary>
            /// <param name="header">The header used by the operation.</param>
            /// <returns>The value produced by direct ide pass through.</returns>
            private int DirectIdePassThrough(IntPtr header)
            {
                return DirectIdePassThroughCore(header, false);
            }

            /// <summary>
            /// Processes direct ide pass through V 2 for the high point miniport session component.
            /// </summary>
            /// <param name="header">The header used by the operation.</param>
            /// <returns>The value produced by direct ide pass through V 2.</returns>
            private int DirectIdePassThroughV2(IntPtr header)
            {
                return DirectIdePassThroughCore(header, true);
            }

            /// <summary>
            /// Processes direct get structure for the high point miniport session component.
            /// </summary>
            /// <typeparam name="T">The T type.</typeparam>
            /// <param name="inputValue">The input value used by the operation.</param>
            /// <param name="command">The command used by the operation.</param>
            /// <param name="value">When this method returns, contains the value result.</param>
            /// <returns>The value produced by direct get structure.</returns>
            private int DirectGetStructure<T>(int inputValue, uint command, out T value)
                where T : struct
            {
                return DirectGetStructure(BitConverter.GetBytes(inputValue), command, out value);
            }

            /// <summary>
            /// Processes direct get structure for the high point miniport session component.
            /// </summary>
            /// <typeparam name="T">The T type.</typeparam>
            /// <param name="inputValue">The input value used by the operation.</param>
            /// <param name="command">The command used by the operation.</param>
            /// <param name="value">When this method returns, contains the value result.</param>
            /// <returns>The value produced by direct get structure.</returns>
            private int DirectGetStructure<T>(uint inputValue, uint command, out T value)
                where T : struct
            {
                return DirectGetStructure(BitConverter.GetBytes(inputValue), command, out value);
            }

            /// <summary>
            /// Processes direct get structure for the high point miniport session component.
            /// </summary>
            /// <typeparam name="T">The T type.</typeparam>
            /// <param name="input">The input used by the operation.</param>
            /// <param name="command">The command used by the operation.</param>
            /// <param name="value">When this method returns, contains the value result.</param>
            /// <returns>The value produced by direct get structure.</returns>
            private int DirectGetStructure<T>(byte[] input, uint command, out T value)
                where T : struct
            {
                value = default;

                if (!EnsureDirectPort(null))
                {
                    return -1;
                }

                var output = new byte[Marshal.SizeOf<T>()];

                var status = ExecuteHptMiniportCommand(_directPortHandle, command, input, output);

                if (status != 0)
                {
                    return status;
                }

                value = MarshalExtensions.FromBytes<T>(output);

                return 0;
            }

            /// <summary>
            /// Attempts to get version from handle.
            /// </summary>
            /// <param name="handle">The native handle used by the operation.</param>
            /// <param name="version">When this method returns, contains the version result.</param>
            /// <returns>
            /// <see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.
            /// </returns>
            private bool TryGetVersionFromHandle(SafeFileHandle handle, out uint version)
            {
                version = 0U;

                if (handle == null || handle.IsInvalid)
                {
                    return false;
                }

                var output = new byte[4];

                var status = ExecuteHptMiniportCommand(handle, HptIoctlGetVersion, null, output);

                if (status != 0 || output.Length < 4)
                {
                    return false;
                }

                version = output.ToUInt32LittleEndian(0);

                return true;
            }

            /// <summary>
            /// Executes hpt miniport command.
            /// </summary>
            /// <param name="handle">The native handle used by the operation.</param>
            /// <param name="command">The command used by the operation.</param>
            /// <param name="input">The input used by the operation.</param>
            /// <param name="output">The output used by the operation.</param>
            /// <returns>The result returned by hpt miniport command.</returns>
            private int ExecuteHptMiniportCommand(SafeFileHandle handle, uint command, byte[] input, byte[] output)
            {
                var status = ExecuteWrappedHptMiniportCommand(handle, command, input, output);

                return status;
            }

            /// <summary>
            /// Executes wrapped hpt miniport command.
            /// </summary>
            /// <param name="handle">The native handle used by the operation.</param>
            /// <param name="command">The command used by the operation.</param>
            /// <param name="input">The input used by the operation.</param>
            /// <param name="output">The output used by the operation.</param>
            /// <returns>The result returned by wrapped hpt miniport command.</returns>
            private int ExecuteWrappedHptMiniportCommand(SafeFileHandle handle, uint command, byte[] input, byte[] output)
            {
                input  = input  ?? Array.Empty<byte>();
                output = output ?? Array.Empty<byte>();

                var inputLength  = input.Length;
                var outputLength = output.Length;

                // HighPoint wraps miniport payloads in an SRB_IO_CONTROL-compatible header followed by shared input/output storage.
                var request = new byte[HptWrappedHeaderSize + inputLength + outputLength];

                request.WriteUInt32LittleEndian(0, HptSrbHeaderLength);

                var signature = Encoding.ASCII.GetBytes(HptSrbSignature);

                Buffer.BlockCopy(signature, 0, request, 4, signature.Length);

                request.WriteUInt32LittleEndian(12, HptMiniportTimeoutSeconds);
                request.WriteUInt32LittleEndian(16, command                  );
                request.WriteUInt32LittleEndian(20, 0U                       );
                request.WriteUInt32LittleEndian(24, (uint)(outputLength + 8) );
                request.WriteUInt32LittleEndian(28, (uint)inputLength        );
                request.WriteUInt32LittleEndian(32, (uint)outputLength       );

                if (inputLength > 0)
                {
                    Buffer.BlockCopy(input, 0, request, HptWrappedHeaderSize, inputLength);
                }

                var response = (byte[])request.Clone();

                if (!_ioControl.SendRawIoControl(handle, IoControlScsiMiniport, request, response, out _))
                {
                    _lastDirectIoctlError = Marshal.GetLastWin32Error();

                    return -1;
                }

                if (response.Length < HptWrappedHeaderSize)
                {
                    return -1;
                }

                var returnCode = BitConverter.ToInt32(response, 20);

                if (returnCode != 0)
                {
                    return returnCode;
                }

                if (outputLength > 0)
                {
                    int reportedLength = BitConverter.ToInt32(response, 24) - 8;

                    if (reportedLength < 0 || reportedLength > outputLength)
                    {
                        reportedLength = outputLength;
                    }

                    var copyLength = Math.Min(reportedLength, Math.Min(outputLength, response.Length - HptWrappedHeaderSize - inputLength));

                    if (copyLength > 0)
                    {
                        Buffer.BlockCopy(response, HptWrappedHeaderSize + inputLength, output, 0, copyLength);
                    }
                }

                return 0;
            }

            #endregion

            #region Nested Types

            /// <summary>
            /// Represents high point device info snapshot data.
            /// </summary>
            internal struct HighPointDeviceInfoSnapshot
            {
                #region Fields

                /// <summary>
                /// Carries the device ID value exchanged with the native API.
                /// </summary>
                public uint DeviceID;

                /// <summary>
                /// Carries the type value exchanged with the native API.
                /// </summary>
                public byte Type;

                /// <summary>
                /// Carries the capacity value exchanged with the native API.
                /// </summary>
                public ulong Capacity;

                /// <summary>
                /// Carries the has device address value exchanged with the native API.
                /// </summary>
                public bool HasDeviceAddress;

                /// <summary>
                /// Carries the controller ID value exchanged with the native API.
                /// </summary>
                public byte ControllerID;

                /// <summary>
                /// Carries the path ID value exchanged with the native API.
                /// </summary>
                public byte PathID;

                /// <summary>
                /// Carries the target ID value exchanged with the native API.
                /// </summary>
                public byte TargetID;

                /// <summary>
                /// Carries the has logical address value exchanged with the native API.
                /// </summary>
                public bool HasLogicalAddress;

                /// <summary>
                /// Carries the V bus ID value exchanged with the native API.
                /// </summary>
                public byte VBusID;

                /// <summary>
                /// Carries the logical target ID value exchanged with the native API.
                /// </summary>
                public byte LogicalTargetID;

                /// <summary>
                /// Carries the model value exchanged with the native API.
                /// </summary>
                public string Model;

                /// <summary>
                /// Carries the serial value exchanged with the native API.
                /// </summary>
                public string Serial;

                /// <summary>
                /// Carries the firmware value exchanged with the native API.
                /// </summary>
                public string Firmware;

                #endregion
            }

            #endregion
        }

        #endregion
    }
}
