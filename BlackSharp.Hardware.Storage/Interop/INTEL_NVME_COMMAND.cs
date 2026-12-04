// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.Storage.Interop
{
    /// <summary>
    /// Represents NTEL NVMe command data exchanged with the underlying platform.
    /// </summary>
    public struct INTEL_NVME_COMMAND
    {
        #region Fields

        /// <summary>
        /// Carries the CDW0 value exchanged with the native API.
        /// </summary>
        public uint CDW0;

        /// <summary>
        /// Carries the NSID value exchanged with the native API.
        /// </summary>
        public uint NSID;

        /// <summary>
        /// Carries the reserved 1 value exchanged with the native API.
        /// </summary>
        public uint Reserved1;

        /// <summary>
        /// Carries the reserved 2 value exchanged with the native API.
        /// </summary>
        public uint Reserved2;

        /// <summary>
        /// Carries the metadata pointer value exchanged with the native API.
        /// </summary>
        public ulong MetadataPointer;

        /// <summary>
        /// Carries the PRP1 value exchanged with the native API.
        /// </summary>
        public ulong PRP1;

        /// <summary>
        /// Carries the PRP2 value exchanged with the native API.
        /// </summary>
        public ulong PRP2;

        /// <summary>
        /// Carries the CDW10 value exchanged with the native API.
        /// </summary>
        public uint CDW10;

        /// <summary>
        /// Carries the CDW11 value exchanged with the native API.
        /// </summary>
        public uint CDW11;

        /// <summary>
        /// Carries the CDW12 value exchanged with the native API.
        /// </summary>
        public uint CDW12;

        /// <summary>
        /// Carries the CDW13 value exchanged with the native API.
        /// </summary>
        public uint CDW13;

        /// <summary>
        /// Carries the CDW14 value exchanged with the native API.
        /// </summary>
        public uint CDW14;

        /// <summary>
        /// Carries the CDW15 value exchanged with the native API.
        /// </summary>
        public uint CDW15;

        #endregion
    }
}
