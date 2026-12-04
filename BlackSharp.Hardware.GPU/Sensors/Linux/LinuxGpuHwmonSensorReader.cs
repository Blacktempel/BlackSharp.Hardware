// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.IO;
using BlackSharp.Hardware.Abstractions;
using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.GPU.FanControl;
using BlackSharp.Hardware.GPU.Models;
using BlackSharp.Hardware.Localization;
using System.Globalization;
using System.Text;

namespace BlackSharp.Hardware.GPU.Sensors.Linux
{
    /// <summary>
    /// Reads Linux GPU hwmon sensor data from the underlying device or platform.
    /// </summary>
    public sealed class LinuxGpuHwmonSensorReader :
        IGPUSensorReader,
        IGPUFanControlSource
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="LinuxGpuHwmonSensorReader"/> class.
        /// </summary>
        /// <param name="identity">The identity used by the operation.</param>
        public LinuxGpuHwmonSensorReader(GPUDeviceIdentity identity)
            : this(GetDevicePath(identity))
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="LinuxGpuHwmonSensorReader"/> class.
        /// </summary>
        /// <param name="devicePath">The platform-specific path identifying the device.</param>
        internal LinuxGpuHwmonSensorReader(string devicePath)
        {
            _devicePath = devicePath ?? string.Empty;
        }

        #endregion

        #region Fields

        /// <summary>
        /// Stores the device path state associated with this instance.
        /// </summary>
        private readonly string _devicePath;

        /// <summary>
        /// Stores the known fan control bindings entries used by this component.
        /// </summary>
        private readonly Dictionary<string, LinuxGpuFanControlBinding> _fanControlBindings = new(StringComparer.Ordinal);

        #endregion

        #region Public

        /// <inheritdoc/>
        public GPULiveSensorSnapshot Read(int physicalAdapterIndex)
        {
            var snapshot = new GPULiveSensorSnapshot();

            // Merge telemetry from every hwmon directory associated with the target GPU.
            foreach (var hwmonPath in EnumerateHwmonPaths())
            {
                var current = new GPULiveSensorSnapshot();

                ReadTemperatures(hwmonPath, current);
                ReadFans(hwmonPath, current);
                ReadVoltages(hwmonPath, current);
                ReadPower(hwmonPath, current);

                snapshot.FillMissingFrom(current);
            }

            return snapshot;
        }

        /// <inheritdoc/>
        public IReadOnlyList<GPUFanControlChannel> GetFanControls(
            string hardwareID,
            Func<int, string> getFanSensorID,
            bool enableWrites)
        {
            _fanControlBindings.Clear();

            var controls        = new List<GPUFanControlChannel>();
            var channelBindings = new Dictionary<int, LinuxGpuFanControlBinding>();

            // Bind pwmN files to their enable controls and remember the paths required for later writes.
            foreach (var hwmonPath in EnumerateHwmonPaths())
            {
                // Inspect every PWM node in this hwmon directory and retain one binding per fan channel.
                foreach (var pwmPath in FileUtilities.GetFilesOrEmpty(hwmonPath, "pwm*"))
                {
                    if (!TryGetChannelIndex(pwmPath, "pwm", string.Empty, out var channelIndex)
                     || channelBindings.ContainsKey(channelIndex))
                    {
                        continue;
                    }

                    var binding = LinuxGpuFanControlBinding.Create(pwmPath, channelIndex);

                    if (binding != null)
                    {
                        channelBindings.Add(channelIndex, binding);
                    }
                }
            }

            // Convert the ordered PWM bindings into public fan-control channels with their live state.
            foreach (var item in channelBindings.OrderBy(item => item.Key))
            {
                var binding   = item.Value;
                var sourceKey = "LinuxHwmon:" + binding.PwmPath;
                var control   = new GPUFanControlChannel(
                    sourceKey,
                    binding.ChannelIndex,
                    0,
                    HardwareIDUtilities.CombineSegments(
                        hardwareID,
                        HardwareIDSegments.Control,
                        HardwareIDSegments.Fan,
                        binding.ChannelIndex.ToString(CultureInfo.InvariantCulture)),
                    new LocalizedSensorName(SensorNameKey.GpuFanNumber, binding.ChannelIndex + 1),
                    getFanSensorID(binding.ChannelIndex),
                    true,
                    !string.IsNullOrWhiteSpace(binding.EnablePath),
                    !enableWrites,
                    HardwareTextTranslation.GetText(HardwareTextKey.Caution))
                {
                    CurrentDutyPercent = binding.ReadDutyPercent(),
                    CurrentMode        = binding.ReadMode(),
                };

                controls.Add(control);
                _fanControlBindings[sourceKey] = binding;
            }

            return controls;
        }

        /// <inheritdoc/>
        public bool TrySetAutomaticFanControl(GPUFanControlChannel control)
        {
            return control != null
                && control.CanSetAutomaticMode
                && _fanControlBindings.TryGetValue(control.SourceKey, out var binding)
                && binding.TrySetAutomatic();
        }

        /// <inheritdoc/>
        public bool TrySetManualFanDutyPercent(GPUFanControlChannel control, int dutyPercent)
        {
            return control != null
                && control.CanSetManualDuty
                && _fanControlBindings.TryGetValue(control.SourceKey, out var binding)
                && binding.TrySetManualDutyPercent(dutyPercent);
        }

        #endregion

        #region Private

        /// <summary>
        /// Enumerates hwmon paths.
        /// </summary>
        /// <returns>The enumerate hwmon paths entries.</returns>
        private IEnumerable<string> EnumerateHwmonPaths()
        {
            if (string.IsNullOrWhiteSpace(_devicePath))
            {
                return Array.Empty<string>();
            }

            var hwmonRoot = Path.Combine(_devicePath, "hwmon");

            return FileUtilities.GetDirectoriesOrEmpty(hwmonRoot, "hwmon*");
        }

        /// <summary>
        /// Retrieves device path.
        /// </summary>
        /// <param name="identity">The identity used by the operation.</param>
        /// <returns>The requested device path.</returns>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="identity"/> is <see langword="null"/>.
        /// </exception>
        private static string GetDevicePath(GPUDeviceIdentity identity)
        {
            if (identity == null)
            {
                throw new ArgumentNullException(nameof(identity));
            }

            if (!string.IsNullOrWhiteSpace(identity.PhysicalDeviceObjectName))
            {
                // Linux discovery stores the canonical sysfs device directory in the physical-device field.
                return identity.PhysicalDeviceObjectName;
            }

            // Keep LocationPath as a fallback for identities assembled by an alternate enumerator.
            return identity.LocationPath;
        }

        /// <summary>
        /// Normalizes label.
        /// </summary>
        /// <param name="label">The label used by the operation.</param>
        /// <returns>The normalized label value.</returns>
        private static string NormalizeLabel(string label)
        {
            if (string.IsNullOrWhiteSpace(label))
            {
                return string.Empty;
            }

            var builder = new StringBuilder(label.Length);

            foreach (char character in label)
            {
                if (char.IsLetterOrDigit(character))
                {
                    builder.Append(char.ToLowerInvariant(character));
                }
            }

            return builder.ToString();
        }

        /// <summary>
        /// Reads fans from the underlying device or platform.
        /// </summary>
        /// <param name="hwmonPath">The hwmon path used by the operation.</param>
        /// <param name="snapshot">The snapshot used by the operation.</param>
        private static void ReadFans(string hwmonPath, GPULiveSensorSnapshot snapshot)
        {
            // Kernel hwmon channel names are one-based, while the public sensor model uses zero-based indices.
            foreach (var inputPath in FileUtilities.GetFilesOrEmpty(hwmonPath, "fan*_input"))
            {
                if (!TryGetChannelIndex(inputPath, "fan", "_input", out var channelIndex)
                 || !TryReadDouble(inputPath, out var rpm)
                 || rpm < 0
                 || double.IsNaN(rpm)
                 || double.IsInfinity(rpm))
                {
                    continue;
                }

                snapshot.SetFan(channelIndex, rpm, null);
            }

            // Decode PWM duty and enable mode for every writable or readable fan-control node.
            foreach (var pwmPath in FileUtilities.GetFilesOrEmpty(hwmonPath, "pwm*"))
            {
                if (!TryGetChannelIndex(pwmPath, "pwm", string.Empty, out var channelIndex)
                 || !TryReadDouble(pwmPath, out var rawDuty))
                {
                    continue;
                }

                double maximum = 255.0;

                if (TryReadDouble(pwmPath + "_max", out var configuredMaximum)
                 && configuredMaximum > 0)
                {
                    maximum = configuredMaximum;
                }

                if (rawDuty < 0
                 || maximum <= 0
                 || double.IsNaN(rawDuty)
                 || double.IsInfinity(rawDuty))
                {
                    continue;
                }

                snapshot.SetFan(channelIndex, null, Math.Min(100.0, rawDuty / maximum * 100.0));
            }
        }

        /// <summary>
        /// Reads power from the underlying device or platform.
        /// </summary>
        /// <param name="hwmonPath">The hwmon path used by the operation.</param>
        /// <param name="snapshot">The snapshot used by the operation.</param>
        private static void ReadPower(string hwmonPath, GPULiveSensorSnapshot snapshot)
        {
            // Prefer averaged power channels and normalize hwmon microwatts into watts.
            foreach (var inputPath in EnumeratePowerInputs(hwmonPath))
            {
                if (!TryGetChannelIndex(inputPath, "power", "_average", out var channelIndex)
                 && !TryGetChannelIndex(inputPath, "power", "_input", out channelIndex))
                {
                    continue;
                }

                if (!TryReadDouble(inputPath, out var microwatts))
                {
                    continue;
                }

                double watts = microwatts / 1000000.0;

                if (!GPUValueDecoder.IsPowerValid(watts))
                {
                    continue;
                }

                var labelPath = Path.Combine(hwmonPath, "power" + (channelIndex + 1).ToString(CultureInfo.InvariantCulture) + "_label");
                var label = NormalizeLabel(FileUtilities.ReadAllTextOrEmpty(labelPath));

                if (label.Contains("board"))
                {
                    snapshot.BoardPower ??= watts;
                }
                else if (label.Contains("core"))
                {
                    snapshot.CorePower ??= watts;
                }
                else if (label.Contains("soc"))
                {
                    snapshot.SocPower ??= watts;
                }
                else
                {
                    snapshot.PackagePower ??= watts;
                }
            }
        }

        /// <summary>
        /// Enumerates power inputs.
        /// </summary>
        /// <param name="hwmonPath">The hwmon path used by the operation.</param>
        /// <returns>The enumerate power inputs entries.</returns>
        private static IEnumerable<string> EnumeratePowerInputs(string hwmonPath)
        {
            var result = new List<string>();
            var channelsWithAverage = new HashSet<int>();

            // Prefer averaged power for each channel because it is more stable than the instantaneous input.
            foreach (var averagePath in FileUtilities.GetFilesOrEmpty(hwmonPath, "power*_average"))
            {
                if (TryGetChannelIndex(averagePath, "power", "_average", out var channelIndex))
                {
                    channelsWithAverage.Add(channelIndex);
                    result.Add(averagePath);
                }
            }

            foreach (var inputPath in FileUtilities.GetFilesOrEmpty(hwmonPath, "power*_input"))
            {
                // Use instantaneous input only when no averaged file exists for the same numbered channel.
                if (TryGetChannelIndex(inputPath, "power", "_input", out var channelIndex)
                 && !channelsWithAverage.Contains(channelIndex))
                {
                    result.Add(inputPath);
                }
            }

            return result;
        }

        /// <summary>
        /// Reads temperatures from the underlying device or platform.
        /// </summary>
        /// <param name="hwmonPath">The hwmon path used by the operation.</param>
        /// <param name="snapshot">The snapshot used by the operation.</param>
        private static void ReadTemperatures(string hwmonPath, GPULiveSensorSnapshot snapshot)
        {
            // Decode every valid hwmon temperature channel and map its label to the GPU sensor model.
            foreach (var inputPath in FileUtilities.GetFilesOrEmpty(hwmonPath, "temp*_input"))
            {
                if (!TryGetChannelIndex(inputPath, "temp", "_input", out var channelIndex)
                 || !TryReadDouble(inputPath, out var millidegrees))
                {
                    continue;
                }

                double temperature = millidegrees / 1000.0;

                if (!GPUValueDecoder.IsTemperatureValid(temperature))
                {
                    continue;
                }

                var labelPath = Path.Combine(hwmonPath, "temp" + (channelIndex + 1).ToString(CultureInfo.InvariantCulture) + "_label");
                var label = NormalizeLabel(FileUtilities.ReadAllTextOrEmpty(labelPath));

                if (label.Contains("junction")
                 || label.Contains("hotspot"))
                {
                    snapshot.HotSpotTemperature ??= temperature;
                }
                else if (label.Contains("memory")
                      || label.Contains("mem"))
                {
                    snapshot.MemoryTemperature ??= temperature;
                }
                else if (label.Contains("edge")
                      || label.Contains("core")
                      || label.Contains("gpu"))
                {
                    snapshot.CoreTemperature ??= temperature;
                }
                else
                {
                    // The AMD GPU hwmon driver has a stable conventional order even when it omits optional labels.
                    ApplyUnlabeledTemperature(snapshot, channelIndex, temperature);
                }
            }
        }

        /// <summary>
        /// Applies unlabeled temperature.
        /// </summary>
        /// <param name="snapshot">The snapshot used by the operation.</param>
        /// <param name="channelIndex">The channel index used by the operation.</param>
        /// <param name="temperature">The temperature used by the operation.</param>
        private static void ApplyUnlabeledTemperature(GPULiveSensorSnapshot snapshot, int channelIndex, double temperature)
        {
            switch (channelIndex)
            {
                case 0:
                {
                    snapshot.CoreTemperature ??= temperature;
                } break;
                case 1:
                {
                    snapshot.HotSpotTemperature ??= temperature;
                } break;
                case 2:
                {
                    snapshot.MemoryTemperature ??= temperature;
                } break;
                default:
                {
                    snapshot.CoreTemperature ??= temperature;
                } break;
            }
        }

        /// <summary>
        /// Reads voltages from the underlying device or platform.
        /// </summary>
        /// <param name="hwmonPath">The hwmon path used by the operation.</param>
        /// <param name="snapshot">The snapshot used by the operation.</param>
        private static void ReadVoltages(string hwmonPath, GPULiveSensorSnapshot snapshot)
        {
            // hwmon voltage inputs are millivolts; the cross-platform snapshot consistently stores volts.
            foreach (var inputPath in FileUtilities.GetFilesOrEmpty(hwmonPath, "in*_input"))
            {
                if (!TryGetZeroBasedChannelIndex(inputPath, "in", "_input", out var channelIndex)
                 || !TryReadDouble(inputPath, out var millivolts))
                {
                    continue;
                }

                double volts = millivolts / 1000.0;

                if (!GPUValueDecoder.IsVoltageValid(volts))
                {
                    continue;
                }

                var label = NormalizeLabel(FileUtilities.ReadAllTextOrEmpty(
                    Path.Combine(hwmonPath, "in" + channelIndex.ToString(CultureInfo.InvariantCulture) + "_label")));

                if (label.Contains("mem"))
                {
                    snapshot.MemoryVoltage ??= volts;
                }
                else if (label.Contains("soc"))
                {
                    snapshot.SocVoltage ??= volts;
                }
                else
                {
                    snapshot.CoreVoltage ??= volts;
                }
            }
        }

        /// <summary>
        /// Attempts to get channel index.
        /// </summary>
        /// <param name="path">The platform path identifying the target resource.</param>
        /// <param name="prefix">The prefix used by the operation.</param>
        /// <param name="suffix">The suffix used by the operation.</param>
        /// <param name="channelIndex">When this method returns, contains the channel index result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryGetChannelIndex(string path, string prefix, string suffix, out int channelIndex)
        {
            channelIndex = -1;

            var fileName = Path.GetFileName(path);

            if (!fileName.StartsWith(prefix, StringComparison.Ordinal)
             || !fileName.EndsWith(suffix, StringComparison.Ordinal))
            {
                return false;
            }

            int length = fileName.Length - prefix.Length - suffix.Length;

            if (length <= 0
             || !int.TryParse(
                    fileName.Substring(prefix.Length, length),
                    NumberStyles.Integer,
                    CultureInfo.InvariantCulture,
                    out var oneBasedChannel)
             || oneBasedChannel <= 0)
            {
                return false;
            }

            channelIndex = oneBasedChannel - 1;

            return true;
        }

        /// <summary>
        /// Attempts to get zero based channel index.
        /// </summary>
        /// <param name="path">The platform path identifying the target resource.</param>
        /// <param name="prefix">The prefix used by the operation.</param>
        /// <param name="suffix">The suffix used by the operation.</param>
        /// <param name="channelIndex">When this method returns, contains the channel index result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryGetZeroBasedChannelIndex(string path, string prefix, string suffix, out int channelIndex)
        {
            channelIndex = -1;

            var fileName = Path.GetFileName(path);

            if (!fileName.StartsWith(prefix, StringComparison.Ordinal)
             || !fileName.EndsWith(suffix, StringComparison.Ordinal))
            {
                return false;
            }

            int length = fileName.Length - prefix.Length - suffix.Length;

            return length > 0
                && int.TryParse(
                    fileName.Substring(prefix.Length, length),
                    NumberStyles.Integer,
                    CultureInfo.InvariantCulture,
                    out channelIndex)
                && channelIndex >= 0;
        }

        /// <summary>
        /// Attempts to read double.
        /// </summary>
        /// <param name="path">The platform path identifying the target resource.</param>
        /// <param name="value">When this method returns, contains the value result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryReadDouble(string path, out double value)
        {
            return FileUtilities.TryReadDouble(path, out value);
        }

        #endregion

        #region Nested Types

        /// <summary>
        /// Provides the Linux GPU fan control binding implementation used by the hardware monitoring system.
        /// </summary>
        sealed class LinuxGpuFanControlBinding
        {
            #region Constructor

            /// <summary>
            /// Initializes a new instance of the <see cref="LinuxGpuFanControlBinding"/> class.
            /// </summary>
            /// <param name="pwmPath">The PWM path used by the operation.</param>
            /// <param name="enablePath">The enable path used by the operation.</param>
            /// <param name="channelIndex">The channel index used by the operation.</param>
            /// <param name="minimum">The minimum used by the operation.</param>
            /// <param name="maximum">The maximum used by the operation.</param>
            /// <param name="automaticMode">The automatic mode used by the operation.</param>
            LinuxGpuFanControlBinding(
                string pwmPath,
                string enablePath,
                int channelIndex,
                double minimum,
                double maximum,
                int automaticMode)
            {
                PwmPath       = pwmPath;
                EnablePath    = enablePath;
                ChannelIndex  = channelIndex;
                Minimum       = minimum;
                Maximum       = maximum;
                AutomaticMode = automaticMode;
            }

            #endregion

            #region Properties

            /// <summary>
            /// Gets the automatic mode.
            /// </summary>
            public int AutomaticMode { get; }

            /// <summary>
            /// Gets the channel index.
            /// </summary>
            public int ChannelIndex { get; }

            /// <summary>
            /// Gets the enable path.
            /// </summary>
            public string EnablePath { get; }

            /// <summary>
            /// Gets the maximum.
            /// </summary>
            public double Maximum { get; }

            /// <summary>
            /// Gets the minimum.
            /// </summary>
            public double Minimum { get; }

            /// <summary>
            /// Gets the PWM path.
            /// </summary>
            public string PwmPath { get; }

            #endregion

            #region Public

            /// <summary>
            /// Processes create for the Linux GPU fan control binding component.
            /// </summary>
            /// <param name="pwmPath">The PWM path used by the operation.</param>
            /// <param name="channelIndex">The channel index used by the operation.</param>
            /// <returns>The value produced by create.</returns>
            public static LinuxGpuFanControlBinding Create(string pwmPath, int channelIndex)
            {
                if (string.IsNullOrWhiteSpace(pwmPath)
                 || !File.Exists(pwmPath))
                {
                    return null;
                }

                // The enable file is optional on read-only drivers. Its presence determines whether the channel can
                // switch between firmware-controlled and manual PWM modes.
                var enablePath = pwmPath + "_enable";

                if (!File.Exists(enablePath))
                {
                    enablePath = string.Empty;
                }

                double minimum = TryReadDouble(pwmPath + "_min", out var configuredMinimum) ? configuredMinimum : 0D;
                double maximum = TryReadDouble(pwmPath + "_max", out var configuredMaximum) ? configuredMaximum : 255D;

                if (maximum <= minimum)
                {
                    // A few drivers publish zeroed or inverted limits before initialization; use the standard byte range.
                    minimum = 0D;
                    maximum = 255D;
                }

                int automaticMode = 2;

                if (!string.IsNullOrWhiteSpace(enablePath)
                 && TryReadDouble(enablePath, out var mode)
                 && mode >= 2D
                 && mode <= int.MaxValue)
                {
                    // Preserve driver-specific automatic modes (for example curve control) instead of assuming mode 2.
                    automaticMode = (int)mode;
                }

                return new LinuxGpuFanControlBinding(pwmPath, enablePath, channelIndex, minimum, maximum, automaticMode);
            }

            /// <summary>
            /// Reads duty percent from the underlying device or platform.
            /// </summary>
            /// <returns>The duty percent value read from the underlying device or platform.</returns>
            public double? ReadDutyPercent()
            {
                return TryReadDouble(PwmPath, out var rawDuty)
                    && rawDuty >= 0D
                    && Maximum > 0D
                        ? Math.Max(0D, Math.Min(100D, rawDuty / Maximum * 100D))
                        : null;
            }

            /// <summary>
            /// Reads mode from the underlying device or platform.
            /// </summary>
            /// <returns>The mode value read from the underlying device or platform.</returns>
            public FanControlMode ReadMode()
            {
                if (string.IsNullOrWhiteSpace(EnablePath)
                 || !TryReadDouble(EnablePath, out var mode))
                {
                    return FanControlMode.Unknown;
                }

                if (mode == 1D)
                {
                    return FanControlMode.ManualDuty;
                }

                return mode >= 2D
                     ? FanControlMode.Automatic
                     : FanControlMode.Unknown;
            }

            /// <summary>
            /// Attempts to set automatic.
            /// </summary>
            /// <returns>
            /// <see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.
            /// </returns>
            public bool TrySetAutomatic()
            {
                return !string.IsNullOrWhiteSpace(EnablePath)
                    && FileUtilities.TryWriteInteger(EnablePath, AutomaticMode);
            }

            /// <summary>
            /// Attempts to set manual duty percent.
            /// </summary>
            /// <param name="dutyPercent">The duty percent used by the operation.</param>
            /// <returns>
            /// <see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.
            /// </returns>
            public bool TrySetManualDutyPercent(int dutyPercent)
            {
                dutyPercent = Math.Max(0, Math.Min(100, dutyPercent));

                int? previousMode = null;

                if (!string.IsNullOrWhiteSpace(EnablePath))
                {
                    // Remember the current mode so a failed PWM write can return ownership to the previous controller.
                    if (TryReadDouble(EnablePath, out var mode)
                     && mode >= 0D
                     && mode <= int.MaxValue)
                    {
                        previousMode = (int)mode;
                    }

                    if (!FileUtilities.TryWriteInteger(EnablePath, 1))
                    {
                        return false;
                    }
                }

                var rawDuty = (int)Math.Round(Minimum + (Maximum - Minimum) * dutyPercent / 100D, MidpointRounding.AwayFromZero);

                if (FileUtilities.TryWriteInteger(PwmPath, rawDuty))
                {
                    return true;
                }

                if (previousMode.HasValue
                 && !string.IsNullOrWhiteSpace(EnablePath))
                {
                    FileUtilities.TryWriteInteger(EnablePath, previousMode.Value);
                }

                return false;
            }

            #endregion
        }

        #endregion
    }
}
