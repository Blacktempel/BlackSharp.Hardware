// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Extensions;

namespace BlackSharp.Hardware.AuxiliaryControllers.MSI.Nuc126.Protocol
{
    /// <summary>
    /// Provides the nuc 126 protocol implementation used by the hardware monitoring system.
    /// </summary>
    public static class Nuc126Protocol
    {
        #region Fields

        /// <summary>
        /// Defines the fixed read sensors command value used by this component.
        /// </summary>
        public const byte ReadSensorsCommand      = 0xA0;

        /// <summary>
        /// Defines the fixed read legacy group A command value used by this component.
        /// </summary>
        public const byte ReadLegacyGroupACommand = 0xA2;

        /// <summary>
        /// Defines the fixed read legacy group B command value used by this component.
        /// </summary>
        public const byte ReadLegacyGroupBCommand = 0xA3;

        /// <summary>
        /// Defines the fixed frame marker value used by this component.
        /// </summary>
        private const byte   FrameMarker             = 0xFA;

        /// <summary>
        /// Defines the fixed standard sensor selector value used by this component.
        /// </summary>
        private const byte   StandardSensorSelector  = 0xFC;

        /// <summary>
        /// Defines the fixed alternate sensor selector value used by this component.
        /// </summary>
        private const byte   AlternateSensorSelector = 0xFE;

        /// <summary>
        /// Defines the fixed water flow selector value used by this component.
        /// </summary>
        private const byte   WaterFlowSelector       = 0xE0;

        /// <summary>
        /// Defines the fixed protocol sequence value used by this component.
        /// </summary>
        private const ushort ProtocolSequence        = 1;

        /// <summary>
        /// Defines the expected size of base payload length.
        /// </summary>
        private const int    BasePayloadLength       = 53;
        private const int    FrameLength             = 64;

        /// <summary>
        /// Defines the expected size of legacy payload length.
        /// </summary>
        private const int    LegacyPayloadLength     = 40;

        /// <summary>
        /// Defines the byte offset used to locate payload offset in the native payload.
        /// </summary>
        private const int    PayloadOffset           = 9;

        /// <summary>
        /// Defines the expected size of water flow payload length.
        /// </summary>
        private const int    WaterFlowPayloadLength  = 55;

        /// <summary>
        /// Identifies the MS-7B10 controller revision.
        /// </summary>
        private const ushort MS7B10ProductID = 0x7B10;

        /// <summary>
        /// Identifies the MS-7C34 controller revision.
        /// </summary>
        private const ushort MS7C34ProductID = 0x7C34;

        /// <summary>
        /// Identifies the MS-7C36 controller revision.
        /// </summary>
        private const ushort MS7C36ProductID = 0x7C36;

        /// <summary>
        /// Identifies the MS-7E48 controller revision.
        /// </summary>
        private const ushort MS7E48ProductID = 0x7E48;

        /// <summary>
        /// Identifies the MS-7E73 controller revision.
        /// </summary>
        private const ushort MS7E73ProductID = 0x7E73;

        /// <summary>
        /// Identifies the MS-7E85 controller revision.
        /// </summary>
        private const ushort MS7E85ProductID = 0x7E85;

        /// <summary>
        /// Stores the known alternate selector product IDs entries used by this component.
        /// </summary>
        private static readonly HashSet<ushort> s_alternateSelectorProductIDs = new()
        {
            0x7B12,
            0x7B16,
            0x7B17,
            0x7B92,
        };

        /// <summary>
        /// Stores the known legacy product IDs entries used by this component.
        /// </summary>
        private static readonly HashSet<ushort> s_legacyProductIDs = new()
        {
            MS7B10ProductID,
            MS7C34ProductID,
            0x7C35,
            MS7C36ProductID,
        };

        /// <summary>
        /// Stores the known modern extended voltage product IDs entries used by this component.
        /// </summary>
        private static readonly HashSet<ushort> s_modernExtendedVoltageProductIDs = new()
        {
            0x7D85,
            0x7E47,
            MS7E48ProductID,
            0x7E49,
            0x7E50,
            0x7E51,
            0x7E53,
            0x7E56,
            0x7E57,
            0x7E59,
            0x7E61,
            0x7E62,
            0x7E66,
            0x7E70,
            0x7E71,
            MS7E73ProductID,
            0x7E75,
            0x7E76,
            0x7E77,
            0x7E78,
            0x7E79,
            0x7E80,
            0x7E81,
            0x7E82,
            0x7E83,
            0x7E84,
            MS7E85ProductID,
            0x7E86,
            0x7E87,
            0x7E88,
            0x7E89,
            0x7E90,
            0x7E91,
            0x7E92,
            0x7E93,
            0x7E95,
            0x7E97,
            0x7E98,
            0x7F02,
            0x7F04,
        };

        /// <summary>
        /// Stores the known water flow product IDs entries used by this component.
        /// </summary>
        private static readonly HashSet<ushort> s_waterFlowProductIDs = new()
        {
            0x7E17,
            0x7E20,
            0x7E21,
            0x7E22,
            MS7E48ProductID,
            MS7E73ProductID,
            MS7E85ProductID,
        };

        #endregion

        #region Properties

        /// <summary>
        /// Gets the required frame length.
        /// </summary>
        public static int RequiredFrameLength => FrameLength;

        #endregion

        #region Public

        /// <summary>
        /// Creates command request.
        /// </summary>
        /// <param name="command">The command used by the operation.</param>
        /// <param name="payload">The payload used by the operation.</param>
        /// <returns>The newly created command request entries.</returns>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="payload"/> is <see langword="null"/>.
        /// </exception>
        /// <exception cref="ArgumentOutOfRangeException">
        /// Thrown when <paramref name="payload"/> is outside the supported range.
        /// </exception>
        public static byte[] CreateCommandRequest(byte command, byte[] payload)
        {
            if (payload == null)
            {
                throw new ArgumentNullException(nameof(payload));
            }

            if (payload.Length > FrameLength - PayloadOffset)
            {
                throw new ArgumentOutOfRangeException(nameof(payload));
            }

            var frame = new byte[FrameLength];

            frame[0] = FrameMarker;
            frame[1] = command;

            ByteArrayExtensions.WriteUInt16LittleEndian(frame, 2, ProtocolSequence);

            Buffer.BlockCopy(payload, 0, frame, PayloadOffset, payload.Length);

            return frame;
        }

        /// <summary>
        /// Creates legacy sensor payload.
        /// </summary>
        /// <param name="blockIndex">The block index used by the operation.</param>
        /// <returns>The newly created legacy sensor payload entries.</returns>
        /// <exception cref="ArgumentOutOfRangeException">
        /// Thrown when <paramref name="blockIndex"/> is outside the supported range.
        /// </exception>
        public static byte[] CreateLegacySensorPayload(int blockIndex)
        {
            if (blockIndex < 0 || blockIndex > 2)
            {
                throw new ArgumentOutOfRangeException(nameof(blockIndex));
            }

            var payload = new byte[LegacyPayloadLength];
            var sensorBase = blockIndex switch
            {
                0 => 1,
                1 => 12,
                _ => 16,
            };
            var groupEnd = blockIndex switch
            {
                0 => 5,
                1 => 15,
                _ => 19,
            };

            // Populate the three legacy sensor request slots with their block-specific register ranges.
            for (int index = 0; index < 3; ++index)
            {
                var offset = index * 10;

                payload[offset]     = 1;
                payload[offset + 2] = (byte)(sensorBase + index);
                payload[offset + 5] = 1;
                payload[offset + 7] = (byte)groupEnd;
            }

            return payload;
        }

        /// <summary>
        /// Creates read sensors payload.
        /// </summary>
        /// <param name="productID">The product identifier.</param>
        /// <returns>The newly created read sensors payload entries.</returns>
        public static byte[] CreateReadSensorsPayload(ushort productID)
        {
            var payload = new byte[BasePayloadLength];

            payload[0] = 1;
            payload[1] = UsesAlternateSensorSelector(productID)
                ? AlternateSensorSelector
                : StandardSensorSelector;

            return payload;
        }

        /// <summary>
        /// Creates read sensors request.
        /// </summary>
        /// <param name="productID">The product identifier.</param>
        /// <returns>The newly created read sensors request entries.</returns>
        public static byte[] CreateReadSensorsRequest(ushort productID)
        {
            return CreateCommandRequest(ReadSensorsCommand, CreateReadSensorsPayload(productID));
        }

        /// <summary>
        /// Creates water flow payload.
        /// </summary>
        /// <returns>The newly created water flow payload entries.</returns>
        public static byte[] CreateWaterFlowPayload()
        {
            var payload = new byte[WaterFlowPayloadLength];

            payload[0] = 1;
            payload[1] = WaterFlowSelector;

            return payload;
        }

        /// <summary>
        /// Processes decode sensor data for the nuc 126 protocol component.
        /// </summary>
        /// <param name="productID">The product identifier.</param>
        /// <param name="basePayload">The base payload used by the operation.</param>
        /// <param name="waterFlowPayload">The water flow payload used by the operation.</param>
        /// <param name="legacyGroupA">The legacy group A used by the operation.</param>
        /// <param name="legacyGroupB">The legacy group B used by the operation.</param>
        /// <returns>The value produced by decode sensor data.</returns>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="basePayload"/> is <see langword="null"/>.
        /// </exception>
        public static Nuc126SensorSnapshot DecodeSensorData(
            ushort productID,
            byte[] basePayload,
            byte[] waterFlowPayload,
            IReadOnlyList<byte[]> legacyGroupA,
            IReadOnlyList<byte[]> legacyGroupB)
        {
            if (basePayload == null)
            {
                throw new ArgumentNullException(nameof(basePayload));
            }

            var snapshot = new Nuc126SensorSnapshot();

            DecodeBaseSensors(productID, basePayload, snapshot);

            if (UsesLegacySensors(productID))
            {
                DecodeLegacySensors(productID, legacyGroupA, legacyGroupB, snapshot);
            }

            if (UsesWaterFlow(productID))
            {
                DecodeWaterFlow(waterFlowPayload, snapshot);
            }

            return snapshot;
        }

        /// <summary>
        /// Attempts to extract response payload.
        /// </summary>
        /// <param name="report">The report used by the operation.</param>
        /// <param name="bytesRead">The bytes read used by the operation.</param>
        /// <param name="command">The command used by the operation.</param>
        /// <param name="expectedSelector">The expected selector used by the operation.</param>
        /// <param name="payloadLength">The payload length used by the operation.</param>
        /// <param name="payload">When this method returns, contains the payload result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        public static bool TryExtractResponsePayload(
            byte[] report,
            int bytesRead,
            byte command,
            byte expectedSelector,
            int payloadLength,
            out byte[] payload)
        {
            payload = null;

            // Locate the fixed 64-byte protocol frame within the HID report, then copy only the
            // caller-requested payload after checking the frame size and payload length.
            if (payloadLength < 0 || payloadLength > FrameLength - PayloadOffset)
            {
                return false;
            }

            var frameOffset = FindFrameOffset(report, bytesRead);

            if (frameOffset < 0 || bytesRead < frameOffset + FrameLength)
            {
                return false;
            }

            if (report[frameOffset] != FrameMarker
             || report[frameOffset + 1] != command
             || report[frameOffset + PayloadOffset + 1] != expectedSelector)
            {
                return false;
            }

            payload = new byte[payloadLength];

            Buffer.BlockCopy(report, frameOffset + PayloadOffset, payload, 0, payload.Length);

            return true;
        }

        /// <summary>
        /// Processes uses legacy sensors for the nuc 126 protocol component.
        /// </summary>
        /// <param name="productID">The product identifier.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        public static bool UsesLegacySensors(ushort productID)
        {
            return s_legacyProductIDs.Contains(productID);
        }

        /// <summary>
        /// Processes uses water flow for the nuc 126 protocol component.
        /// </summary>
        /// <param name="productID">The product identifier.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        public static bool UsesWaterFlow(ushort productID)
        {
            return s_waterFlowProductIDs.Contains(productID);
        }

        #endregion

        #region Private

        /// <summary>
        /// Processes decode base sensors for the nuc 126 protocol component.
        /// </summary>
        /// <param name="productID">The product identifier.</param>
        /// <param name="payload">The payload used by the operation.</param>
        /// <param name="snapshot">The snapshot used by the operation.</param>
        private static void DecodeBaseSensors(ushort productID, IReadOnlyList<byte> payload, Nuc126SensorSnapshot snapshot)
        {
            for (int index = 0; index < 4; ++index)
            {
                // Decode the common sensor prefix first; product-specific decoders can then append channels without duplicating base offsets.
                if (10 + index < payload.Count)
                {
                    snapshot.SetTemperature(index, Nuc126ValueDecoder.DecodeTemperature(payload[10 + index]));
                }
            }

            for (int index = 0; index < 4; ++index)
            {
                var offset = 2 + index * 2;

                if (offset + 1 < payload.Count)
                {
                    snapshot.SetVoltage(index, Nuc126ValueDecoder.DecodeVoltage(ReadUInt16(payload, offset)));
                }
            }

            if (!s_modernExtendedVoltageProductIDs.Contains(productID))
            {
                return;
            }

            for (int index = 4; index < Nuc126SensorSnapshot.VoltageCount; ++index)
            {
                var offset = 6 + index * 2;

                if (offset + 1 < payload.Count)
                {
                    snapshot.SetVoltage(index, Nuc126ValueDecoder.DecodeVoltage(ReadUInt16(payload, offset)));
                }
            }
        }

        /// <summary>
        /// Processes decode legacy sensors for the nuc 126 protocol component.
        /// </summary>
        /// <param name="productID">The product identifier.</param>
        /// <param name="groupA">The group A used by the operation.</param>
        /// <param name="groupB">The group B used by the operation.</param>
        /// <param name="snapshot">The snapshot used by the operation.</param>
        private static void DecodeLegacySensors(
            ushort productID,
            IReadOnlyList<byte[]> groupA,
            IReadOnlyList<byte[]> groupB,
            Nuc126SensorSnapshot snapshot)
        {
            var groupABlock1 = GetBlock(groupA, 0);
            var groupABlock2 = GetBlock(groupA, 1);
            var groupABlock3 = GetBlock(groupA, 2);
            var groupBBlock1 = GetBlock(groupB, 0);
            var groupBBlock2 = GetBlock(groupB, 1);
            var groupBBlock3 = GetBlock(groupB, 2);

            // Legacy firmware splits three fan channels across corresponding blocks in the two response groups.
            for (int index = 0; index < 3; ++index)
            {
                var offset = 4 + index * 10;

                if (HasPair(groupABlock2, offset, offset + 5))
                {
                    snapshot.SetVoltage(
                        4 + index,
                        Nuc126ValueDecoder.DecodeLegacyVoltage(groupABlock2[offset], groupABlock2[offset + 5]));
                }

                if (HasPair(groupABlock3, offset, offset + 5))
                {
                    snapshot.SetFanSpeed(
                        index,
                        Nuc126ValueDecoder.DecodeFanSpeed(groupABlock3[offset], groupABlock3[offset + 5]));
                }

                if (HasPair(groupBBlock3, offset, offset + 5))
                {
                    snapshot.SetFanSpeed(
                        4 + index,
                        Nuc126ValueDecoder.DecodeFanSpeed(groupBBlock3[offset], groupBBlock3[offset + 5]));
                }
            }

            if (productID == MS7B10ProductID)
            {
                // Decode the three additional voltage channels exposed by this controller revision.
                for (int index = 0; index < 3; ++index)
                {
                    var offset = 4 + index * 10;

                    if (HasPair(groupBBlock2, offset, offset + 5))
                    {
                        snapshot.SetVoltage(
                            7 + index,
                            Nuc126ValueDecoder.DecodeLegacyVoltage(groupBBlock2[offset], groupBBlock2[offset + 5]));
                    }
                }
            }

            if (productID == MS7C34ProductID || productID == MS7C36ProductID)
            {
                if (HasPair(groupBBlock1, 4, 9))
                {
                    snapshot.SetTemperature(7, Nuc126ValueDecoder.DecodeRtdTemperature(groupBBlock1[4], groupBBlock1[9]));
                }

                if (HasPair(groupBBlock1, 14, 19))
                {
                    snapshot.SetTemperature(8, Nuc126ValueDecoder.DecodeRtdTemperature(groupBBlock1[14], groupBBlock1[19]));
                }
            }
        }

        /// <summary>
        /// Processes decode water flow for the nuc 126 protocol component.
        /// </summary>
        /// <param name="payload">The payload used by the operation.</param>
        /// <param name="snapshot">The snapshot used by the operation.</param>
        private static void DecodeWaterFlow(IReadOnlyList<byte> payload, Nuc126SensorSnapshot snapshot)
        {
            if (payload == null || payload.Count < 5 || payload[1] == 0)
            {
                return;
            }

            snapshot.WaterFlow = Nuc126ValueDecoder.DecodeWaterFlow(ReadUInt16(payload, 3));
        }

        /// <summary>
        /// Processes find frame offset for the nuc 126 protocol component.
        /// </summary>
        /// <param name="report">The report used by the operation.</param>
        /// <param name="bytesRead">The bytes read used by the operation.</param>
        /// <returns>The value produced by find frame offset.</returns>
        private static int FindFrameOffset(byte[] report, int bytesRead)
        {
            if (report == null || bytesRead <= 0 || bytesRead > report.Length)
            {
                return -1;
            }

            if (report[0] == FrameMarker)
            {
                return 0;
            }

            return bytesRead > 1 && report[1] == FrameMarker ? 1 : -1;
        }

        /// <summary>
        /// Retrieves block.
        /// </summary>
        /// <param name="blocks">The blocks used by the operation.</param>
        /// <param name="index">The zero-based index of the target entry.</param>
        /// <returns>The requested block entries.</returns>
        private static byte[] GetBlock(IReadOnlyList<byte[]> blocks, int index)
        {
            return blocks != null && index >= 0 && index < blocks.Count
                 ? blocks[index]
                 : null;
        }

        /// <summary>
        /// Determines whether pair.
        /// </summary>
        /// <param name="values">The values used by the operation.</param>
        /// <param name="firstIndex">The first index used by the operation.</param>
        /// <param name="secondIndex">The second index used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool HasPair(IReadOnlyList<byte> values, int firstIndex, int secondIndex)
        {
            return values != null
                && firstIndex >= 0
                && secondIndex >= 0
                && firstIndex < values.Count
                && secondIndex < values.Count;
        }

        /// <summary>
        /// Reads UInt16 from the underlying device or platform.
        /// </summary>
        /// <param name="values">The values used by the operation.</param>
        /// <param name="offset">The zero-based byte offset at which processing begins.</param>
        /// <returns>The UInt16 value read from the underlying device or platform.</returns>
        private static ushort ReadUInt16(IReadOnlyList<byte> values, int offset)
        {
            return (ushort)(values[offset] | values[offset + 1] << 8);
        }

        /// <summary>
        /// Processes uses alternate sensor selector for the nuc 126 protocol component.
        /// </summary>
        /// <param name="productID">The product identifier.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool UsesAlternateSensorSelector(ushort productID)
        {
            return s_alternateSelectorProductIDs.Contains(productID);
        }

        #endregion
    }
}
