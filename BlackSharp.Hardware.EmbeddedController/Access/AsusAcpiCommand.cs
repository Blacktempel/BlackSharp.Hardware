// SPDX-License-Identifier: MPL-2.0

using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.EmbeddedController.Access
{
    /// <summary>
    /// Represents ASUS ACPI command data.
    /// </summary>
    [StructLayout(LayoutKind.Sequential, Pack = 4)]
    internal struct AsusAcpiCommand
    {
        #region Fields

        /// <summary>
        /// Carries the command value exchanged with the native API.
        /// </summary>
        public ulong Command;

        /// <summary>
        /// Carries the argument value exchanged with the native API.
        /// </summary>
        public uint  Argument;

        /// <summary>
        /// Carries the reserved value exchanged with the native API.
        /// </summary>
        public uint  Reserved;

        #endregion
    }
}
