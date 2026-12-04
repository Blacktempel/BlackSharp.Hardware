// SPDX-License-Identifier: MPL-2.0

using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.Storage.Interop
{
    /// <summary>
    /// Represents STORAGE PROPERTY QUERY data exchanged with the underlying platform.
    /// </summary>
    public struct STORAGE_PROPERTY_QUERY
    {
        #region Fields

        /// <summary>
        /// Carries the property ID value exchanged with the native API.
        /// </summary>
        public int PropertyID;

        /// <summary>
        /// Carries the query type value exchanged with the native API.
        /// </summary>
        public int    QueryType;

        /// <summary>
        /// Stores the known additional parameters entries used by this component.
        /// </summary>
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 1)]
        public byte[] AdditionalParameters;

        #endregion

        #region Public

        /// <summary>
        /// Creates default.
        /// </summary>
        /// <returns>A new default instance.</returns>
        public static STORAGE_PROPERTY_QUERY CreateDefault()
        {
            var value = new STORAGE_PROPERTY_QUERY();

            value.AdditionalParameters = new byte[1];

            return value;
        }

        #endregion
    }
}
