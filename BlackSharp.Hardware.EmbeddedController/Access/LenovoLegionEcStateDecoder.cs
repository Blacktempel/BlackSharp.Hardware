// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Driver.Interop.Structures;
using BlackSharp.Hardware.EmbeddedController.Models;

namespace BlackSharp.Hardware.EmbeddedController.Access
{
    /// <summary>
    /// Decodes GKCN telemetry and translates percentage targets to the firmware RPM-table units.
    /// </summary>
    internal sealed class LenovoLegionEcStateDecoder
    {
        #region Fields

        /// <summary>
        /// Limits the tachometer readings accepted as measured revolutions per minute.
        /// </summary>
        private const uint MaximumFanSpeedRpm        = 10000;

        /// <summary>
        /// Limits the temperature bytes accepted as Celsius measurements.
        /// </summary>
        private const byte MaximumTemperatureCelsius = 125;

        /// <summary>
        /// The number of revolutions per minute represented by one RPM-table unit.
        /// </summary>
        private const uint RpmPerTableUnit           = 100;

        /// <summary>
        /// Stores the exact successful percentage requested for each native fan index.
        /// </summary>
        private readonly byte[] _requestedPercent = new byte[2];

        /// <summary>
        /// Stores the rounded table byte produced by each successful percentage request.
        /// </summary>
        private readonly byte[] _requestedRaw     = new byte[2];

        /// <summary>
        /// Stores the original maximum table byte used for each successful request.
        /// </summary>
        private readonly byte[] _requestedMaximum = new byte[2];

        /// <summary>
        /// Identifies fan indices with a cached successful percentage request.
        /// </summary>
        private uint            _requestedMask;

        #endregion

        #region Public

        /// <summary>
        /// Decodes available RPM, Celsius and active percentage targets from one raw response.
        /// </summary>
        /// <param name="packet">The raw firmware readings and session targets.</param>
        /// <param name="restorationPendingMask">The querying caller's pending fan write attempts.</param>
        /// <returns>The decoded state, with null for implausible or unavailable measurements and targets.</returns>
        public LenovoLegionEcState Decode(LenovoLegionEcPacket packet, uint restorationPendingMask = 0)
        {
            return new LenovoLegionEcState(
                DecodeFanSpeed(packet.Fan1Raw),
                DecodeFanSpeed(packet.Fan2Raw),
                DecodeTemperature(packet.CpuTemperature),
                DecodeTemperature(packet.GpuTemperature),
                DecodeTemperature(packet.SensorTemperature),
                packet.ManualMask,
                DecodeTarget(0, packet.ManualMask, packet.Fan1TargetRaw, packet.Fan1MaximumRaw),
                DecodeTarget(1, packet.ManualMask, packet.Fan2TargetRaw, packet.Fan2MaximumRaw),
                restorationPendingMask);
        }

        /// <summary>
        /// Calculates the nearest firmware RPM-table byte for a percentage of the original maximum.
        /// </summary>
        /// <param name="maximumRaw">The original maximum in hundreds of RPM; zero is unavailable.</param>
        /// <param name="percent">The requested percentage from zero through 100.</param>
        /// <param name="targetRaw">Receives the rounded target byte on success.</param>
        /// <returns>Whether the maximum and percentage describe a valid target.</returns>
        public static bool TryGetRawTarget(byte maximumRaw, byte percent, out byte targetRaw)
        {
            targetRaw = 0;

            if (maximumRaw == 0 || maximumRaw > MaximumFanSpeedRpm / RpmPerTableUnit || percent > 100)
            {
                return false;
            }

            targetRaw = (byte)((maximumRaw * percent + 50) / 100);

            return true;
        }

        /// <summary>
        /// Stores a supplied percentage, raw target and original maximum for matching subsequent responses.
        /// </summary>
        /// <param name="fanIndex">The native fan index, zero for CPU or one for GPU.</param>
        /// <param name="percent">The applied percentage.</param>
        /// <param name="targetRaw">The raw target accepted by the driver.</param>
        /// <param name="maximumRaw">The original maximum used for this request.</param>
        public void RememberTarget(byte fanIndex, byte percent, byte targetRaw, byte maximumRaw)
        {
            _requestedPercent[fanIndex] = percent;
            _requestedRaw[fanIndex]     = targetRaw;
            _requestedMaximum[fanIndex] = maximumRaw;
            _requestedMask             |= 1U << fanIndex;
        }

        /// <summary>
        /// Discards the cached percentage for one fan.
        /// </summary>
        /// <param name="fanIndex">The native fan index, zero for CPU or one for GPU.</param>
        public void ForgetTarget(byte fanIndex)
        {
            _requestedMask &= ~(1U << fanIndex);
        }

        /// <summary>
        /// Discards both cached percentage requests.
        /// </summary>
        public void ForgetTargets()
        {
            _requestedMask = 0;
        }

        #endregion

        #region Private

        /// <summary>
        /// Accepts the profile's tachometer word as RPM when it lies within the plausible range.
        /// </summary>
        /// <param name="raw">The raw tachometer word.</param>
        /// <returns>The measured RPM, including zero, or null above the plausible range.</returns>
        private static uint? DecodeFanSpeed(uint raw)
        {
            return raw <= MaximumFanSpeedRpm ? raw : (uint?)null;
        }

        /// <summary>
        /// Accepts the profile's temperature byte as Celsius when it lies within the plausible range.
        /// </summary>
        /// <param name="raw">The raw temperature byte.</param>
        /// <returns>The Celsius measurement, or null for unavailable or implausible bytes.</returns>
        private static byte? DecodeTemperature(byte raw)
        {
            return raw <= MaximumTemperatureCelsius ? raw : (byte?)null;
        }

        /// <summary>
        /// Resolves an active raw target to its exact cached request or a rounded percentage.
        /// </summary>
        /// <param name="fanIndex">The native fan index.</param>
        /// <param name="manualMask">The firmware's active target bits.</param>
        /// <param name="targetRaw">The active RPM-table byte.</param>
        /// <param name="maximumRaw">The original maximum RPM-table byte.</param>
        /// <returns>The active percentage, or null when no valid target is available.</returns>
        private byte? DecodeTarget(byte fanIndex, uint manualMask, byte targetRaw, byte maximumRaw)
        {
            var bit = 1U << fanIndex;

            if ((manualMask & bit) == 0 || maximumRaw == 0
             || maximumRaw > MaximumFanSpeedRpm / RpmPerTableUnit || targetRaw > maximumRaw)
            {
                _requestedMask &= ~bit;

                return null;
            }

            // Reuse the user's percentage only while both its encoded target and captured maximum still match.
            if ((_requestedMask & bit) != 0 && _requestedRaw[fanIndex] == targetRaw
             && _requestedMaximum[fanIndex] == maximumRaw)
            {
                return _requestedPercent[fanIndex];
            }

            _requestedMask &= ~bit;

            return (byte)((targetRaw * 100 + maximumRaw / 2) / maximumRaw);
        }

        #endregion
    }
}
