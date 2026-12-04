// SPDX-License-Identifier: MPL-2.0

using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.Display.Interop.Windows.Structures
{
    /// <summary>
    /// Represents monitor timing report data exchanged with the underlying platform.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    internal struct MonitorTimingReport
    {
        #region Fields

        /// <summary>
        /// Carries the horizontal frequency hz value exchanged with the native API.
        /// </summary>
        public uint HorizontalFrequencyHz;

        /// <summary>
        /// Carries the vertical frequency hz value exchanged with the native API.
        /// </summary>
        public uint VerticalFrequencyHz;

        /// <summary>
        /// Carries the timing status value exchanged with the native API.
        /// </summary>
        public byte TimingStatus;

        #endregion
    }
}
