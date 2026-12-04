// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions.Enums;

namespace BlackSharp.Hardware.SuperIO.Linux
{
    /// <summary>
    /// Provides the Linux hwmon device classifier implementation used by the hardware monitoring system.
    /// </summary>
    internal static class LinuxHwmonDeviceClassifier
    {
        #region Fields

        /// <summary>
        /// Stores the known embedded controller names entries used by this component.
        /// </summary>
        private static readonly string[] EmbeddedControllerNames =
        {
            "asus_ec",
            "asus_atk",
            "asus_wmi",
            "asusec",
            "cros_ec",
            "dell_ddv",
            "dell_smm",
            "gigabyte_wmi",
            "hp_wmi",
            "thinkpad",
        };

        /// <summary>
        /// Stores the known CPU device names entries used by this component.
        /// </summary>
        private static readonly string[] CPUDeviceNames =
        {
            "coretemp",
            "cpu_thermal",
            "k10temp",
            "x86_pkg_temp",
            "zenpower",
        };

        /// <summary>
        /// Stores the known GPU device names entries used by this component.
        /// </summary>
        private static readonly string[] GPUDeviceNames =
        {
            "amdgpu",
            "i915",
            "nouveau",
        };

        /// <summary>
        /// Stores the known storage device names entries used by this component.
        /// </summary>
        private static readonly string[] StorageDeviceNames =
        {
            "drivetemp",
            "nvme",
        };

        /// <summary>
        /// Stores the known super I/O names entries used by this component.
        /// </summary>
        private static readonly string[] SuperIONames =
        {
            "abituguru",
            "as99127",
            "dme1737",
            "f718",
            "f753",
            "it8",
            "lm78",
            "lm80",
            "lm85",
            "nct61",
            "nct66",
            "nct67",
            "pc873",
            "sch56",
            "sis5595",
            "smsc47",
            "via686",
            "vt1211",
            "vt8231",
            "w836",
            "w837",
        };

        #endregion

        #region Public

        /// <summary>
        /// Retrieves hardware type.
        /// </summary>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <returns>The requested hardware type.</returns>
        public static HardwareType GetHardwareType(string name)
        {
            // Driver names are normalized before ordered prefix classification. More specific EC and
            // Super-I/O families take precedence over broader CPU/platform categories.
            var normalizedName = Normalize(name);

            if (string.Equals(normalizedName, "acpitz", StringComparison.Ordinal))
            {
                return HardwareType.ACPI;
            }

            if (StartsWithAny(normalizedName, EmbeddedControllerNames))
            {
                return HardwareType.EmbeddedController;
            }

            if (StartsWithAny(normalizedName, SuperIONames))
            {
                return HardwareType.SuperIO;
            }

            if (StartsWithAny(normalizedName, CPUDeviceNames))
            {
                return HardwareType.CPU;
            }

            if (StartsWithAny(normalizedName, GPUDeviceNames))
            {
                return HardwareType.GPU;
            }

            if (StartsWithAny(normalizedName, StorageDeviceNames))
            {
                return HardwareType.Storage;
            }

            return HardwareType.Other;
        }

        /// <summary>
        /// Retrieves manufacturer.
        /// </summary>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <returns>The requested manufacturer.</returns>
        public static string GetManufacturer(string name)
        {
            var normalizedName = Normalize(name);

            // Linux hwmon driver names conventionally begin with the Super I/O chip family rather than a vendor name.
            if (normalizedName.StartsWith("nct", StringComparison.Ordinal))
            {
                return "Nuvoton";
            }

            if (normalizedName.StartsWith("it8", StringComparison.Ordinal))
            {
                return "ITE";
            }

            if (normalizedName.StartsWith("f718", StringComparison.Ordinal)
             || normalizedName.StartsWith("f753", StringComparison.Ordinal))
            {
                return "Fintek";
            }

            if (normalizedName.StartsWith("w836", StringComparison.Ordinal)
             || normalizedName.StartsWith("w837", StringComparison.Ordinal))
            {
                return "Winbond";
            }

            if (normalizedName.StartsWith("dell_smm", StringComparison.Ordinal))
            {
                return "Dell";
            }

            if (normalizedName.StartsWith("asus_", StringComparison.Ordinal)
             || normalizedName.StartsWith("asusec", StringComparison.Ordinal))
            {
                return "ASUS";
            }

            if (normalizedName.StartsWith("hp_wmi", StringComparison.Ordinal))
            {
                return "HP";
            }

            if (normalizedName.StartsWith("thinkpad", StringComparison.Ordinal))
            {
                return "Lenovo";
            }

            if (normalizedName.StartsWith("coretemp", StringComparison.Ordinal)
             || normalizedName.StartsWith("i915", StringComparison.Ordinal))
            {
                return "Intel";
            }

            if (normalizedName.StartsWith("k10temp", StringComparison.Ordinal)
             || normalizedName.StartsWith("zenpower", StringComparison.Ordinal)
             || normalizedName.StartsWith("amdgpu", StringComparison.Ordinal))
            {
                return "AMD";
            }

            if (normalizedName.StartsWith("nouveau", StringComparison.Ordinal))
            {
                return "NVIDIA";
            }

            return string.Empty;
        }

        #endregion

        #region Private

        /// <summary>
        /// Processes normalize for the Linux hwmon device classifier component.
        /// </summary>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <returns>The value produced by normalize.</returns>
        private static string Normalize(string name)
        {
            return (name ?? string.Empty).Trim().ToLowerInvariant();
        }

        /// <summary>
        /// Starts s with any.
        /// </summary>
        /// <param name="value">The value to use for starts with any.</param>
        /// <param name="prefixes">The prefixes used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool StartsWithAny(string value, IEnumerable<string> prefixes)
        {
            return prefixes.Any(prefix => value.StartsWith(prefix, StringComparison.Ordinal));
        }

        #endregion
    }
}
