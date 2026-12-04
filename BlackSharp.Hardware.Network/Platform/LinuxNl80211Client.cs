// SPDX-License-Identifier: MPL-2.0

using System.Diagnostics;
using System.Text;

namespace BlackSharp.Hardware.Network.Platform
{
    /// <summary>
    /// Reads the associated Wi-Fi network and negotiated rates directly from Linux generic netlink.
    /// </summary>
    internal sealed class LinuxNl80211Client : ILinuxWirelessLinkReader
    {
        #region Constructor

        /// <summary>
        /// Initializes the stateless nl80211 link reader.
        /// </summary>
        private LinuxNl80211Client()
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// The maximum time allowed for one kernel query.
        /// </summary>
        private const int QueryTimeoutMs       = 750;

        /// <summary>
        /// The receive capacity for a complete netlink datagram.
        /// </summary>
        private const int ReceiveBufferLength  = 65536;

        /// <summary>
        /// The generic-netlink control family ID.
        /// </summary>
        private const ushort GenericControlFamily = 16;

        /// <summary>
        /// The NLM_F_REQUEST flag.
        /// </summary>
        private const ushort NetlinkRequestFlag    = 1;

        /// <summary>
        /// The NLM_F_ACK flag.
        /// </summary>
        private const ushort NetlinkAckFlag        = 4;

        /// <summary>
        /// The NLM_F_DUMP flag combination.
        /// </summary>
        private const ushort NetlinkDumpFlags      = 0x300;

        /// <summary>
        /// The NLM_F_DUMP_INTR flag indicating an incomplete dump.
        /// </summary>
        private const ushort NetlinkDumpInterruptedFlag = 0x10;

        /// <summary>
        /// The NLMSG_ERROR response type.
        /// </summary>
        private const ushort NetlinkErrorType      = 2;

        /// <summary>
        /// The NLMSG_DONE response type.
        /// </summary>
        private const ushort NetlinkDoneType       = 3;

        /// <summary>
        /// The CTRL_CMD_GETFAMILY command.
        /// </summary>
        private const byte ControlGetFamilyCommand = 3;

        /// <summary>
        /// The NL80211_CMD_GET_STATION command.
        /// </summary>
        private const byte GetStationCommand       = 17;

        /// <summary>
        /// The NL80211_CMD_GET_SCAN command for cached BSS entries.
        /// </summary>
        private const byte GetScanCommand          = 32;

        /// <summary>
        /// The CTRL_ATTR_FAMILY_ID attribute.
        /// </summary>
        private const ushort ControlFamilyIDAttribute   = 1;

        /// <summary>
        /// The CTRL_ATTR_FAMILY_NAME attribute.
        /// </summary>
        private const ushort ControlFamilyNameAttribute = 2;

        /// <summary>
        /// The NL80211_ATTR_IFINDEX attribute.
        /// </summary>
        private const ushort InterfaceIndexAttribute   = 3;

        /// <summary>
        /// The NL80211_ATTR_MAC attribute.
        /// </summary>
        private const ushort MacAddressAttribute       = 6;

        /// <summary>
        /// The NL80211_ATTR_STA_INFO attribute.
        /// </summary>
        private const ushort StationInfoAttribute      = 21;

        /// <summary>
        /// The NL80211_ATTR_BSS attribute.
        /// </summary>
        private const ushort BSSAttribute              = 47;

        /// <summary>
        /// The NL80211_BSS_BSSID attribute.
        /// </summary>
        private const ushort BSSAddressAttribute             = 1;

        /// <summary>
        /// The NL80211_BSS_INFORMATION_ELEMENTS attribute.
        /// </summary>
        private const ushort BSSInformationElementsAttribute = 6;

        /// <summary>
        /// The NL80211_BSS_STATUS attribute.
        /// </summary>
        private const ushort BSSStatusAttribute              = 9;

        /// <summary>
        /// The associated BSS status.
        /// </summary>
        private const uint   BSSAssociatedStatus             = 1;

        /// <summary>
        /// The joined IBSS status.
        /// </summary>
        private const uint   BSSJoinedIBSSStatus             = 2;

        /// <summary>
        /// The NL80211_STA_INFO_TX_BITRATE attribute.
        /// </summary>
        private const ushort StationTransmitRateAttribute = 8;

        /// <summary>
        /// The NL80211_STA_INFO_RX_BITRATE attribute.
        /// </summary>
        private const ushort StationReceiveRateAttribute  = 14;

        /// <summary>
        /// The 16-bit NL80211_RATE_INFO_BITRATE attribute.
        /// </summary>
        private const ushort Rate16Attribute               = 1;

        /// <summary>
        /// The 32-bit NL80211_RATE_INFO_BITRATE32 attribute.
        /// </summary>
        private const ushort Rate32Attribute               = 5;

        /// <summary>
        /// The byte length of struct nlmsghdr.
        /// </summary>
        private const int NetlinkHeaderLength        = 16;

        /// <summary>
        /// The byte length of struct genlmsghdr.
        /// </summary>
        private const int GenericHeaderLength        = 4;

        /// <summary>
        /// The byte length of struct nlattr.
        /// </summary>
        private const int AttributeHeaderLength      = 4;

        /// <summary>
        /// The byte length of an 802.11 MAC address.
        /// </summary>
        private const int MacAddressLength           = 6;

        /// <summary>
        /// The largest valid SSID information-element payload.
        /// </summary>
        private const int MaxSSIDLength              = 32;

        /// <summary>
        /// The number of bits per second represented by one nl80211 bitrate unit.
        /// </summary>
        private const int RateUnitsToBitsPerSecond    = 100000;

        /// <summary>
        /// Excludes NLA_F_NESTED and NLA_F_NET_BYTEORDER from attribute types.
        /// </summary>
        private const ushort AttributeTypeMask       = 0x3fff;

        #endregion

        #region Properties

        /// <summary>
        /// Gets the stateless production link reader.
        /// </summary>
        internal static LinuxNl80211Client Instance { get; } = new();

        #endregion

        #region Public

        /// <inheritdoc/>
        public void ReadWirelessLink(string interfaceName, LinuxWirelessLinkInfo result)
        {
            if (result == null)
            {
                return;
            }

            using var socket = LinuxNetlinkSocket.Open(interfaceName, out var interfaceIndex);

            if (socket != null)
            {
                ReadWirelessLink(socket, interfaceIndex, result);
            }
        }

        #endregion

        #region Internal

        /// <summary>
        /// Reads the association and station data through an opened generic-netlink socket.
        /// </summary>
        /// <param name="socket">The socket used to exchange datagrams.</param>
        /// <param name="interfaceIndex">The Linux interface index of the adapter to query.</param>
        /// <param name="result">The link details to populate when the kernel supplies them.</param>
        internal static void ReadWirelessLink(ILinuxNetlinkSocket socket, uint interfaceIndex, LinuxWirelessLinkInfo result)
        {
            var receiveBuffer = new byte[ReceiveBufferLength];

            // The generic-netlink control family assigns this family identifier at runtime.
            var families = Query(socket, BuildFamilyRequest(), GenericControlFamily, false, receiveBuffer);

            if (families == null || !TryReadFamilyID(families, out ushort familyID))
            {
                return;
            }

            // GET_SCAN reads the existing BSS cache; it does not initiate an active radio scan.
            var scanEntries = Query(socket,
                BuildWirelessRequest(familyID, GetScanCommand, NetlinkRequestFlag | NetlinkDumpFlags, 2, interfaceIndex, null),
                familyID, true, receiveBuffer);

            if (scanEntries == null)
            {
                return;
            }

            byte[] associatedAddress = null;

            // Select the access point marked as associated by the kernel.
            foreach (var entry in scanEntries)
            {
                if (TryParseAssociatedBSS(entry, result, out associatedAddress))
                {
                    break;
                }
            }

            if (associatedAddress == null)
            {
                return;
            }

            var stations = Query(socket,
                BuildWirelessRequest(familyID, GetStationCommand, NetlinkRequestFlag | NetlinkAckFlag, 3, interfaceIndex, associatedAddress),
                familyID, false, receiveBuffer);

            if (stations == null)
            {
                return;
            }

            // Use the sample that belongs to the requested access point.
            foreach (var station in stations)
            {
                if (TryParseStation(station, associatedAddress, result))
                {
                    break;
                }
            }
        }

        /// <summary>
        /// Extracts the associated BSS and its SSID from one nl80211 scan-cache reply.
        /// </summary>
        /// <param name="message">A complete generic-netlink reply.</param>
        /// <param name="result">The link details to populate.</param>
        /// <param name="address">The associated access point address when found.</param>
        /// <returns><see langword="true"/> when the reply describes the current association.</returns>
        internal static bool TryParseAssociatedBSS(byte[] message, LinuxWirelessLinkInfo result, out byte[] address)
        {
            address = null;

            if (result == null || message == null || message.Length < NetlinkHeaderLength + GenericHeaderLength
             || !TryGetAttribute(message, NetlinkHeaderLength + GenericHeaderLength, message.Length, BSSAttribute, out var bss)
             || !TryGetAttribute(message, bss.Offset, bss.Offset + bss.Count, BSSStatusAttribute, out var status)
             || status.Count < sizeof(uint))
            {
                return false;
            }

            uint state = BitConverter.ToUInt32(status.Array, status.Offset);

            if (state != BSSAssociatedStatus && state != BSSJoinedIBSSStatus)
            {
                return false;
            }

            if (!TryGetAttribute(message, bss.Offset, bss.Offset + bss.Count, BSSAddressAttribute, out var mac)
             || mac.Count != MacAddressLength)
            {
                return false;
            }

            address = new byte[MacAddressLength];
            Array.Copy(mac.Array, mac.Offset, address, 0, MacAddressLength);

            if (TryGetAttribute(message, bss.Offset, bss.Offset + bss.Count, BSSInformationElementsAttribute, out var elements))
            {
                result.NetworkName = ReadSSID(elements);
            }

            return true;
        }

        /// <summary>
        /// Extracts available RX and TX PHY rates from one station reply.
        /// </summary>
        /// <param name="message">A complete generic-netlink reply.</param>
        /// <param name="address">The access point address requested from the kernel.</param>
        /// <param name="result">The link details to populate.</param>
        /// <returns><see langword="true"/> when the station reply matches the access point.</returns>
        internal static bool TryParseStation(byte[] message, byte[] address, LinuxWirelessLinkInfo result)
        {
            if (result == null || address == null || address.Length != MacAddressLength
             || message == null || message.Length < NetlinkHeaderLength + GenericHeaderLength)
            {
                return false;
            }

            int start = NetlinkHeaderLength + GenericHeaderLength;

            if (!TryGetAttribute(message, start, message.Length, MacAddressAttribute, out var mac)
             || mac.Count != MacAddressLength)
            {
                return false;
            }

            // Compare the kernel-reported station address to the requested access point address.
            for (int index = 0; index < MacAddressLength; ++index)
            {
                if (mac.Array[mac.Offset + index] != address[index])
                {
                    return false;
                }
            }

            if (TryGetAttribute(message, start, message.Length, StationInfoAttribute, out var station))
            {
                result.ReceiveRateBitsPerSecond  = ReadRate(message, station, StationReceiveRateAttribute);
                result.TransmitRateBitsPerSecond = ReadRate(message, station, StationTransmitRateAttribute);
            }

            return true;
        }

        /// <summary>
        /// Collects replies from one kernel datagram for the requested sequence and netlink family.
        /// </summary>
        /// <param name="buffer">The datagram buffer.</param>
        /// <param name="received">The number of bytes received.</param>
        /// <param name="sequence">The request sequence number.</param>
        /// <param name="familyID">The expected reply family.</param>
        /// <param name="replies">The collection receiving matching replies.</param>
        /// <param name="finished">Receives whether the expected dump terminator was present.</param>
        /// <returns><see langword="false"/> for an invalid message, interrupted dump, or matching kernel error.</returns>
        internal static bool TryCollectReplies(
            byte[] buffer,
            int received,
            uint sequence,
            ushort familyID,
            List<byte[]> replies,
            out bool finished)
        {
            finished = false;

            if (buffer == null || received < NetlinkHeaderLength || received > buffer.Length)
            {
                return false;
            }

            // Read each aligned message, checking its size before accessing the payload.
            for (int offset = 0; offset + NetlinkHeaderLength <= received;)
            {
                uint length = BitConverter.ToUInt32(buffer, offset);

                if (length < NetlinkHeaderLength || length > received - offset)
                {
                    return false;
                }

                ushort type = BitConverter.ToUInt16(buffer, offset + 4);

                if (BitConverter.ToUInt32(buffer, offset + 8) == sequence
                 && BitConverter.ToUInt32(buffer, offset + 12) == 0)
                {
                    if (type == NetlinkErrorType)
                    {
                        if (length < NetlinkHeaderLength + sizeof(int)
                         || BitConverter.ToInt32(buffer, offset + NetlinkHeaderLength) != 0)
                        {
                            return false;
                        }
                    }
                    else if (type == NetlinkDoneType)
                    {
                        finished = (BitConverter.ToUInt16(buffer, offset + 6) & NetlinkDumpInterruptedFlag) == 0;

                        return finished;
                    }
                    else if (type == familyID && length >= NetlinkHeaderLength + GenericHeaderLength)
                    {
                        var reply = new byte[(int)length];

                        Array.Copy(buffer, offset, reply, 0, (int)length);
                        replies.Add(reply);
                    }
                }

                offset += Align((int)length);
            }

            return true;
        }

        /// <summary>
        /// Builds the control-family lookup for the nl80211 family.
        /// </summary>
        /// <returns>The encoded lookup request.</returns>
        internal static byte[] BuildFamilyRequest()
        {
            var message = CreateMessage(GenericControlFamily, NetlinkRequestFlag | NetlinkAckFlag, 1, ControlGetFamilyCommand, 12);

            WriteAttribute(message, NetlinkHeaderLength + GenericHeaderLength, ControlFamilyNameAttribute, Encoding.ASCII.GetBytes("nl80211\0"));

            return message;
        }

        /// <summary>
        /// Builds an interface-scoped scan-cache or station query.
        /// </summary>
        /// <param name="familyID">The resolved nl80211 family ID.</param>
        /// <param name="command">The nl80211 command to execute.</param>
        /// <param name="flags">The netlink request flags.</param>
        /// <param name="sequence">The request sequence number.</param>
        /// <param name="interfaceIndex">The Wi-Fi interface index.</param>
        /// <param name="mac">The requested station address, if applicable.</param>
        /// <returns>The encoded wireless request.</returns>
        internal static byte[] BuildWirelessRequest(ushort familyID, byte command, ushort flags, uint sequence, uint interfaceIndex, byte[] mac)
        {
            var message = CreateMessage(familyID, flags, sequence, command, 8 + (mac == null ? 0 : 12));
            int offset  = NetlinkHeaderLength + GenericHeaderLength;

            WriteAttribute(message, offset, InterfaceIndexAttribute, BitConverter.GetBytes(interfaceIndex));

            if (mac != null)
            {
                WriteAttribute(message, offset + 8, MacAddressAttribute, mac);
            }

            return message;
        }

        /// <summary>
        /// Finds the kernel-assigned generic-netlink family ID for nl80211.
        /// </summary>
        /// <param name="replies">The control-family replies.</param>
        /// <param name="familyID">The resolved family ID.</param>
        /// <returns><see langword="true"/> when the ID is present.</returns>
        internal static bool TryReadFamilyID(IEnumerable<byte[]> replies, out ushort familyID)
        {
            // Find the first control reply containing a complete family identifier.
            foreach (var reply in replies)
            {
                if (TryGetAttribute(reply, NetlinkHeaderLength + GenericHeaderLength, reply.Length, ControlFamilyIDAttribute, out var attribute)
                 && attribute.Count >= sizeof(ushort))
                {
                    familyID = BitConverter.ToUInt16(attribute.Array, attribute.Offset);

                    return familyID != 0;
                }
            }

            familyID = 0;

            return false;
        }

        #endregion

        #region Private

        /// <summary>
        /// Sends a netlink request. Collects replies with the request's sequence and family.
        /// </summary>
        /// <param name="socket">The open generic-netlink socket.</param>
        /// <param name="request">The encoded request datagram.</param>
        /// <param name="familyID">The expected reply family.</param>
        /// <param name="multipart">Whether a dump terminator is required.</param>
        /// <param name="buffer">The reusable receive buffer.</param>
        /// <returns>The matching replies, or <see langword="null"/> on failure.</returns>
        private static List<byte[]> Query(ILinuxNetlinkSocket socket, byte[] request, ushort familyID, bool multipart, byte[] buffer)
        {
            if (!socket.Send(request))
            {
                return null;
            }

            uint sequence = BitConverter.ToUInt32(request, 8);
            var replies   = new List<byte[]>();

            long deadline = Stopwatch.GetTimestamp() + Stopwatch.Frequency * QueryTimeoutMs / 1000;

            // Poll for kernel datagrams until the reply finishes or the request expires.
            while (Stopwatch.GetTimestamp() < deadline)
            {
                // Calculate the remaining time in milliseconds, ensuring at least 1 ms to avoid a zero timeout.
                int remaining = (int)Math.Max(1, (deadline - Stopwatch.GetTimestamp()) * 1000 / Stopwatch.Frequency);

                var received = socket.Receive(buffer, remaining);

                if (received <= 0
                 || !TryCollectReplies(buffer, received, sequence, familyID, replies, out var finished))
                {
                    return null;
                }

                if (finished || (!multipart && replies.Count > 0))
                {
                    return replies;
                }
            }

            return null;
        }

        /// <summary>
        /// Reads the SSID information element from the associated BSS.
        /// </summary>
        /// <param name="elements">The 802.11 information-element sequence.</param>
        /// <returns>The SSID, or an empty string when absent.</returns>
        private static string ReadSSID(ArraySegment<byte> elements)
        {
            // The SSID is encoded as an 802.11 information element with ID 0 and a length of up to 32 bytes.
            for (int offset = elements.Offset; offset + 2 <= elements.Offset + elements.Count;)
            {
                int size = elements.Array[offset + 1];

                if (offset + 2 + size > elements.Offset + elements.Count)
                {
                    break;
                }

                if (elements.Array[offset] == 0 && size <= MaxSSIDLength)
                {
                    return Encoding.UTF8.GetString(elements.Array, offset + 2, size);
                }

                offset += size + 2;
            }

            return string.Empty;
        }

        /// <summary>
        /// Converts a nested nl80211 bitrate, expressed in units of 100 kbit/s, to bits per second.
        /// </summary>
        /// <param name="message">The complete station reply.</param>
        /// <param name="station">The nested station-information attributes.</param>
        /// <param name="rateType">The requested receive or transmit rate attribute.</param>
        /// <returns>The reported rate, or <see langword="null"/> when absent.</returns>
        private static long? ReadRate(byte[] message, ArraySegment<byte> station, ushort rateType)
        {
            if (!TryGetAttribute(message, station.Offset, station.Offset + station.Count, rateType, out var rate))
            {
                return null;
            }

            if (TryGetAttribute(message, rate.Offset, rate.Offset + rate.Count, Rate32Attribute, out var wide)
             && wide.Count >= sizeof(uint))
            {
                return (long)BitConverter.ToUInt32(wide.Array, wide.Offset) * RateUnitsToBitsPerSecond;
            }

            if (TryGetAttribute(message, rate.Offset, rate.Offset + rate.Count, Rate16Attribute, out var narrow)
             && narrow.Count >= sizeof(ushort))
            {
                return (long)BitConverter.ToUInt16(narrow.Array, narrow.Offset) * RateUnitsToBitsPerSecond;
            }

            return null;
        }

        /// <summary>
        /// Finds a netlink attribute by type. Validates each length and advances by the aligned size.
        /// </summary>
        /// <param name="message">The enclosing netlink message.</param>
        /// <param name="start">The first attribute byte.</param>
        /// <param name="end">The end of the enclosing attribute range.</param>
        /// <param name="type">The requested attribute type.</param>
        /// <param name="payload">The matching payload, when found.</param>
        /// <returns><see langword="true"/> when a valid matching attribute exists.</returns>
        private static bool TryGetAttribute(byte[] message, int start, int end, ushort type, out ArraySegment<byte> payload)
        {
            payload = default;

            if (message == null || start < 0 || end > message.Length || start > end)
            {
                return false;
            }

            // Iterate through each attribute validating its length and alignment, until the requested type is found.
            for (int offset = start; offset + AttributeHeaderLength <= end;)
            {
                int length = BitConverter.ToUInt16(message, offset);

                if (length < AttributeHeaderLength || length > end - offset)
                {
                    return false;
                }

                if ((BitConverter.ToUInt16(message, offset + 2) & AttributeTypeMask) == type)
                {
                    payload = new ArraySegment<byte>(message, offset + AttributeHeaderLength, length - AttributeHeaderLength);

                    return true;
                }

                offset += Align(length);
            }

            return false;
        }

        /// <summary>
        /// Writes the common netlink and generic-netlink headers.
        /// </summary>
        /// <param name="type">The netlink family or message type.</param>
        /// <param name="flags">The request flags.</param>
        /// <param name="sequence">The request sequence number.</param>
        /// <param name="command">The generic-netlink command.</param>
        /// <param name="attributeLength">The aligned attribute-byte count.</param>
        /// <returns>The initialized message buffer.</returns>
        private static byte[] CreateMessage(ushort type, ushort flags, uint sequence, byte command, int attributeLength)
        {
            var message = new byte[NetlinkHeaderLength + GenericHeaderLength + attributeLength];

            BitConverter.GetBytes((uint)message.Length).CopyTo(message, 0);
            BitConverter.GetBytes(type                ).CopyTo(message, 4);
            BitConverter.GetBytes(flags               ).CopyTo(message, 6);
            BitConverter.GetBytes(sequence            ).CopyTo(message, 8);

            message[NetlinkHeaderLength]     = command;
            message[NetlinkHeaderLength + 1] = 1;

            return message;
        }

        /// <summary>
        /// Writes a netlink attribute and leaves its aligned padding zero-filled.
        /// </summary>
        /// <param name="message">The destination message.</param>
        /// <param name="offset">The attribute start offset.</param>
        /// <param name="type">The attribute type.</param>
        /// <param name="value">The attribute payload.</param>
        private static void WriteAttribute(byte[] message, int offset, ushort type, byte[] value)
        {
            BitConverter.GetBytes((ushort)(AttributeHeaderLength + value.Length)).CopyTo(message, offset);
            BitConverter.GetBytes(type).CopyTo(message, offset + 2);

            Array.Copy(value, 0, message, offset + AttributeHeaderLength, value.Length);
        }

        /// <summary>
        /// Rounds a netlink record length up to its four-byte boundary.
        /// </summary>
        /// <param name="length">The unaligned length.</param>
        /// <returns>The aligned length.</returns>
        private static int Align(int length) => (length + 3) & ~3;

        #endregion

    }
}
