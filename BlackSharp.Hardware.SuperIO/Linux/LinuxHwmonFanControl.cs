// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.IO;
using BlackSharp.Hardware.Abstractions;
using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Abstractions.Interfaces;
using BlackSharp.Hardware.Localization;
using System.Globalization;

namespace BlackSharp.Hardware.SuperIO.Linux
{
    /// <summary>
    /// Provides the Linux hwmon fan control implementation used by the hardware monitoring system.
    /// </summary>
    internal sealed class LinuxHwmonFanControl : IFanControl
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="LinuxHwmonFanControl"/> class.
        /// </summary>
        /// <param name="id">The stable identifier associated with the target object.</param>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <param name="sensorID">The sensor identifier.</param>
        /// <param name="pwmPath">The PWM path used by the operation.</param>
        /// <param name="enablePath">The enable path used by the operation.</param>
        /// <param name="minimum">The minimum used by the operation.</param>
        /// <param name="maximum">The maximum used by the operation.</param>
        /// <param name="automaticMode">The automatic mode used by the operation.</param>
        /// <param name="enableWrites">The enable writes used by the operation.</param>
        LinuxHwmonFanControl(
            string id,
            LocalizedSensorName name,
            string sensorID,
            string pwmPath,
            string enablePath,
            double minimum,
            double maximum,
            int automaticMode,
            bool enableWrites)
        {
            ID             = id;
            _name          = name;
            SensorID       = sensorID;
            _pwmPath       = pwmPath;
            _enablePath    = enablePath;
            _minimum       = minimum;
            _maximum       = maximum;
            _automaticMode = automaticMode;
            _enableWrites  = enableWrites;

            var modes = new List<FanControlMode>
            {
                FanControlMode.ManualDuty,
            };

            if (!string.IsNullOrWhiteSpace(_enablePath))
            {
                modes.Add(FanControlMode.Automatic);
            }

            SupportedModes = enableWrites
                ? modes.ToArray()
                : Array.Empty<FanControlMode>();

            Refresh();
        }

        #endregion

        #region Fields

        /// <summary>
        /// Stores the automatic mode state associated with this instance.
        /// </summary>
        private readonly int                 _automaticMode;
        private readonly bool                _enableWrites;

        /// <summary>
        /// Stores the enable path state associated with this instance.
        /// </summary>
        private readonly string              _enablePath;

        /// <summary>
        /// Stores the maximum state associated with this instance.
        /// </summary>
        private readonly double              _maximum;

        /// <summary>
        /// Stores the minimum state associated with this instance.
        /// </summary>
        private readonly double              _minimum;

        /// <summary>
        /// Stores the name state associated with this instance.
        /// </summary>
        private readonly LocalizedSensorName _name;

        /// <summary>
        /// Stores the PWM path state associated with this instance.
        /// </summary>
        private readonly string              _pwmPath;

        #endregion

        #region Properties

        /// <inheritdoc/>
        public string ID { get; }

        /// <inheritdoc/>
        public string Name => _name.Text;

        /// <inheritdoc/>
        public ControlType ControlType => ControlType.Fan;

        /// <inheritdoc/>
        public bool CanWrite => CanSetManualDuty || CanSetAutomaticMode;

        /// <inheritdoc/>
        public bool IsWriteRestricted => !_enableWrites;

        /// <inheritdoc/>
        public string WriteSafetyNote => HardwareTextTranslation.GetText(HardwareTextKey.Caution);

        /// <inheritdoc/>
        public string SensorID { get; }

        /// <inheritdoc/>
        public double? CurrentDutyPercent { get; private set; }

        /// <inheritdoc/>
        public double? ManualDutyPercent => null;

        /// <inheritdoc/>
        public FanControlMode CurrentMode { get; private set; }

        /// <inheritdoc/>
        public IReadOnlyList<FanControlMode> SupportedModes { get; }

        /// <inheritdoc/>
        public bool CanSetManualDuty => _enableWrites;

        /// <inheritdoc/>
        public bool CanSetAutomaticMode => _enableWrites && !string.IsNullOrWhiteSpace(_enablePath);

        /// <inheritdoc/>
        public bool CanSetCurvePoints => false;

        /// <inheritdoc/>
        public bool CanSetConfiguration => false;

        #endregion

        #region Internal

        /// <summary>
        /// Processes discover for the Linux hwmon fan control component.
        /// </summary>
        /// <param name="hardwareID">The hardware identifier.</param>
        /// <param name="hwmonPath">The hwmon path used by the operation.</param>
        /// <param name="enableWrites">The enable writes used by the operation.</param>
        /// <returns>The discover entries.</returns>
        internal static IReadOnlyList<LinuxHwmonFanControl> Discover(string hardwareID, string hwmonPath, bool enableWrites)
        {
            var files    = LinuxHwmonSensorReader.EnumerateAttributeFiles(hwmonPath);
            var controls = new List<LinuxHwmonFanControl>();

            // A writable pwmN file becomes a control only when its optional enable and range attributes form a usable channel.
            foreach (var item in files
                .Where(item => IsPwmAttribute(item.Key))
                .OrderBy(item => GetPwmIndex(item.Key)))
            {
                int index = GetPwmIndex(item.Key);

                if (index <= 0)
                {
                    continue;
                }

                var enablePath = files.TryGetValue(
                    "pwm" + index.ToString(CultureInfo.InvariantCulture) + "_enable",
                    out var configuredEnablePath)
                        ? configuredEnablePath
                        : string.Empty;

                var minimum = ReadBoundary(files, "pwm" + index.ToString(CultureInfo.InvariantCulture) + "_min", 0D);
                var maximum = ReadBoundary(files, "pwm" + index.ToString(CultureInfo.InvariantCulture) + "_max", 255D);

                if (maximum <= minimum)
                {
                    minimum = 0D;
                    maximum = 255D;
                }

                int automaticMode = 2;

                if (!string.IsNullOrWhiteSpace(enablePath)
                 && FileUtilities.TryReadDouble(enablePath, out var mode)
                 && mode >= 2D
                 && mode <= int.MaxValue)
                {
                    automaticMode = (int)mode;
                }

                var sensorID = HardwareIDUtilities.CombineSegments(
                    hardwareID,
                    HardwareIDSegments.Sensor,
                    files.ContainsKey("fan" + index.ToString(CultureInfo.InvariantCulture) + "_input")
                            ? "fan"
                            : "pwm",
                    index.ToString(CultureInfo.InvariantCulture));

                var controlID = HardwareIDUtilities.CombineSegments(
                    hardwareID,
                    HardwareIDSegments.Control,
                    HardwareIDSegments.Fan,
                    index.ToString(CultureInfo.InvariantCulture));

                controls.Add(
                    new LinuxHwmonFanControl(
                        controlID,
                        new LocalizedSensorName(SensorNameKey.FanControlNumber, index),
                        sensorID,
                        item.Value,
                        enablePath,
                        minimum,
                        maximum,
                        automaticMode,
                        enableWrites));
            }

            return controls;
        }

        /// <summary>
        /// Processes refresh for the Linux hwmon fan control component.
        /// </summary>
        internal void Refresh()
        {
            CurrentDutyPercent = null;
            CurrentMode        = FanControlMode.Unknown;

            // hwmon exposes PWM as a chip-specific raw range, so normalize against the discovered maximum.
            if (FileUtilities.TryReadDouble(_pwmPath, out var rawDuty)
             && rawDuty >= 0D
             && _maximum > 0D)
            {
                CurrentDutyPercent = Math.Max(0D, Math.Min(100D, rawDuty / _maximum * 100D));
            }

            if (string.IsNullOrWhiteSpace(_enablePath)
             || !FileUtilities.TryReadDouble(_enablePath, out var mode))
            {
                return;
            }

            // The standard pwm_enable convention uses 1 for manual and values from 2 upward for automatic modes.
            if (mode == 1D)
            {
                CurrentMode = FanControlMode.ManualDuty;
            }
            else if (mode >= 2D)
            {
                CurrentMode = FanControlMode.Automatic;
            }
        }

        /// <summary>
        /// Attempts to set automatic.
        /// </summary>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        internal bool TrySetAutomatic()
        {
            if (!CanSetAutomaticMode
             || !FileUtilities.TryWriteInteger(_enablePath, _automaticMode))
            {
                return false;
            }

            Refresh();

            return CurrentMode == FanControlMode.Automatic;
        }

        /// <summary>
        /// Attempts to set manual duty percent.
        /// </summary>
        /// <param name="dutyPercent">The duty percent used by the operation.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        internal bool TrySetManualDutyPercent(int dutyPercent)
        {
            if (!CanSetManualDuty)
            {
                return false;
            }

            dutyPercent = Math.Max(0, Math.Min(100, dutyPercent));

            // Save the current pwm-enable mode before switching to manual control so failed writes can roll back cleanly.
            int? previousMode = null;

            if (!string.IsNullOrWhiteSpace(_enablePath))
            {
                if (FileUtilities.TryReadDouble(_enablePath, out var mode)
                 && mode >= 0D
                 && mode <= int.MaxValue)
                {
                    previousMode = (int)mode;
                }

                if (!FileUtilities.TryWriteInteger(_enablePath, 1))
                {
                    return false;
                }
            }

            var rawDuty = (int)Math.Round(_minimum + (_maximum - _minimum) * dutyPercent / 100D, MidpointRounding.AwayFromZero);

            if (!FileUtilities.TryWriteInteger(_pwmPath, rawDuty))
            {
                if (previousMode.HasValue
                 && !string.IsNullOrWhiteSpace(_enablePath))
                {
                    FileUtilities.TryWriteInteger(_enablePath, previousMode.Value);
                }

                return false;
            }

            Refresh();

            return true;
        }

        #endregion

        #region Private

        /// <summary>
        /// Retrieves PWM index.
        /// </summary>
        /// <param name="attributeName">The attribute name used by the operation.</param>
        /// <returns>The requested PWM index.</returns>
        private static int GetPwmIndex(string attributeName)
        {
            if (!IsPwmAttribute(attributeName)
             || !int.TryParse(
                    attributeName.Substring("pwm".Length),
                    NumberStyles.None,
                    CultureInfo.InvariantCulture,
                    out var index))
            {
                return -1;
            }

            return index;
        }

        /// <summary>
        /// Determines whether PWM attribute.
        /// </summary>
        /// <param name="attributeName">The attribute name used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool IsPwmAttribute(string attributeName)
        {
            if (string.IsNullOrWhiteSpace(attributeName)
             || !attributeName.StartsWith("pwm", StringComparison.Ordinal))
            {
                return false;
            }

            for (int i = "pwm".Length; i < attributeName.Length; i++)
            {
                if (!char.IsDigit(attributeName[i]))
                {
                    return false;
                }
            }

            return attributeName.Length > "pwm".Length;
        }

        /// <summary>
        /// Reads boundary from the underlying device or platform.
        /// </summary>
        /// <param name="files">The files used by the operation.</param>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <param name="fallback">The fallback used by the operation.</param>
        /// <returns>The boundary value read from the underlying device or platform.</returns>
        private static double ReadBoundary(IReadOnlyDictionary<string, string> files, string name, double fallback)
        {
            return files.TryGetValue(name, out var path)
                && FileUtilities.TryReadDouble(path, out var value)
                    ? value
                    : fallback;
        }

        #endregion
    }
}
