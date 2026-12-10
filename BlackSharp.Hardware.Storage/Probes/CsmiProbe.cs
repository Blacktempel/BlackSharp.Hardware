// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Extensions;
using BlackSharp.Core.Interop.Windows.Enums;
using BlackSharp.Core.Utilities;
using BlackSharp.Hardware.Storage.Constants;
using BlackSharp.Hardware.Storage.Core;
using BlackSharp.Hardware.Storage.Devices;
using BlackSharp.Hardware.Storage.Interop;
using BlackSharp.Hardware.Storage.Smart;
using Microsoft.Win32.SafeHandles;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Text;

namespace BlackSharp.Hardware.Storage.Probes
{
    /// <summary>
    /// Discovers csmi entries exposed by the system.
    /// </summary>
    public static class CsmiProbe
    {
        #region Fields

        /// <summary>
        /// Stores the known csmi all signature entries used by this component.
        /// </summary>
        private static readonly byte[] CsmiAllSignature = Encoding.ASCII.GetBytes("CSMIALL");

        /// <summary>
        /// Stores the known csmi SAS signature entries used by this component.
        /// </summary>
        private static readonly byte[] CsmiSasSignature = Encoding.ASCII.GetBytes("CSMISAS");

        /// <summary>
        /// Defines the fixed csmi get driver info value used by this component.
        /// </summary>
        private const uint CsmiGetDriverInfo = 1;

        /// <summary>
        /// Defines the fixed csmi get phy info value used by this component.
        /// </summary>
        private const uint CsmiGetPhyInfo = 20;

        /// <summary>
        /// Defines the fixed csmi stp pass through value used by this component.
        /// </summary>
        private const uint CsmiStpPassThrough = 25;

        /// <summary>
        /// Defines the maximum duration allowed for csmi timeout seconds.
        /// </summary>
        private const uint CsmiTimeoutSeconds = 60;

        /// <summary>
        /// Defines the fixed SMART command value used by this component.
        /// </summary>
        private const byte SmartCommand = 0xB0;

        /// <summary>
        /// Defines the fixed SMART read data subcommand value used by this component.
        /// </summary>
        private const byte SmartReadDataSubcommand = 0xD0;

        /// <summary>
        /// Defines the fixed SMART read threshold subcommand value used by this component.
        /// </summary>
        private const byte SmartReadThresholdSubcommand = 0xD1;

        /// <summary>
        /// Identifies the ATA SMART ENABLE OPERATIONS subcommand.
        /// </summary>
        private const byte SmartEnableOperationsSubcommand = 0xD8;

        /// <summary>
        /// Defines the fixed SMART cylinder low value used by this component.
        /// </summary>
        private const byte SmartCylinderLow = 0x4F;

        /// <summary>
        /// Defines the fixed SMART cylinder high value used by this component.
        /// </summary>
        private const byte SmartCylinderHigh = 0xC2;

        /// <summary>
        /// Defines the fixed csmi link rate negotiated value used by this component.
        /// </summary>
        private const uint CsmiLinkRateNegotiated = 0x00;

        /// <summary>
        /// Defines the fixed csmi stp read value used by this component.
        /// </summary>
        private const uint CsmiStpRead = 0x00000001;

        /// <summary>
        /// Defines the fixed csmi stp unspecified value used by this component.
        /// </summary>
        private const uint CsmiStpUnspecified = 0x00000004;

        /// <summary>
        /// Defines the fixed csmi stp pio value used by this component.
        /// </summary>
        private const uint CsmiStpPio = 0x00000010;

        /// <summary>
        /// Defines the fixed csmi protocol SATA value used by this component.
        /// </summary>
        internal const byte CsmiProtocolSata = 0x01;

        /// <summary>
        /// Defines the fixed csmi protocol stp value used by this component.
        /// </summary>
        internal const byte CsmiProtocolStp = 0x04;

        #endregion

        #region Public

        /// <summary>
        /// Attempts to populate driver info.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="ioControl">The I/O control used by the operation.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        public static bool TryPopulateDriverInfo(StorageDevice device, IStorageIoControl ioControl)
        {
            if (device == null || ioControl == null || string.IsNullOrWhiteSpace(device.DevicePath))
            {
                return false;
            }

            // CSMI miniport requests target the controller device and require write access even for information queries.
            var handle = ioControl.OpenDevice(
                device.DevicePath,
                DesiredAccess.GenericRead | DesiredAccess.GenericWrite,
                FileShareMode.ReadWrite,
                FileCreationDisposition.OpenExisting,
                FileFlagsAndAttributes.Normal);

            if (handle == null || handle.IsInvalid)
            {
                return false;
            }

            using (handle)
            {
                return TryPopulateDriverInfoFromHandle(device, ioControl, handle);
            }
        }

        /// <summary>
        /// Attempts to populate driver info from handle.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="ioControl">The I/O control used by the operation.</param>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        public static bool TryPopulateDriverInfoFromHandle(StorageDevice device, IStorageIoControl ioControl, SafeFileHandle handle)
        {
            if (device == null || ioControl == null || handle == null || handle.IsInvalid)
            {
                return false;
            }

            var buffer = CSMI_SAS_DRIVER_INFO_BUFFER.CreateDefault();

            // Driver information establishes that this port accepts the CSMI signature before more invasive PHY commands run.
            if (!SendCsmiMiniport(handle, ioControl, CsmiGetDriverInfo, CsmiAllSignature, ref buffer))
            {
                return false;
            }

            var name        = StringUtilities.DecodeASCII(buffer.Information.szName);
            var description = StringUtilities.DecodeASCII(buffer.Information.szDescription);

            var revision = new Version(buffer.Information.usMajorRevision, buffer.Information.usMinorRevision).ToString();

            if (!string.IsNullOrWhiteSpace(name))
            {
                if (string.IsNullOrWhiteSpace(device.Controller.Service))
                {
                    device.Controller.Service = name;
                }

                if (string.IsNullOrWhiteSpace(device.Controller.Name))
                {
                    device.Controller.Name = description;
                }

                if (string.IsNullOrWhiteSpace(device.Controller.Kind))
                {
                    device.Controller.Kind = ControllerKindNames.Csmi;
                }

                if (string.IsNullOrWhiteSpace(device.ProductRevision))
                {
                    device.ProductRevision = revision;
                }
            }

            return !string.IsNullOrWhiteSpace(name) || !string.IsNullOrWhiteSpace(description);
        }

        /// <summary>
        /// Attempts to populate topology data.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="ioControl">The I/O control used by the operation.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        public static bool TryPopulateTopologyData(StorageDevice device, IStorageIoControl ioControl)
        {
            return TryPopulateFromScsiPort(device, ioControl, TryPopulateTopologyDataFromHandle);
        }

        /// <summary>
        /// Attempts to populate topology data from handle.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="ioControl">The I/O control used by the operation.</param>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        public static bool TryPopulateTopologyDataFromHandle(StorageDevice device, IStorageIoControl ioControl, SafeFileHandle handle)
        {
            if (device == null || ioControl == null || handle == null || handle.IsInvalid)
            {
                return false;
            }

            if (!TryGetPhyInfoFromHandle(ioControl, handle, out var phyInfoBuffer))
            {
                return false;
            }

            var count = phyInfoBuffer.Information.bNumberOfPhys;

            device.Csmi.PhyCount = count;

            // Each PHY may describe a different attached target, so retain per-PHY SAS addresses and negotiated rates.
            if (count <= 0)
            {
                return false;
            }

            int selectedIndex   = -1;
            var hasRequestedPhy = HasRequestedPhy(device);

            // Select the first ATA-capable PHY matching the requested controller coordinates.
            for (int i = 0; i < count && i < phyInfoBuffer.Information.Phy.Length; ++i)
            {
                var candidate = phyInfoBuffer.Information.Phy[i];

                if (!MatchesRequestedPhy(device, candidate))
                {
                    continue;
                }

                if (IsAtaCapablePhy(candidate))
                {
                    selectedIndex = i;
                    break;
                }
            }

            if (selectedIndex < 0)
            {
                if (hasRequestedPhy)
                {
                    return false;
                }

                selectedIndex = 0;
            }

            var phy = phyInfoBuffer.Information.Phy[selectedIndex];

            ApplyPhyInfo(device, phy);

            if ((phy.Attached.bTargetPortProtocol & CsmiProtocolStp) != 0)
            {
                device.TransportKind = StorageTransportKind.Ata;
            }
            else if ((phy.Attached.bTargetPortProtocol & CsmiProtocolSata) != 0)
            {
                device.TransportKind = StorageTransportKind.Ata;
            }
            else
            {
                device.TransportKind = StorageTransportKind.Sas;
            }

            if (string.IsNullOrWhiteSpace(device.Controller.Kind))
            {
                device.Controller.Kind = ControllerKindNames.Csmi;
            }

            return true;
        }

        /// <summary>
        /// Attempts to populate ATA data.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="ioControl">The I/O control used by the operation.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        public static bool TryPopulateAtaData(StorageDevice device, IStorageIoControl ioControl)
        {
            return TryPopulateFromScsiPort(device, ioControl, TryPopulateAtaDataFromHandle);
        }

        /// <summary>
        /// Attempts to populate ATA data from handle.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="ioControl">The I/O control used by the operation.</param>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        public static bool TryPopulateAtaDataFromHandle(StorageDevice device, IStorageIoControl ioControl, SafeFileHandle handle)
        {
            if (device == null || ioControl == null || handle == null || handle.IsInvalid)
            {
                return false;
            }

            if (!TryGetPhyInfoFromHandle(ioControl, handle, out var phyInfoBuffer))
            {
                return false;
            }

            var count = phyInfoBuffer.Information.bNumberOfPhys;

            // Match the enumerated disk against CSMI PHY targets before issuing ATA passthrough to a controller port.
            if (count <= 0)
            {
                return false;
            }

            var hasRequestedPhy = HasRequestedPhy(device);

            // Probe matching ATA-capable PHYs until one returns usable identify and SMART data.
            for (int i = 0; i < count && i < phyInfoBuffer.Information.Phy.Length; ++i)
            {
                var phy = phyInfoBuffer.Information.Phy[i];

                if (!MatchesRequestedPhy(device, phy))
                {
                    continue;
                }

                if (!IsAtaCapablePhy(phy))
                {
                    if (!hasRequestedPhy)
                    {
                        continue;
                    }

                    return false;
                }

                if (SendAtaCommand(handle, ioControl, phy, AtaProtocolConstants.IdentifyDeviceCommand, 0x00, 0x00, AtaProtocolConstants.SectorSize, out var identifyData))
                {
                    ApplyAtaIdentify(device, identifyData);

                    byte[] smartData       = null;
                    byte[] smartThresholds = null;

                    bool smartOk = SendAtaCommand(handle, ioControl, phy, SmartCommand, SmartReadDataSubcommand     , 0x00, AtaProtocolConstants.SectorSize, out smartData)
                                && SendAtaCommand(handle, ioControl, phy, SmartCommand, SmartReadThresholdSubcommand, 0x00, AtaProtocolConstants.SectorSize, out smartThresholds);

                    if (!smartOk)
                    {
                        if (SendAtaCommand(handle, ioControl, phy, SmartCommand, SmartEnableOperationsSubcommand, 0x00, 0, out _))
                        {
                            smartOk = SendAtaCommand(handle, ioControl, phy, SmartCommand, SmartReadDataSubcommand     , 0x00, AtaProtocolConstants.SectorSize, out smartData)
                                   && SendAtaCommand(handle, ioControl, phy, SmartCommand, SmartReadThresholdSubcommand, 0x00, AtaProtocolConstants.SectorSize, out smartThresholds);
                        }
                    }

                    if (smartOk)
                    {
                        device.SupportsSmart   = true;
                        device.SmartAttributes = ParseSmartPages(smartData, smartThresholds);
                    }

                    device.Controller.Kind = string.IsNullOrWhiteSpace(device.Controller.Kind) ? "CSMI" : device.Controller.Kind;

                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Applies ATA identify.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="identifyData">The identify data used by the operation.</param>
        public static void ApplyAtaIdentify(StorageDevice device, byte[] identifyData)
        {
            if (identifyData == null || identifyData.Length < AtaProtocolConstants.SectorSize)
            {
                return;
            }

            var serial   = AtaStringDecoder.ReadIdentifySerial  (identifyData);
            var firmware = AtaStringDecoder.ReadIdentifyFirmware(identifyData);
            var model    = AtaStringDecoder.ReadIdentifyModel   (identifyData);

            // CSMI reaches the physical member behind a RAID controller, so its ATA identity may replace generic
            // controller-facing names while retaining an existing non-placeholder display label.
            if (!string.IsNullOrWhiteSpace(model))
            {
                device.ProductName = model;

                if (string.IsNullOrWhiteSpace(device.DisplayName) || device.DisplayName.Equals(StorageTextConstants.UnknownDisk, StringComparison.OrdinalIgnoreCase))
                {
                    device.DisplayName = model;
                }
            }

            if (!string.IsNullOrWhiteSpace(serial))
            {
                device.SerialNumber = serial;
            }

            if (!string.IsNullOrWhiteSpace(firmware))
            {
                device.ProductRevision = firmware;
            }
        }

        /// <summary>
        /// Parses SMART pages.
        /// </summary>
        /// <param name="dataPage">The data page used by the operation.</param>
        /// <param name="thresholdPage">The threshold page used by the operation.</param>
        /// <returns>The parsed SMART pages entries.</returns>
        public static List<SmartAttributeEntry> ParseSmartPages(byte[] dataPage, byte[] thresholdPage)
        {
            var result     = new List<SmartAttributeEntry>();
            var thresholds = new Dictionary<byte, byte>();

            // Build the threshold lookup first, then attach matching values while decoding the 30 SMART attribute slots.
            if (thresholdPage != null && thresholdPage.Length >= 362)
            {
                for (int offset = 2; offset + 12 <= 362; offset += 12)
                {
                    byte id = thresholdPage[offset];

                    if (id != 0)
                    {
                        thresholds[id] = thresholdPage[offset + 1];
                    }
                }
            }

            if (dataPage == null || dataPage.Length < 362)
            {
                return result;
            }

            // Decode every populated SMART record returned through the CSMI passthrough path.
            for (int offset = 2; offset + 12 <= 362; offset += 12)
            {
                byte id = dataPage[offset];

                if (id == 0)
                {
                    continue;
                }

                var entry = new SmartAttributeEntry();

                entry.ID           = id;
                entry.StatusFlags  = dataPage.ToUInt16LittleEndian(offset + 1);
                entry.CurrentValue = dataPage[offset + 3];
                entry.WorstValue   = dataPage[offset + 4];
                entry.RawValue     = dataPage.ToUInt48LittleEndian(offset + 5);

                byte threshold;

                if (thresholds.TryGetValue(id, out threshold))
                {
                    entry.ThresholdValue = threshold;
                }

                result.Add(entry);
            }

            return result;
        }

        #endregion

        #region Internal

        /// <summary>
        /// Attempts to get phy info from handle.
        /// </summary>
        /// <param name="ioControl">The I/O control used by the operation.</param>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="phyInfoBuffer">When this method returns, contains the phy info buffer result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        internal static bool TryGetPhyInfoFromHandle(IStorageIoControl ioControl, SafeFileHandle handle, out CSMI_SAS_PHY_INFO_BUFFER phyInfoBuffer)
        {
            phyInfoBuffer = CSMI_SAS_PHY_INFO_BUFFER.CreateDefault();

            if (ioControl == null || handle == null || handle.IsInvalid)
            {
                return false;
            }

            return SendCsmiMiniport(handle, ioControl, CsmiGetPhyInfo, CsmiSasSignature, ref phyInfoBuffer);
        }

        /// <summary>
        /// Attempts to read ATA identify from handle.
        /// </summary>
        /// <param name="ioControl">The I/O control used by the operation.</param>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="phy">The phy used by the operation.</param>
        /// <param name="identifyData">When this method returns, contains the identify data result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        internal static bool TryReadAtaIdentifyFromHandle(IStorageIoControl ioControl, SafeFileHandle handle, CSMI_SAS_PHY_ENTITY phy, out byte[] identifyData)
        {
            identifyData = null;

            if (ioControl == null || handle == null || handle.IsInvalid || !IsAtaCapablePhy(phy))
            {
                return false;
            }

            return SendAtaCommand(handle, ioControl, phy, AtaProtocolConstants.IdentifyDeviceCommand, 0x00, 0x00,
                AtaProtocolConstants.SectorSize, out identifyData);
        }

        /// <summary>
        /// Determines whether ATA capable phy.
        /// </summary>
        /// <param name="phy">The phy used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        internal static bool IsAtaCapablePhy(CSMI_SAS_PHY_ENTITY phy)
        {
            return (phy.Attached.bTargetPortProtocol & CsmiProtocolSata) != 0
                || (phy.Attached.bTargetPortProtocol & CsmiProtocolStp) != 0;
        }

        /// <summary>
        /// Applies phy info.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="phy">The phy used by the operation.</param>
        internal static void ApplyPhyInfo(StorageDevice device, CSMI_SAS_PHY_ENTITY phy)
        {
            if (device == null)
            {
                return;
            }

            device.Csmi.PortIdentifier         = phy.bPortIdentifier;
            device.Csmi.AttachedPhyIdentifier  = phy.Attached.bPhyIdentifier;
            device.Csmi.NegotiatedLinkRate     = phy.bNegotiatedLinkRate;
            device.Csmi.NegotiatedLinkRateName = GetLinkRateName(phy.bNegotiatedLinkRate);
            device.Csmi.AttachedSasAddress     = FormatSasAddress(phy.Attached.bSASAddress);
            device.Csmi.TargetProtocol         = phy.Attached.bTargetPortProtocol;
        }

        #endregion

        #region Private

        /// <summary>
        /// Attempts to populate from SCSI port.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="ioControl">The I/O control used by the operation.</param>
        /// <param name="populate">The populate used by the operation.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryPopulateFromScsiPort(
            StorageDevice device,
            IStorageIoControl ioControl,
            Func<StorageDevice, IStorageIoControl, SafeFileHandle, bool> populate)
        {
            if (device == null || ioControl == null || !device.Scsi.PortNumber.HasValue)
            {
                return false;
            }

            var scsiPortPath = StoragePathBuilder.BuildScsiPortPath(device.Scsi.PortNumber.Value);

            // Open the controller port once and delegate ownership of the CSMI operation while keeping handle lifetime
            // local to this helper.
            var handle = ioControl.OpenDevice(
                scsiPortPath,
                DesiredAccess.GenericRead | DesiredAccess.GenericWrite,
                FileShareMode.ReadWrite,
                FileCreationDisposition.OpenExisting,
                FileFlagsAndAttributes.Normal);

            if (handle == null || handle.IsInvalid)
            {
                return false;
            }

            using (handle)
            {
                return populate(device, ioControl, handle);
            }
        }

        /// <summary>
        /// Determines whether requested phy.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool HasRequestedPhy(StorageDevice device)
        {
            if (device == null)
            {
                return false;
            }

            return device.Csmi.PortIdentifier.HasValue
                || device.Csmi.AttachedPhyIdentifier.HasValue
                || !string.IsNullOrWhiteSpace(device.Csmi.AttachedSasAddress)
                || device.Scsi.TargetID.HasValue;
        }

        /// <summary>
        /// Processes matches requested phy for the csmi component.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="phy">The phy used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool MatchesRequestedPhy(StorageDevice device, CSMI_SAS_PHY_ENTITY phy)
        {
            if (device == null)
            {
                return true;
            }

            // Apply every identity component supplied by enumeration. A mismatch on any concrete component excludes the
            // PHY, preventing ATA commands from being sent to a neighboring RAID member.
            if (device.Csmi.PortIdentifier.HasValue && phy.bPortIdentifier != device.Csmi.PortIdentifier.Value)
            {
                return false;
            }

            if (device.Csmi.AttachedPhyIdentifier.HasValue && phy.Attached.bPhyIdentifier != device.Csmi.AttachedPhyIdentifier.Value)
            {
                return false;
            }

            if (!string.IsNullOrWhiteSpace(device.Csmi.AttachedSasAddress))
            {
                var candidateAddress = FormatSasAddress(phy.Attached.bSASAddress);

                if (!string.Equals(candidateAddress, device.Csmi.AttachedSasAddress, StringComparison.OrdinalIgnoreCase))
                {
                    return false;
                }
            }

            if (!device.Csmi.PortIdentifier.HasValue && device.Scsi.TargetID.HasValue && phy.bPortIdentifier != device.Scsi.TargetID.Value)
            {
                // SCSI target ID is only a fallback when CSMI did not provide its own port identifier.
                return false;
            }

            return true;
        }

        /// <summary>
        /// Formats SAS address.
        /// </summary>
        /// <param name="sasAddress">The SAS address used by the operation.</param>
        /// <returns>The formatted SAS address text.</returns>
        private static string FormatSasAddress(byte[] sasAddress)
        {
            if (sasAddress == null || sasAddress.Length == 0)
            {
                return string.Empty;
            }

            var sb = new StringBuilder(sasAddress.Length * 2);

            for (int i = 0; i < sasAddress.Length; ++i)
            {
                sb.Append(sasAddress[i].ToString("X2", CultureInfo.InvariantCulture));
            }

            return sb.ToString();
        }

        /// <summary>
        /// Retrieves link rate name.
        /// </summary>
        /// <param name="linkRate">The link rate used by the operation.</param>
        /// <returns>The requested link rate name.</returns>
        private static string GetLinkRateName(byte linkRate)
        {
            switch (linkRate)
            {
                case 0x08:
                    return "1.5 Gbps";
                case 0x09:
                    return "3.0 Gbps";
                case 0x0A:
                    return "6.0 Gbps";
                case 0x0B:
                    return "12.0 Gbps";
                default:
                    return string.Empty;
            }
        }

        /// <summary>
        /// Sends ATA command.
        /// </summary>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="ioControl">The I/O control used by the operation.</param>
        /// <param name="phy">The phy used by the operation.</param>
        /// <param name="main">The main used by the operation.</param>
        /// <param name="sub">The sub used by the operation.</param>
        /// <param name="param">The param used by the operation.</param>
        /// <param name="dataLength">The data length used by the operation.</param>
        /// <param name="data">When this method returns, contains the data result.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool SendAtaCommand(SafeFileHandle handle, IStorageIoControl ioControl, CSMI_SAS_PHY_ENTITY phy, byte main, byte sub, byte param, int dataLength, out byte[] data)
        {
            data = null;

            int totalSize = Marshal.SizeOf<CSMI_SAS_STP_PASSTHRU_BUFFER>() + Math.Max(0, dataLength) - 1;

            // The CSMI structure declares a one-byte trailing buffer, so extend the allocation by the remaining payload length.
            if (totalSize < Marshal.SizeOf<CSMI_SAS_STP_PASSTHRU_BUFFER>())
            {
                totalSize = Marshal.SizeOf<CSMI_SAS_STP_PASSTHRU_BUFFER>();
            }

            var buffer = new byte[totalSize];

            var request = CSMI_SAS_STP_PASSTHRU_BUFFER.CreateDefault();

            request.Parameters.bPhyIdentifier  = phy.Attached.bPhyIdentifier;
            request.Parameters.bPortIdentifier = phy.bPortIdentifier;

            Array.Copy(phy.Attached.bSASAddress, request.Parameters.bDestinationSASAddress, Math.Min(phy.Attached.bSASAddress.Length, request.Parameters.bDestinationSASAddress.Length));

            request.Parameters.bConnectionRate = (byte)CsmiLinkRateNegotiated;
            request.Parameters.uDataLength     = (uint)Math.Max(0, dataLength);

            // Encode the PIO transfer direction from the payload length.
            request.Parameters.uFlags = CsmiStpPio | (dataLength > 0 ? CsmiStpRead : CsmiStpUnspecified);

            request.Parameters.bCommandFIS[0]  = 0x27;
            request.Parameters.bCommandFIS[1]  = 0x80;
            request.Parameters.bCommandFIS[2]  = main;
            request.Parameters.bCommandFIS[3]  = sub;
            request.Parameters.bCommandFIS[4]  = 0;
            request.Parameters.bCommandFIS[5]  = main == SmartCommand ? SmartCylinderLow : (byte)0;
            request.Parameters.bCommandFIS[6]  = main == SmartCommand ? SmartCylinderHigh : (byte)0;
            request.Parameters.bCommandFIS[7]  = 0xA0;
            request.Parameters.bCommandFIS[12] = param;

            var requestBytes = MarshalExtensions.GetBytes(request);

            Buffer.BlockCopy(requestBytes, 0, buffer, 0, requestBytes.Length);

            var headerOnly = MarshalExtensions.FromBytes<CSMI_SAS_STP_PASSTHRU_BUFFER>(buffer);

            if (!SendCsmiMiniport(handle, ioControl, CsmiStpPassThrough, CsmiSasSignature, ref headerOnly, buffer))
            {
                return false;
            }

            if (dataLength <= 0)
            {
                data = Array.Empty<byte>();

                return true;
            }

            var dataOffset = Marshal.OffsetOf<CSMI_SAS_STP_PASSTHRU_BUFFER>(nameof(CSMI_SAS_STP_PASSTHRU_BUFFER.bDataBuffer)).ToInt32();

            if (dataOffset + dataLength > buffer.Length)
            {
                return false;
            }

            data = new byte[dataLength];

            Buffer.BlockCopy(buffer, dataOffset, data, 0, data.Length);

            return true;
        }

        /// <summary>
        /// Sends csmi miniport.
        /// </summary>
        /// <typeparam name="T">The T type.</typeparam>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="ioControl">The I/O control used by the operation.</param>
        /// <param name="controlCode">The control code used by the operation.</param>
        /// <param name="signature">The signature used by the operation.</param>
        /// <param name="request">The request used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool SendCsmiMiniport<T>(SafeFileHandle handle, IStorageIoControl ioControl, uint controlCode, byte[] signature, ref T request)
            where T : struct
        {
            var buffer = MarshalExtensions.GetBytes(request);

            var ok = SendCsmiMiniport(handle, ioControl, controlCode, signature, ref request, buffer);

            if (ok)
            {
                request = MarshalExtensions.FromBytes<T>(buffer);
            }

            return ok;
        }

        /// <summary>
        /// Sends csmi miniport.
        /// </summary>
        /// <typeparam name="T">The T type.</typeparam>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="ioControl">The I/O control used by the operation.</param>
        /// <param name="controlCode">The control code used by the operation.</param>
        /// <param name="signature">The signature used by the operation.</param>
        /// <param name="request">The request used by the operation.</param>
        /// <param name="buffer">The buffer that receives or supplies the operation data.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool SendCsmiMiniport<T>(SafeFileHandle handle, IStorageIoControl ioControl, uint controlCode, byte[] signature, ref T request, byte[] buffer)
            where T : struct
        {
            var totalSize = buffer.Length;

            // CSMI wraps the typed request in an SRB header. Length covers only the payload following that header and the
            // signature is truncated or padded to the fixed eight-byte miniport field.
            var header = new SRB_IO_CONTROL();

            header.HeaderLength = (uint)Marshal.SizeOf<SRB_IO_CONTROL>();
            header.Signature    = new byte[8];

            Array.Copy(signature, header.Signature, Math.Min(signature.Length, header.Signature.Length));

            header.Timeout     = CsmiTimeoutSeconds;
            header.ControlCode = controlCode;
            header.ReturnCode  = 0;
            header.Length      = (uint)(totalSize - Marshal.SizeOf<SRB_IO_CONTROL>());

            var headerBytes = MarshalExtensions.GetBytes(header);

            Buffer.BlockCopy(headerBytes, 0, buffer, 0, headerBytes.Length);

            if (!ioControl.TryScsiMiniport(handle, buffer, buffer, out var bytesReturned))
            {
                return false;
            }

            request = MarshalExtensions.FromBytes<T>(buffer);

            // The Windows IOCTL may succeed while the controller reports a protocol error in ReturnCode.
            var resultHeader = MarshalExtensions.FromBytes<SRB_IO_CONTROL>(buffer);

            return resultHeader.ReturnCode == 0;
        }

        #endregion
    }
}
