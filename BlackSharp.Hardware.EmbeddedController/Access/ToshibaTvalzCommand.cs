// SPDX-License-Identifier: MPL-2.0

using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.EmbeddedController.Access
{
    /// <summary>
    /// Represents the 24-byte command buffer exchanged with the Toshiba TVALZ driver.
    /// </summary>
    [StructLayout(LayoutKind.Sequential, Pack = 4)]
    internal struct ToshibaTvalzCommand
    {
        #region Fields

        /// <summary>
        /// Carries the command identifier at byte offset zero.
        /// </summary>
        public uint Command;

        /// <summary>
        /// Carries the function selector at byte offset four.
        /// </summary>
        public uint Function;

        /// <summary>
        /// Carries the returned fan speed in the low word at byte offset eight.
        /// </summary>
        public uint Rpm;

        /// <summary>
        /// Carries the availability flag in the low word at byte offset twelve.
        /// </summary>
        public uint Available;

        /// <summary>
        /// Reserves the DWORD at byte offset sixteen; fan requests leave this field zero.
        /// </summary>
        public uint Reserved;

        /// <summary>
        /// Carries the zero-based fan slot at byte offset twenty.
        /// </summary>
        public uint FanIndex;

        #endregion
    }
}
