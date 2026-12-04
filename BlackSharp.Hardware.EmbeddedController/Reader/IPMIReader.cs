// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Logging;
using BlackSharp.Driver.Interop;
using BlackSharp.Hardware.EmbeddedController.Access;
using BlackSharp.Hardware.EmbeddedController.Models;
using BlackSharp.Hardware.EmbeddedController.Provider;
using System.Diagnostics;
using HardwareLog = BlackSharp.Hardware.Abstractions.Logging.HardwareAssemblyLog<BlackSharp.Hardware.EmbeddedController.Reader.IPMIReader>;

namespace BlackSharp.Hardware.EmbeddedController.Reader
{
    /// <summary>
    /// Maintains a consistent SDR inventory and reads sensors by their assigned numbers.
    /// </summary>
    internal sealed class IPMIReader
    {
        #region Constructor

        /// <summary>
        /// Initializes a reader on a caller-provided BMC transport.
        /// </summary>
        /// <param name="transport">The local BMC transport.</param>
        /// <param name="options">The inventory refresh configuration.</param>
        public IPMIReader(IIPMITransport transport, IPMIHardwareProviderOptions options)
        {
            _transport       = transport ?? throw new ArgumentNullException(nameof(transport));
            _refreshInterval = options.RepositoryRefreshInterval;
        }

        #endregion

        #region Fields

        /// <summary>
        /// Maximum number of record links followed during one inventory scan.
        /// </summary>
        private const int MaximumRecords = 4096;

        /// <summary>
        /// Limits one inventory refresh, excluding the last in-flight native request.
        /// </summary>
        private static readonly TimeSpan MaximumInventoryDuration = TimeSpan.FromSeconds(30);

        /// <summary>
        /// Stores the local BMC transport.
        /// </summary>
        private readonly IIPMITransport _transport;

        /// <summary>
        /// Stores the configured interval between repository checks.
        /// </summary>
        private readonly TimeSpan _refreshInterval;

        /// <summary>
        /// Retains the last complete sensor inventory when a refresh fails.
        /// </summary>
        private IReadOnlyList<IPMISensorDescriptor> _descriptors = Array.Empty<IPMISensorDescriptor>();

        /// <summary>
        /// Records whether a successful repository check has occurred.
        /// </summary>
        private bool _hasInventory;

        /// <summary>
        /// Records the latest monotonic repository-check timestamp.
        /// </summary>
        private long _lastCheck;

        /// <summary>
        /// Stores the metadata signature of the last complete inventory.
        /// </summary>
        private string _repositorySignature;

        /// <summary>
        /// Stores the last command completion code for adaptive SDR fragment sizing.
        /// </summary>
        private byte _lastCompletionCode;

        #endregion

        #region Properties

        /// <summary>
        /// Gets the latest complete inventory.
        /// </summary>
        public IReadOnlyList<IPMISensorDescriptor> Descriptors => _descriptors;

        /// <summary>
        /// Gets whether the last exchange reached the BMC.
        /// </summary>
        public bool LastTransportSucceeded { get; private set; } = true;

        #endregion

        #region Public

        /// <summary>
        /// Reads the BMC identity and first consistent SDR inventory.
        /// </summary>
        /// <param name="identity">Receives the standard Get Device ID response.</param>
        /// <returns>Whether a usable numeric sensor inventory was obtained.</returns>
        public bool TryInitialize(out byte[] identity)
        {
            identity = Array.Empty<byte>();

            // The firmware revision's high bit reports initialization in progress; wait for a usable BMC identity.
            if (!Read(IPMIConstants.ApplicationNetFn, 0, IPMIConstants.GetDeviceID, Array.Empty<byte>(), out identity)
             || identity.Length < 11 || (identity[2] & 0x80) != 0)
            {
                HardwareLog.Debug("IPMI BMC identity is unavailable or firmware initialization is still in progress.");
                return false;
            }

            return RefreshInventory(true) && _descriptors.Count > 0;
        }

        /// <summary>
        /// Checks whether the cached SDR inventory needs to be refreshed.
        /// </summary>
        public void RefreshInventoryIfDue()
        {
            RefreshInventory(false);
        }

        /// <summary>
        /// Reads one sensor while rejecting unavailable or disabled scans.
        /// </summary>
        /// <param name="descriptor">The sensor identity and coefficients.</param>
        /// <param name="raw">Receives the raw reading byte.</param>
        /// <param name="value">Receives a valid converted reading.</param>
        /// <returns>Whether the reading can be displayed.</returns>
        public bool TryReadSensor(IPMISensorDescriptor descriptor, out byte raw, out double value)
        {
            raw   = 0;
            value = 0;

            // Status bit 6 must enable scanning and bit 5 must not mark this reading unavailable.
            if (!Read(IPMIConstants.SensorNetFn, descriptor.Lun, IPMIConstants.GetSensorReading,
                new byte[] { descriptor.Number }, out var response)
             || response.Length < 2 || (response[1] & 0x60) != 0x40)
            {
                HardwareLog.Trace($"IPMI sensor unavailable: LUN={descriptor.Lun}, Number=0x{descriptor.Number:X2}.");
                return false;
            }

            raw = response[0];

            var valid = IPMISensorDecoder.TryConvert(descriptor, raw, out value);

            HardwareLog.Trace($"IPMI sensor: LUN={descriptor.Lun}, Number=0x{descriptor.Number:X2}, Raw=0x{raw:X2}, Valid={valid}, Value={value}, Unit={descriptor.Unit}.");
            return valid;
        }

        #endregion

        #region Private

        /// <summary>
        /// Rebuilds the inventory atomically when repository metadata changes.
        /// </summary>
        private bool RefreshInventory(bool force)
        {
            var now = Stopwatch.GetTimestamp();

            // Use monotonic time so system-clock adjustments do not trigger extra repository traffic.
            if (!force && _lastCheck != 0
             && (now - _lastCheck) / (double)Stopwatch.Frequency < _refreshInterval.TotalSeconds)
            {
                return _hasInventory;
            }

            _lastCheck = now;
            var timer = Stopwatch.StartNew();

            // Retry an entire inventory snapshot when a reservation expires or repository metadata changes.
            for (int attempt = 0; attempt < 3 && timer.Elapsed < MaximumInventoryDuration; ++attempt)
            {
                if (!Read(IPMIConstants.StorageNetFn, 0, IPMIConstants.GetRepositoryInfo, Array.Empty<byte>(), out var info)
                 || info.Length < 14)
                {
                    return false;
                }

                var signature = GetSignature(info);

                if (!force && _hasInventory && signature == _repositorySignature)
                {
                    return true;
                }

                if (!TryReadInventory(info, timer, out var descriptors))
                {
                    continue;
                }

                // Confirm the repository metadata still matches before publishing the new inventory.
                if (!Read(IPMIConstants.StorageNetFn, 0, IPMIConstants.GetRepositoryInfo, Array.Empty<byte>(), out var after)
                 || after.Length < 14 || GetSignature(after) != signature)
                {
                    continue;
                }

                // Publish only a complete, consistent snapshot; failures leave the previous descriptors intact.
                _descriptors         = descriptors;
                _repositorySignature = signature;
                _hasInventory        = true;

                HardwareLog.Debug($"IPMI inventory updated: Records={info[1] | (info[2] << 8)}, NumericSensors={descriptors.Count}.");
                return true;
            }

            HardwareLog.Warn("IPMI inventory refresh failed or its reservation changed; the previous complete inventory is retained.");
            return false;
        }

        /// <summary>
        /// Reads SDR records using a repository reservation when supported and joins their fragments.
        /// </summary>
        private bool TryReadInventory(byte[] info, Stopwatch timer, out IReadOnlyList<IPMISensorDescriptor> descriptors)
        {
            var result = new List<IPMISensorDescriptor>();
            descriptors = result;

            if ((info[1] | (info[2] << 8)) == 0)
            {
                return true;
            }

            // Every partial read carries this reservation so the BMC can reject fragments from a changed repository.
            var reserved = Read(IPMIConstants.StorageNetFn, 0, IPMIConstants.ReserveRepository, Array.Empty<byte>(), out var reservation)
                        && reservation.Length >= 2;

            if (!reserved && (!LastTransportSucceeded || _lastCompletionCode != 0xC1))
            {
                return false;
            }

            if (!reserved)
            {
                // Some BMCs support complete reads at offset zero in place of repository reservations.
                reservation = new byte[2];
            }

            // Start traversal at record zero, then follow BMC-provided next-record IDs.
            ushort recordID = 0;

            var visited = new HashSet<ushort>();
            var sensorKeys = new HashSet<int>();

            // Follow next-record links up to the end marker, rejecting cycles and enforcing the shared time budget.
            while (recordID != ushort.MaxValue)
            {
                if (visited.Count >= MaximumRecords || !visited.Add(recordID) || timer.Elapsed >= MaximumInventoryDuration
                 || !TryReadFragment(reservation, recordID, 0, 5, out var header, out var nextID))
                {
                    return false;
                }

                var actualID = (ushort)(header[0] | (header[1] << 8));

                // The initial zero is a selector; all later requests must return the explicitly requested record.
                if (visited.Count > 1 && actualID != recordID)
                {
                    return false;
                }

                var length = header[4] + 5;

                // Full sensor records carry the analog conversion coefficients used below.
                if (header[3] == 1 && length >= 48 && length <= byte.MaxValue)
                {
                    var record = new byte[length];
                    Buffer.BlockCopy(header, 0, record, 0, header.Length);

                    var offset = header.Length;
                    var fragmentLength = IPMIConstants.MaximumRequestLength;

                    if (!reserved)
                    {
                        // Retrieve the complete record at offset zero when the BMC lacks reservation support.
                        if (length > IPMIConstants.MaximumSDRReadLength
                         || !TryReadFragment(reservation, recordID, 0, (byte)length, out record, out var wholeNextID)
                         || wholeNextID != nextID || (record[0] | (record[1] << 8)) != actualID)
                        {
                            return false;
                        }

                        offset = length;
                    }

                    // Read and append the remaining record bytes using the same repository reservation.
                    while (offset < record.Length)
                    {
                        var count = Math.Min(fragmentLength, record.Length - offset);

                        if (timer.Elapsed >= MaximumInventoryDuration)
                        {
                            return false;
                        }

                        if (!TryReadFragment(reservation, recordID, (byte)offset, (byte)count, out var fragment, out var fragmentNextID))
                        {
                            // Small controllers may support fewer than 32 data bytes; retry the same offset.
                            if (_lastCompletionCode == 0xCA && count > 1)
                            {
                                fragmentLength = Math.Max(1, count / 2);
                                continue;
                            }

                            return false;
                        }

                        // A changed link signals a different repository snapshot; retry inventory collection.
                        if (fragmentNextID != nextID)
                        {
                            return false;
                        }

                        Buffer.BlockCopy(fragment, 0, record, offset, fragment.Length);
                        offset += fragment.Length;
                    }

                    HardwareLog.Trace($"IPMI SDR: ID=0x{actualID:X4}, Data={BitConverter.ToString(record)}.");

                    // LUN and sensor number identify a sensor even when its SDR record is reordered or duplicated.
                    if (IPMISensorDecoder.TryParse(record, out var descriptor)
                     && sensorKeys.Add((descriptor.Lun << 8) | descriptor.Number))
                    {
                        result.Add(descriptor);
                    }
                    else
                    {
                        HardwareLog.Debug($"IPMI SDR 0x{actualID:X4} skipped: unsupported unit, encoding, remote owner or duplicate sensor.");
                    }
                }

                recordID = nextID;
            }

            return true;
        }

        /// <summary>
        /// Reads a complete SDR fragment and its next-record pointer.
        /// </summary>
        private bool TryReadFragment(byte[] reservation, ushort recordID, byte offset, byte count, out byte[] data, out ushort nextID)
        {
            data   = Array.Empty<byte>();
            nextID = ushort.MaxValue;

            // Reservation and record ID are little-endian; offset and byte count address the SDR record itself.
            var request = new byte[] { reservation[0], reservation[1], (byte)recordID, (byte)(recordID >> 8), offset, count };

            if (!Read(IPMIConstants.StorageNetFn, 0, IPMIConstants.GetSDR, request, out var response)
             || response.Length != count + 2)
            {
                return false;
            }

            // The response prefixes each fragment with the next record's ID, not part of the requested record data.
            nextID = (ushort)(response[0] | (response[1] << 8));
            data = new byte[count];

            Buffer.BlockCopy(response, 2, data, 0, count);
            return true;
        }

        /// <summary>
        /// Executes one command and records BMC errors separately from transport errors.
        /// </summary>
        private bool Read(byte netFn, byte lun, byte command, byte[] request, out byte[] response)
        {
            bool exchanged;

            try
            {
                exchanged = _transport.TryExecute(netFn, lun, command, request, out _lastCompletionCode, out response);

                // A BMC completion error still proves the transport worked and may allow a protocol-specific retry.
                LastTransportSucceeded = exchanged && response != null;
            }
            catch (Exception exception)
            {
                _lastCompletionCode = byte.MaxValue;

                LastTransportSucceeded = false;
                response = Array.Empty<byte>();

                HardwareLog.Log(LogLevel.Warn, $"IPMI command threw an exception: NetFn=0x{netFn:X2}, LUN={lun}, Command=0x{command:X2}.", exception);
                return false;
            }

            if (!exchanged || _lastCompletionCode != 0 || response == null)
            {
                HardwareLog.Debug($"IPMI command failed: NetFn=0x{netFn:X2}, LUN={lun}, Command=0x{command:X2}, Transport={exchanged}, Completion=0x{_lastCompletionCode:X2}.");

                response = Array.Empty<byte>();
                return false;
            }

            return true;
        }

        /// <summary>
        /// Uses record count and add/erase timestamps to detect actual inventory changes.
        /// </summary>
        private static string GetSignature(byte[] info)
        {
            // Compare SDR version, record count, add/erase timestamps and operation flags; free-space changes are irrelevant.
            return BitConverter.ToString(info, 0, 3) + BitConverter.ToString(info, 5, 9);
        }

        #endregion
    }
}
