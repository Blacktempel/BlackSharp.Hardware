// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Converters;
using BlackSharp.Core.Converters.Enums;
using BlackSharp.Hardware.Abstractions.Models;
using BlackSharp.Hardware.GPU.Models;
using System.Globalization;

namespace BlackSharp.Hardware.GPU.Sensors
{
    /// <summary>
    /// Provides the GPU value decoder implementation used by the hardware monitoring system.
    /// </summary>
    internal static class GPUValueDecoder
    {
        #region Public

        /// <summary>
        /// Formats memory size.
        /// </summary>
        /// <param name="bytes">The bytes used by the operation.</param>
        /// <returns>The formatted memory size text.</returns>
        public static string FormatMemorySize(ulong bytes)
        {
            var megabytes = DataUnitConverter.ToMegaByte(bytes, DataUnit.Byte);

            if (megabytes >= 1_000)
            {
                var gigabytes = DataUnitConverter.ToGigaByte(bytes, DataUnit.Byte);

                return gigabytes.ToString("0.##", CultureInfo.InvariantCulture) + " GB";
            }

            return megabytes.ToString("0.##", CultureInfo.InvariantCulture) + " MB";
        }

        /// <summary>
        /// Retrieves vendor.
        /// </summary>
        /// <param name="vendorID">The vendor identifier.</param>
        /// <returns>The requested vendor.</returns>
        public static GPUVendor GetVendor(ushort vendorID)
        {
            switch (vendorID)
            {
                case 0x10DE:
                    return GPUVendor.NVIDIA;
                case 0x1002:
                case 0x1022:
                    return GPUVendor.AMD;
                case 0x8086:
                    return GPUVendor.Intel;
                default:
                    return GPUVendor.Unknown;
            }
        }

        /// <summary>
        /// Retrieves vendor name.
        /// </summary>
        /// <param name="vendorID">The vendor identifier.</param>
        /// <returns>The requested vendor name.</returns>
        public static string GetVendorName(ushort vendorID)
        {
            switch (GetVendor(vendorID))
            {
                case GPUVendor.NVIDIA:
                    return "NVIDIA";
                case GPUVendor.AMD:
                    return "AMD";
                case GPUVendor.Intel:
                    return "Intel";
                default:
                    return "Unknown";
            }
        }

        /// <summary>
        /// Determines whether temperature valid.
        /// </summary>
        /// <param name="value">The value to use for is temperature valid.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        public static bool IsTemperatureValid(double value)
        {
            return SensorValue.IsValid(value)
                && value > -64
                && value < 256;
        }

        /// <summary>
        /// Determines whether clock valid.
        /// </summary>
        /// <param name="value">The value to use for is clock valid.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        public static bool IsClockValid(double value)
        {
            return SensorValue.IsValid(value)
                && value > 0
                && value < 100000;
        }

        /// <summary>
        /// Determines whether current valid.
        /// </summary>
        /// <param name="value">The value to use for is current valid.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        public static bool IsCurrentValid(double value)
        {
            return SensorValue.IsValid(value)
                && value >= 0
                && value < 1000;
        }

        /// <summary>
        /// Determines whether power valid.
        /// </summary>
        /// <param name="value">The value to use for is power valid.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        public static bool IsPowerValid(double value)
        {
            return SensorValue.IsValid(value)
                && value >= 0
                && value < 2000;
        }

        /// <summary>
        /// Determines whether voltage valid.
        /// </summary>
        /// <param name="value">The value to use for is voltage valid.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        public static bool IsVoltageValid(double value)
        {
            return SensorValue.IsValid(value)
                && value > 0
                && value < 5;
        }

        #endregion
    }
}
