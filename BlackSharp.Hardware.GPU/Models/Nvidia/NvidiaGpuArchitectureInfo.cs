// SPDX-License-Identifier: MPL-2.0

using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.GPU.Models.Nvidia
{
    /// <summary>
    /// Represents NVIDIA GPU architecture info data.
    /// </summary>
    [StructLayout(LayoutKind.Sequential, Pack = 8)]
    internal struct NvidiaGpuArchitectureInfo
    {
        #region Fields

        /// <summary>
        /// Carries the version value exchanged with the native API.
        /// </summary>
        public uint Version;

        /// <summary>
        /// Carries the architecture value exchanged with the native API.
        /// </summary>
        public uint Architecture;

        /// <summary>
        /// Carries the implementation value exchanged with the native API.
        /// </summary>
        public uint Implementation;

        /// <summary>
        /// Carries the revision value exchanged with the native API.
        /// </summary>
        public uint Revision;

        #endregion
    }
}
