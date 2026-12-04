// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Converters;
using BlackSharp.Core.Converters.Enums;
using BlackSharp.Core.Extensions;
using BlackSharp.Core.Numerics;
using BlackSharp.Hardware.Abstractions;
using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Abstractions.Interfaces;
using BlackSharp.Hardware.Abstractions.Models;
using BlackSharp.Hardware.Abstractions.Units;
using BlackSharp.Hardware.Localization;
using BlackSharp.Hardware.Network.Reporting;
using System.Globalization;
using System.Text;

namespace BlackSharp.Hardware.Network.Models
{
    /// <summary>
    /// Provides the network hardware implementation used by the hardware monitoring system.
    /// </summary>
    public sealed class NetworkHardware :
        IHardware,
        IHardwareRefreshStatus,
        IHardwareReportProvider
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="NetworkHardware"/> class.
        /// </summary>
        /// <param name="snapshot">The snapshot used by the operation.</param>
        /// <param name="readingReader">The reading reader used by the operation.</param>
        /// <param name="sensorLifecycleOptions">The sensor lifecycle options used by the operation.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="snapshot"/> is <see langword="null"/>.
        /// </exception>
        /// <exception cref="ArgumentException">Thrown when <paramref name="snapshot"/> is invalid.</exception>
        internal NetworkHardware(
            NetworkInterfaceSnapshot snapshot,
            Func<string, NetworkInterfaceReading> readingReader,
            SensorLifecycleOptions sensorLifecycleOptions)
        {
            if (snapshot == null)
            {
                throw new ArgumentNullException(nameof(snapshot));
            }

            if (string.IsNullOrWhiteSpace(snapshot.ID))
            {
                throw new ArgumentException("The network interface snapshot must have a stable ID.", nameof(snapshot));
            }

            _interfaceID     = snapshot.ID.Trim();
            _id              = HardwareIDUtilities.CombineSegments(HardwareIDSegments.Network, HardwareIDUtilities.SanitizeSegment(_interfaceID, HardwareIDSegments.Network));
            _readingReader   = readingReader;
            _sensorLifecycle = new SensorLifecycleCollection(sensorLifecycleOptions);

            // Create stable sensor instances once and let the lifecycle collection decide which ones are visible for the
            // current adapter. This avoids replacing UI nodes when counters temporarily disappear.
            _downloadSpeed  = CreateSensor("DownloadSpeed" , SensorNameKey.DownloadSpeed , SensorType.Throughput, HardwareUnits.BytesPerSecond);
            _uploadSpeed    = CreateSensor("UploadSpeed"   , SensorNameKey.UploadSpeed   , SensorType.Throughput, HardwareUnits.BytesPerSecond);
            _downloadedData = CreateSensor("DownloadedData", SensorNameKey.DataDownloaded, SensorType.Data      , HardwareUnits.Bytes         );
            _uploadedData   = CreateSensor("UploadedData"  , SensorNameKey.DataUploaded  , SensorType.Data      , HardwareUnits.Bytes         );

            _downloadUtilization = CreateSensor("DownloadUtilization", SensorNameKey.DownloadUtilization, SensorType.Load, HardwareUnits.Percent);
            _uploadUtilization   = CreateSensor("UploadUtilization"  , SensorNameKey.UploadUtilization  , SensorType.Load, HardwareUnits.Percent);
            _networkUtilization  = CreateSensor("NetworkUtilization" , SensorNameKey.NetworkUtilization , SensorType.Load, HardwareUnits.Percent);

            _receiveLinkSpeed  = CreateSensor("ReceiveLinkSpeed" , SensorNameKey.ReceiveLinkSpeed , SensorType.Throughput, HardwareUnits.BytesPerSecond);
            _transmitLinkSpeed = CreateSensor("TransmitLinkSpeed", SensorNameKey.TransmitLinkSpeed, SensorType.Throughput, HardwareUnits.BytesPerSecond);
            _maximumLinkSpeed  = CreateSensor("MaximumLinkSpeed" , SensorNameKey.MaximumLinkSpeed , SensorType.Throughput, HardwareUnits.BytesPerSecond);

            var packetUnit = HardwareTextTranslation.GetText(HardwareTextKey.PacketUnit);

            _packetsReceived        = CreateSensor("PacketsReceived"       , SensorNameKey.PacketsReceived       , SensorType.Data, packetUnit);
            _packetsSent            = CreateSensor("PacketsSent"           , SensorNameKey.PacketsSent           , SensorType.Data, packetUnit);
            _receiveErrors          = CreateSensor("ReceiveErrors"         , SensorNameKey.ReceiveErrors         , SensorType.Data, packetUnit);
            _transmitErrors         = CreateSensor("TransmitErrors"        , SensorNameKey.TransmitErrors        , SensorType.Data, packetUnit);
            _receiveDiscards        = CreateSensor("ReceiveDiscards"       , SensorNameKey.ReceiveDiscards       , SensorType.Data, packetUnit);
            _transmitDiscards       = CreateSensor("TransmitDiscards"      , SensorNameKey.TransmitDiscards      , SensorType.Data, packetUnit);
            _unknownProtocolPackets = CreateSensor("UnknownProtocolPackets", SensorNameKey.UnknownProtocolPackets, SensorType.Data, packetUnit);
            _outputQueueLength      = CreateSensor("OutputQueueLength"     , SensorNameKey.OutputQueueLength     , SensorType.Data, packetUnit);

            _wirelessSignalQuality = CreateSensor("WirelessSignalQuality", SensorNameKey.WiFiSignalQuality, SensorType.Load, HardwareUnits.Percent);

            // Keep a single ordered candidate list for lifecycle updates and report generation; the individual fields
            // remain available for fast assignment during refresh.
            _sensorCandidates = new ISensor[]
            {
                _downloadSpeed,
                _uploadSpeed,
                _downloadedData,
                _uploadedData,
                _downloadUtilization,
                _uploadUtilization,
                _networkUtilization,
                _receiveLinkSpeed,
                _transmitLinkSpeed,
                _maximumLinkSpeed,
                _packetsReceived,
                _packetsSent,
                _receiveErrors,
                _transmitErrors,
                _receiveDiscards,
                _transmitDiscards,
                _unknownProtocolPackets,
                _outputQueueLength,
                _wirelessSignalQuality,
            };

            // Apply the enumeration snapshot last so identity and metadata are visible together with the initialized
            // sensor surface from the first observation of this adapter.
            ApplySnapshot(snapshot);
        }

        #endregion

        #region Fields

        /// <summary>
        /// Stores the downloaded data state associated with this instance.
        /// </summary>
        private readonly NetworkSensor                         _downloadedData;

        /// <summary>
        /// Stores the download speed state associated with this instance.
        /// </summary>
        private readonly NetworkSensor                         _downloadSpeed;

        /// <summary>
        /// Stores the download utilization state associated with this instance.
        /// </summary>
        private readonly NetworkSensor                         _downloadUtilization;

        private readonly string                                _id;

        /// <summary>
        /// Stores the known sensor candidates entries used by this component.
        /// </summary>
        private readonly IReadOnlyList<ISensor>                _sensorCandidates;

        private readonly string                                _interfaceID;

        /// <summary>
        /// Stores the maximum link speed state associated with this instance.
        /// </summary>
        private readonly NetworkSensor                         _maximumLinkSpeed;

        /// <summary>
        /// Stores the network utilization state associated with this instance.
        /// </summary>
        private readonly NetworkSensor                         _networkUtilization;

        /// <summary>
        /// Defines the expected size of output queue length.
        /// </summary>
        private readonly NetworkSensor                         _outputQueueLength;

        /// <summary>
        /// Stores the packets received state associated with this instance.
        /// </summary>
        private readonly NetworkSensor                         _packetsReceived;

        /// <summary>
        /// Stores the packets sent state associated with this instance.
        /// </summary>
        private readonly NetworkSensor                         _packetsSent;

        /// <summary>
        /// Stores the reading reader state associated with this instance.
        /// </summary>
        private readonly Func<string, NetworkInterfaceReading> _readingReader;

        /// <summary>
        /// Stores the receive discards state associated with this instance.
        /// </summary>
        private readonly NetworkSensor                         _receiveDiscards;

        /// <summary>
        /// Stores the receive errors state associated with this instance.
        /// </summary>
        private readonly NetworkSensor                         _receiveErrors;

        /// <summary>
        /// Stores the receive link speed state associated with this instance.
        /// </summary>
        private readonly NetworkSensor                         _receiveLinkSpeed;

        /// <summary>
        /// Stores the sensor lifecycle state associated with this instance.
        /// </summary>
        private readonly SensorLifecycleCollection             _sensorLifecycle;

        /// <summary>
        /// Synchronizes access to state shared by concurrent operations.
        /// </summary>
        private readonly object                                _syncRoot = new();

        /// <summary>
        /// Stores the transmit discards state associated with this instance.
        /// </summary>
        private readonly NetworkSensor                         _transmitDiscards;

        /// <summary>
        /// Stores the transmit errors state associated with this instance.
        /// </summary>
        private readonly NetworkSensor                         _transmitErrors;

        /// <summary>
        /// Stores the transmit link speed state associated with this instance.
        /// </summary>
        private readonly NetworkSensor                         _transmitLinkSpeed;

        /// <summary>
        /// Stores the unknown protocol packets state associated with this instance.
        /// </summary>
        private readonly NetworkSensor                         _unknownProtocolPackets;

        /// <summary>
        /// Stores the uploaded data state associated with this instance.
        /// </summary>
        private readonly NetworkSensor                         _uploadedData;

        /// <summary>
        /// Stores the upload speed state associated with this instance.
        /// </summary>
        private readonly NetworkSensor                         _uploadSpeed;

        /// <summary>
        /// Stores the upload utilization state associated with this instance.
        /// </summary>
        private readonly NetworkSensor                         _uploadUtilization;

        /// <summary>
        /// Stores the wireless signal quality state associated with this instance.
        /// </summary>
        private readonly NetworkSensor                         _wirelessSignalQuality;

        /// <summary>
        /// Stores the has counter sample state associated with this instance.
        /// </summary>
        private bool                                _hasCounterSample;

        /// <summary>
        /// Stores the known information entries used by this component.
        /// </summary>
        private IReadOnlyList<IHardwareInformation> _information = Array.Empty<IHardwareInformation>();

        /// <summary>
        /// Stores the information culture name state associated with this instance.
        /// </summary>
        private string                              _informationCultureName = string.Empty;

        /// <summary>
        /// Stores the last bytes received state associated with this instance.
        /// </summary>
        private long                                _lastBytesReceived;

        /// <summary>
        /// Stores the last bytes sent state associated with this instance.
        /// </summary>
        private long                                _lastBytesSent;

        /// <summary>
        /// Stores the last timestamp state associated with this instance.
        /// </summary>
        private long                                _lastTimestamp;

        /// <summary>
        /// Stores the last timestamp frequency state associated with this instance.
        /// </summary>
        private long                                _lastTimestampFrequency;

        /// <summary>
        /// Stores the manufacturer state associated with this instance.
        /// </summary>
        private string                              _manufacturer = string.Empty;

        /// <summary>
        /// Stores the model state associated with this instance.
        /// </summary>
        private string                              _model        = string.Empty;

        /// <summary>
        /// Stores the name state associated with this instance.
        /// </summary>
        private string                              _name         = string.Empty;

        /// <summary>
        /// Stores the serial number state associated with this instance.
        /// </summary>
        private string                              _serialNumber = string.Empty;

        /// <summary>
        /// Stores the snapshot state associated with this instance.
        /// </summary>
        private NetworkInterfaceSnapshot            _snapshot;

        #endregion

        #region Properties

        /// <inheritdoc/>
        public string ID => _id;

        /// <inheritdoc/>
        public string Name
        {
            get
            {
                lock (_syncRoot)
                {
                    return string.IsNullOrWhiteSpace(_name)
                         ? SensorNameTranslation.GetText(SensorNameKey.NetworkInterface)
                         : _name;
                }
            }
        }

        /// <inheritdoc/>
        public HardwareType HardwareType => HardwareType.Network;

        /// <inheritdoc/>
        public string Manufacturer
        {
            get
            {
                lock (_syncRoot)
                {
                    return _manufacturer;
                }
            }
        }

        /// <inheritdoc/>
        public string Model
        {
            get
            {
                lock (_syncRoot)
                {
                    return string.IsNullOrWhiteSpace(_model) ? Name : _model;
                }
            }
        }

        /// <inheritdoc/>
        public string SerialNumber
        {
            get
            {
                lock (_syncRoot)
                {
                    return _serialNumber;
                }
            }
        }

        /// <inheritdoc/>
        public IReadOnlyList<IHardwareInformation> Information
        {
            get
            {
                lock (_syncRoot)
                {
                    var cultureName = HardwareLocalization.CurrentCulture.Name;

                    if (!StringComparer.Ordinal.Equals(_informationCultureName, cultureName))
                    {
                        _information            = NetworkInformationFactory.Create(_id, _snapshot);
                        _informationCultureName = cultureName;
                    }

                    return _information;
                }
            }
        }

        /// <inheritdoc/>
        public IReadOnlyList<ISensor> Sensors
        {
            get
            {
                lock (_syncRoot)
                {
                    return _sensorLifecycle.Sensors.ToArray();
                }
            }
        }

        /// <inheritdoc/>
        public IReadOnlyList<IControl> Controls => Array.Empty<IControl>();

        /// <inheritdoc/>
        public IReadOnlyList<IHardware> SubHardware => Array.Empty<IHardware>();

        /// <inheritdoc/>
        public bool LastRefreshSucceeded { get; private set; } = true;

        /// <summary>
        /// Gets the snapshot.
        /// </summary>
        public NetworkInterfaceSnapshot Snapshot
        {
            get
            {
                lock (_syncRoot)
                {
                    return _snapshot?.Clone();
                }
            }
        }

        /// <summary>
        /// Gets the interface identifier.
        /// </summary>
        internal string InterfaceID => _interfaceID;

        #endregion

        #region Public

        /// <inheritdoc/>
        public void Refresh()
        {
            NetworkInterfaceReading reading = null;
            try
            {
                reading = _readingReader?.Invoke(_interfaceID);
            }
            catch
            {
                reading = null;
            }

            if (reading == null)
            {
                MarkRefreshFailed();

                return;
            }

            ApplyReading(reading);
        }

        /// <inheritdoc/>
        public string GetReport()
        {
            // Snapshot once so a concurrent refresh cannot mix fields from two sampling cycles in
            // the textual report.
            var snapshot = Snapshot;

            if (snapshot == null)
            {
                return string.Empty;
            }

            var builder = new StringBuilder();

            var name    = string.IsNullOrWhiteSpace(snapshot.Name)
                ? SensorNameTranslation.GetInvariantText(SensorNameKey.NetworkInterface)
                : snapshot.Name;
            var model   = string.IsNullOrWhiteSpace(snapshot.Model)
                ? name
                : snapshot.Model;

            builder.Append("Name: "                       ).AppendLine(name);
            builder.Append("Description: "                ).AppendLine(snapshot.Description);
            builder.Append("Manufacturer: "               ).AppendLine(snapshot.Manufacturer);
            builder.Append("Model: "                      ).AppendLine(model);
            builder.Append("Interface ID: "               ).AppendLine(snapshot.ID);
            builder.Append("Interface Type: "             ).AppendLine(snapshot.InterfaceType.ToString());
            builder.Append("Operational Status: "         ).AppendLine(snapshot.OperationalStatus.ToString());
            builder.Append("MAC Addresses: "              ).AppendLine(string.Join(", ", snapshot.MACAddresses));
            builder.Append("IP Addresses: "               ).AppendLine(string.Join(", ", snapshot.IPAddresses.Select(address => address.Address)));
            builder.Append("Current Receive Link Speed: " ).AppendLine(NetworkValueFormatter.FormatLinkSpeed(snapshot.ReceiveLinkSpeedBitsPerSecond));
            builder.Append("Current Transmit Link Speed: ").AppendLine(NetworkValueFormatter.FormatLinkSpeed(snapshot.TransmitLinkSpeedBitsPerSecond));
            builder.Append("Maximum Link Speed: "         ).AppendLine(NetworkValueFormatter.FormatLinkSpeed(snapshot.MaximumLinkSpeedBitsPerSecond));
            builder.Append("Receive Buffer Size: "        ).AppendLine(NetworkValueFormatter.FormatBufferSize(snapshot.ReceiveBufferSize, snapshot.BufferSizeUnit));
            builder.Append("Transmit Buffer Size: "       ).AppendLine(NetworkValueFormatter.FormatBufferSize(snapshot.TransmitBufferSize, snapshot.BufferSizeUnit));
            builder.Append("Bytes Received: "             ).AppendLine(snapshot.BytesReceived.ToString(CultureInfo.InvariantCulture));
            builder.Append("Bytes Sent: "                 ).AppendLine(snapshot.BytesSent.ToString(CultureInfo.InvariantCulture));

            return builder.ToString();
        }

        #endregion

        #region Internal

        /// <summary>
        /// Applies reading.
        /// </summary>
        /// <param name="reading">The reading used by the operation.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="reading"/> is <see langword="null"/>.
        /// </exception>
        /// <exception cref="ArgumentException">Thrown when <paramref name="reading"/> is invalid.</exception>
        internal void ApplyReading(NetworkInterfaceReading reading)
        {
            if (reading == null)
            {
                throw new ArgumentNullException(nameof(reading));
            }

            if (!StringComparer.OrdinalIgnoreCase.Equals(reading.ID, _interfaceID))
            {
                throw new ArgumentException("The reading belongs to a different network interface.", nameof(reading));
            }

            lock (_syncRoot)
            {
                reading.ApplyTo(_snapshot);

                UpdateThroughput(_snapshot);

                ApplyCurrentValues(_snapshot);

                LastRefreshSucceeded = true;

                _sensorLifecycle.Synchronize(_sensorCandidates);
            }
        }

        /// <summary>
        /// Applies snapshot.
        /// </summary>
        /// <param name="snapshot">The snapshot used by the operation.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="snapshot"/> is <see langword="null"/>.
        /// </exception>
        /// <exception cref="ArgumentException">Thrown when <paramref name="snapshot"/> is invalid.</exception>
        internal void ApplySnapshot(NetworkInterfaceSnapshot snapshot)
        {
            if (snapshot == null)
            {
                throw new ArgumentNullException(nameof(snapshot));
            }

            if (!StringComparer.OrdinalIgnoreCase.Equals(snapshot.ID, _interfaceID))
            {
                throw new ArgumentException("The snapshot belongs to a different network interface.", nameof(snapshot));
            }

            // Detach the hardware state from the provider's mutable polling snapshot.
            snapshot = snapshot.Clone();

            lock (_syncRoot)
            {
                // Calculate counter deltas before replacing the previous snapshot used as the baseline.
                UpdateThroughput(snapshot);

                _snapshot               = snapshot;
                _name                   = StringExtensions.FirstNotNullOrWhiteSpace(snapshot.Name, snapshot.Description);
                _manufacturer           = snapshot.Manufacturer ?? string.Empty;
                _model                  = StringExtensions.FirstNotNullOrWhiteSpace(snapshot.Model, snapshot.Description, _name);
                _serialNumber           = snapshot.MACAddresses.FirstOrDefault() ?? string.Empty;
                _information            = NetworkInformationFactory.Create(_id, snapshot);
                _informationCultureName = HardwareLocalization.CurrentCulture.Name;

                ApplyCurrentValues(snapshot);

                LastRefreshSucceeded = true;

                // Synchronize after all values are applied so newly discovered counters appear atomically.
                _sensorLifecycle.Synchronize(_sensorCandidates);
            }
        }

        /// <summary>
        /// Processes mark refresh failed for the network hardware component.
        /// </summary>
        internal void MarkRefreshFailed()
        {
            lock (_syncRoot)
            {
                LastRefreshSucceeded = false;

                MarkLiveSensorsUnavailable();

                _sensorLifecycle.Synchronize(_sensorCandidates);
            }
        }

        #endregion

        #region Private

        /// <summary>
        /// Creates sensor.
        /// </summary>
        /// <param name="idSuffix">The ID suffix used by the operation.</param>
        /// <param name="nameKey">The name key used by the operation.</param>
        /// <param name="sensorType">The sensor type used by the operation.</param>
        /// <param name="unit">The unit used by the operation.</param>
        /// <returns>A new sensor instance.</returns>
        private NetworkSensor CreateSensor(string idSuffix, SensorNameKey nameKey, SensorType sensorType, string unit)
        {
            return new NetworkSensor(
                HardwareIDUtilities.CombineSegments(_id, HardwareIDSegments.Sensor, idSuffix),
                new LocalizedSensorName(nameKey),
                sensorType,
                unit);
        }

        /// <summary>
        /// Updates throughput.
        /// </summary>
        /// <param name="snapshot">The snapshot used by the operation.</param>
        private void UpdateThroughput(NetworkInterfaceSnapshot snapshot)
        {
            // Compute rates only from monotonic counter deltas and reset the baseline when an adapter restart makes counters move backwards.
            _downloadSpeed.Value       = null;
            _uploadSpeed.Value         = null;
            _downloadUtilization.Value = null;
            _uploadUtilization.Value   = null;
            _networkUtilization.Value  = null;

            var validInterval = _hasCounterSample
                             && snapshot.Timestamp > _lastTimestamp
                             && snapshot.TimestampFrequency > 0
                             && _lastTimestampFrequency == snapshot.TimestampFrequency;

            var validCounters = snapshot.BytesReceived >= _lastBytesReceived
                             && snapshot.BytesSent >= _lastBytesSent;

            if (validInterval && validCounters)
            {
                var seconds = (snapshot.Timestamp - _lastTimestamp) / (double)snapshot.TimestampFrequency;

                if (seconds > 0 && SensorValue.IsValid(seconds))
                {
                    var downloadBytesPerSecond = (snapshot.BytesReceived - _lastBytesReceived) / seconds;
                    var uploadBytesPerSecond   = (snapshot.BytesSent - _lastBytesSent) / seconds;

                    _downloadSpeed.Value = downloadBytesPerSecond;
                    _uploadSpeed.Value   = uploadBytesPerSecond;

                    _downloadUtilization.Value = CalculateUtilization(downloadBytesPerSecond, snapshot.ReceiveLinkSpeedBitsPerSecond);
                    _uploadUtilization.Value   = CalculateUtilization(uploadBytesPerSecond  , snapshot.TransmitLinkSpeedBitsPerSecond);

                    _networkUtilization.Value = MathEx.Max(_downloadUtilization.Value, _uploadUtilization.Value);
                }
            }

            _hasCounterSample = true;

            _lastBytesReceived = Math.Max(0, snapshot.BytesReceived);
            _lastBytesSent     = Math.Max(0, snapshot.BytesSent    );
            _lastTimestamp     = snapshot.Timestamp;

            _lastTimestampFrequency = snapshot.TimestampFrequency;
        }

        /// <summary>
        /// Applies current values.
        /// </summary>
        /// <param name="snapshot">The snapshot used by the operation.</param>
        private void ApplyCurrentValues(NetworkInterfaceSnapshot snapshot)
        {
            _downloadedData.Value = Math.Max(0, snapshot.BytesReceived);
            _uploadedData.Value   = Math.Max(0, snapshot.BytesSent    );

            _receiveLinkSpeed.Value  = ToBytesPerSecond(snapshot.ReceiveLinkSpeedBitsPerSecond );
            _transmitLinkSpeed.Value = ToBytesPerSecond(snapshot.TransmitLinkSpeedBitsPerSecond);
            _maximumLinkSpeed.Value  = ToBytesPerSecond(snapshot.MaximumLinkSpeedBitsPerSecond );

            _packetsReceived.Value = SaturatingNonNegativeAdd(snapshot.UnicastPacketsReceived, snapshot.NonUnicastPacketsReceived);
            _packetsSent    .Value = SaturatingNonNegativeAdd(snapshot.UnicastPacketsSent    , snapshot.NonUnicastPacketsSent    );

            _receiveErrors .Value = Math.Max(0, snapshot.IncomingPacketsWithErrors);
            _transmitErrors.Value = Math.Max(0, snapshot.OutgoingPacketsWithErrors);

            _receiveDiscards .Value = Math.Max(0, snapshot.IncomingPacketsDiscarded);
            _transmitDiscards.Value = Math.Max(0, snapshot.OutgoingPacketsDiscarded);

            _unknownProtocolPackets.Value = Math.Max(0, snapshot.IncomingUnknownProtocolPackets);

            _outputQueueLength.Value = Math.Max(0, snapshot.OutputQueueLength);

            _wirelessSignalQuality.Value = CapPercentage(snapshot.WirelessSignalQualityPercent);
        }

        /// <summary>
        /// Processes mark live sensors unavailable for the network hardware component.
        /// </summary>
        private void MarkLiveSensorsUnavailable()
        {
            _downloadSpeed      .Value = null;
            _uploadSpeed        .Value = null;
            _downloadUtilization.Value = null;
            _uploadUtilization  .Value = null;
            _networkUtilization .Value = null;
            _receiveLinkSpeed   .Value = null;
            _transmitLinkSpeed  .Value = null;

            _wirelessSignalQuality.Value = null;
        }

        /// <summary>
        /// Calculates utilization.
        /// </summary>
        /// <param name="bytesPerSecond">The bytes per second used by the operation.</param>
        /// <param name="linkSpeedBitsPerSecond">The link speed bits per second used by the operation.</param>
        /// <returns>The calculated utilization value.</returns>
        private static double? CalculateUtilization(double bytesPerSecond, long? linkSpeedBitsPerSecond)
        {
            if (!linkSpeedBitsPerSecond.HasValue
             || linkSpeedBitsPerSecond.Value <= 0
             || bytesPerSecond < 0
             || !SensorValue.IsValid(bytesPerSecond))
            {
                return null;
            }

            return CapPercentage(bytesPerSecond * 8.0 / linkSpeedBitsPerSecond.Value * 100.0);
        }

        /// <summary>
        /// Converts a positive link rate to bytes per second.
        /// </summary>
        /// <param name="bitsPerSecond">The link rate in bits per second, or <see langword="null"/>.</param>
        /// <returns>The rate in bytes per second, or <see langword="null"/> for an unavailable or nonpositive rate.</returns>
        private static double? ToBytesPerSecond(long? bitsPerSecond)
        {
            return bitsPerSecond.HasValue && bitsPerSecond.Value > 0
                 ? decimal.ToDouble(DataUnitConverter.ToByte(bitsPerSecond.Value, DataUnit.Bit))
                 : null;
        }

        /// <summary>
        /// Processes cap percentage for the network hardware component.
        /// </summary>
        /// <param name="value">The value to use for cap percentage.</param>
        /// <returns>The value produced by cap percentage.</returns>
        private static double? CapPercentage(double? value)
        {
            if (!SensorValue.IsValid(value))
            {
                return null;
            }

            return MathEx.Clamp(value.Value, 0.0, 100.0);
        }

        /// <summary>
        /// Processes saturating non negative add for the network hardware component.
        /// </summary>
        /// <param name="left">The left operand.</param>
        /// <param name="right">The right operand.</param>
        /// <returns>The value produced by saturating non negative add.</returns>
        private static long SaturatingNonNegativeAdd(long left, long right)
        {
            left  = Math.Max(0, left );
            right = Math.Max(0, right);

            return left > long.MaxValue - right ? long.MaxValue : left + right;
        }

        #endregion
    }
}
