// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Extensions;

namespace BlackSharp.Hardware.PowerMonitor.Protocols.AquaComputer
{
    /// <summary>
    /// Provides the AMPINEL protocol implementation used by the hardware monitoring system.
    /// </summary>
    internal static class AmpinelProtocol
    {
        #region Fields

        /// <summary>
        /// Defines the fixed known product ID value used by this component.
        /// </summary>
        public const int    KnownProductID                   = 0xF015;

        /// <summary>
        /// Defines the fixed sensor input report ID value used by this component.
        /// </summary>
        public const byte   SensorInputReportID              = 0x01;

        /// <summary>
        /// Defines the fixed names feature report ID value used by this component.
        /// </summary>
        public const byte   NamesFeatureReportID             = 0x08;

        /// <summary>
        /// Defines the fixed known structure ID value used by this component.
        /// </summary>
        public const ushort KnownStructureID                 = 101;

        /// <summary>
        /// Defines the expected size of device header length.
        /// </summary>
        public const int    DeviceHeaderLength               = 39;

        /// <summary>
        /// Defines the expected size of sensor status block length.
        /// </summary>
        public const int    SensorStatusBlockLength          = 494;

        /// <summary>
        /// Defines the expected size of parsed input length.
        /// </summary>
        public const int    ParsedInputLength                = DeviceHeaderLength + SensorStatusBlockLength;

        /// <summary>
        /// Defines the expected size of observed input report length.
        /// </summary>
        public const int    ObservedInputReportLength        = 544;

        /// <summary>
        /// Defines the expected size of sensor count.
        /// </summary>
        public const int    SensorCount                      = 20;

        /// <summary>
        /// Defines the expected size of channel count.
        /// </summary>
        public const int    ChannelCount                     = 6;

        /// <summary>
        /// Defines the expected size of log count.
        /// </summary>
        public const int    LogCount                         = 10;

        /// <summary>
        /// Defines the expected size of feature name count.
        /// </summary>
        public const int    FeatureNameCount                 = 40;

        /// <summary>
        /// Defines the expected size of feature name length.
        /// </summary>
        public const int    FeatureNameLength                = 24;

        /// <summary>
        /// Defines the expected size of required names feature report length.
        /// </summary>
        public const int    RequiredNamesFeatureReportLength = 1 + FeatureNameCount * FeatureNameLength;

        #endregion

        #region Public

        /// <summary>
        /// Attempts to parse input report.
        /// </summary>
        /// <param name="report">The report used by the operation.</param>
        /// <param name="names">The names used by the operation.</param>
        /// <param name="snapshot">When this method returns, contains the snapshot result.</param>
        /// <param name="reason">When this method returns, contains the reason result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        /// <exception cref="InvalidDataException">Thrown when the operation cannot be completed.</exception>
        public static bool TryParseInputReport(
            byte[] report,
            AmpinelNames names,
            out AmpinelSnapshot snapshot,
            out string reason)
        {
            snapshot = null;

            if (report == null || report.Length < ParsedInputLength)
            {
                reason = "The AMPINEL input report is shorter than the verified structure.";

                return false;
            }

            if (report[0] != SensorInputReportID)
            {
                reason = "The AMPINEL input report ID is not 0x01.";

                return false;
            }

            // Parse the verified fixed-size regions independently so an offset error cannot silently shift every following value.
            try
            {
                var header = new AmpinelBinaryReader(report, 0, DeviceHeaderLength);

                var deviceInfo = ReadDeviceInfo(header);

                if (header.Position != DeviceHeaderLength)
                {
                    throw new InvalidDataException("The AMPINEL device header has an unexpected size.");
                }

                if (deviceInfo.StructureID != KnownStructureID)
                {
                    reason = "The AMPINEL structure ID is not supported.";

                    return false;
                }

                var status = new AmpinelBinaryReader(report, DeviceHeaderLength, SensorStatusBlockLength);

                var clock = ReadClock(status);

                if (!clock.IsPlausible)
                {
                    reason = "The AMPINEL status timestamp is not plausible.";

                    return false;
                }

                var settingsChanged = status.ReadByte();
                var profileID       = status.ReadByte();
                var effectiveNames  = names ?? AmpinelNames.Default;
                var sensors         = new AmpinelSensorItem[SensorCount];

                // Decode every fixed-width sensor record from the Ampinel status report.
                for (int index = 0; index < sensors.Length; ++index)
                {
                    sensors[index] = new AmpinelSensorItem
                    {
                        Index    = index,
                        Name     = effectiveNames.GetSensorName(index),
                        UnitCode = status.ReadByte(),
                        RawValue = status.ReadInt16BigEndian(),
                    };
                }

                var currentLowPass    = status.ReadInt16BigEndianArray(ChannelCount);
                var voltageInLowPass  = status.ReadInt16BigEndianArray(ChannelCount);
                var voltageOutLowPass = status.ReadInt16BigEndianArray(ChannelCount);
                var powerLowPass      = status.ReadInt16BigEndianArray(ChannelCount);
                var powerLossLowPass  = status.ReadInt16BigEndianArray(ChannelCount);
                var mosfetResistance  = status.ReadInt16BigEndianArray(ChannelCount);
                var inputPinStates    = status.ReadBytes(8);
                var outputPinStates   = status.ReadBytes(8);

                var result = new AmpinelSnapshot
                {
                    DeviceInfo               = deviceInfo,
                    DeviceClock              = clock,
                    SettingsChanged          = settingsChanged,
                    ProfileID                = profileID,
                    Sensors                  = sensors,
                    CurrentLowPass           = currentLowPass,
                    VoltageInLowPass         = voltageInLowPass,
                    VoltageOutLowPass        = voltageOutLowPass,
                    PowerLowPass             = powerLowPass,
                    PowerLossLowPass         = powerLossLowPass,
                    MosfetResistance         = mosfetResistance,
                    InputPinStates           = inputPinStates,
                    OutputPinStates          = outputPinStates,
                    PowerTotalLowPass        = status.ReadInt16BigEndian(),
                    CurrentTotalLowPass      = status.ReadInt16BigEndian(),
                    CurrentDeviationLowPass  = status.ReadInt16BigEndian(),
                    PowerLossTotalLowPass    = status.ReadInt16BigEndian(),
                    VoltageInAverage         = status.ReadInt16BigEndian(),
                    PowerTotalMaximum        = status.ReadInt16BigEndian(),
                    CurrentTotalMaximum      = status.ReadInt16BigEndian(),
                    HotspotMaximum           = status.ReadInt16BigEndian(),
                    TemperatureConnectorIn   = status.ReadInt16BigEndian(),
                    TemperatureConnectorOut  = status.ReadInt16BigEndian(),
                    TemperaturePcb1          = status.ReadInt16BigEndian(),
                    TemperaturePcb2          = status.ReadInt16BigEndian(),
                    TemperatureExternal      = status.ReadInt16BigEndian(),
                    TemperatureHotspot       = status.ReadInt16BigEndian(),
                    TemperatureHotspotPcb    = status.ReadInt16BigEndian(),
                    ControlMode              = status.ReadUInt16BigEndian(),
                    SensorMode               = status.ReadUInt16BigEndian(),
                    BalancePowerLimit        = status.ReadInt16BigEndian(),
                    BalancePowerLimitCurrent = status.ReadInt16BigEndian(),
                    Alarm1                   = status.ReadUInt32BigEndian(),
                    Alarm2                   = status.ReadUInt32BigEndian(),
                    AlarmBuffer1             = status.ReadUInt32BigEndian(),
                    AlarmBuffer2             = status.ReadUInt32BigEndian(),
                    AlarmLevel               = status.ReadInt16BigEndian(),
                    AlarmTimer               = status.ReadInt16BigEndian(),
                    LastSavedLog             = ReadLogItem(status),
                };

                result.Log = new AmpinelLogItem[LogCount];

                for (int index = 0; index < result.Log.Length; ++index)
                {
                    result.Log[index] = ReadLogItem(status);
                }

                result.Counter = status.ReadUInt16BigEndianArray(ChannelCount);

                if (status.Position != SensorStatusBlockLength)
                {
                    throw new InvalidDataException("The AMPINEL sensor/status block has an unexpected size.");
                }

                int trailerLength = report.Length - ParsedInputLength;

                result.TransportTrailer = trailerLength > 0
                    ? report.CopyRange(ParsedInputLength, trailerLength)
                    : Array.Empty<byte>();

                snapshot = result;
                reason   = null;

                return true;
            }
            catch (InvalidDataException exception)
            {
                reason = exception.Message;

                return false;
            }
            catch (ArgumentOutOfRangeException exception)
            {
                reason = exception.Message;

                return false;
            }
        }

        /// <summary>
        /// Attempts to parse names feature report.
        /// </summary>
        /// <param name="report">The report used by the operation.</param>
        /// <param name="names">When this method returns, contains the names result.</param>
        /// <param name="reason">When this method returns, contains the reason result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        public static bool TryParseNamesFeatureReport(byte[] report, out AmpinelNames names, out string reason)
        {
            names = null;

            // Names occupy fixed UTF-16 slots; validate framing before decoding each slot independently.
            if (report == null || report.Length < RequiredNamesFeatureReportLength)
            {
                reason = "The AMPINEL names feature report is too short.";

                return false;
            }

            if (report[0] != NamesFeatureReportID)
            {
                reason = "The AMPINEL names feature report ID is not 0x08.";

                return false;
            }

            var allNames           = new string[FeatureNameCount];
            int plausibleNameCount = 0;

            // Decode and validate every channel name stored in the feature report.
            for (int index = 0; index < allNames.Length; ++index)
            {
                int offset = 1 + index * FeatureNameLength;

                allNames[index] = ReadFixedText(report, offset, FeatureNameLength);

                if (index < SensorCount && !string.IsNullOrWhiteSpace(allNames[index]))
                {
                    ++plausibleNameCount;
                }
            }

            if (plausibleNameCount < 8)
            {
                reason = "The AMPINEL names feature report does not contain enough plausible sensor names.";

                return false;
            }

            var sensorNames     = new string[SensorCount];
            var additionalNames = new string[FeatureNameCount - SensorCount];

            Array.Copy(allNames, 0          , sensorNames    , 0, sensorNames.Length    );
            Array.Copy(allNames, SensorCount, additionalNames, 0, additionalNames.Length);

            names  = new AmpinelNames(sensorNames, additionalNames);
            reason = null;

            return true;
        }

        #endregion

        #region Private

        /// <summary>
        /// Reads device info from the underlying device or platform.
        /// </summary>
        /// <param name="reader">The reader used by the operation.</param>
        /// <returns>The device info value read from the underlying device or platform.</returns>
        private static AmpinelDeviceInfo ReadDeviceInfo(AmpinelBinaryReader reader)
        {
            // Consume every field in its on-wire order to keep the reader aligned with the following section.
            return new AmpinelDeviceInfo
            {
                ReportID              = reader.ReadByte(),
                StructureID           = reader.ReadUInt16BigEndian(),
                SerialNumber          = reader.ReadUInt32BigEndian(),
                HardwareVersion       = reader.ReadUInt16BigEndian(),
                DeviceType            = reader.ReadUInt16BigEndian(),
                BootloaderVersion     = reader.ReadUInt16BigEndian(),
                FirmwareVersion       = reader.ReadUInt16BigEndian(),
                SystemState           = reader.ReadUInt32BigEndian(),
                FeatureUnlock         = reader.ReadByte(),
                DeviceTime            = reader.ReadUInt32BigEndian(),
                PowerUpCount          = reader.ReadUInt32BigEndian(),
                RuntimeTotal          = reader.ReadUInt32BigEndian(),
                TimeSinceLastKeyPress = reader.ReadUInt16BigEndian(),
                Language              = reader.ReadByte(),
                Timestamp             = reader.ReadUInt32BigEndian(),
            };
        }

        /// <summary>
        /// Reads clock from the underlying device or platform.
        /// </summary>
        /// <param name="reader">The reader used by the operation.</param>
        /// <returns>The clock value read from the underlying device or platform.</returns>
        private static AmpinelTime ReadClock(AmpinelBinaryReader reader)
        {
            return new AmpinelTime
            {
                Second  = reader.ReadByte(),
                Minute  = reader.ReadByte(),
                Hour    = reader.ReadByte(),
                Day     = reader.ReadByte(),
                Month   = reader.ReadByte(),
                Year    = reader.ReadUInt16BigEndian(),
                YearDay = reader.ReadUInt16BigEndian(),
                WeekDay = reader.ReadByte(),
            };
        }

        /// <summary>
        /// Reads log item from the underlying device or platform.
        /// </summary>
        /// <param name="reader">The reader used by the operation.</param>
        /// <returns>The log item value read from the underlying device or platform.</returns>
        private static AmpinelLogItem ReadLogItem(AmpinelBinaryReader reader)
        {
            // Decode the fixed log record sequentially because the report carries no per-field offsets.
            return new AmpinelLogItem
            {
                Time               = reader.ReadUInt32BigEndian(),
                ItemID             = reader.ReadByte(),
                EventID            = reader.ReadByte(),
                AlarmLevel         = reader.ReadInt16BigEndian(),
                CurrentTotal       = reader.ReadInt16BigEndian(),
                CurrentDeviation   = reader.ReadInt16BigEndian(),
                PeakCurrent        = reader.ReadInt16BigEndian(),
                HotspotTemperature = reader.ReadInt16BigEndian(),
                Alarm1             = reader.ReadUInt32BigEndian(),
                Alarm2             = reader.ReadUInt32BigEndian(),
            };
        }

        /// <summary>
        /// Reads fixed text from the underlying device or platform.
        /// </summary>
        /// <param name="buffer">The buffer that receives or supplies the operation data.</param>
        /// <param name="offset">The zero-based byte offset at which processing begins.</param>
        /// <param name="length">The number of bytes or entries to process.</param>
        /// <returns>The fixed text value read from the underlying device or platform.</returns>
        private static string ReadFixedText(byte[] buffer, int offset, int length)
        {
            int end     = offset;
            var maximum = Math.Min(buffer.Length, offset + length);

            // Locate the first terminator without reading beyond the field's fixed-width slot.
            while (end < maximum && buffer[end] != 0)
            {
                ++end;
            }

            int textLength = end - offset;
            var characters = new char[textLength];

            // Preserve the protocol's one-byte character mapping instead of applying the process code page.
            for (int index = 0; index < characters.Length; ++index)
            {
                characters[index] = (char)buffer[offset + index];
            }

            return new string(characters).Trim();
        }

        #endregion
    }
}
