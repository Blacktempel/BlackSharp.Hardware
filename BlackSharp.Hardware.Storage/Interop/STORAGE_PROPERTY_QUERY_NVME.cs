// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.Storage.Interop
{
    /// <summary>
    /// Represents STORAGE PROPERTY QUERY NVMe data exchanged with the underlying platform.
    /// </summary>
    public struct STORAGE_PROPERTY_QUERY_NVME
    {
        #region Fields

        /// <summary>
        /// Carries the property ID value exchanged with the native API.
        /// </summary>
        public int PropertyID;

        /// <summary>
        /// Carries the query type value exchanged with the native API.
        /// </summary>
        public int QueryType;

        #endregion

        #region Public

        /// <summary>
        /// Creates default.
        /// </summary>
        /// <returns>A new default instance.</returns>
        public static STORAGE_PROPERTY_QUERY_NVME CreateDefault()
        {
            return new STORAGE_PROPERTY_QUERY_NVME();
        }

        #endregion
    }
}
