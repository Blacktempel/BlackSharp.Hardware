// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Storage.Constants;
using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.Storage.Interop
{
    /// <summary>
    /// Represents NVMe STORAGE QUERY WITH BUFFER data exchanged with the underlying platform.
    /// </summary>
    public struct NVME_STORAGE_QUERY_WITH_BUFFER
    {
        #region Fields

        /// <summary>
        /// Carries the query value exchanged with the native API.
        /// </summary>
        public STORAGE_PROPERTY_QUERY_NVME Query;

        /// <summary>
        /// Carries the protocol specific value exchanged with the native API.
        /// </summary>
        public STORAGE_PROTOCOL_SPECIFIC_DATA ProtocolSpecific;

        /// <summary>
        /// Stores the known buffer entries used by this component.
        /// </summary>
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = BufferSizeConstants.Size4K)]
        public byte[]                         Buffer;

        #endregion

        #region Public

        /// <summary>
        /// Creates default.
        /// </summary>
        /// <returns>A new default instance.</returns>
        public static NVME_STORAGE_QUERY_WITH_BUFFER CreateDefault()
        {
            var value = new NVME_STORAGE_QUERY_WITH_BUFFER();

            value.Query            = STORAGE_PROPERTY_QUERY_NVME.CreateDefault();
            value.ProtocolSpecific = STORAGE_PROTOCOL_SPECIFIC_DATA.CreateDefault();
            value.Buffer           = new byte[BufferSizeConstants.Size4K];

            return value;
        }

        #endregion
    }
}
