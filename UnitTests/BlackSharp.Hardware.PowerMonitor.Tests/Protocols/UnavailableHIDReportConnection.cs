// SPDX-License-Identifier: MPL-2.0

using BlackSharp.IO.HID;

namespace BlackSharp.Hardware.PowerMonitor.Tests.Protocols
{
    /// <summary>
    /// Supplies HID report sizes and simulates an unavailable device stream.
    /// </summary>
    internal sealed class UnavailableHIDReportConnection : IHIDReportConnection
    {
        #region Constructor

        /// <summary>
        /// Sets the report sizes exposed by the fixture.
        /// </summary>
        /// <param name="inputReportLength">The input report size in bytes.</param>
        /// <param name="outputReportLength">The output report size in bytes.</param>
        public UnavailableHIDReportConnection(int inputReportLength, int outputReportLength)
        {
            InputReportLength  = inputReportLength;
            OutputReportLength = outputReportLength;
        }

        #endregion

        #region Properties

        /// <inheritdoc/>
        public int InputReportLength { get; }

        /// <inheritdoc/>
        public int OutputReportLength { get; }

        #endregion

        #region Public

        /// <inheritdoc/>
        public bool TryOpenStream(out Stream stream)
        {
            stream = null;

            return false;
        }

        #endregion
    }
}
