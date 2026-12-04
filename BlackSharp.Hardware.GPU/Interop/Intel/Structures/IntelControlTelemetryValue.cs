// SPDX-License-Identifier: MPL-2.0

using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.GPU.Interop.Intel.Structures
{
    /// <summary>
    /// Represents Intel control telemetry value data exchanged with the underlying platform.
    /// </summary>
    [StructLayout(LayoutKind.Explicit)]
    internal struct IntelControlTelemetryValue
    {
        #region Fields

        /// <summary>
        /// Carries the Int8 value exchanged with the native API.
        /// </summary>
        [FieldOffset(0)]
        public sbyte Int8;

        /// <summary>
        /// Carries the UInt8 value exchanged with the native API.
        /// </summary>
        [FieldOffset(0)]
        public byte UInt8;

        /// <summary>
        /// Carries the Int16 value exchanged with the native API.
        /// </summary>
        [FieldOffset(0)]
        public short Int16;

        /// <summary>
        /// Carries the UInt16 value exchanged with the native API.
        /// </summary>
        [FieldOffset(0)]
        public ushort UInt16;

        /// <summary>
        /// Carries the Int32 value exchanged with the native API.
        /// </summary>
        [FieldOffset(0)]
        public int Int32;

        /// <summary>
        /// Carries the UInt32 value exchanged with the native API.
        /// </summary>
        [FieldOffset(0)]
        public uint UInt32;

        /// <summary>
        /// Carries the Int64 value exchanged with the native API.
        /// </summary>
        [FieldOffset(0)]
        public long Int64;

        /// <summary>
        /// Carries the UInt64 value exchanged with the native API.
        /// </summary>
        [FieldOffset(0)]
        public ulong UInt64;

        /// <summary>
        /// Carries the float value exchanged with the native API.
        /// </summary>
        [FieldOffset(0)]
        public float Float;

        /// <summary>
        /// Carries the double value exchanged with the native API.
        /// </summary>
        [FieldOffset(0)]
        public double Double;

        #endregion
    }
}
