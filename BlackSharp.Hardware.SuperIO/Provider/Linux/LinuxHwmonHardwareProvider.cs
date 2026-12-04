// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions.Interfaces;
using BlackSharp.Hardware.Abstractions.Models;
using BlackSharp.Hardware.SuperIO.Linux;
using System.Globalization;

namespace BlackSharp.Hardware.SuperIO.Provider.Linux
{
    /// <summary>
    /// Provides Linux hwmon hardware services to the hardware monitoring pipeline.
    /// </summary>
    public sealed class LinuxHwmonHardwareProvider : IHardwareProvider
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="LinuxHwmonHardwareProvider"/> class.
        /// </summary>
        /// <param name="hwmonRootPath">The hwmon root path used by the operation.</param>
        /// <param name="sensorLifecycleOptions">The sensor lifecycle options used by the operation.</param>
        public LinuxHwmonHardwareProvider(string hwmonRootPath, SensorLifecycleOptions sensorLifecycleOptions)
            : this(hwmonRootPath, sensorLifecycleOptions, false)
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="LinuxHwmonHardwareProvider"/> class.
        /// </summary>
        /// <param name="hwmonRootPath">The hwmon root path used by the operation.</param>
        /// <param name="sensorLifecycleOptions">The sensor lifecycle options used by the operation.</param>
        /// <param name="enableFanControlWrites">The enable fan control writes used by the operation.</param>
        public LinuxHwmonHardwareProvider(
            string hwmonRootPath,
            SensorLifecycleOptions sensorLifecycleOptions,
            bool enableFanControlWrites)
        {
            _hwmonRootPath          = hwmonRootPath ?? string.Empty;
            _sensorLifecycleOptions = sensorLifecycleOptions?.Clone() ?? new SensorLifecycleOptions();
            _enableFanControlWrites = enableFanControlWrites;
        }

        #endregion

        #region Fields

        /// <summary>
        /// Stores the hwmon root path state associated with this instance.
        /// </summary>
        private readonly string                 _hwmonRootPath;

        /// <summary>
        /// Stores the sensor lifecycle options state associated with this instance.
        /// </summary>
        private readonly SensorLifecycleOptions _sensorLifecycleOptions;

        /// <summary>
        /// Stores the enable fan control writes state associated with this instance.
        /// </summary>
        private readonly bool                   _enableFanControlWrites;

        #endregion

        #region Public

        /// <inheritdoc/>
        public IReadOnlyList<IHardware> DiscoverHardware()
        {
            IEnumerable<string> hwmonPaths;

            try
            {
                if (string.IsNullOrWhiteSpace(_hwmonRootPath)
                 || !Directory.Exists(_hwmonRootPath))
                {
                    return Array.Empty<IHardware>();
                }

                hwmonPaths = Directory
                    .EnumerateDirectories(_hwmonRootPath, "hwmon*")
                    .OrderBy(GetHwmonIndex)
                    .ThenBy(path => path, StringComparer.Ordinal)
                    .ToArray();
            }
            catch
            {
                return Array.Empty<IHardware>();
            }

            var result = new List<IHardware>();

            // Convert every eligible hwmon directory into a distinct Super I/O hardware instance.
            foreach (var hwmonPath in hwmonPaths)
            {
                try
                {
                    var name = LinuxHwmonSensorReader.ReadDeviceName(hwmonPath);

                    if (string.IsNullOrWhiteSpace(name)
                     || string.Equals(name, "acpitz", StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    result.Add(
                        new LinuxHwmonHardware(
                            hwmonPath,
                            name,
                            LinuxHwmonSensorReader.ReadDeviceLabel(hwmonPath),
                            _sensorLifecycleOptions,
                            _enableFanControlWrites));
                }
                catch
                {
                    // A disappearing or malformed hwmon device must not hide other devices.
                }
            }

            return result;
        }

        #endregion

        #region Private

        /// <summary>
        /// Retrieves hwmon index.
        /// </summary>
        /// <param name="path">The platform path identifying the target resource.</param>
        /// <returns>The requested hwmon index.</returns>
        private static int GetHwmonIndex(string path)
        {
            var name = Path.GetFileName(path);

            if (name.StartsWith("hwmon", StringComparison.Ordinal)
             && int.TryParse(
                    name.Substring("hwmon".Length),
                    NumberStyles.None,
                    CultureInfo.InvariantCulture,
                    out var index))
            {
                return index;
            }

            return int.MaxValue;
        }

        #endregion
    }
}
