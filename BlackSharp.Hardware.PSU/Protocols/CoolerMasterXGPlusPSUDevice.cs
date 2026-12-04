// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Logging;
using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Abstractions.Units;
using BlackSharp.Hardware.Localization;
using BlackSharp.Hardware.PSU.Devices;
using BlackSharp.Hardware.PSU.Enums;
using BlackSharp.Hardware.PSU.Interop;
using BlackSharp.Hardware.PSU.Provider;
using BlackSharp.IO.HID;
using System.Diagnostics;
using System.Globalization;

using HardwareLog = BlackSharp.Hardware.Abstractions.Logging.HardwareAssemblyLog<BlackSharp.Hardware.PSU.Provider.PSUHardwareProvider>;

namespace BlackSharp.Hardware.PSU.Protocols
{
    /// <summary>
    /// Reads telemetry and firmware metadata from the Cooler Master XG750 Plus Platinum.
    /// </summary>
    /// <remarks>
    /// The device protocol does not identify whether total power describes AC input or DC output.
    /// Only read requests are sent through the bidirectional vendor HID interface.
    /// </remarks>
    internal sealed class CoolerMasterXGPlusPSUDevice : HIDPSUDeviceBase
    {
        #region Constructor

        /// <summary>
        /// Creates the three telemetry sensors for a Cooler Master XG750 Plus Platinum.
        /// </summary>
        /// <param name="deviceInfo">The bidirectional vendor HID interface.</param>
        /// <param name="options">The PSU options containing the I/O timeout in milliseconds.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="deviceInfo"/> or <paramref name="options"/> is <see langword="null"/>.
        /// </exception>
        public CoolerMasterXGPlusPSUDevice(HIDDevice deviceInfo, PSUHardwareProviderOptions options)
            : base(deviceInfo, options, "Cooler Master", ModelName, PSUProtocol.CoolerMasterXGPlusHID)
        {
            Name = "Cooler Master " + ModelName;

            AddSensor("Fan"        , SensorNameKey.Fan        , SensorType.Fan        , HardwareUnits.RevolutionsPerMinute);
            AddSensor("Temperature", SensorNameKey.Temperature, SensorType.Temperature, HardwareUnits.Celsius             );
            AddSensor("TotalPower" , SensorNameKey.TotalPower , SensorType.Power      , HardwareUnits.Watts               );
        }

        #endregion

        #region Fields

        /// <summary>
        /// Identifies the model associated with the supported USB product ID.
        /// </summary>
        private const string ModelName = "XG750 Plus Platinum";

        /// <summary>
        /// Defines the minimum HID report size for the bidirectional vendor interface.
        /// </summary>
        private const int MinimumReportLength = 64;

        /// <summary>
        /// Defines the response size needed to include the complete telemetry payload.
        /// </summary>
        private const int MinimumResponseLength = 10;

        /// <summary>
        /// Limits the number of responses inspected for one read request.
        /// </summary>
        private const int MaximumResponseCount = 4;

        /// <summary>
        /// Marks the start of the protocol header following HID report ID zero.
        /// </summary>
        private const byte Header = 0x80;

        /// <summary>
        /// Identifies a read request in the third protocol byte.
        /// </summary>
        private const byte ReadRequestKind = 0x01;

        /// <summary>
        /// Identifies a device response in the third protocol byte.
        /// </summary>
        private const byte ResponseKind = 0x03;

        /// <summary>
        /// Requests the one-byte firmware version.
        /// </summary>
        private const byte FirmwareCommand = 0x01;

        /// <summary>
        /// Requests fan speed, total power and temperature as three little-endian words.
        /// </summary>
        private const byte TelemetryCommand = 0x06;

        /// <summary>
        /// Defines the first fan speed rejected by the telemetry plausibility check, in RPM.
        /// </summary>
        private const int InvalidFanSpeed = 5000;

        /// <summary>
        /// Defines the first total power rejected by the telemetry plausibility check, in watts.
        /// </summary>
        private const int InvalidTotalPower = 2000;

        /// <summary>
        /// Defines the first temperature rejected by the telemetry plausibility check, in degrees Celsius.
        /// </summary>
        private const int InvalidTemperature = 150;

        /// <summary>
        /// Serializes command exchanges and sensor updates for this device.
        /// </summary>
        private readonly object _sync = new();

        #endregion

        #region Public

        /// <inheritdoc/>
        public override bool Initialize()
        {
            lock (_sync)
            {
                if (!TryReadCommand(FirmwareCommand, out var response))
                {
                    return false;
                }

                FirmwareVersion = "0x" + response[4].ToString("X2", CultureInfo.InvariantCulture);

                HardwareLog.Logger?.Log(LogLevel.Debug, nameof(CoolerMasterXGPlusPSUDevice),
                    $"Read firmware {FirmwareVersion} from '{ID}'.");

                return true;
            }
        }

        /// <inheritdoc/>
        public override bool Refresh()
        {
            lock (_sync)
            {
                ClearSensorValues();

                if (!TryReadCommand(TelemetryCommand, out var response))
                {
                    return false;
                }

                var fanSpeed    = ReadUInt16LittleEndian(response, 4);
                var totalPower  = ReadUInt16LittleEndian(response, 6);
                var temperature = ReadUInt16LittleEndian(response, 8);

                // Reject the entire frame if any measurement falls outside the device's plausible range.
                if (fanSpeed >= InvalidFanSpeed || totalPower >= InvalidTotalPower || temperature >= InvalidTemperature)
                {
                    HardwareLog.Logger?.Log(LogLevel.Debug, nameof(CoolerMasterXGPlusPSUDevice),
                        $"Discarded implausible telemetry from '{ID}': fan={fanSpeed} RPM, power={totalPower} W, temperature={temperature} C.");

                    return false;
                }

                SetSensorValue("Fan"        , fanSpeed   );
                SetSensorValue("Temperature", temperature);
                SetSensorValue("TotalPower" , totalPower );

                HardwareLog.Logger?.Log(LogLevel.Trace, nameof(CoolerMasterXGPlusPSUDevice),
                    $"Read telemetry from '{ID}': fan={fanSpeed} RPM, power={totalPower} W, temperature={temperature} C.");

                return true;
            }
        }

        #endregion

        #region Internal

        /// <summary>
        /// Identifies the XG750 Plus Platinum vendor interface from its USB metadata.
        /// </summary>
        /// <param name="vendorID">The USB vendor identifier.</param>
        /// <param name="productID">The USB product identifier.</param>
        /// <param name="inputReportLength">The maximum input report size in bytes.</param>
        /// <param name="outputReportLength">The maximum output report size in bytes.</param>
        /// <param name="interfaceNumber">The USB interface number, or <see langword="null"/> when unavailable.</param>
        /// <returns>
        /// <see langword="true"/> for product 2516:017B with reports of at least 64 bytes on interface zero
        /// or an interface whose number is unavailable; otherwise, <see langword="false"/>.
        /// </returns>
        internal static bool IsSupported(
            int vendorID,
            int productID,
            int inputReportLength,
            int outputReportLength,
            int? interfaceNumber)
        {
            return vendorID == PSUUSBVendorIDs.CoolerMaster
                && productID == PSUUSBProductIDs.CoolerMasterXG750PlusPlatinum
                && inputReportLength >= MinimumReportLength
                && outputReportLength >= MinimumReportLength
                && (!interfaceNumber.HasValue || interfaceNumber.Value == 0);
        }

        #endregion

        #region Private

        /// <summary>
        /// Sends one read request, then inspects up to four responses within the configured I/O timeout.
        /// </summary>
        /// <param name="command">The firmware or telemetry command byte.</param>
        /// <param name="response">The matching report on success; otherwise, <see langword="null"/>.</param>
        /// <returns>
        /// <see langword="true"/> when a complete matching response arrives before the timeout;
        /// otherwise, <see langword="false"/>.
        /// </returns>
        private bool TryReadCommand(byte command, out byte[] response)
        {
            response = null;

            var timeoutMilliseconds = Options.IOTimeoutMilliseconds;

            if (InputReportLength < MinimumReportLength || OutputReportLength < MinimumReportLength || timeoutMilliseconds <= 0)
            {
                return false;
            }

            var stopwatch = Stopwatch.StartNew();

            try
            {
                if (!TryOpenStream(out var stream))
                {
                    HardwareLog.Logger?.Log(LogLevel.Debug, nameof(CoolerMasterXGPlusPSUDevice),
                        $"Could not open HID interface '{ID}'.");

                    return false;
                }

                using (stream)
                {
                    var remainingMilliseconds = GetRemainingTimeoutMilliseconds(stopwatch, timeoutMilliseconds);

                    if (remainingMilliseconds <= 0)
                    {
                        return false;
                    }

                    if (stream.CanTimeout)
                    {
                        stream.WriteTimeout = remainingMilliseconds;
                    }

                    // Byte zero is the HID report ID. Kind 0x01 queries data; all remaining bytes stay zero.
                    var request = new byte[OutputReportLength];
                    request[1] = Header;
                    request[2] = command;
                    request[3] = ReadRequestKind;

                    stream.Write(request, 0, request.Length);

                    HardwareLog.Logger?.Log(LogLevel.Trace, nameof(CoolerMasterXGPlusPSUDevice),
                        $"Sent read command 0x{command:X2} to '{ID}'.");

                    var input = new byte[InputReportLength];

                    // Inspect responses on this stream, skipping incomplete frames or replies to other commands.
                    for (int attempt = 0; attempt < MaximumResponseCount; ++attempt)
                    {
                        remainingMilliseconds = GetRemainingTimeoutMilliseconds(stopwatch, timeoutMilliseconds);

                        if (remainingMilliseconds <= 0)
                        {
                            return false;
                        }

                        if (stream.CanTimeout)
                        {
                            stream.ReadTimeout = remainingMilliseconds;
                        }

                        var bytesRead = stream.Read(input, 0, input.Length);

                        if (bytesRead <= 0 || GetRemainingTimeoutMilliseconds(stopwatch, timeoutMilliseconds) <= 0)
                        {
                            return false;
                        }

                        if (bytesRead >= MinimumResponseLength
                         && input[0] == 0
                         && input[1] == Header
                         && input[2] == command
                         && input[3] == ResponseKind)
                        {
                            response = input;

                            return true;
                        }

                        HardwareLog.Logger?.Log(LogLevel.Trace, nameof(CoolerMasterXGPlusPSUDevice),
                            $"Skipped nonmatching HID response ({bytesRead} bytes) for command 0x{command:X2} from '{ID}'.");
                    }
                }
            }
            catch (Exception exception) when (exception is IOException
                                           || exception is TimeoutException
                                           || exception is UnauthorizedAccessException)
            {
                HardwareLog.Logger?.Log(LogLevel.Debug, nameof(CoolerMasterXGPlusPSUDevice),
                    $"HID read command 0x{command:X2} failed for '{ID}'.", exception);
            }

            response = null;

            return false;
        }

        /// <summary>
        /// Calculates the milliseconds remaining in one command exchange.
        /// </summary>
        /// <param name="stopwatch">The timer started before opening the HID stream.</param>
        /// <param name="timeoutMilliseconds">The total command timeout in milliseconds.</param>
        /// <returns>The remaining milliseconds, or zero when the timeout has elapsed.</returns>
        private static int GetRemainingTimeoutMilliseconds(Stopwatch stopwatch, int timeoutMilliseconds)
        {
            return (int)Math.Max(0, timeoutMilliseconds - stopwatch.ElapsedMilliseconds);
        }

        #endregion
    }
}
