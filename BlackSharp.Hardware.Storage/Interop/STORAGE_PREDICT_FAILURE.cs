// SPDX-License-Identifier: MPL-2.0

using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.Storage.Interop
{
    /// <summary>
    /// Represents STORAGE PREDICT FAILURE data exchanged with the underlying platform.
    /// </summary>
    public struct STORAGE_PREDICT_FAILURE
    {
        #region Fields

        /// <summary>
        /// Carries the predict failure value exchanged with the native API.
        /// </summary>
        public uint   PredictFailure;

        /// <summary>
        /// Stores the known vendor specific entries used by this component.
        /// </summary>
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 512)]
        public byte[] VendorSpecific;

        #endregion

        #region Public

        /// <summary>
        /// Creates default.
        /// </summary>
        /// <returns>A new default instance.</returns>
        public static STORAGE_PREDICT_FAILURE CreateDefault()
        {
            var value = new STORAGE_PREDICT_FAILURE();

            value.VendorSpecific = new byte[512];

            return value;
        }

        #endregion
    }
}
