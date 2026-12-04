// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.Memory.Models
{
    /// <summary>
    /// Contains an AMD PMT table returned by a hardware-access implementation.
    /// </summary>
    public sealed class MemoryAmdPmtTable
    {
        #region Properties

        /// <summary>
        /// Gets or sets the PMT table version.
        /// </summary>
        public uint   Version { get; set; }

        /// <summary>
        /// Gets or sets the raw table bytes.
        /// </summary>
        public byte[] Data    { get; set; } = Array.Empty<byte>();

        #endregion
    }
}
