// SPDX-License-Identifier: MPL-2.0

using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.Storage.Interop
{
    /// <summary>
    /// Represents CSMI SAS PHY INFO data exchanged with the underlying platform.
    /// </summary>
    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    public struct CSMI_SAS_PHY_INFO
    {
        #region Fields

        /// <summary>
        /// Carries the b number of phys value exchanged with the native API.
        /// </summary>
        public byte                  bNumberOfPhys;

        /// <summary>
        /// Stores the known b reserved entries used by this component.
        /// </summary>
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 3)]
        public byte[]                bReserved;

        /// <summary>
        /// Stores the known phy entries used by this component.
        /// </summary>
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 32)]
        public CSMI_SAS_PHY_ENTITY[] Phy;

        #endregion

        #region Public

        /// <summary>
        /// Creates default.
        /// </summary>
        /// <returns>A new default instance.</returns>
        public static CSMI_SAS_PHY_INFO CreateDefault()
        {
            var value = new CSMI_SAS_PHY_INFO();

            value.bReserved = new byte[3];
            value.Phy       = new CSMI_SAS_PHY_ENTITY[32];

            for (int i = 0; i < value.Phy.Length; ++i)
            {
                value.Phy[i] = CSMI_SAS_PHY_ENTITY.CreateDefault();
            }

            return value;
        }

        #endregion
    }
}
