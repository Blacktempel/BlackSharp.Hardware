// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.Storage.Interop
{
    /// <summary>
    /// Represents mega raid pass through command data exchanged with the underlying platform.
    /// </summary>
    internal struct MegaRaidPassThroughCommand
    {
        #region Fields

        /// <summary>
        /// Carries the command type value exchanged with the native API.
        /// </summary>
        public byte CommandType;

        /// <summary>
        /// Carries the sub command value exchanged with the native API.
        /// </summary>
        public byte SubCommand;

        /// <summary>
        /// Carries the reserved value exchanged with the native API.
        /// </summary>
        public ushort Reserved;

        /// <summary>
        /// Carries the controller ID value exchanged with the native API.
        /// </summary>
        public uint ControllerID;

        /// <summary>
        /// Defines the expected size of buffer length.
        /// </summary>
        public uint BufferLength;

        /// <summary>
        /// Carries the buffer value exchanged with the native API.
        /// </summary>
        public IntPtr Buffer;

        #endregion
    }
}
