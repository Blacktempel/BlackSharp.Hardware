// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.Storage.Interop
{
    /// <summary>
    /// Represents SFFDISK QUERY DEVICE PROTOCOL DATA data exchanged with the underlying platform.
    /// </summary>
    public struct SFFDISK_QUERY_DEVICE_PROTOCOL_DATA
    {
        #region Fields

        /// <summary>
        /// Defines the expected size of size.
        /// </summary>
        public ushort Size;

        /// <summary>
        /// Carries the reserved value exchanged with the native API.
        /// </summary>
        public ushort Reserved;

        /// <summary>
        /// Carries the protocol guid value exchanged with the native API.
        /// </summary>
        public Guid ProtocolGuid;

        #endregion
    }
}
