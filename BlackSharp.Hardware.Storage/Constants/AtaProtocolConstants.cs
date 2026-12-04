// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.Storage.Constants
{
    /// <summary>
    /// Defines the ATA IDENTIFY DEVICE command and fixed ATA sector payload size.
    /// </summary>
    internal static class AtaProtocolConstants
    {
        #region Fields

        /// <summary>
        /// Requests the ATA device identity.
        /// </summary>
        internal const byte IdentifyDeviceCommand = 0xEC;

        /// <summary>
        /// Defines the size in bytes of an ATA IDENTIFY, SMART or log sector payload.
        /// </summary>
        internal const int SectorSize = 512;

        #endregion
    }
}
