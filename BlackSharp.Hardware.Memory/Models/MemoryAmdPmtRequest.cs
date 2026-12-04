// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.Memory.Models
{
    /// <summary>
    /// Describes an AMD PMT table-read request.
    /// </summary>
    public sealed class MemoryAmdPmtRequest
    {
        #region Properties

        /// <summary>
        /// Gets or sets the mailbox configuration.
        /// </summary>
        public MemoryAmdPmtConfiguration Configuration    { get; set; }

        /// <summary>
        /// Gets or sets the enable message.
        /// </summary>
        public uint                      EnableMessage    { get; set; }

        /// <summary>
        /// Gets or sets the version message.
        /// </summary>
        public uint                      VersionMessage   { get; set; }

        /// <summary>
        /// Gets or sets the transfer message.
        /// </summary>
        public uint                      TransferMessage  { get; set; }

        /// <summary>
        /// Gets or sets the transfer argument.
        /// </summary>
        public uint                      TransferArgument { get; set; }

        /// <summary>
        /// Gets or sets the set message.
        /// </summary>
        public uint                      SetMessage       { get; set; }

        /// <summary>
        /// Gets or sets the set argument.
        /// </summary>
        public uint                      SetArgument      { get; set; }

        /// <summary>
        /// Gets or sets the address message.
        /// </summary>
        public uint                      AddressMessage   { get; set; }

        /// <summary>
        /// Gets or sets the address argument.
        /// </summary>
        public uint                      AddressArgument  { get; set; }

        #endregion
    }
}
