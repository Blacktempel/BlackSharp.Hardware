// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Logging;
using BlackSharp.Hardware.Battery.Interop;
using System.Diagnostics;
using HardwareLog = BlackSharp.Hardware.Abstractions.Logging.HardwareAssemblyLog<BlackSharp.Hardware.Battery.Provider.BatteryHardwareProvider>;

namespace BlackSharp.Hardware.Battery.Devices.Logitech
{
    /// <summary>
    /// Reads Centurion state of charge through direct or bridged 64-byte headset reports.
    /// </summary>
    /// <remarks>
    /// Uses feature lookup, protocol discovery and battery reads. Accepts matched single-frame responses
    /// as battery readings.
    /// </remarks>
    internal sealed class LogitechCenturionBatteryReader : ILogitechBatteryStatusReader
    {
        #region Constructor

        /// <summary>
        /// Initializes a candidate transport on the caller-owned connection.
        /// </summary>
        /// <param name="connection">The connection owned by discovery and, subsequently, the battery wrapper.</param>
        /// <param name="reportID">The direct or addressed Centurion report identifier.</param>
        /// <param name="address">The addressed transport's device address.</param>
        /// <param name="discoveryTimer">The deadline shared by all optional transport candidates.</param>
        private LogitechCenturionBatteryReader(LogitechHidConnection connection, byte reportID, byte address, Stopwatch discoveryTimer)
        {
            _connection     = connection;
            _reportID       = reportID;
            _address        = address;
            _discoveryTimer = discoveryTimer;
        }

        #endregion

        #region Fields

        /// <summary>
        /// Identifies direct Centurion reports.
        /// </summary>
        private const byte DirectReportID = 0x51;

        /// <summary>
        /// Identifies Centurion reports containing an additional address byte.
        /// </summary>
        private const byte AddressedReportID = 0x50;

        /// <summary>
        /// Defines the complete Centurion HID report size, including its report identifier.
        /// </summary>
        private const int ReportLength = 64;

        /// <summary>
        /// Identifies the feature that provides a state-of-charge percentage.
        /// </summary>
        private const ushort BatteryFeatureID = 0x0104;

        /// <summary>
        /// Identifies the receiver feature forwarding requests to its paired headset.
        /// </summary>
        private const ushort BridgeFeatureID = 0x0003;

        /// <summary>
        /// Distinguishes this client's solicited responses from notifications.
        /// </summary>
        private const byte SoftwareID = 0x08;

        /// <summary>
        /// Response timeout, in milliseconds, for an ordinary request.
        /// </summary>
        private const int TimeoutMilliseconds = 500;

        /// <summary>
        /// Response timeout, in milliseconds, when probing one receiver address.
        /// </summary>
        private const int AddressTimeoutMilliseconds = 5;

        /// <summary>
        /// Shared elapsed-time limit, in milliseconds, for battery feature discovery.
        /// </summary>
        private const int DiscoveryTimeoutMilliseconds = 4000;

        /// <summary>
        /// Limits optional Centurion probing to headset transport IDs present in the supplied device catalog.
        /// </summary>
        private static readonly HashSet<int> s_candidateProductIDs = new()
        {
            0x0AF7,         // PRO X 2 LIGHTSPEED.
            0x0B09, 0x0B0B, // A50 X.
            0x0B18, 0x0B19, // G522.
            0x0B1A, 0x0B1C, // A50.
            0x0B21,         // G325.
            0x0B2E, 0x0B35, // A20 X.
            0x0B45,         // PRO X3 LIGHTSPEED.
        };

        /// <summary>
        /// Carries the shared report stream.
        /// </summary>
        private readonly LogitechHidConnection _connection;

        /// <summary>
        /// Selects the direct or addressed report layout.
        /// </summary>
        private readonly byte _reportID;

        /// <summary>
        /// Addresses the receiver when the transport uses report 0x50.
        /// </summary>
        private readonly byte _address;

        /// <summary>
        /// Applies one deadline across the entire optional protocol discovery.
        /// </summary>
        private readonly Stopwatch _discoveryTimer;

        /// <summary>
        /// Applies the discovery deadline only until a battery feature has been resolved.
        /// </summary>
        private bool _discovering = true;

        /// <summary>
        /// Stores the battery feature index resolved from the active device's feature set.
        /// </summary>
        private byte _batteryIndex;

        /// <summary>
        /// Stores the optional bridge feature index; zero denotes a directly readable battery.
        /// </summary>
        private byte _bridgeIndex;

        #endregion

        #region Public

        /// <inheritdoc/>
        public bool TryRead(out double? chargeLevel, out uint powerState)
        {
            chargeLevel = null;
            powerState  = 0;

            if (!TryRequest(_batteryIndex, SoftwareID, Array.Empty<byte>(), _bridgeIndex != 0,
                    TimeoutMilliseconds, out var payload)
             || payload.Length < 3 || payload[0] > 100 || payload[2] > 3)
            {
                return false;
            }

            chargeLevel = payload[0];

            switch (payload[2])
            {
                case 0:
                    powerState = BatteryNativeMethods.BatteryPowerDischarging;
                    break;
                case 1:
                case 2:
                    powerState = BatteryNativeMethods.BatteryPowerOnLine | BatteryNativeMethods.BatteryPowerCharging;
                    break;
                case 3:
                    powerState = BatteryNativeMethods.BatteryPowerOnLine;
                    break;
            }

            HardwareLog.Logger.Log(LogLevel.Trace, nameof(LogitechCenturionBatteryReader),
                $"Centurion battery: report=0x{_reportID:X2}, address=0x{_address:X2}, bridge=0x{_bridgeIndex:X2}, percentage={chargeLevel}, state=0x{powerState:X8}.");

            return true;
        }

        #endregion

        #region Internal

        /// <summary>
        /// Checks whether the device catalog identifies a headset eligible for optional Centurion discovery.
        /// </summary>
        /// <param name="productID">The enumerated USB product identifier.</param>
        /// <returns><see langword="true"/> for a catalogued Centurion headset transport.</returns>
        internal static bool IsCandidateProduct(int productID)
        {
            return s_candidateProductIDs.Contains(productID);
        }

        /// <summary>
        /// Resolves a direct battery or a headset behind a Centurion receiver bridge.
        /// </summary>
        /// <param name="connection">The already opened candidate HID interface.</param>
        /// <param name="reader">Receives a reader with a resolved battery feature.</param>
        /// <returns><see langword="true"/> when the battery feature was found.</returns>
        internal static bool TryCreate(LogitechHidConnection connection, out LogitechCenturionBatteryReader reader)
        {
            reader = null;

            if (connection.MaximumInputReportLength < ReportLength || connection.MaximumOutputReportLength < ReportLength)
            {
                return false;
            }

            try
            {
                var discoveryTimer = Stopwatch.StartNew();
                var direct = new LogitechCenturionBatteryReader(connection, DirectReportID, 0, discoveryTimer);

                if (direct.TryInitialize())
                {
                    direct._discovering = false;
                    reader = direct;

                    return true;
                }

                // Probe addressed receiver endpoints through protocol-version reads.
                for (int address = 0; address <= byte.MaxValue; ++address)
                {
                    if (discoveryTimer.ElapsedMilliseconds >= DiscoveryTimeoutMilliseconds)
                    {
                        return false;
                    }

                    var addressed = new LogitechCenturionBatteryReader(connection, AddressedReportID, (byte)address, discoveryTimer);

                    if (addressed.TryRequest(0, 0x18, new byte[] { 0, 0, 0xA5 }, false,
                            AddressTimeoutMilliseconds, out var reply)
                     && reply.Length >= 2 && addressed.TryInitialize())
                    {
                        addressed._discovering = false;
                        reader = addressed;

                        return true;
                    }
                }
            }
            catch (Exception exception) when (exception is IOException || exception is TimeoutException
                                           || exception is NotSupportedException || exception is UnauthorizedAccessException)
            {
                HardwareLog.Logger.Log(LogLevel.Trace, nameof(LogitechCenturionBatteryReader),
                    "Centurion battery discovery failed.", exception);
            }

            return false;
        }

        #endregion

        #region Private

        /// <summary>
        /// Resolves a direct battery feature or a receiver-bridged headset battery feature.
        /// </summary>
        /// <returns><see langword="true"/> when a battery feature was resolved.</returns>
        private bool TryInitialize()
        {
            if (TryResolveFeature(BatteryFeatureID, false, out _batteryIndex))
            {
                return true;
            }

            return TryResolveFeature(BridgeFeatureID, false, out _bridgeIndex)
                && TryResolveFeature(BatteryFeatureID, true, out _batteryIndex);
        }

        /// <summary>
        /// Resolves a feature by ID, falling back to the Centurion feature-set directory when needed.
        /// </summary>
        /// <param name="featureID">The requested feature identifier.</param>
        /// <param name="bridged">Whether the request targets the headset behind the receiver.</param>
        /// <param name="index">Receives the resolved feature index.</param>
        /// <returns><see langword="true"/> when the requested feature is advertised.</returns>
        private bool TryResolveFeature(ushort featureID, bool bridged, out byte index)
        {
            index = 0;

            if (TryRequest(0, SoftwareID, new[] { (byte)(featureID >> 8), (byte)featureID }, bridged,
                    TimeoutMilliseconds, out var direct) && direct.Length >= 1 && direct[0] != 0)
            {
                index = direct[0];

                return true;
            }

            if (!TryRequest(0, SoftwareID, new byte[] { 0, 1 }, bridged, TimeoutMilliseconds, out var directory)
             || directory.Length < 1 || directory[0] == 0
             || !TryRequest(directory[0], SoftwareID, Array.Empty<byte>(), bridged, TimeoutMilliseconds, out var count)
             || count.Length < 1)
            {
                return false;
            }

            // Directory entries provide the feature index followed by its two-byte feature ID.
            for (int candidate = 1; candidate < count[0]; ++candidate)
            {
                if (_discoveryTimer.ElapsedMilliseconds >= DiscoveryTimeoutMilliseconds)
                {
                    return false;
                }

                if (TryRequest(directory[0], 0x18, new[] { (byte)candidate }, bridged, TimeoutMilliseconds, out var entry)
                 && entry.Length >= 3 && entry[0] != 0 && ((entry[1] << 8) | entry[2]) == featureID)
                {
                    index = entry[0];

                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Sends a single-frame read and matches its direct response or bridge message event.
        /// </summary>
        /// <param name="feature">The target feature index.</param>
        /// <param name="function">The function and client software ID.</param>
        /// <param name="arguments">The feature's read-only request arguments.</param>
        /// <param name="bridged">Whether a bridge envelope is needed.</param>
        /// <param name="timeout">The exchange deadline in milliseconds.</param>
        /// <param name="payload">Receives the matched feature response data.</param>
        /// <returns><see langword="true"/> when a valid, unfragmented reply arrives.</returns>
        private bool TryRequest(byte feature, byte function, byte[] arguments, bool bridged, int timeout, out byte[] payload)
        {
            payload = Array.Empty<byte>();

            if (_discovering)
            {
                timeout = Math.Min(timeout, DiscoveryTimeoutMilliseconds - (int)_discoveryTimer.ElapsedMilliseconds);

                if (timeout <= 0)
                {
                    return false;
                }
            }

            int shift = _reportID == AddressedReportID ? 1 : 0;

            int offset = 3 + shift;
            var request = new byte[ReportLength];

            request[0] = _reportID;

            if (shift != 0)
            {
                request[1] = _address;
            }

            request[1 + shift] = (byte)(3 + arguments.Length + (bridged ? 5 : 0));

            if (bridged)
            {
                request[offset++] = _bridgeIndex;
                request[offset++] = 0x18;
                request[offset++] = 0;
                request[offset++] = (byte)(3 + arguments.Length);
                request[offset++] = 0;
            }

            request[offset++] = feature;
            request[offset++] = function;

            Array.Copy(arguments, 0, request, offset, arguments.Length);

            _connection.WriteReport(request);

            var timer = Stopwatch.StartNew();
            var report = new byte[_connection.MaximumInputReportLength];

            // Ignore ACKs, other software clients and unrelated device notifications until the matching data arrives.
            while (timer.ElapsedMilliseconds < timeout)
            {
                _connection.Stream.ReadTimeout = Math.Max(1, timeout - (int)timer.ElapsedMilliseconds);

                int length;

                try
                {
                    length = _connection.Stream.Read(report, 0, report.Length);
                }
                catch (TimeoutException)
                {
                    return false;
                }
                catch (IOException)
                {
                    return false;
                }

                if (length == 0)
                {
                    return false;
                }

                int start = 3 + shift;
                int end   = 2 + shift + report[1 + shift];

                if (length < start + 2 || report[0] != _reportID || (shift != 0 && report[1] != _address)
                 || report[2 + shift] != 0 || end > length || end < start + 2)
                {
                    continue;
                }

                if (bridged)
                {
                    // Bridge events contain a declared sub-message length, a zero response marker and the echoed request.
                    if (report[start] != _bridgeIndex || report[start + 1] != 0x10 || end < start + 7)
                    {
                        continue;
                    }

                    int subLength = ((report[start + 2] & 0x0F) << 8) | report[start + 3];

                    if ((report[start + 2] & 0xF0) != 0 || subLength < 3 || start + 4 + subLength > end || report[start + 4] != 0)
                    {
                        continue;
                    }

                    end = start + 4 + subLength;
                    start += 5;
                }

                if (report[start] == 0xFF && end >= start + 3
                 && report[start + 1] == feature && report[start + 2] == function)
                {
                    return false;
                }

                if (report[start] != feature || report[start + 1] != function)
                {
                    continue;
                }

                payload = new byte[end - start - 2];

                Array.Copy(report, start + 2, payload, 0, payload.Length);

                return true;
            }

            return false;
        }

        #endregion
    }
}
