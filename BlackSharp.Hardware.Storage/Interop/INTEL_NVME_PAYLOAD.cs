// SPDX-License-Identifier: MPL-2.0

using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.Storage.Interop
{
    /// <summary>
    /// Represents NTEL NVMe PAYLOAD data exchanged with the underlying platform.
    /// </summary>
    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    public struct INTEL_NVME_PAYLOAD
    {
        #region Fields

        /// <summary>
        /// Carries the version value exchanged with the native API.
        /// </summary>
        public byte Version;

        /// <summary>
        /// Carries the path ID value exchanged with the native API.
        /// </summary>
        public byte PathID;

        /// <summary>
        /// Carries the target ID value exchanged with the native API.
        /// </summary>
        public byte TargetID;

        /// <summary>
        /// Carries the lun value exchanged with the native API.
        /// </summary>
        public byte Lun;

        /// <summary>
        /// Carries the cmd value exchanged with the native API.
        /// </summary>
        public INTEL_NVME_COMMAND Cmd;

        /// <summary>
        /// Stores the known completion entry entries used by this component.
        /// </summary>
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 4)]
        public uint[]             CompletionEntry;

        /// <summary>
        /// Carries the queue ID value exchanged with the native API.
        /// </summary>
        public uint QueueID;

        /// <summary>
        /// Defines the expected size of parameter buffer length.
        /// </summary>
        public uint ParameterBufferLength;

        /// <summary>
        /// Defines the expected size of return buffer length.
        /// </summary>
        public uint   ReturnBufferLength;

        /// <summary>
        /// Stores the known reserved entries used by this component.
        /// </summary>
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 0x28)]
        public byte[] Reserved;

        #endregion

        #region Public

        /// <summary>
        /// Creates default.
        /// </summary>
        /// <returns>A new default instance.</returns>
        public static INTEL_NVME_PAYLOAD CreateDefault()
        {
            var value = new INTEL_NVME_PAYLOAD();

            value.CompletionEntry = new uint[4];
            value.Reserved        = new byte[0x28];

            return value;
        }

        #endregion
    }
}
