// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.GPU.Interop.Intel.Enums;
using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.GPU.Interop.Intel.Structures
{
    /// <summary>
    /// Represents Intel system management engine properties data exchanged with the underlying platform.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    internal struct IntelSystemManagementEngineProperties
    {
        #region Fields

        /// <summary>
        /// Carries the stype value exchanged with the native API.
        /// </summary>
        public IntelSystemManagementStructureType Stype;

        /// <summary>
        /// Carries the P next value exchanged with the native API.
        /// </summary>
        public IntPtr                             PNext;

        /// <summary>
        /// Carries the type value exchanged with the native API.
        /// </summary>
        public IntelSystemManagementEngineGroup   Type;

        /// <summary>
        /// Carries the on subdevice value exchanged with the native API.
        /// </summary>
        public byte                               OnSubdevice;

        /// <summary>
        /// Carries the subdevice ID value exchanged with the native API.
        /// </summary>
        public uint                               SubdeviceID;

        #endregion
    }
}
