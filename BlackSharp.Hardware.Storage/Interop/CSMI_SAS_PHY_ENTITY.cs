// SPDX-License-Identifier: MPL-2.0

using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.Storage.Interop
{
    /// <summary>
    /// Represents CSMI SAS PHY ENTITY data exchanged with the underlying platform.
    /// </summary>
    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    public struct CSMI_SAS_PHY_ENTITY
    {
        #region Fields

        /// <summary>
        /// Carries the identify value exchanged with the native API.
        /// </summary>
        public CSMI_SAS_IDENTIFY Identify;

        /// <summary>
        /// Carries the b port identifier value exchanged with the native API.
        /// </summary>
        public byte bPortIdentifier;

        /// <summary>
        /// Carries the b negotiated link rate value exchanged with the native API.
        /// </summary>
        public byte bNegotiatedLinkRate;

        /// <summary>
        /// Carries the b minimum link rate value exchanged with the native API.
        /// </summary>
        public byte bMinimumLinkRate;

        /// <summary>
        /// Carries the b maximum link rate value exchanged with the native API.
        /// </summary>
        public byte bMaximumLinkRate;

        /// <summary>
        /// Defines the expected size of b phy change count.
        /// </summary>
        public byte bPhyChangeCount;

        /// <summary>
        /// Carries the b auto discover value exchanged with the native API.
        /// </summary>
        public byte bAutoDiscover;

        /// <summary>
        /// Carries the b phy features value exchanged with the native API.
        /// </summary>
        public byte bPhyFeatures;

        /// <summary>
        /// Carries the b reserved value exchanged with the native API.
        /// </summary>
        public byte bReserved;

        /// <summary>
        /// Carries the attached value exchanged with the native API.
        /// </summary>
        public CSMI_SAS_IDENTIFY Attached;

        #endregion

        #region Public

        /// <summary>
        /// Creates default.
        /// </summary>
        /// <returns>A new default instance.</returns>
        public static CSMI_SAS_PHY_ENTITY CreateDefault()
        {
            var value = new CSMI_SAS_PHY_ENTITY();

            value.Identify = CSMI_SAS_IDENTIFY.CreateDefault();
            value.Attached = CSMI_SAS_IDENTIFY.CreateDefault();

            return value;
        }

        #endregion
    }
}
