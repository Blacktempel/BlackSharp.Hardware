// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.Chipset.Models
{
    /// <summary>
    /// Provides the AMD PMT message profile implementation used by the hardware monitoring system.
    /// </summary>
    public sealed class AmdPmtMessageProfile
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="AmdPmtMessageProfile"/> class.
        /// </summary>
        /// <param name="enableMessage">The enable message used by the operation.</param>
        /// <param name="versionMessage">The version message used by the operation.</param>
        /// <param name="transferMessage">The transfer message used by the operation.</param>
        /// <param name="transferArgument">The transfer argument used by the operation.</param>
        /// <param name="setMessage">The set message used by the operation.</param>
        /// <param name="setArgument">The set argument used by the operation.</param>
        /// <param name="addressMessage">The address message used by the operation.</param>
        /// <param name="addressArgument">The address argument used by the operation.</param>
        internal AmdPmtMessageProfile(
            uint enableMessage,
            uint versionMessage,
            uint transferMessage,
            uint transferArgument,
            uint setMessage,
            uint setArgument,
            uint addressMessage,
            uint addressArgument)
        {
            EnableMessage    = enableMessage;
            VersionMessage   = versionMessage;
            TransferMessage  = transferMessage;
            TransferArgument = transferArgument;
            SetMessage       = setMessage;
            SetArgument      = setArgument;
            AddressMessage   = addressMessage;
            AddressArgument  = addressArgument;
        }

        #endregion

        #region Properties

        /// <summary>
        /// Gets the enable message.
        /// </summary>
        public uint EnableMessage { get; }

        /// <summary>
        /// Gets the version message.
        /// </summary>
        public uint VersionMessage { get; }

        /// <summary>
        /// Gets the transfer message.
        /// </summary>
        public uint TransferMessage { get; }

        /// <summary>
        /// Gets the transfer argument.
        /// </summary>
        public uint TransferArgument { get; }

        /// <summary>
        /// Gets the set message.
        /// </summary>
        public uint SetMessage { get; }

        /// <summary>
        /// Gets the set argument.
        /// </summary>
        public uint SetArgument { get; }

        /// <summary>
        /// Gets the address message.
        /// </summary>
        public uint AddressMessage { get; }

        /// <summary>
        /// Gets the address argument.
        /// </summary>
        public uint AddressArgument { get; }

        #endregion
    }
}
