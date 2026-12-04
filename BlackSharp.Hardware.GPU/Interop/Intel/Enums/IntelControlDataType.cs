// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.GPU.Interop.Intel.Enums
{
    /// <summary>
    /// Defines the supported Intel control data type values.
    /// </summary>
    internal enum IntelControlDataType
    {
        /// <summary>
        /// Identifies the Int8 Intel control data type option.
        /// </summary>
        Int8    = 0,

        /// <summary>
        /// Identifies the UInt8 Intel control data type option.
        /// </summary>
        UInt8   = 1,

        /// <summary>
        /// Identifies the Int16 Intel control data type option.
        /// </summary>
        Int16   = 2,

        /// <summary>
        /// Identifies the UInt16 Intel control data type option.
        /// </summary>
        UInt16  = 3,

        /// <summary>
        /// Identifies the Int32 Intel control data type option.
        /// </summary>
        Int32   = 4,

        /// <summary>
        /// Identifies the UInt32 Intel control data type option.
        /// </summary>
        UInt32  = 5,

        /// <summary>
        /// Identifies the Int64 Intel control data type option.
        /// </summary>
        Int64   = 6,

        /// <summary>
        /// Identifies the UInt64 Intel control data type option.
        /// </summary>
        UInt64  = 7,

        /// <summary>
        /// Identifies the float Intel control data type option.
        /// </summary>
        Float   = 8,

        /// <summary>
        /// Identifies the double Intel control data type option.
        /// </summary>
        Double  = 9,

        /// <summary>
        /// Indicates that the Intel control data type value could not be determined.
        /// </summary>
        Unknown = 0x4800FFFF,
    }
}
