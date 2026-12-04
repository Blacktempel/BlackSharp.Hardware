// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Extensions;

namespace BlackSharp.Hardware.Storage.Utilities
{
    /// <summary>
    /// Provides reusable operations for Linux storage path.
    /// </summary>
    internal static class LinuxStoragePathUtilities
    {
        #region Public

        /// <summary>
        /// Processes should skip block device for the Linux storage path component.
        /// </summary>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        public static bool ShouldSkipBlockDevice(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                return true;
            }

            return name.StartsWithAny(
                StringComparison.OrdinalIgnoreCase,
                "loop",
                "ram",
                "zram",
                "dm-",
                "md",
                "fd");
        }

        /// <summary>
        /// Processes trim partition suffix for the Linux storage path component.
        /// </summary>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <returns>The value produced by trim partition suffix.</returns>
        public static string TrimPartitionSuffix(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                return string.Empty;
            }

            // NVMe and MMC partition names use an explicit 'p' separator because their disk names end in digits.
            if (name.StartsWithAny(StringComparison.OrdinalIgnoreCase, "nvme", "mmcblk"))
            {
                var index = name.LastIndexOf('p');

                return index > 0 ? name.Substring(0, index) : name;
            }

            var end = name.Length;

            // Traditional block devices append the partition number directly, for example sda1.
            while (end > 0 && char.IsDigit(name[end - 1]))
            {
                --end;
            }

            return end > 0 ? name.Substring(0, end) : name;
        }

        #endregion
    }
}
