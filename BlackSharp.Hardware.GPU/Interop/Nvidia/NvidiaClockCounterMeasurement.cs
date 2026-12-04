// SPDX-License-Identifier: MPL-2.0

using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.GPU.Interop.Nvidia
{
    /// <summary>
    /// Represents NVIDIA clock counter measurement data exchanged with the underlying platform.
    /// </summary>
    [StructLayout(LayoutKind.Explicit, Size = 0x178)]
    internal struct NvidiaClockCounterMeasurement
    {
        #region Fields

        /// <summary>
        /// Carries the version value exchanged with the native API.
        /// </summary>
        [FieldOffset(0x00)]
        public uint Version;

        /// <summary>
        /// Carries the domain value exchanged with the native API.
        /// </summary>
        [FieldOffset(0x04)]
        public uint Domain;

        /// <summary>
        /// Carries the enabled value exchanged with the native API.
        /// </summary>
        [FieldOffset(0x0B)]
        public byte Enabled;

        /// <summary>
        /// Carries the source value exchanged with the native API.
        /// </summary>
        [FieldOffset(0x10)]
        public byte Source;

        /// <summary>
        /// Carries the frequency value exchanged with the native API.
        /// </summary>
        [FieldOffset(0x14)]
        public uint Frequency;

        #endregion

        #region Public

        /// <summary>
        /// Processes create for the NVIDIA clock counter measurement component.
        /// </summary>
        /// <param name="domain">The domain used by the operation.</param>
        /// <returns>The value produced by create.</returns>
        public static NvidiaClockCounterMeasurement Create(uint domain)
        {
            return new NvidiaClockCounterMeasurement
            {
                Version = 0x00030178,
                Domain  = domain,
                Enabled = 1,
                Source  = 0xFF,
            };
        }

        #endregion
    }
}
