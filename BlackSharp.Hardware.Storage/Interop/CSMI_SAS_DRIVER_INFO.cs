// SPDX-License-Identifier: MPL-2.0

using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.Storage.Interop
{
    /// <summary>
    /// Represents CSMI SAS DRIVER INFO data exchanged with the underlying platform.
    /// </summary>
    public struct CSMI_SAS_DRIVER_INFO
    {
        #region Fields

        /// <summary>
        /// Stores the known sz name entries used by this component.
        /// </summary>
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 81)]
        public byte[] szName;

        /// <summary>
        /// Stores the known sz description entries used by this component.
        /// </summary>
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 81)]
        public byte[] szDescription;

        /// <summary>
        /// Carries the us major revision value exchanged with the native API.
        /// </summary>
        public ushort usMajorRevision;

        /// <summary>
        /// Carries the us minor revision value exchanged with the native API.
        /// </summary>
        public ushort usMinorRevision;

        /// <summary>
        /// Carries the us build revision value exchanged with the native API.
        /// </summary>
        public ushort usBuildRevision;

        /// <summary>
        /// Carries the us release revision value exchanged with the native API.
        /// </summary>
        public ushort usReleaseRevision;

        /// <summary>
        /// Carries the us CSMI major revision value exchanged with the native API.
        /// </summary>
        public ushort usCSMIMajorRevision;

        /// <summary>
        /// Carries the us CSMI minor revision value exchanged with the native API.
        /// </summary>
        public ushort usCSMIMinorRevision;

        #endregion

        #region Public

        /// <summary>
        /// Creates default.
        /// </summary>
        /// <returns>A new default instance.</returns>
        public static CSMI_SAS_DRIVER_INFO CreateDefault()
        {
            var value = new CSMI_SAS_DRIVER_INFO();

            value.szName        = new byte[81];
            value.szDescription = new byte[81];

            return value;
        }

        #endregion
    }
}
