// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.GPU.Interop.Nvidia;
using BlackSharp.Hardware.GPU.Interop.Nvidia.Enums;
using BlackSharp.Hardware.GPU.Interop.Nvidia.Structures;
using BlackSharp.Hardware.GPU.Models;
using System.Buffers.Binary;

namespace BlackSharp.Hardware.GPU.Sensors.Nvidia
{
    /// <summary>
    /// Reads the electrical channels exposed by the NVIDIA power monitor.
    /// </summary>
    internal sealed class NvidiaGpuPowerMonitorReader
    {
        #region Fields

        /// <summary>
        /// Defines the number of channels and relationships in the power-monitor packets.
        /// </summary>
        private const int ChannelCount = 32;

        /// <summary>
        /// Defines the location of the power-monitor support flag.
        /// </summary>
        private const int InfoSupportedOffset = 4;

        /// <summary>
        /// Defines the location of the information packet's channel mask.
        /// </summary>
        private const int InfoChannelMaskOffset = 16;

        /// <summary>
        /// Defines the size of the information packet's header in bytes.
        /// </summary>
        private const int InfoHeaderSize = 40;

        /// <summary>
        /// Defines the size of one channel information record in bytes.
        /// </summary>
        private const int InfoChannelSize = 60;

        /// <summary>
        /// Defines the version 1 channel relationship size in bytes.
        /// </summary>
        private const int InfoV1RelationshipSize = 24;

        /// <summary>
        /// Defines the version 3 channel relationship size in bytes.
        /// </summary>
        private const int InfoV3RelationshipSize = 40;

        /// <summary>
        /// Defines the offset of the channel type in an information record.
        /// </summary>
        private const int InfoTypeOffset = 12;

        /// <summary>
        /// Defines the offset of the rail ID in a channel information record.
        /// </summary>
        private const int InfoRailOffset = 16;

        /// <summary>
        /// Defines the size of the version 1 information packet.
        /// </summary>
        private const int InfoV1Size = InfoHeaderSize + ChannelCount * (InfoChannelSize + InfoV1RelationshipSize);

        /// <summary>
        /// Defines the size of the version 3 information packet.
        /// </summary>
        private const int InfoV3Size = InfoHeaderSize + ChannelCount * (InfoChannelSize + InfoV3RelationshipSize);

        /// <summary>
        /// Defines the location of the status packet's channel mask.
        /// </summary>
        private const int StatusChannelMaskOffset = 4;

        /// <summary>
        /// Defines the size of the status packet's header in bytes.
        /// </summary>
        private const int StatusHeaderSize = 28;

        /// <summary>
        /// Defines the size of one packed channel measurement in bytes.
        /// </summary>
        private const int StatusChannelSize = 44;

        /// <summary>
        /// Defines the location of the channel's mean power in milliwatts.
        /// </summary>
        private const int StatusPowerOffset = 0;

        /// <summary>
        /// Defines the location of the channel's current in milliamperes.
        /// </summary>
        private const int StatusCurrentOffset = 12;

        /// <summary>
        /// Defines the location of the channel's voltage in microvolts.
        /// </summary>
        private const int StatusVoltageOffset = 16;

        /// <summary>
        /// Defines the size of the NVIDIA power-monitor status packet.
        /// </summary>
        private const int StatusSize = StatusHeaderSize + ChannelCount * StatusChannelSize;

        /// <summary>
        /// Defines the size of the alternate status packet in bytes.
        /// </summary>
        private const int AlternateStatusSize = 0x24D8;

        /// <summary>
        /// Defines the size of the alternate measurement packet header.
        /// </summary>
        private const int AlternateStatusHeaderSize = 0x50;

        /// <summary>
        /// Defines the size of one alternate channel record in bytes.
        /// </summary>
        private const int AlternateStatusChannelSize = 0xD8;

        /// <summary>
        /// Defines the minimum usable voltage sample in microvolts.
        /// </summary>
        private const uint MinimumVoltageMicrovolts = 500;

        /// <summary>
        /// Defines the current component of the unavailable reading pair.
        /// </summary>
        private const uint UnavailableCurrentMilliamperes = 255;

        /// <summary>
        /// Defines the voltage component of the unavailable reading pair.
        /// </summary>
        private const uint UnavailableVoltageMicrovolts = 264;

        /// <summary>
        /// Stores the requested channel mask.
        /// </summary>
        private readonly uint _channelMask;

        /// <summary>
        /// Holds the native rail identifier at each channel index.
        /// </summary>
        private readonly byte[] _rails;

        /// <summary>
        /// Holds the processing type of each channel.
        /// </summary>
        private readonly NvidiaGpuPowerChannelType[] _channelTypes;

        /// <summary>
        /// Holds the mask of channels whose rail identifier occurs more than once.
        /// </summary>
        private readonly uint _duplicateRails;

        /// <summary>
        /// Stores the reusable native measurement packet.
        /// </summary>
        private readonly byte[] _status = new byte[StatusSize];

        /// <summary>
        /// Holds the reusable alternate status packet after its first request.
        /// </summary>
        private byte[] _alternateStatus;

        /// <summary>
        /// Records whether the most recent successful request used the alternate packet.
        /// </summary>
        private bool _preferAlternateStatus;

        #endregion

        #region Constructor

        /// <summary>
        /// Initializes the reader with the identified rail channels.
        /// </summary>
        /// <param name="rails">The power rail associated with each channel index.</param>
        /// <param name="channelTypes">The processing type of each channel.</param>
        /// <param name="channelMask">The mask of reported channels.</param>
        /// <param name="duplicateRails">The mask of channels with shared rail identifiers.</param>
        private NvidiaGpuPowerMonitorReader(byte[] rails, NvidiaGpuPowerChannelType[] channelTypes, uint channelMask, uint duplicateRails)
        {
            _rails          = rails;
            _channelTypes   = channelTypes;
            _channelMask    = channelMask;
            _duplicateRails = duplicateRails;
        }

        #endregion

        #region Public

        /// <summary>
        /// Queries the GPU and creates a reader for its identified rail channels.
        /// </summary>
        /// <param name="handle">The native GPU handle.</param>
        /// <returns>The reader for the reported channels, when available.</returns>
        public static NvidiaGpuPowerMonitorReader Create(NvidiaPhysicalGpuHandle handle)
        {
            return Create(info => NvidiaGpuNativeMethods.IsOk(NvidiaGpuNativeMethods.GetPowerMonitorInfo(handle, info)));
        }

        /// <summary>
        /// Reads the reported rail measurements into the GPU snapshot.
        /// </summary>
        /// <param name="handle">The native GPU handle.</param>
        /// <param name="snapshot">The GPU snapshot to populate.</param>
        public void Read(NvidiaPhysicalGpuHandle handle, GPULiveSensorSnapshot snapshot)
        {
            ReadCore(handle, static (gpu, packet) => NvidiaGpuNativeMethods.IsOk(NvidiaGpuNativeMethods.GetPowerMonitorStatus(gpu, packet)), snapshot);
        }

        #endregion

        #region Internal

        /// <summary>
        /// Creates a reader for the supported rails in the information packet.
        /// </summary>
        /// <param name="queryInfo">The operation that fills the power-monitor information packet.</param>
        /// <returns>The reader for the reported channels, when available.</returns>
        internal static NvidiaGpuPowerMonitorReader Create(Func<byte[], bool> queryInfo)
        {
            return Create(queryInfo, InfoV3Size, 3) ?? Create(queryInfo, InfoV1Size, 1);
        }

        /// <summary>
        /// Reads a rail measurement snapshot through the supplied status query.
        /// </summary>
        /// <param name="queryStatus">The operation that fills the power-monitor status packet.</param>
        /// <param name="snapshot">The GPU snapshot to populate.</param>
        internal void Read(Func<byte[], bool> queryStatus, GPULiveSensorSnapshot snapshot)
        {
            ReadCore(queryStatus, static (query, packet) => query(packet), snapshot);
        }

        #endregion

        #region Private

        /// <summary>
        /// Queries an information packet and registers the channels selected by its mask.
        /// </summary>
        /// <param name="queryInfo">The operation that fills the information packet.</param>
        /// <param name="size">The size of the native packet in bytes.</param>
        /// <param name="version">The native packet version.</param>
        /// <returns>The reader for the reported channels, or null if none are available.</returns>
        private static NvidiaGpuPowerMonitorReader Create(Func<byte[], bool> queryInfo, int size, int version)
        {
            var info = new byte[size];
            var encodedVersion = size | (version << 16);
            BinaryPrimitives.WriteInt32LittleEndian(info, encodedVersion);

            if (!queryInfo(info)
             || BitConverter.ToInt32(info, 0) != encodedVersion
             || info[InfoSupportedOffset] == 0)
            {
                return null;
            }

            var channelMask = BitConverter.ToUInt32(info, InfoChannelMaskOffset);

            if (channelMask == 0)
            {
                return null;
            }

            var rails        = new byte[ChannelCount];
            var channelTypes = new NvidiaGpuPowerChannelType[ChannelCount];
            var railCounts   = new byte[byte.MaxValue + 1];

            // Record the native rail identifier and type for each reported channel.
            for (int i = 0; i < ChannelCount; ++i)
            {
                if ((channelMask & (1u << i)) == 0)
                {
                    continue;
                }

                int offset = InfoHeaderSize + i * InfoChannelSize;
                byte railID = info[offset + InfoRailOffset];

                rails[i] = railID;
                channelTypes[i] = (NvidiaGpuPowerChannelType)BitConverter.ToInt32(info, offset + InfoTypeOffset);

                railCounts[railID]++;
            }

            uint duplicateRails = 0;

            // Mark the channels that share a rail identifier.
            for (int i = 0; i < ChannelCount; ++i)
            {
                uint channel = 1u << i;

                if ((channelMask & channel) != 0 && railCounts[rails[i]] > 1)
                {
                    duplicateRails |= channel;
                }
            }

            return new NvidiaGpuPowerMonitorReader(rails, channelTypes, channelMask, duplicateRails);
        }

        /// <summary>
        /// Reads the preferred packet layout and tries the other layout if the query fails.
        /// </summary>
        /// <typeparam name="T">The context supplied to the status query.</typeparam>
        /// <param name="context">The context supplied to the status query.</param>
        /// <param name="queryStatus">The operation that fills the status packet.</param>
        /// <param name="snapshot">The GPU snapshot to populate.</param>
        private void ReadCore<T>(T context, Func<T, byte[], bool> queryStatus, GPULiveSensorSnapshot snapshot)
        {
            if (!TryReadStatus(context, queryStatus, snapshot, _preferAlternateStatus))
            {
                TryReadStatus(context, queryStatus, snapshot, !_preferAlternateStatus);
            }
        }

        /// <summary>
        /// Requests a status packet and decodes its returned channel readings.
        /// </summary>
        /// <typeparam name="T">The context supplied to the status query.</typeparam>
        /// <param name="context">The context supplied to the status query.</param>
        /// <param name="queryStatus">The operation that fills the status packet.</param>
        /// <param name="snapshot">The GPU snapshot to populate.</param>
        /// <param name="alternate">Whether to use the alternate packet layout.</param>
        /// <returns><see langword="true"/> if the driver returned the requested layout.</returns>
        private bool TryReadStatus<T>(T context, Func<T, byte[], bool> queryStatus, GPULiveSensorSnapshot snapshot, bool alternate)
        {
            var status  = alternate ? (_alternateStatus ??= new byte[AlternateStatusSize]) : _status;
            var header  = alternate ? AlternateStatusHeaderSize : StatusHeaderSize;
            var stride  = alternate ? AlternateStatusChannelSize : StatusChannelSize;

            var version = status.Length | (1 << 16);

            Array.Clear(status, 0, status.Length);

            BinaryPrimitives.WriteInt32LittleEndian(status, version);
            BinaryPrimitives.WriteUInt32LittleEndian(status.AsSpan(StatusChannelMaskOffset), _channelMask);

            // Mark output measurements unavailable until the driver fills their fields.
            for (int i = 0; i < ChannelCount; ++i)
            {
                if ((_channelMask & (1u << i)) == 0)
                {
                    continue;
                }

                var offset = header + i * stride;

                if (!alternate)
                {
                    BinaryPrimitives.WriteUInt32LittleEndian(status.AsSpan(offset + StatusPowerOffset), uint.MaxValue);
                }

                BinaryPrimitives.WriteUInt32LittleEndian(status.AsSpan(offset + StatusCurrentOffset), uint.MaxValue);
                BinaryPrimitives.WriteUInt32LittleEndian(status.AsSpan(offset + StatusVoltageOffset), uint.MaxValue);
            }

            if (!queryStatus(context, status) || BitConverter.ToInt32(status, 0) != version)
            {
                return false;
            }

            _preferAlternateStatus = alternate;
            DecodeStatus(status, header, stride, alternate, snapshot);

            return true;
        }

        /// <summary>
        /// Copies the available electrical readings for each returned channel into the snapshot.
        /// </summary>
        /// <param name="status">The returned status packet.</param>
        /// <param name="header">The channel array offset in bytes.</param>
        /// <param name="stride">The size of one channel record in bytes.</param>
        /// <param name="alternate">Whether the packet uses the alternate layout.</param>
        /// <param name="snapshot">The GPU snapshot to populate.</param>
        private void DecodeStatus(byte[] status, int header, int stride, bool alternate, GPULiveSensorSnapshot snapshot)
        {
            var measuredChannels = BitConverter.ToUInt32(status, StatusChannelMaskOffset) & _channelMask;

            // Decode each returned channel at its native index and convert its readings to SI units.
            for (int i = 0; i < ChannelCount; ++i)
            {
                uint channel = 1u << i;
                if ((measuredChannels & channel) == 0)
                {
                    continue;
                }

                var offset     = header + i * stride;
                var milliwatts = alternate ? uint.MaxValue : BitConverter.ToUInt32(status, offset + StatusPowerOffset);
                var milliamps  = BitConverter.ToUInt32(status, offset + StatusCurrentOffset);
                var microvolts = BitConverter.ToUInt32(status, offset + StatusVoltageOffset);

                if (milliamps == UnavailableCurrentMilliamperes && microvolts == UnavailableVoltageMicrovolts)
                {
                    continue;
                }

                double? voltage = microvolts >= MinimumVoltageMicrovolts && microvolts < uint.MaxValue ? microvolts / 1_000_000.0 : null;
                double? current = milliamps < uint.MaxValue && (milliamps > 0 || voltage.HasValue) ? milliamps / 1000.0 : null;
                double? power   = milliwatts < uint.MaxValue ? milliwatts / 1000.0 : null;

                if ((!power.HasValue || power.Value == 0) && current.HasValue && voltage.HasValue)
                {
                    power = current.Value * voltage.Value;
                }

                var  rail        = (NvidiaGpuPowerRail)_rails[i];
                var  type        = _channelTypes[i];
                bool isSum       = type == NvidiaGpuPowerChannelType.Summation;
                bool isEstimated = type is NvidiaGpuPowerChannelType.Estimation or NvidiaGpuPowerChannelType.PStateEstimation;

                if (rail == NvidiaGpuPowerRail.Pcie3V3Input && isEstimated)
                {
                    continue;
                }

                // Processed channels report power; their voltage and current fields can be calculation inputs.
                if (isSum || isEstimated
                 || type is NvidiaGpuPowerChannelType.Slow or NvidiaGpuPowerChannelType.GeminiCorrection or NvidiaGpuPowerChannelType.C1X)
                {
                    current = null;
                    voltage = null;
                }

                if (power.HasValue || current.HasValue || voltage.HasValue)
                {
                    snapshot.PowerRails.Add(new GPUPowerRailSnapshot(
                        i, _rails[i], (_duplicateRails & channel) != 0, isSum, isEstimated, power, current, voltage));
                }
            }
        }

        #endregion
    }
}
