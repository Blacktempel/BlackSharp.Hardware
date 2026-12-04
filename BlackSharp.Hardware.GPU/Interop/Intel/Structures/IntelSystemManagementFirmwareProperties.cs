// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.GPU.Interop.Intel.Enums;
using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.GPU.Interop.Intel.Structures
{
    /// <summary>
    /// Represents Intel system management firmware properties data exchanged with the underlying platform.
    /// </summary>
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Ansi)]
    internal struct IntelSystemManagementFirmwareProperties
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
        /// Carries the on subdevice value exchanged with the native API.
        /// </summary>
        public byte                               OnSubdevice;

        /// <summary>
        /// Carries the subdevice ID value exchanged with the native API.
        /// </summary>
        public uint                               SubdeviceID;

        /// <summary>
        /// Carries the can control value exchanged with the native API.
        /// </summary>
        public byte                               CanControl;

        /// <summary>
        /// Carries the name value exchanged with the native API.
        /// </summary>
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 64)]
        public string Name;

        /// <summary>
        /// Carries the version value exchanged with the native API.
        /// </summary>
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 64)]
        public string Version;

        #endregion
    }
}
