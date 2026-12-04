// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions;
using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Abstractions.Units;
using BlackSharp.Hardware.Cooler.Devices;
using BlackSharp.Hardware.Cooler.Interop;
using BlackSharp.Hardware.Cooler.Models;
using BlackSharp.Hardware.Cooler.Provider;
using BlackSharp.Hardware.Localization;
using BlackSharp.IO.Ports.Models;
using System.Diagnostics;
using System.Globalization;
using System.Text;

namespace BlackSharp.Hardware.Cooler.Protocols.FanPico
{
    /// <summary>
    /// Reads and controls FanPico fan outputs through its cross-platform serial command interface.
    /// </summary>
    internal sealed class FanPicoDevice : SerialCoolerDeviceBase, ICoolerDeviceFanControlState
    {
        #region Constructor

        /// <summary>
        /// Initializes one candidate serial interface; the device identity is validated before use.
        /// </summary>
        /// <param name="deviceInfo">The enumerated serial port.</param>
        /// <param name="options">The provider settings.</param>
        /// <param name="serialPort">The serial port opener, or <see langword="null"/> for the system opener.</param>
        internal FanPicoDevice(
            SerialDeviceInfo deviceInfo,
            CoolerHardwareProviderOptions options,
            ICoolerSerialPort serialPort = null)
            : base(deviceInfo, options, "TJKO Industries", "FanPico", CoolerProtocol.FanPico, serialPort)
        {
            Name = "FanPico";
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the USB CDC connection speed used by the FanPico command console.
        /// </summary>
        private const uint BaudRate = 115200;

        /// <summary>
        /// Applies a response-size limit and timeout during serial discovery.
        /// </summary>
        private const int MaximumResponseLength = 256;

        /// <summary>
        /// Serializes snapshots and control changes for this device.
        /// </summary>
        private readonly object _syncRoot = new();

        /// <summary>
        /// Keeps the original source of each fan before its first write.
        /// </summary>
        private readonly Dictionary<int, string> _originalSources = new();

        /// <summary>
        /// Tracks only channels actually modified by this instance.
        /// </summary>
        private readonly HashSet<int> _changedFans = new();

        /// <summary>
        /// Holds the fan channels after the device identity has been validated.
        /// </summary>
        private CoolerFanControlChannel[] _fanControls = Array.Empty<CoolerFanControlChannel>();

        #endregion

        #region Public

        /// <inheritdoc/>
        public override bool Initialize()
        {
            lock (_syncRoot)
            {
                using var stream = Open(BaudRate);

                if (stream == null || !TryQuery(stream, "*IDN?", out var identity)
                 || !TryParseIdentity(identity, out var model, out var serialNumber, out var fanCount))
                {
                    return false;
                }

                Name         = model;
                Model        = model;
                SerialNumber = serialNumber;

                _fanControls = new CoolerFanControlChannel[fanCount];

                // FanPico channels are 1-based, so the first channel is "Fan1" and the last is "Fan8".
                for (int index = 0; index < fanCount; ++index)
                {
                    var number = index + 1;

                    var name = new LocalizedSensorName(SensorNameKey.FanNumber, number);

                    var sensor = AddSensor(HardwareSensorID.FanPrefix + number, name, SensorType.Fan, HardwareUnits.RevolutionsPerMinute);

                    AddSensor(HardwareSensorID.DutyPrefix + "Fan" + number, new LocalizedSensorName(SensorNameKey.FanControl), SensorType.Level, HardwareUnits.Percent);

                    _fanControls[index] = AddFanControl(
                        HardwareControlID.ControlPrefix + "Fan" + number,
                        new LocalizedSensorName(SensorNameKey.ControlName, name),
                        sensor.ID,
                        ControlType.Fan,
                        true,
                        true,
                        Options.EnableFanControlWrites,
                        0,
                        HardwareTextTranslation.GetText(HardwareTextKey.FanControlWritesLimited));
                }

                return RefreshCore(stream);
            }
        }

        /// <inheritdoc/>
        public override bool Refresh()
        {
            lock (_syncRoot)
            {
                using var stream = Open(BaudRate);

                if (stream == null || !TryQuery(stream, "*IDN?", out var identity)
                 || !TryParseIdentity(identity, out _, out _, out var fanCount)
                 || fanCount != _fanControls.Length)
                {
                    ClearSensorValues();
                    return false;
                }

                return RefreshCore(stream);
            }
        }

        /// <inheritdoc/>
        public override bool TrySetManualFanDutyPercent(CoolerFanControlChannel control, int dutyPercent)
        {
            lock (_syncRoot)
            {
                var index = Array.IndexOf(_fanControls, control);

                if (index < 0 || !control.CanSetManualDuty || !_originalSources.ContainsKey(index))
                {
                    return false;
                }

                var duty = ClampDuty(dutyPercent, control.MinimumDutyPercent);
                var source = "FIXED," + duty.ToString(CultureInfo.InvariantCulture);

                if (!TrySetSource(index, source))
                {
                    return false;
                }

                _changedFans.Add(index);

                control.CurrentDutyPercent = duty;
                control.CurrentMode        = FanControlMode.ManualDuty;

                return true;
            }
        }

        /// <inheritdoc/>
        public override bool TrySetAutomaticFanControl(CoolerFanControlChannel control)
        {
            lock (_syncRoot)
            {
                var index = Array.IndexOf(_fanControls, control);

                if (index < 0 || !control.CanSetAutomaticMode
                 || !_originalSources.TryGetValue(index, out var source)
                 || !TrySetSource(index, source))
                {
                    return false;
                }

                _changedFans.Remove(index);

                control.CurrentMode = FanControlMode.Automatic;

                return true;
            }
        }

        /// <summary>
        /// Selects only named FanPico ports or an explicitly configured port for identity probing.
        /// </summary>
        /// <param name="deviceInfo">The enumerated serial port.</param>
        /// <param name="configuredPort">An optional explicit port path.</param>
        /// <returns>Whether the port is a safe FanPico candidate.</returns>
        public static bool IsCandidate(SerialDeviceInfo deviceInfo, string configuredPort)
        {
            return deviceInfo != null
                && !string.IsNullOrWhiteSpace(deviceInfo.PortName)
                && (deviceInfo.FriendlyName?.IndexOf("FanPico", StringComparison.OrdinalIgnoreCase) >= 0
                    || (!string.IsNullOrWhiteSpace(configuredPort)
                        && string.Equals(deviceInfo.PortName, configuredPort, StringComparison.OrdinalIgnoreCase)));
        }

        #endregion

        #region Internal

        /// <summary>
        /// Validates the identity response and derives the number of fan outputs from the model.
        /// </summary>
        /// <param name="response">The command response.</param>
        /// <param name="model">The validated model.</param>
        /// <param name="serialNumber">The device serial number.</param>
        /// <param name="fanCount">The fan output count.</param>
        /// <returns>Whether the response identifies a supported FanPico.</returns>
        internal static bool TryParseIdentity(string response, out string model, out string serialNumber, out int fanCount)
        {
            model = string.Empty;
            serialNumber = string.Empty;
            fanCount = 0;

            var fields = response?.Split(',');

            if (fields == null || fields.Length != 4
             || !string.Equals(fields[0].Trim(), "TJKO Industries", StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            model        = fields[1].Trim();
            serialNumber = fields[2].Trim();

            if (!model.StartsWith("FANPICO-", StringComparison.OrdinalIgnoreCase)
             || model.Length < 11
             || serialNumber.Length == 0
             || !int.TryParse(model.Substring(8, 2), NumberStyles.None, CultureInfo.InvariantCulture, out fanCount)
             || fanCount < 1 || fanCount > 8)
            {
                model        = string.Empty;
                serialNumber = string.Empty;
                fanCount     = 0;

                return false;
            }

            return true;
        }

        /// <summary>
        /// Parses the reported output duty and measured fan speed from one controller response.
        /// </summary>
        /// <param name="response">The measurement response.</param>
        /// <param name="dutyPercent">The actual output duty.</param>
        /// <param name="rpm">The measured tachometer speed.</param>
        /// <returns>Whether the response is valid.</returns>
        internal static bool TryParseMeasurement(string response, out double dutyPercent, out double rpm)
        {
            dutyPercent = 0;
            rpm = 0;

            var fields = response?.Split(',');

            return fields != null && fields.Length == 3
                && double.TryParse(fields[0], NumberStyles.Float, CultureInfo.InvariantCulture, out dutyPercent)
                && double.TryParse(fields[1], NumberStyles.Float, CultureInfo.InvariantCulture, out var frequency)
                && double.TryParse(fields[2], NumberStyles.Float, CultureInfo.InvariantCulture, out rpm)
                && !double.IsNaN(dutyPercent) && dutyPercent >= 0 && dutyPercent <= 100
                && !double.IsNaN(frequency) && frequency >= 0 && frequency <= 10000
                && !double.IsNaN(rpm) && rpm >= 0 && rpm <= 30000;
        }

        /// <summary>
        /// Accepts only documented source modes and numeric arguments before replaying a saved source.
        /// </summary>
        /// <param name="response">The source query response.</param>
        /// <returns>Whether it can safely be used in a source command.</returns>
        internal static bool IsValidSource(string response)
        {
            var fields = response?.Split(',');

            if (fields == null || fields.Length != 2
             || !int.TryParse(fields[1], NumberStyles.None, CultureInfo.InvariantCulture, out var number))
            {
                return false;
            }

            switch (fields[0].ToUpperInvariant())
            {
                case "FIXED":   return number >= 0 && number <= 100;
                case "MBFAN":   return number >= 1 && number <= 4;
                case "SENSOR":
                case "VSENSOR":
                case "FAN":     return number >= 1 && number <= 8;
                default:        return false;
            }
        }

        #endregion

        #region Private

        /// <summary>
        /// Refreshes every channel using the device's measured duty and tachometer response.
        /// </summary>
        /// <param name="stream">The validated serial connection.</param>
        /// <returns>Whether at least one measurement was valid.</returns>
        private bool RefreshCore(ICoolerSerialConnection stream)
        {
            bool found = false;

            // Read the duty and tachometer values for each exposed channel.
            for (int index = 0; index < _fanControls.Length; ++index)
            {
                var number = index + 1;

                if (!TryQuery(stream, "MEAS:FAN" + number + "?", out var response)
                 || !TryParseMeasurement(response, out var duty, out var rpm))
                {
                    SetSensorValue(HardwareSensorID.FanPrefix + number         , null);
                    SetSensorValue(HardwareSensorID.DutyPrefix + "Fan" + number, null);

                    continue;
                }

                SetSensorValue(HardwareSensorID.FanPrefix + number         , rpm );
                SetSensorValue(HardwareSensorID.DutyPrefix + "Fan" + number, duty);

                _fanControls[index].CurrentDutyPercent = duty;

                found = true;
            }

            return found;
        }

        /// <summary>
        /// Sends a source change and checks that the controller applied the exact value.
        /// </summary>
        /// <param name="index">The zero-based fan index.</param>
        /// <param name="source">The validated source value.</param>
        /// <returns>Whether the controller reports the requested source.</returns>
        private bool TrySetSource(int index, string source)
        {
            if (!IsValidSource(source))
            {
                return false;
            }

            using var stream = Open(BaudRate);

            if (stream == null || !TryQuery(stream, "*IDN?", out var identity)
             || !TryParseIdentity(identity, out _, out _, out var fanCount)
             || fanCount != _fanControls.Length
             || !TryWriteCommand(stream, "CONF:FAN" + (index + 1) + ":SOURCE " + source)
             || !TryQuery(stream, "CONF:FAN" + (index + 1) + ":SOU?", out var applied))
            {
                return false;
            }

            return string.Equals(applied, source, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Sends one ASCII command with newline framing.
        /// </summary>
        /// <param name="stream">The serial connection.</param>
        /// <param name="command">The validated command.</param>
        /// <returns>Whether the command was written in full.</returns>
        private bool TryWriteCommand(ICoolerSerialConnection stream, string command)
        {
            var bytes = Encoding.ASCII.GetBytes(command + "\n");

            return stream.Write(bytes, Options.IOTimeoutMilliseconds, out var written) && written == bytes.Length;
        }

        /// <summary>
        /// Reads one response line before the timeout or length limit, skipping echoed commands.
        /// </summary>
        /// <param name="stream">The serial connection.</param>
        /// <param name="command">The read-only command.</param>
        /// <param name="response">The returned line.</param>
        /// <returns>Whether one nonempty response line was received.</returns>
        private bool TryQuery(ICoolerSerialConnection stream, string command, out string response)
        {
            response = string.Empty;

            if (!TryWriteCommand(stream, command))
            {
                return false;
            }

            var stopwatch = Stopwatch.StartNew();
            var builder = new StringBuilder();

            // Collect printable response bytes. Ignore blank lines and echoed commands.
            while (stopwatch.ElapsedMilliseconds < Options.IOTimeoutMilliseconds
                && builder.Length < MaximumResponseLength)
            {
                var remaining = Options.IOTimeoutMilliseconds - (int)stopwatch.ElapsedMilliseconds;

                if (remaining <= 0 || !stream.ReadAtLeast(1, 1, remaining, out var data))
                {
                    return false;
                }

                if (data[0] == '\n')
                {
                    var line = builder.ToString().Trim();
                    builder.Clear();

                    if (line.Length == 0 || string.Equals(line, command, StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    response = line;
                    return true;
                }

                if (data[0] >= 0x20 && data[0] <= 0x7E)
                {
                    builder.Append((char)data[0]);
                }
            }

            return false;
        }

        #endregion

        #region Interface Implementations

        /// <inheritdoc/>
        bool ICoolerDeviceFanControlState.TryCaptureFanControlState(CoolerFanControlChannel control)
        {
            lock (_syncRoot)
            {
                var index = Array.IndexOf(_fanControls, control);

                if (index < 0 || !control.CanWrite)
                {
                    return false;
                }

                if (_originalSources.ContainsKey(index))
                {
                    return true;
                }

                using var stream = Open(BaudRate);

                if (stream == null || !TryQuery(stream, "*IDN?", out var identity)
                 || !TryParseIdentity(identity, out _, out _, out var fanCount)
                 || fanCount != _fanControls.Length
                 || !TryQuery(stream, "CONF:FAN" + (index + 1) + ":SOU?", out var source)
                 || !IsValidSource(source))
                {
                    return false;
                }

                _originalSources[index] = source;
                return true;
            }
        }

        /// <inheritdoc/>
        bool ICoolerDeviceFanControlState.TryRestoreFanControlState()
        {
            lock (_syncRoot)
            {
                bool restored = true;

                // Replay the saved source for each channel that this device instance changed.
                foreach (var index in _changedFans.ToArray())
                {
                    if (!_originalSources.TryGetValue(index, out var source) || !TrySetSource(index, source))
                    {
                        restored = false;
                        continue;
                    }

                    _changedFans.Remove(index);
                }

                return restored;
            }
        }

        #endregion
    }
}
