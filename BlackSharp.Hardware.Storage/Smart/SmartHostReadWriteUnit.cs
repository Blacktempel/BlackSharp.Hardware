// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.Storage.Smart
{
    /// <summary>
    /// Defines the supported SMART host read write unit values.
    /// </summary>
    internal enum SmartHostReadWriteUnit
    {
        /// <summary>
        /// Indicates that the measurement unit could not be determined.
        /// </summary>
        Unknown = 0,

        /// <summary>
        /// Uses unit 512 bytes as the measurement unit.
        /// </summary>
        Unit512Bytes,

        /// <summary>
        /// Uses unit 1 mi B as the measurement unit.
        /// </summary>
        Unit1MiB,

        /// <summary>
        /// Uses unit 16 mi B as the measurement unit.
        /// </summary>
        Unit16MiB,

        /// <summary>
        /// Uses unit 32 mi B as the measurement unit.
        /// </summary>
        Unit32MiB,

        /// <summary>
        /// Uses unit gigabytes as the measurement unit.
        /// </summary>
        UnitGigabytes,
    }
}
