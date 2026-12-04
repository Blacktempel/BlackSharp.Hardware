// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Logging;
using BlackSharp.Hardware.Battery.Interop;
using BlackSharp.Hardware.Battery.Interop.Structures;
using BlackSharp.Hardware.Battery.Models;
using BlackSharp.IO.HID;
using System.Diagnostics;
using System.Text;
using HardwareLog = BlackSharp.Hardware.Abstractions.Logging.HardwareAssemblyLog<BlackSharp.Hardware.Battery.Provider.BatteryHardwareProvider>;

namespace BlackSharp.Hardware.Battery.Devices.Logitech
{
    /// <summary>
    /// Reads Logitech HID++ battery percentages, calibrated voltage estimates and charging status.
    /// </summary>
    internal sealed class LogitechHidBatteryDevice : IBatteryDevice
    {
        #region Constructor

        /// <summary>
        /// Initializes a battery device whose HID++ feature was verified during discovery.
        /// </summary>
        /// <param name="device">The HID interface carrying HID++ reports.</param>
        /// <param name="connection">The shared HID report connection.</param>
        /// <param name="deviceIndex">The HID++ receiver slot or direct-device index.</param>
        /// <param name="levelFeatureIndex">The selected battery-level feature index, or zero when unavailable.</param>
        /// <param name="unifiedBattery">Whether the selected level feature uses Unified Battery framing.</param>
        /// <param name="reportsPercentage">Whether the selected level feature reports percentages.</param>
        /// <param name="voltageFeatureIndex">The device-specific battery-voltage feature index.</param>
        /// <param name="deviceName">The name reported by the paired device.</param>
        /// <param name="deviceSerialNumber">The serial number reported by the paired device.</param>
        /// <param name="adcVoltage">Whether voltage uses headset ADC Measurement framing.</param>
        /// <param name="batteryProfile">The calibration resolved from the paired device's own IDs.</param>
        /// <param name="statusReader">An optional reader for a supplementary Logitech transport.</param>
        private LogitechHidBatteryDevice(HIDDevice device, LogitechHidConnection connection, byte deviceIndex, byte levelFeatureIndex, bool unifiedBattery, bool reportsPercentage, byte voltageFeatureIndex, string deviceName, string deviceSerialNumber, bool adcVoltage, LogitechBatteryProfile batteryProfile, ILogitechBatteryStatusReader statusReader = null)
        {
            _connection          = connection;
            _connection.AddReference();

            _deviceIndex         = deviceIndex;
            _levelFeatureIndex   = levelFeatureIndex;
            _unifiedBattery      = unifiedBattery;
            _reportsPercentage   = reportsPercentage;
            _voltageFeatureIndex = voltageFeatureIndex;
            _adcVoltage          = adcVoltage;
            _batteryProfile      = batteryProfile;
            _statusReader        = statusReader;

            DevicePath   = device.DevicePath + "#" + deviceIndex.ToString("X2");
            BatteryTag   = CreateBatteryTag(DevicePath);
            Manufacturer = string.IsNullOrWhiteSpace(device.Manufacturer) ? "Logitech" : device.Manufacturer;

            Name         = !string.IsNullOrWhiteSpace(deviceName)
                ? deviceName
                : string.IsNullOrWhiteSpace(device.ProductName)
                    ? "Logitech HID++ " + device.ProductID.ToString("X4")
                    : device.ProductName;

            // Associate the USB serial with the receiver; paired wireless devices provide their own identity.
            SerialNumber = !string.IsNullOrWhiteSpace(deviceSerialNumber)
                ? deviceSerialNumber
                : deviceIndex == 0xFF ? device.SerialNumber : string.Empty;

            UniqueID     = string.IsNullOrWhiteSpace(SerialNumber) ? DevicePath : SerialNumber;
            Information  = new BatteryInformation
            {
                Capabilities        = BatteryNativeMethods.BatterySystemBattery,
                Technology          = 1,
                DesignedCapacity    = BatteryNativeMethods.BatteryUnknownCapacity,
                FullChargedCapacity = BatteryNativeMethods.BatteryUnknownCapacity,
            };
        }

        #endregion

        #region Fields

        /// <summary>
        /// Identifies Logitech USB HID devices.
        /// </summary>
        private const int LogitechVendorID = 0x046D;

        /// <summary>
        /// Identifies the HID++ short report format.
        /// </summary>
        private const byte ShortReportID = 0x10;

        /// <summary>
        /// Identifies the HID++ long report format.
        /// </summary>
        private const byte LongReportID = 0x11;

        /// <summary>
        /// Identifies the root feature that resolves a feature ID to a device-specific index.
        /// </summary>
        private const byte RootFeatureIndex = 0;

        /// <summary>
        /// Identifies the original HID++ 2.0 battery-level feature.
        /// </summary>
        private const ushort BatteryLevelFeatureID = 0x1000;

        /// <summary>
        /// Identifies the battery-voltage feature in HID++ 2.0.
        /// </summary>
        private const ushort BatteryVoltageFeatureID = 0x1001;

        /// <summary>
        /// Identifies the ADC voltage and charge-state feature used by several wireless headsets.
        /// </summary>
        private const ushort AdcMeasurementFeatureID = 0x1F20;

        /// <summary>
        /// Identifies Unified Battery, whose capabilities indicate whether percentages are available.
        /// </summary>
        private const ushort UnifiedBatteryFeatureID = 0x1004;

        /// <summary>
        /// Marks support for state-of-charge percentages in Unified Battery capabilities.
        /// </summary>
        private const byte StateOfChargeCapability = 0x02;

        /// <summary>
        /// Distinguishes the protocol-version reply from unrelated or queued receiver traffic.
        /// </summary>
        private const byte ProtocolPingCookie = 0xA5;

        /// <summary>
        /// Identifies the HID++ feature that supplies the paired devices name.
        /// </summary>
        private const ushort DeviceNameFeatureID = 0x0005;

        /// <summary>
        /// Identifies the HID++ device-information feature containing the paired devices serial number.
        /// </summary>
        private const ushort DeviceInformationFeatureID = 0x0003;

        /// <summary>
        /// Selects the first function with a nonzero application software ID.
        /// </summary>
        private const byte FunctionZero = 0x08;

        /// <summary>
        /// Selects the second feature function with the same application software ID.
        /// </summary>
        private const byte FunctionOne = 0x18;

        /// <summary>
        /// Limits the optional device-name query to a reasonable number of UTF-8 bytes.
        /// </summary>
        private const int MaximumDeviceNameLength = 128;

        /// <summary>
        /// Applies a timeout to each receiver discovery exchange.
        /// </summary>
        private const int DiscoveryTimeoutMilliseconds = 500;

        /// <summary>
        /// Limits a battery refresh exchange.
        /// </summary>
        private const int RefreshTimeoutMilliseconds = 500;

        /// <summary>
        /// Carries the addressed receiver slot, or 0xFF for a direct device.
        /// </summary>
        private readonly byte _deviceIndex;

        /// <summary>
        /// Identifies the selected percentage or coarse-level feature, or zero when only voltage is supported.
        /// </summary>
        private readonly byte _levelFeatureIndex;

        /// <summary>
        /// Selects the Unified Battery status function and payload format.
        /// </summary>
        private readonly bool _unifiedBattery;

        /// <summary>
        /// Records whether the selected battery-level feature supplies a real percentage.
        /// </summary>
        private readonly bool _reportsPercentage;

        /// <summary>
        /// Carries the feature index reported by this device's root feature.
        /// </summary>
        private readonly byte _voltageFeatureIndex;

        /// <summary>
        /// Selects the headset ADC voltage and charge-state layout.
        /// </summary>
        private readonly bool _adcVoltage;

        /// <summary>
        /// Stores the paired peripheral's voltage calibration.
        /// </summary>
        private readonly LogitechBatteryProfile _batteryProfile;

        /// <summary>
        /// Supplies battery readings for the device.
        /// </summary>
        private readonly ILogitechBatteryStatusReader _statusReader;

        /// <summary>
        /// Shares the open HID stream with other receiver slots.
        /// </summary>
        private readonly LogitechHidConnection _connection;

        /// <summary>
        /// Tracks whether the report stream has been released.
        /// </summary>
        private bool _disposed;

        #endregion

        #region Properties

        /// <inheritdoc/>
        public uint BatteryTag { get; }

        /// <inheritdoc/>
        public double? ChargeLevel { get; private set; }

        /// <inheritdoc/>
        public BatteryChemistry Chemistry => BatteryChemistry.Unknown;

        /// <inheritdoc/>
        public string ChemistryCode => string.Empty;

        /// <inheritdoc/>
        public string DevicePath { get; }

        /// <inheritdoc/>
        public BatteryInformation Information { get; }

        /// <inheritdoc/>
        public bool IsChargeLevelEstimated { get; private set; }

        /// <summary>
        /// Gets the calibration identifier for diagnostic reports, or an empty string when none is used.
        /// </summary>
        internal string BatteryProfileName => _batteryProfile?.Name ?? string.Empty;

        /// <inheritdoc/>
        public bool IsAttached => !_disposed;

        /// <inheritdoc/>
        public string Manufacturer { get; }

        /// <inheritdoc/>
        public string Name { get; }

        /// <inheritdoc/>
        public string SerialNumber { get; }

        /// <inheritdoc/>
        public string UniqueID { get; }

        #endregion

        #region Public

        /// <inheritdoc/>
        public void Dispose()
        {
            lock (_connection.SyncRoot)
            {
                if (_disposed)
                {
                    return;
                }

                _disposed = true;
                _connection.ReleaseReference();
            }
        }

        /// <inheritdoc/>
        public bool TryReadEstimatedTime(out uint seconds)
        {
            seconds = 0;

            return false;
        }

        /// <inheritdoc/>
        public bool TryReadStatus(out BatteryStatus status)
        {
            lock (_connection.SyncRoot)
            {
                ChargeLevel            = null;
                IsChargeLevelEstimated = false;

                status = new BatteryStatus
                {
                    Capacity = BatteryNativeMethods.BatteryUnknownCapacity,
                    Voltage  = BatteryNativeMethods.BatteryUnknownVoltage,
                    Rate     = unchecked((int)BatteryNativeMethods.BatteryUnknownRate),
                };

                if (_disposed)
                {
                    return false;
                }

                double? chargeLevel = null;
                uint    powerState  = 0;

                if (_statusReader != null)
                {
                    try
                    {
                        if (!_statusReader.TryRead(out chargeLevel, out powerState))
                        {
                            return false;
                        }
                    }
                    catch (IOException)
                    {
                        return false;
                    }
                    catch (TimeoutException)
                    {
                        return false;
                    }

                    ChargeLevel       = chargeLevel;
                    status.PowerState = powerState;

                    return true;
                }

                var levelSucceeded = _levelFeatureIndex != 0
                    && TryReadLevel(_connection, _deviceIndex, _levelFeatureIndex, _unifiedBattery, _reportsPercentage,
                        out chargeLevel, out powerState);

                if (levelSucceeded)
                {
                    ChargeLevel       = chargeLevel;
                    status.PowerState = powerState;
                }

                // Preserve a reported percentage and supplement it with voltage when available.
                uint millivolts        = 0;
                uint voltagePowerState = 0;
                bool fullyCharged      = false;

                var voltageSucceeded = _voltageFeatureIndex != 0
                    && TryReadVoltage(_connection, _deviceIndex, _voltageFeatureIndex, RefreshTimeoutMilliseconds,
                        _adcVoltage, out millivolts, out voltagePowerState, out fullyCharged);

                if (voltageSucceeded)
                {
                    status.Voltage = millivolts;

                    if (!levelSucceeded)
                    {
                        status.PowerState = voltagePowerState;
                    }

                    // Real state-of-charge reports always take precedence over voltage-based estimates.
                    if (!ChargeLevel.HasValue && _batteryProfile != null)
                    {
                        ChargeLevel = _batteryProfile.Estimate(millivolts,
                            (voltagePowerState & BatteryNativeMethods.BatteryPowerCharging) != 0, fullyCharged);

                        IsChargeLevelEstimated = ChargeLevel.HasValue;
                    }
                }

                HardwareLog.Logger.Log(LogLevel.Trace, nameof(LogitechHidBatteryDevice),
                    $"HID++ battery slot 0x{_deviceIndex:X2}: level read={levelSucceeded}, percentage={ChargeLevel}, estimated={IsChargeLevelEstimated}, profile={_batteryProfile?.Name}, voltage read={voltageSucceeded}, millivolts={millivolts}, fully charged={fullyCharged}.");

                return levelSucceeded || voltageSucceeded;
            }
        }

        /// <inheritdoc/>
        public bool TryReadTemperature(out uint tenthsKelvin)
        {
            tenthsKelvin = 0;

            return false;
        }

        #endregion

        #region Internal

        /// <summary>
        /// Probes Logitech HID++ interfaces and returns devices exposing battery level or voltage.
        /// </summary>
        /// <returns>The discovered peripheral battery devices.</returns>
        internal static IReadOnlyList<IBatteryDevice> Enumerate()
        {
            var result = new List<IBatteryDevice>();

            // Inspect each Logitech interface once and share its connection across all responsive receiver slots.
            foreach (var device in HIDDeviceList.Local.GetDevices())
            {
                if (device.VendorID != LogitechVendorID
                 || device.MaximumInputReportLength < 7
                 || device.MaximumOutputReportLength < 7)
                {
                    continue;
                }

                if (!device.TryOpen(out var stream))
                {
                    continue;
                }

                DiscoverConnectedBatteries(device, new LogitechHidConnection(stream), result);
            }

            return result;
        }

        /// <summary>
        /// Probes the direct index or receiver slots and adds active batteries not already represented by serial number.
        /// </summary>
        /// <param name="device">The HID interface associated with the open connection.</param>
        /// <param name="connection">The report connection whose discovery reference is released by this method.</param>
        /// <param name="batteries">The collection of discovered batteries.</param>
        internal static void DiscoverConnectedBatteries(
            HIDDevice device,
            LogitechHidConnection connection,
            ICollection<IBatteryDevice> batteries)
        {
            try
            {
                connection.Stream.ReadTimeout  = DiscoveryTimeoutMilliseconds;
                connection.Stream.WriteTimeout = DiscoveryTimeoutMilliseconds;

                // A direct HID++ interface uses 0xFF. A receiver forwards reports to slots 1 through 6.
                if (TryCreateBattery(device, connection, 0xFF, out var directDevice,
                    LogitechCenturionBatteryReader.IsCandidateProduct(device.ProductID)))
                {
                    AddIfDistinct(batteries, directDevice);
                    return;
                }

                // Represent each responsive receiver slot as its own paired battery device.
                for (byte slot = 1; slot <= 6; ++slot)
                {
                    if (TryCreateBattery(device, connection, slot, out var receiverDevice))
                    {
                        AddIfDistinct(batteries, receiverDevice);
                    }
                }
            }
            catch (IOException)
            {
                // Receiver removal can interrupt the slot probe.
            }
            catch (UnauthorizedAccessException)
            {
            }
            catch (NotSupportedException)
            {
            }
            finally
            {
                connection.ReleaseReference();
            }
        }

        /// <summary>
        /// Parses the battery-voltage reply for the requested device and feature.
        /// </summary>
        /// <param name="report">The received HID report.</param>
        /// <param name="length">The number of received bytes.</param>
        /// <param name="deviceIndex">The requested HID++ device index.</param>
        /// <param name="featureIndex">The resolved battery feature index.</param>
        /// <param name="millivolts">Receives the battery voltage in millivolts.</param>
        /// <param name="charging">Receives whether the device reports charging.</param>
        /// <returns><see langword="true"/> when the reply contains a valid voltage.</returns>
        internal static bool TryParseVoltage(byte[] report, int length, byte deviceIndex, byte featureIndex, out uint millivolts, out bool charging)
        {
            millivolts = 0;
            charging   = false;

            if (!IsMatchingReply(report, length, deviceIndex, featureIndex, FunctionZero) || length < 7)
            {
                return false;
            }

            millivolts = (uint)((report[4] << 8) | report[5]);
            charging   = (report[6] & 0x80) != 0 && (report[6] & 0x03) == 0;

            return millivolts > 0;
        }

        /// <summary>
        /// Copies one short or long HID++ name reply into the target UTF-8 buffer.
        /// </summary>
        /// <param name="report">The received HID++ report.</param>
        /// <param name="length">The received report length.</param>
        /// <param name="destination">The complete device-name buffer.</param>
        /// <param name="offset">The next byte position in the buffer.</param>
        /// <param name="copied">The number of bytes copied.</param>
        /// <returns><see langword="true"/> when the reply contains a usable chunk.</returns>
        internal static bool TryCopyDeviceNameChunk(byte[] report, int length, byte[] destination, int offset, out int copied)
        {
            copied = 0;

            if (report == null || destination == null || offset < 0 || offset >= destination.Length
             || length > report.Length || length <= 4
             || (report[0] != ShortReportID && report[0] != LongReportID))
            {
                return false;
            }

            int capacity = report[0] == LongReportID ? 16 : 3;
            copied = Math.Min(Math.Min(capacity, length - 4), destination.Length - offset);

            Array.Copy(report, 4, destination, offset, copied);

            return copied > 0;
        }

        /// <summary>
        /// Formats the paired device's four-byte HID++ serial in the same form exposed by Linux sysfs.
        /// </summary>
        /// <param name="report">The matching device-information reply.</param>
        /// <param name="length">The number of received bytes.</param>
        /// <param name="serialNumber">The formatted paired-device serial number.</param>
        /// <returns><see langword="true"/> when the reply contains a complete serial number.</returns>
        internal static bool TryParseDeviceSerialNumber(byte[] report, int length, out string serialNumber)
        {
            serialNumber = string.Empty;

            if (report == null || length < 9 || length > report.Length)
            {
                return false;
            }

            serialNumber = BitConverter.ToString(report, 5, 4).ToLowerInvariant();

            return true;
        }

        /// <summary>
        /// Extracts advertised transport model IDs from Device Information.
        /// </summary>
        /// <param name="report">The matched Device Information reply.</param>
        /// <param name="length">The received report length.</param>
        /// <returns>The advertised model identifiers, or an empty array for an incomplete reply.</returns>
        internal static ushort[] ParseDeviceProductIDs(byte[] report, int length)
        {
            if (report == null || length > report.Length || length < 17)
            {
                return Array.Empty<ushort>();
            }

            var result = new List<ushort>();
            int offset = 11;

            // The transport mask orders the two-byte Bluetooth, BLE, wireless and USB IDs in six model bytes.
            for (int mask = 1; mask <= 8; mask <<= 1)
            {
                if ((report[10] & mask) != 0)
                {
                    if (offset + 1 >= 17)
                    {
                        return Array.Empty<ushort>();
                    }

                    ushort productID = (ushort)((report[offset] << 8) | report[offset + 1]);

                    if (productID != 0)
                    {
                        result.Add(productID);
                    }

                    offset += 2;
                }
            }

            return result.ToArray();
        }

        /// <summary>
        /// Resolves the supported battery features and verifies one HID++ device index responds to a status query.
        /// </summary>
        /// <param name="device">The candidate HID interface.</param>
        /// <param name="connection">The shared HID connection.</param>
        /// <param name="deviceIndex">The direct-device index or receiver slot.</param>
        /// <param name="battery">Receives the battery wrapper.</param>
        /// <param name="probeCenturion">Whether the device catalog permits optional Centurion protocol discovery.</param>
        /// <returns><see langword="true"/> when a battery status could be read.</returns>
        internal static bool TryCreateBattery(HIDDevice device, LogitechHidConnection connection, byte deviceIndex, out LogitechHidBatteryDevice battery, bool probeCenturion = false)
        {
            battery = null;

            try
            {
                if (!TryPing(connection, deviceIndex, out bool hid10))
                {
                    ILogitechBatteryStatusReader statusReader;

                    if (probeCenturion && deviceIndex == 0xFF && LogitechCenturionBatteryReader.TryCreate(connection, out var centurionReader))
                    {
                        statusReader = centurionReader;
                    }
                    else if (hid10)
                    {
                        statusReader = new LogitechHid10BatteryReader(connection, deviceIndex);
                    }
                    else
                    {
                        return false;
                    }

                    var supplementaryDevice = new LogitechHidBatteryDevice(device, connection, deviceIndex, 0, false, true, 0,
                        device.ProductName, string.Empty, false, null, statusReader);

                    return TryVerifyCandidate(supplementaryDevice, out battery);
                }

                bool unifiedBattery    = false;
                bool reportsPercentage = false;
                byte levelFeatureIndex = 0;

                if (TryResolveFeature(connection, deviceIndex, UnifiedBatteryFeatureID, out levelFeatureIndex))
                {
                    connection.WriteReport(CreateRequest(connection, deviceIndex, levelFeatureIndex));

                    if (TryReadReply(connection, deviceIndex, levelFeatureIndex, FunctionZero, DiscoveryTimeoutMilliseconds,
                        out var capabilities, out var capabilitiesLength) && capabilitiesLength >= 6)
                    {
                        unifiedBattery    = true;
                        reportsPercentage = (capabilities[5] & StateOfChargeCapability) != 0;
                    }
                    else
                    {
                        levelFeatureIndex = 0;
                    }
                }

                // Prefer a real percentage over a coarse Unified Battery level when both features exist.
                if (!reportsPercentage
                 && TryResolveFeature(connection, deviceIndex, BatteryLevelFeatureID, out var legacyFeatureIndex))
                {
                    levelFeatureIndex = legacyFeatureIndex;
                    unifiedBattery    = false;
                    reportsPercentage = true;
                }

                TryResolveFeature(connection, deviceIndex, BatteryVoltageFeatureID, out var voltageFeatureIndex);

                bool adcVoltage = false;

                if (voltageFeatureIndex == 0 && levelFeatureIndex == 0)
                {
                    adcVoltage = TryResolveFeature(connection, deviceIndex, AdcMeasurementFeatureID, out voltageFeatureIndex);
                }

                if (levelFeatureIndex == 0 && voltageFeatureIndex == 0)
                {
                    return false;
                }

                // Read the paired wireless device's name from its own feature response.
                string deviceName;
                string deviceSerialNumber;
                ushort[] productIDs = Array.Empty<ushort>();

                try
                {
                    TryReadDeviceName(connection, deviceIndex, out deviceName);
                }
                catch (Exception exception) when (exception is IOException
                                               || exception is TimeoutException
                                               || exception is UnauthorizedAccessException
                                               || exception is NotSupportedException)
                {
                    // Preserve a verified battery when its optional name read fails.
                    deviceName = string.Empty;
                }

                try
                {
                    TryReadDeviceInformation(connection, deviceIndex, out deviceSerialNumber, out productIDs);
                }
                catch (Exception exception) when (exception is IOException
                                               || exception is TimeoutException
                                               || exception is UnauthorizedAccessException
                                               || exception is NotSupportedException)
                {
                    deviceSerialNumber = string.Empty;
                }

                // Use the USB product ID for direct devices and paired model IDs for receiver slots.
                var profile = LogitechBatteryProfiles.Find(productIDs.Length != 0
                    ? productIDs
                    : deviceIndex == 0xFF ? new[] { (ushort)device.ProductID } : Array.Empty<ushort>());

                if (voltageFeatureIndex != 0 && profile == null && !reportsPercentage)
                {
                    HardwareLog.Logger.Log(LogLevel.Debug, nameof(LogitechHidBatteryDevice),
                        $"No voltage calibration is mapped for '{deviceName}', slot 0x{deviceIndex:X2}, model IDs={string.Join(",", productIDs.Select(id => id.ToString("X4")))}. Keeping voltage without inventing a percentage.");
                }

                var candidate = new LogitechHidBatteryDevice(device, connection, deviceIndex, levelFeatureIndex,
                    unifiedBattery, reportsPercentage, voltageFeatureIndex, deviceName, deviceSerialNumber, adcVoltage, profile);

                if (!TryVerifyCandidate(candidate, out battery))
                {
                    return false;
                }

                HardwareLog.Logger.Log(LogLevel.Debug, nameof(LogitechHidBatteryDevice),
                    $"Discovered HID++ battery '{deviceName}', slot 0x{deviceIndex:X2}: level index=0x{levelFeatureIndex:X2}, unified={unifiedBattery}, percentage supported={reportsPercentage}, voltage index=0x{voltageFeatureIndex:X2}.");

                return true;
            }
            catch (IOException)
            {
                return false;
            }
            catch (TimeoutException)
            {
                return false;
            }
            catch (UnauthorizedAccessException)
            {
                return false;
            }
            catch (NotSupportedException)
            {
                return false;
            }
        }

        #endregion

        #region Private

        /// <summary>
        /// Verifies an initial status and releases the candidate's connection ownership on failure.
        /// </summary>
        /// <param name="candidate">The newly constructed battery wrapper.</param>
        /// <param name="battery">Receives the verified wrapper.</param>
        /// <returns><see langword="true"/> when the candidate supplies a valid initial status.</returns>
        private static bool TryVerifyCandidate(LogitechHidBatteryDevice candidate, out LogitechHidBatteryDevice battery)
        {
            battery = null;

            try
            {
                if (!candidate.TryReadStatus(out _))
                {
                    return false;
                }

                battery = candidate;

                return true;
            }
            finally
            {
                if (battery == null)
                {
                    candidate.Dispose();
                }
            }
        }

        /// <summary>
        /// Deduplicates paired batteries exposed by a Linux hidraw child and its receiver.
        /// </summary>
        /// <param name="devices">The batteries already discovered.</param>
        /// <param name="candidate">The newly discovered HID++ battery.</param>
        private static void AddIfDistinct(ICollection<IBatteryDevice> devices, LogitechHidBatteryDevice candidate)
        {
            if (!string.IsNullOrWhiteSpace(candidate.SerialNumber)
             && devices.Any(device => StringComparer.OrdinalIgnoreCase.Equals(device.SerialNumber, candidate.SerialNumber)))
            {
                candidate.Dispose();

                return;
            }

            devices.Add(candidate);
        }

        /// <summary>
        /// Derives a stable nonzero tag from the HID interface and receiver slot.
        /// </summary>
        /// <param name="path">The complete device path.</param>
        /// <returns>A stable battery tag.</returns>
        private static uint CreateBatteryTag(string path)
        {
            const uint OffsetBasis = 2166136261;
            const uint Prime       = 16777619;

            uint hash = OffsetBasis;

            foreach (var character in path)
            {
                hash ^= char.ToUpperInvariant(character);
                hash = unchecked(hash * Prime);
            }

            return hash == 0 ? 1u : hash;
        }

        /// <summary>
        /// Checks the HID++ report envelope and the echoed software ID.
        /// </summary>
        /// <param name="report">The received report.</param>
        /// <param name="length">The number of received bytes.</param>
        /// <param name="deviceIndex">The requested device index.</param>
        /// <param name="featureIndex">The requested feature index.</param>
        /// <param name="function">The function and software ID echoed by the device.</param>
        /// <returns><see langword="true"/> when the report matches the request.</returns>
        private static bool IsMatchingReply(byte[] report, int length, byte deviceIndex, byte featureIndex, byte function)
        {
            return report != null
                && length <= report.Length
                && length >= 5
                && (report[0] == ShortReportID || report[0] == LongReportID)
                && report[1] == deviceIndex
                && report[2] == featureIndex
                && report[3] == function;
        }

        /// <summary>
        /// Verifies a live HID++ 2.0 device before probing its feature table.
        /// </summary>
        /// <param name="connection">The shared HID report connection.</param>
        /// <param name="deviceIndex">The receiver slot or direct-device index.</param>
        /// <param name="hid10">Receives whether the peripheral explicitly identifies as HID++ 1.0.</param>
        /// <returns><see langword="true"/> when the addressed device returns the expected protocol cookie.</returns>
        private static bool TryPing(LogitechHidConnection connection, byte deviceIndex, out bool hid10)
        {
            hid10 = false;

            try
            {
                var request = CreateRequest(connection, deviceIndex, RootFeatureIndex, FunctionOne);

                request[6] = ProtocolPingCookie;
                connection.WriteReport(request);

                bool replied = TryReadReply(connection, deviceIndex, RootFeatureIndex, FunctionOne, DiscoveryTimeoutMilliseconds,
                    out var report, out var length);

                // An explicit InvalidSubID response to the version query identifies the older register protocol.
                hid10 = !replied && length >= 7 && report[0] == ShortReportID && report[1] == deviceIndex
                    && report[2] == 0x8F && report[3] == RootFeatureIndex
                    && report[4] == FunctionOne && report[5] == 1;

                if (replied && length >= 7 && report[6] == ProtocolPingCookie)
                {
                    hid10 = report[4] == 1;

                    return report[4] >= 2;
                }

                return false;
            }
            catch (Exception exception) when (exception is IOException || exception is TimeoutException || exception is NotSupportedException)
            {
                // Centurion interfaces can reject the standard report ID during protocol discovery.
                return false;
            }
        }

        /// <summary>
        /// Reads the selected battery-level feature.
        /// </summary>
        /// <param name="connection">The shared HID report connection.</param>
        /// <param name="deviceIndex">The receiver slot or direct-device index.</param>
        /// <param name="featureIndex">The resolved battery-level feature index.</param>
        /// <param name="unifiedBattery">Whether the feature uses Unified Battery framing.</param>
        /// <param name="reportsPercentage">Whether state-of-charge percentages are advertised.</param>
        /// <param name="chargeLevel">Receives the reported percentage, when available.</param>
        /// <param name="powerState">Receives the decoded power-state flags.</param>
        /// <returns><see langword="true"/> when a matching battery status was decoded.</returns>
        private static bool TryReadLevel(LogitechHidConnection connection, byte deviceIndex, byte featureIndex,
            bool unifiedBattery, bool reportsPercentage, out double? chargeLevel, out uint powerState)
        {
            chargeLevel = null;
            powerState  = 0;

            try
            {
                var function = unifiedBattery ? FunctionOne : FunctionZero;

                connection.WriteReport(CreateRequest(connection, deviceIndex, featureIndex, function));

                if (!TryReadReply(connection, deviceIndex, featureIndex, function, RefreshTimeoutMilliseconds,
                    out var report, out var length))
                {
                    return false;
                }

                return unifiedBattery
                     ? LogitechHidBatteryStatusDecoder.TryDecodeUnifiedBattery(report, length, reportsPercentage, out chargeLevel, out powerState)
                     : LogitechHidBatteryStatusDecoder.TryDecodeLevelStatus(report, length, out chargeLevel, out powerState);
            }
            catch (IOException)
            {
                return false;
            }
            catch (TimeoutException)
            {
                return false;
            }
        }

        /// <summary>
        /// Reads a matching reply before the exchange deadline, ignoring unsolicited mouse reports.
        /// </summary>
        /// <param name="connection">The shared HID report connection.</param>
        /// <param name="deviceIndex">The requested HID++ device index.</param>
        /// <param name="featureIndex">The requested feature index.</param>
        /// <param name="function">The requested function and software ID.</param>
        /// <param name="timeoutMilliseconds">The exchange deadline.</param>
        /// <param name="report">Receives the matching report.</param>
        /// <param name="length">Receives the report length.</param>
        /// <returns><see langword="true"/> when a matching report arrives.</returns>
        private static bool TryReadReply(LogitechHidConnection connection, byte deviceIndex, byte featureIndex, byte function, int timeoutMilliseconds, out byte[] report, out int length)
        {
            report = new byte[connection.MaximumInputReportLength];
            length = 0;

            var stopwatch = Stopwatch.StartNew();

            // The receiver can send unsolicited reports, so we must ignore those until the matching reply arrives.
            while (stopwatch.ElapsedMilliseconds < timeoutMilliseconds)
            {
                connection.Stream.ReadTimeout = Math.Max(1, timeoutMilliseconds - (int)stopwatch.ElapsedMilliseconds);

                try
                {
                    length = connection.Stream.Read(report, 0, report.Length);
                }
                catch (IOException exception)
                {
                    HardwareLog.Logger.Log(LogLevel.Trace, nameof(LogitechHidBatteryDevice),
                        $"HID++ slot 0x{deviceIndex:X2} failed reading feature 0x{featureIndex:X2}, function 0x{function:X2}.", exception);

                    return false;
                }
                catch (TimeoutException exception)
                {
                    HardwareLog.Logger.Log(LogLevel.Trace, nameof(LogitechHidBatteryDevice),
                        $"HID++ slot 0x{deviceIndex:X2} timed out reading feature 0x{featureIndex:X2}, function 0x{function:X2}.", exception);

                    return false;
                }

                if (IsMatchingReply(report, length, deviceIndex, featureIndex, function))
                {
                    return true;
                }

                // Recognize protocol errors for unsupported features and disconnected receiver slots.
                if (length == 0
                 || (length >= 6 && (report[0] == ShortReportID || report[0] == LongReportID)
                     && report[1] == deviceIndex && (report[2] == 0xFF || report[2] == 0x8F)
                     && report[3] == featureIndex && report[4] == function))
                {
                    HardwareLog.Logger.Log(LogLevel.Trace, nameof(LogitechHidBatteryDevice),
                        $"HID++ slot 0x{deviceIndex:X2} did not supply feature 0x{featureIndex:X2}, function 0x{function:X2}.");

                    return false;
                }
            }

            return false;
        }

        /// <summary>
        /// Queries IRoot for the index assigned to a feature by this device.
        /// </summary>
        /// <param name="connection">The shared HID report connection.</param>
        /// <param name="deviceIndex">The requested HID++ device index.</param>
        /// <param name="featureID">The requested HID++ feature identifier.</param>
        /// <param name="featureIndex">Receives the feature index.</param>
        /// <returns><see langword="true"/> when the battery feature is available.</returns>
        private static bool TryResolveFeature(LogitechHidConnection connection, byte deviceIndex, ushort featureID, out byte featureIndex)
        {
            featureIndex = 0;

            var request = CreateRequest(connection, deviceIndex, RootFeatureIndex);

            request[4] = (byte)(featureID >> 8);
            request[5] = (byte)(featureID & 0xFF);

            connection.WriteReport(request);

            if (!TryReadReply(connection, deviceIndex, RootFeatureIndex, FunctionZero, DiscoveryTimeoutMilliseconds, out var report, out var length)
             || length < 5)
            {
                return false;
            }

            featureIndex = report[4];

            return featureIndex != 0;
        }

        /// <summary>
        /// Reads the paired device's UTF-8 name.
        /// </summary>
        /// <param name="connection">The shared HID report connection.</param>
        /// <param name="deviceIndex">The receiver slot or direct-device index.</param>
        /// <param name="name">The device name when the optional feature succeeds.</param>
        /// <returns><see langword="true"/> when a nonempty name was read.</returns>
        private static bool TryReadDeviceName(LogitechHidConnection connection, byte deviceIndex, out string name)
        {
            name = string.Empty;

            if (!TryResolveFeature(connection, deviceIndex, DeviceNameFeatureID, out var featureIndex))
            {
                return false;
            }

            connection.WriteReport(CreateRequest(connection, deviceIndex, featureIndex));

            if (!TryReadReply(connection, deviceIndex, featureIndex, FunctionZero, DiscoveryTimeoutMilliseconds, out var countReport, out var countLength)
             || countLength < 5)
            {
                return false;
            }

            int nameLength = countReport[4];

            if (nameLength == 0 || nameLength > MaximumDeviceNameLength)
            {
                return false;
            }

            var bytes = new byte[nameLength];

            // Assemble the UTF-8 name from successive short or long reports until all advertised bytes are present.
            for (int offset = 0; offset < bytes.Length;)
            {
                var request = CreateRequest(connection, deviceIndex, featureIndex, FunctionOne);
                request[4] = (byte)offset;

                connection.WriteReport(request);

                if (!TryReadReply(connection, deviceIndex, featureIndex, FunctionOne, DiscoveryTimeoutMilliseconds, out var chunk, out var chunkLength)
                 || !TryCopyDeviceNameChunk(chunk, chunkLength, bytes, offset, out int copied))
                {
                    return false;
                }

                offset += copied;
            }

            name = Encoding.UTF8.GetString(bytes).TrimEnd('\0').Trim();

            return name.Length != 0;
        }

        /// <summary>
        /// Reads the serial number and transport IDs of the paired device.
        /// </summary>
        /// <param name="connection">The shared HID report connection.</param>
        /// <param name="deviceIndex">The receiver slot or direct-device index.</param>
        /// <param name="serialNumber">The paired device's serial number.</param>
        /// <param name="productIDs">The paired device's Bluetooth, wireless or USB product identifiers.</param>
        /// <returns><see langword="true"/> when a serial number was returned.</returns>
        private static bool TryReadDeviceInformation(LogitechHidConnection connection, byte deviceIndex, out string serialNumber, out ushort[] productIDs)
        {
            serialNumber = string.Empty;
            productIDs   = Array.Empty<ushort>();

            if (!TryResolveFeature(connection, deviceIndex, DeviceInformationFeatureID, out var featureIndex))
            {
                return false;
            }

            connection.WriteReport(CreateRequest(connection, deviceIndex, featureIndex));

            if (!TryReadReply(connection, deviceIndex, featureIndex, FunctionZero, DiscoveryTimeoutMilliseconds, out var report, out var length)
             || !TryParseDeviceSerialNumber(report, length, out serialNumber))
            {
                return false;
            }

            productIDs = ParseDeviceProductIDs(report, length);

            return true;
        }

        /// <summary>
        /// Reads the device's current battery voltage and charge status.
        /// </summary>
        /// <param name="connection">The shared HID report connection.</param>
        /// <param name="deviceIndex">The requested HID++ device index.</param>
        /// <param name="featureIndex">The resolved battery-voltage feature index.</param>
        /// <param name="timeoutMilliseconds">The exchange deadline.</param>
        /// <param name="millivolts">Receives the voltage in millivolts.</param>
        /// <param name="adcVoltage">Whether the feature uses headset ADC flags.</param>
        /// <param name="powerState">Receives the decoded power flags.</param>
        /// <param name="fullyCharged">Receives whether charge completion is explicitly reported.</param>
        /// <returns><see langword="true"/> when voltage was read.</returns>
        private static bool TryReadVoltage(LogitechHidConnection connection, byte deviceIndex, byte featureIndex, int timeoutMilliseconds, bool adcVoltage, out uint millivolts, out uint powerState, out bool fullyCharged)
        {
            millivolts   = 0;
            powerState   = 0;
            fullyCharged = false;

            try
            {
                connection.WriteReport(CreateRequest(connection, deviceIndex, featureIndex));

                if (!TryReadReply(connection, deviceIndex, featureIndex, FunctionZero, timeoutMilliseconds, out var report, out var length)
                 || !TryParseVoltage(report, length, deviceIndex, featureIndex, out millivolts, out _))
                {
                    return false;
                }

                return LogitechHidBatteryStatusDecoder.TryDecodeVoltageFlags(report[6], adcVoltage, out powerState, out fullyCharged);
            }
            catch (IOException)
            {
                return false;
            }
            catch (TimeoutException)
            {
                return false;
            }
        }

        /// <summary>
        /// Builds a long HID++ request where supported, falling back to a short report otherwise.
        /// </summary>
        /// <param name="connection">The shared HID report connection.</param>
        /// <param name="deviceIndex">The direct-device index or receiver slot.</param>
        /// <param name="featureIndex">The requested feature index.</param>
        /// <param name="function">The requested feature function and software ID.</param>
        /// <returns>The complete request report.</returns>
        private static byte[] CreateRequest(LogitechHidConnection connection, byte deviceIndex, byte featureIndex, byte function = FunctionZero)
        {
            var length = connection.MaximumOutputReportLength >= 20 ? 20 : 7;
            var report = new byte[length];

            report[0] = length == 20 ? LongReportID : ShortReportID;
            report[1] = deviceIndex;
            report[2] = featureIndex;
            report[3] = function;

            return report;
        }

        #endregion
    }
}
