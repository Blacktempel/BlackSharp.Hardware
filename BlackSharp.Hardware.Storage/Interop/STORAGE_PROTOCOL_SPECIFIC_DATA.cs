// SPDX-License-Identifier: MPL-2.0

using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.Storage.Interop
{
    /// <summary>
    /// Represents STORAGE PROTOCOL SPECIFIC DATA data exchanged with the underlying platform.
    /// </summary>
    public struct STORAGE_PROTOCOL_SPECIFIC_DATA
    {
        #region Fields

        /// <summary>
        /// Carries the protocol type value exchanged with the native API.
        /// </summary>
        public uint ProtocolType;

        /// <summary>
        /// Carries the data type value exchanged with the native API.
        /// </summary>
        public uint DataType;

        /// <summary>
        /// Carries the protocol data request value value exchanged with the native API.
        /// </summary>
        public uint ProtocolDataRequestValue;

        /// <summary>
        /// Carries the protocol data request sub value value exchanged with the native API.
        /// </summary>
        public uint ProtocolDataRequestSubValue;

        /// <summary>
        /// Defines the byte offset used to locate protocol data offset in the native payload.
        /// </summary>
        public uint ProtocolDataOffset;

        /// <summary>
        /// Defines the expected size of protocol data length.
        /// </summary>
        public uint ProtocolDataLength;

        /// <summary>
        /// Carries the fixed protocol return data value exchanged with the native API.
        /// </summary>
        public uint   FixedProtocolReturnData;

        /// <summary>
        /// Stores the known reserved entries used by this component.
        /// </summary>
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 3)]
        public uint[] Reserved;

        #endregion

        #region Public

        /// <summary>
        /// Creates default.
        /// </summary>
        /// <returns>A new default instance.</returns>
        public static STORAGE_PROTOCOL_SPECIFIC_DATA CreateDefault()
        {
            var value = new STORAGE_PROTOCOL_SPECIFIC_DATA();

            value.Reserved = new uint[3];

            return value;
        }

        #endregion
    }
}
