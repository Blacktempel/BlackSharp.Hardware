// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.Storage.Constants
{
    /// <summary>
    /// Provides the mega raid miniport constants implementation used by the hardware monitoring system.
    /// </summary>
    internal static class MegaRaidMiniportConstants
    {
        #region Fields

        /// <summary>
        /// Defines the expected size of maximum physical drive count.
        /// </summary>
        public const int MaximumPhysicalDriveCount = 240;

        /// <summary>
        /// Defines the expected size of mailbox length.
        /// </summary>
        public const int MailboxLength = 12;

        /// <summary>
        /// Defines the fixed sense buffer length for pass through value used by this component.
        /// </summary>
        public const int SenseBufferLengthForPassThrough = 112;

        /// <summary>
        /// Defines the fixed sense buffer length for dcmd value used by this component.
        /// </summary>
        public const int SenseBufferLengthForDcmd = 120;

        /// <summary>
        /// Defines the expected size of data buffer length.
        /// </summary>
        public const int DataBufferLength = 4096;

        #endregion
    }
}
