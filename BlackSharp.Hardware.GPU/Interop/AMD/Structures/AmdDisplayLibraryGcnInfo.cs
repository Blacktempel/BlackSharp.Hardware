// SPDX-License-Identifier: MPL-2.0

using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.GPU.Interop.AMD.Structures
{
    /// <summary>
    /// Represents AMD display library gcn info data exchanged with the underlying platform.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    internal struct AmdDisplayLibraryGcnInfo
    {
        #region Fields

        /// <summary>
        /// Defines the expected size of cu count.
        /// </summary>
        public int CuCount;

        /// <summary>
        /// Defines the expected size of tex count.
        /// </summary>
        public int TexCount;

        /// <summary>
        /// Defines the expected size of rop count.
        /// </summary>
        public int RopCount;

        /// <summary>
        /// Carries the family ID value exchanged with the native API.
        /// </summary>
        public int FamilyID;

        /// <summary>
        /// Carries the revision ID value exchanged with the native API.
        /// </summary>
        public int RevisionID;

        #endregion
    }
}
