// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.Battery.Devices.Linux
{
    /// <summary>
    /// Discovers Linux battery device entries exposed by the system.
    /// </summary>
    internal static class LinuxBatteryDeviceEnumerator
    {
        #region Fields

        /// <summary>
        /// Defines the default Linux power-supply path.
        /// </summary>
        private const string DefaultPowerSupplyPath = "/sys/class/power_supply";

        #endregion

        #region Public

        /// <summary>
        /// Retrieves system batteries.
        /// </summary>
        /// <returns>The requested system batteries entries.</returns>
        public static IReadOnlyList<IBatteryDevice> GetSystemBatteries()
        {
            return GetSystemBatteries(DefaultPowerSupplyPath);
        }

        #endregion

        #region Internal

        /// <summary>
        /// Retrieves system batteries.
        /// </summary>
        /// <param name="powerSupplyPath">The power supply path used by the operation.</param>
        /// <returns>The requested system batteries entries.</returns>
        internal static IReadOnlyList<IBatteryDevice> GetSystemBatteries(string powerSupplyPath)
        {
            var result = new List<IBatteryDevice>();

            if (string.IsNullOrWhiteSpace(powerSupplyPath)
             || !Directory.Exists(powerSupplyPath))
            {
                return result;
            }

            string[] paths;

            try
            {
                paths = Directory.GetDirectories(powerSupplyPath)
                    .OrderBy(path => path, StringComparer.Ordinal)
                    .ToArray();
            }
            catch (IOException)
            {
                return result;
            }
            catch (UnauthorizedAccessException)
            {
                return result;
            }

            // Inspect every power-supply entry and retain only attached battery devices that can be opened safely.
            foreach (var path in paths)
            {
                try
                {
                    if (!LinuxBatteryDevice.IsBattery(path))
                    {
                        continue;
                    }

                    var device = new LinuxBatteryDevice(path);

                    if (device.IsAttached)
                    {
                        result.Add(device);
                    }
                    else
                    {
                        device.Dispose();
                    }
                }
                catch (IOException)
                {
                    // A power-supply device may disappear while sysfs is being enumerated.
                }
                catch (UnauthorizedAccessException)
                {
                    // An inaccessible device must not hide other batteries.
                }
            }

            return result;
        }

        #endregion
    }
}
