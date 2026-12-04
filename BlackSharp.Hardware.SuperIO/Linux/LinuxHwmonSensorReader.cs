// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.IO;
using BlackSharp.Hardware.Abstractions;
using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Abstractions.Interfaces;
using BlackSharp.Hardware.Abstractions.Units;
using BlackSharp.Hardware.Localization;
using System.Globalization;
using System.Text.RegularExpressions;

namespace BlackSharp.Hardware.SuperIO.Linux
{
    /// <summary>
    /// Reads Linux hwmon sensor data from the underlying device or platform.
    /// </summary>
    internal static class LinuxHwmonSensorReader
    {
        #region Fields

        /// <summary>
        /// Stores the shared input file name pattern state used across component instances.
        /// </summary>
        private static readonly Regex InputFileNamePattern = new("^(temp|in|fan|curr|energy|freq)([0-9]+)_input$", RegexOptions.Compiled | RegexOptions.CultureInvariant);

        /// <summary>
        /// Stores the shared power file name pattern state used across component instances.
        /// </summary>
        private static readonly Regex PowerFileNamePattern = new("^power([0-9]+)_(input|average)$", RegexOptions.Compiled | RegexOptions.CultureInvariant);

        /// <summary>
        /// Stores the shared PWM file name pattern state used across component instances.
        /// </summary>
        private static readonly Regex PwmFileNamePattern = new("^pwm([0-9]+)$", RegexOptions.Compiled | RegexOptions.CultureInvariant);

        #endregion

        #region Public

        /// <summary>
        /// Reads sensors from the underlying device or platform.
        /// </summary>
        /// <param name="hardwareID">The hardware identifier.</param>
        /// <param name="hwmonPath">The hwmon path used by the operation.</param>
        /// <returns>The sensors entries read from the underlying device or platform.</returns>
        public static IReadOnlyList<ISensor> ReadSensors(string hardwareID, string hwmonPath)
        {
            var files       = EnumerateAttributeFiles(hwmonPath);
            var definitions = CreateDefinitions(files);
            var sensors     = new List<ISensor>(definitions.Count);

            foreach (var definition in definitions)
            {
                sensors.Add(CreateSensor(hardwareID, definition, files));
            }

            return sensors;
        }

        /// <summary>
        /// Reads device label from the underlying device or platform.
        /// </summary>
        /// <param name="hwmonPath">The hwmon path used by the operation.</param>
        /// <returns>The device label value read from the underlying device or platform.</returns>
        public static string ReadDeviceLabel(string hwmonPath)
        {
            return ReadAttributeText(hwmonPath, "label");
        }

        /// <summary>
        /// Reads device name from the underlying device or platform.
        /// </summary>
        /// <param name="hwmonPath">The hwmon path used by the operation.</param>
        /// <returns>The device name value read from the underlying device or platform.</returns>
        public static string ReadDeviceName(string hwmonPath)
        {
            return ReadAttributeText(hwmonPath, "name");
        }

        #endregion

        #region Internal

        /// <summary>
        /// Enumerates attribute files.
        /// </summary>
        /// <param name="hwmonPath">The hwmon path used by the operation.</param>
        /// <returns>The value produced by enumerate attribute files.</returns>
        internal static Dictionary<string, string> EnumerateAttributeFiles(string hwmonPath)
        {
            var files = new Dictionary<string, string>(StringComparer.Ordinal);

            AddAttributeFiles(files, hwmonPath);
            AddAttributeFiles(files, Path.Combine(hwmonPath, "device"));

            return files;
        }

        #endregion

        #region Private

        /// <summary>
        /// Creates definition.
        /// </summary>
        /// <param name="kind">The kind used by the operation.</param>
        /// <param name="index">The zero-based index of the target entry.</param>
        /// <param name="inputPath">The input path used by the operation.</param>
        /// <returns>A new definition instance.</returns>
        /// <exception cref="ArgumentOutOfRangeException">
        /// Thrown when <paramref name="kind"/> is outside the supported range.
        /// </exception>
        private static LinuxHwmonSensorDefinition CreateDefinition(string kind, int index, string inputPath)
        {
            // Map kernel hwmon prefixes to public sensor types, units, and ABI scaling factors.
            switch (kind)
            {
                case "temp":
                    return new LinuxHwmonSensorDefinition(kind, index, inputPath, SensorType.Temperature, HardwareUnits.Celsius             , 0.001D     , SensorNameKey.Temperature);
                case "in":
                    return new LinuxHwmonSensorDefinition(kind, index, inputPath, SensorType.Voltage    , HardwareUnits.Volts               , 0.001D     , SensorNameKey.Voltage    );
                case "fan":
                    return new LinuxHwmonSensorDefinition(kind, index, inputPath, SensorType.Fan        , HardwareUnits.RevolutionsPerMinute, 1D         , SensorNameKey.Fan        );
                case "curr":
                    return new LinuxHwmonSensorDefinition(kind, index, inputPath, SensorType.Current    , HardwareUnits.Amperes             , 0.001D     , SensorNameKey.Current    );
                case "power":
                    return new LinuxHwmonSensorDefinition(kind, index, inputPath, SensorType.Power      , HardwareUnits.Watts               , 0.000001D  , SensorNameKey.Power      );
                case "energy":
                    return new LinuxHwmonSensorDefinition(kind, index, inputPath, SensorType.Energy     , HardwareUnits.Joules              , 0.000001D  , SensorNameKey.Energy     );
                case "freq":
                    return new LinuxHwmonSensorDefinition(kind, index, inputPath, SensorType.Clock      , HardwareUnits.Hertz               , 1D         , SensorNameKey.Clock      );
                case "pwm":
                    return new LinuxHwmonSensorDefinition(kind, index, inputPath, SensorType.Level      , HardwareUnits.Percent             , 100D / 255D, SensorNameKey.FanDuty    );
                default:
                    throw new ArgumentOutOfRangeException(nameof(kind));
            }
        }

        /// <summary>
        /// Creates definitions.
        /// </summary>
        /// <param name="files">The files used by the operation.</param>
        /// <returns>The newly created definitions entries.</returns>
        private static IReadOnlyList<LinuxHwmonSensorDefinition> CreateDefinitions(IReadOnlyDictionary<string, string> files)
        {
            var definitions = new Dictionary<string, LinuxHwmonSensorDefinition>(StringComparer.Ordinal);

            // Group related hwmon files by their textual prefix and numeric channel index. Input
            // files establish sensors; label, min, max, and alarm files enrich those definitions.
            foreach (var item in files.OrderBy(item => item.Key, StringComparer.Ordinal))
            {
                var match = InputFileNamePattern.Match(item.Key);

                if (match.Success
                 && TryParseIndex(match.Groups[2].Value, out var inputIndex))
                {
                    AddDefinition(definitions, CreateDefinition(match.Groups[1].Value, inputIndex, item.Value));
                    continue;
                }

                match = PowerFileNamePattern.Match(item.Key);

                if (match.Success
                 && TryParseIndex(match.Groups[1].Value, out var powerIndex))
                {
                    var definition = CreateDefinition("power", powerIndex, item.Value);
                    var key        = definition.Key;

                    if (!definitions.ContainsKey(key)
                     || StringComparer.Ordinal.Equals(match.Groups[2].Value, "input"))
                    {
                        definitions[key] = definition;
                    }

                    continue;
                }

                match = PwmFileNamePattern.Match(item.Key);

                if (match.Success
                 && TryParseIndex(match.Groups[1].Value, out var pwmIndex))
                {
                    AddDefinition(definitions, CreateDefinition("pwm", pwmIndex, item.Value));
                }
            }

            return definitions.Values
                .OrderBy(definition => definition.SortOrder)
                .ThenBy(definition => definition.Index)
                .ToArray();
        }

        /// <summary>
        /// Creates sensor.
        /// </summary>
        /// <param name="hardwareID">The hardware identifier.</param>
        /// <param name="definition">The definition used by the operation.</param>
        /// <param name="files">The files used by the operation.</param>
        /// <returns>A new sensor instance.</returns>
        private static ISensor CreateSensor(
            string hardwareID,
            LinuxHwmonSensorDefinition definition,
            IReadOnlyDictionary<string, string> files)
        {
            var id = HardwareIDUtilities.CombineSegments(
                hardwareID,
                HardwareIDSegments.Sensor,
                definition.Kind,
                definition.Index.ToString(CultureInfo.InvariantCulture));
            var channelLabel = ReadChannelLabel(definition, files);
            LocalizedSensorName name;

            if (string.IsNullOrWhiteSpace(channelLabel))
            {
                name = new LocalizedSensorName(SensorNameKey.CombinedName, definition.DefaultName, definition.Index);
            }
            else
            {
                name = LocalizedSensorName.FromDefaultText(channelLabel);
            }

            var value = TryReadValue(definition, files, out var reading)
                ? reading
                : (double?)null;

            return new LinuxHwmonSensor(id, name, definition.SensorType, definition.Unit, value);
        }

        /// <summary>
        /// Adds definition.
        /// </summary>
        /// <param name="definitions">The definitions used by the operation.</param>
        /// <param name="definition">The definition used by the operation.</param>
        private static void AddDefinition(
            IDictionary<string, LinuxHwmonSensorDefinition> definitions,
            LinuxHwmonSensorDefinition definition)
        {
            if (!definitions.ContainsKey(definition.Key))
            {
                definitions.Add(definition.Key, definition);
            }
        }

        /// <summary>
        /// Adds attribute files.
        /// </summary>
        /// <param name="files">The files used by the operation.</param>
        /// <param name="directoryPath">The directory path used by the operation.</param>
        private static void AddAttributeFiles(IDictionary<string, string> files, string directoryPath)
        {
            var paths = FileUtilities.GetFilesOrEmpty(directoryPath);

            foreach (var path in paths)
            {
                var name = Path.GetFileName(path);

                if (!files.ContainsKey(name))
                {
                    files.Add(name, path);
                }
            }
        }

        /// <summary>
        /// Reads attribute text from the underlying device or platform.
        /// </summary>
        /// <param name="hwmonPath">The hwmon path used by the operation.</param>
        /// <param name="attributeName">The attribute name used by the operation.</param>
        /// <returns>The attribute text value read from the underlying device or platform.</returns>
        private static string ReadAttributeText(string hwmonPath, string attributeName)
        {
            var value = FileUtilities.ReadAllTextOrEmpty(Path.Combine(hwmonPath, attributeName));

            if (!string.IsNullOrWhiteSpace(value))
            {
                return value;
            }

            return FileUtilities.ReadAllTextOrEmpty(Path.Combine(hwmonPath, "device", attributeName));
        }

        /// <summary>
        /// Reads channel label from the underlying device or platform.
        /// </summary>
        /// <param name="definition">The definition used by the operation.</param>
        /// <param name="files">The files used by the operation.</param>
        /// <returns>The channel label value read from the underlying device or platform.</returns>
        private static string ReadChannelLabel(LinuxHwmonSensorDefinition definition, IReadOnlyDictionary<string, string> files)
        {
            if (files.TryGetValue(definition.Kind + definition.Index + "_label", out var labelPath))
            {
                var label = FileUtilities.ReadAllTextOrEmpty(labelPath);

                if (!string.IsNullOrWhiteSpace(label))
                {
                    return label;
                }
            }

            if (StringComparer.Ordinal.Equals(definition.Kind, "pwm")
             && files.TryGetValue("fan" + definition.Index + "_label", out var fanLabelPath))
            {
                var fanLabel = FileUtilities.ReadAllTextOrEmpty(fanLabelPath);

                if (!string.IsNullOrWhiteSpace(fanLabel))
                {
                    return fanLabel;
                }
            }

            return string.Empty;
        }

        /// <summary>
        /// Attempts to parse index.
        /// </summary>
        /// <param name="value">The value to use for try parse index.</param>
        /// <param name="index">When this method returns, contains the index result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryParseIndex(string value, out int index)
        {
            return int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out index);
        }

        /// <summary>
        /// Attempts to read value.
        /// </summary>
        /// <param name="definition">The definition used by the operation.</param>
        /// <param name="files">The files used by the operation.</param>
        /// <param name="value">When this method returns, contains the value result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryReadValue(
            LinuxHwmonSensorDefinition definition,
            IReadOnlyDictionary<string, string> files,
            out double value)
        {
            value = 0D;

            // Kernel fault and enable companions take precedence over an otherwise readable input;
            // disabled or faulted channels must not publish stale numeric values.
            if (files.TryGetValue(definition.Kind + definition.Index + "_fault", out var faultPath)
             && FileUtilities.TryReadDouble(faultPath, out var fault)
             && fault != 0D)
            {
                return false;
            }

            if (!StringComparer.Ordinal.Equals(definition.Kind, "pwm")
             && files.TryGetValue(definition.Kind + definition.Index + "_enable", out var enablePath)
             && FileUtilities.TryReadDouble(enablePath, out var enabled)
             && enabled == 0D)
            {
                return false;
            }

            if (!FileUtilities.TryReadDouble(definition.InputPath, out var rawValue))
            {
                return false;
            }

            if (StringComparer.Ordinal.Equals(definition.Kind, "pwm")
             && (rawValue < 0D || rawValue > 255D))
            {
                return false;
            }

            value = rawValue * definition.Scale;

            return !double.IsNaN(value) && !double.IsInfinity(value);
        }

        #endregion

        #region Nested Types

        /// <summary>
        /// Provides the Linux hwmon sensor implementation used by the hardware monitoring system.
        /// </summary>
        sealed class LinuxHwmonSensor : ISensor
        {
            #region Constructor

            /// <summary>
            /// Initializes a new instance of the <see cref="LinuxHwmonSensor"/> class.
            /// </summary>
            /// <param name="id">The stable identifier associated with the target object.</param>
            /// <param name="name">The human-readable name associated with the target object.</param>
            /// <param name="sensorType">The sensor type used by the operation.</param>
            /// <param name="unit">The unit used by the operation.</param>
            /// <param name="value">The value to use for Linux hwmon sensor.</param>
            public LinuxHwmonSensor(string id, LocalizedSensorName name, SensorType sensorType, string unit, double? value)
            {
                ID         = id;
                _name      = name;
                SensorType = sensorType;
                Unit       = unit;
                Value      = value;
            }

            #endregion

            #region Fields

            /// <summary>
            /// Stores the name state associated with this instance.
            /// </summary>
            private readonly LocalizedSensorName _name;

            #endregion

            #region Properties

            /// <inheritdoc/>
            public string ID { get; }

            /// <inheritdoc/>
            public string Name => _name.Text;

            /// <inheritdoc/>
            public SensorType SensorType { get; }

            /// <inheritdoc/>
            public string Unit { get; }

            /// <inheritdoc/>
            public double? Value { get; }

            #endregion
        }

        /// <summary>
        /// Provides the Linux hwmon sensor definition implementation used by the hardware monitoring system.
        /// </summary>
        sealed class LinuxHwmonSensorDefinition
        {
            #region Constructor

            /// <summary>
            /// Initializes a new instance of the <see cref="LinuxHwmonSensorDefinition"/> class.
            /// </summary>
            /// <param name="kind">The kind used by the operation.</param>
            /// <param name="index">The zero-based index of the target entry.</param>
            /// <param name="inputPath">The input path used by the operation.</param>
            /// <param name="sensorType">The sensor type used by the operation.</param>
            /// <param name="unit">The unit used by the operation.</param>
            /// <param name="scale">The scale used by the operation.</param>
            /// <param name="defaultName">The default name used by the operation.</param>
            public LinuxHwmonSensorDefinition(
                string kind,
                int index,
                string inputPath,
                SensorType sensorType,
                string unit,
                double scale,
                SensorNameKey defaultName)
            {
                Kind        = kind;
                Index       = index;
                InputPath   = inputPath;
                SensorType  = sensorType;
                Unit        = unit;
                Scale       = scale;
                DefaultName = defaultName;
            }

            #endregion

            #region Properties

            /// <summary>
            /// Gets the default name.
            /// </summary>
            public SensorNameKey DefaultName { get; }

            /// <summary>
            /// Gets the index.
            /// </summary>
            public int Index { get; }

            /// <summary>
            /// Gets the input path.
            /// </summary>
            public string InputPath { get; }

            /// <summary>
            /// Gets the key.
            /// </summary>
            public string Key => Kind + Index.ToString(CultureInfo.InvariantCulture);

            /// <summary>
            /// Gets the kind.
            /// </summary>
            public string Kind { get; }

            /// <summary>
            /// Gets the scale.
            /// </summary>
            public double Scale { get; }

            /// <summary>
            /// Gets the sensor type.
            /// </summary>
            public SensorType SensorType { get; }

            /// <summary>
            /// Gets the sort order.
            /// </summary>
            public int SortOrder => GetSortOrder(Kind);

            /// <summary>
            /// Gets the unit.
            /// </summary>
            public string Unit { get; }

            #endregion

            #region Private

            /// <summary>
            /// Retrieves sort order.
            /// </summary>
            /// <param name="kind">The kind used by the operation.</param>
            /// <returns>The requested sort order.</returns>
            private static int GetSortOrder(string kind)
            {
                switch (kind)
                {
                    // Keep the report/UI order stable regardless of filesystem enumeration order.
                    case "temp":
                        return 0;
                    case "in":
                        return 1;
                    case "fan":
                        return 2;
                    case "pwm":
                        return 3;
                    case "curr":
                        return 4;
                    case "power":
                        return 5;
                    case "energy":
                        return 6;
                    case "freq":
                        return 7;
                    default:
                        return int.MaxValue;
                }
            }

            #endregion
        }

        #endregion
    }
}
