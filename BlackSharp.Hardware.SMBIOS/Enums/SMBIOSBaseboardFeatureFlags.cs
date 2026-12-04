// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SMBIOS.Enums
{
    /// <summary>
    /// Defines the supported SMBIOS baseboard feature flags values.
    /// </summary>
    [Flags]
    public enum SMBIOSBaseboardFeatureFlags : byte
    {
        /// <summary>
        /// Indicates that no SMBIOS baseboard feature flags are enabled.
        /// </summary>
        None                  = 0,

        /// <summary>
        /// Enables the hosting board behavior.
        /// </summary>
        HostingBoard          = 1 << 0,

        /// <summary>
        /// Enables the requires daughter board behavior.
        /// </summary>
        RequiresDaughterBoard = 1 << 1,

        /// <summary>
        /// Enables the removable behavior.
        /// </summary>
        Removable             = 1 << 2,

        /// <summary>
        /// Enables the replaceable behavior.
        /// </summary>
        Replaceable           = 1 << 3,

        /// <summary>
        /// Enables the hot swappable behavior.
        /// </summary>
        HotSwappable          = 1 << 4,
    }
}
