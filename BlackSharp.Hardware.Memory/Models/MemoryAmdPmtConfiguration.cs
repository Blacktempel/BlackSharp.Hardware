// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.Memory.Models
{
    /// <summary>
    /// Describes the AMD PMT mailbox required by memory telemetry.
    /// </summary>
    public sealed class MemoryAmdPmtConfiguration
    {
        #region Properties

        /// <summary>
        /// Gets or sets the PCI bus.
        /// </summary>
        public byte                Bus               { get; set; }

        /// <summary>
        /// Gets or sets the PCI device.
        /// </summary>
        public byte                Device            { get; set; }

        /// <summary>
        /// Gets or sets the PCI function.
        /// </summary>
        public byte                Function          { get; set; }

        /// <summary>
        /// Gets or sets the message register.
        /// </summary>
        public uint                MessageRegister   { get; set; }

        /// <summary>
        /// Gets or sets the response register.
        /// </summary>
        public uint                ResponseRegister  { get; set; }

        /// <summary>
        /// Gets or sets the argument registers.
        /// </summary>
        public IReadOnlyList<uint> ArgumentRegisters { get; set; } = Array.Empty<uint>();

        #endregion
    }
}
