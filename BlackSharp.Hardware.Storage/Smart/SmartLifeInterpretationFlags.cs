// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.Storage.Smart
{
    /// <summary>
    /// Defines the supported SMART life interpretation flags values.
    /// </summary>
    [Flags]
    internal enum SmartLifeInterpretationFlags
    {
        /// <summary>
        /// Indicates that no SMART life interpretation flags are enabled.
        /// </summary>
        None                        = 0x00,

        /// <summary>
        /// Enables the raw value behavior.
        /// </summary>
        RawValue                    = 0x01,

        /// <summary>
        /// Enables the raw value increment behavior.
        /// </summary>
        RawValueIncrement           = 0x02,

        /// <summary>
        /// Enables the SanDisk USB memory behavior.
        /// </summary>
        SanDiskUsbMemory            = 0x04,

        /// <summary>
        /// Enables the SanDisk hundredths in two bytes behavior.
        /// </summary>
        SanDiskHundredthsInTwoBytes = 0x08,

        /// <summary>
        /// Enables the SanDisk byte 1 remaining behavior.
        /// </summary>
        SanDiskByte1Remaining       = 0x10,

        /// <summary>
        /// Enables the SanDisk current value behavior.
        /// </summary>
        SanDiskCurrentValue         = 0x20,
    }
}
