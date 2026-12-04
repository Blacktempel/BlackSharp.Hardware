// SPDX-License-Identifier: MPL-2.0

using BlackSharp.IO.HID;

namespace BlackSharp.Hardware.Battery.Devices.Logitech
{
    /// <summary>
    /// Shares one HID stream among battery devices addressed through the same Logitech receiver.
    /// </summary>
    internal sealed class LogitechHidConnection
    {
        #region Constructor

        /// <summary>
        /// Initializes a receiver connection owned initially by the discovery operation.
        /// </summary>
        /// <param name="stream">The opened HID stream.</param>
        internal LogitechHidConnection(HIDStream stream)
            : this(stream, stream?.Device.MaximumInputReportLength ?? 0, stream?.Device.MaximumOutputReportLength ?? 0)
        {
        }

        /// <summary>
        /// Initializes a report connection with explicit HID framing and a replaceable byte-stream transport.
        /// </summary>
        /// <param name="stream">The readable and writable report stream.</param>
        /// <param name="maximumInputReportLength">The largest input report accepted by the interface.</param>
        /// <param name="maximumOutputReportLength">The largest output report accepted by the interface.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="stream"/> is null.</exception>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when report lengths cannot carry a short HID++ report.</exception>
        internal LogitechHidConnection(Stream stream, int maximumInputReportLength, int maximumOutputReportLength)
        {
            Stream = stream ?? throw new ArgumentNullException(nameof(stream));

            if (maximumInputReportLength < 7)
            {
                throw new ArgumentOutOfRangeException(nameof(maximumInputReportLength));
            }

            if (maximumOutputReportLength < 7)
            {
                throw new ArgumentOutOfRangeException(nameof(maximumOutputReportLength));
            }

            MaximumInputReportLength  = maximumInputReportLength;
            MaximumOutputReportLength = maximumOutputReportLength;
        }

        #endregion

        #region Fields

        /// <summary>
        /// Counts the discovery owner and all live battery wrappers.
        /// </summary>
        private int _references = 1;

        #endregion

        #region Properties

        /// <summary>
        /// Gets the synchronization object for serial HID++ transactions and disposal.
        /// </summary>
        internal object SyncRoot { get; } = new();

        /// <summary>
        /// Gets the shared HID report stream.
        /// </summary>
        internal Stream Stream { get; }

        /// <summary>
        /// Gets the input-buffer size required by this HID interface.
        /// </summary>
        internal int MaximumInputReportLength { get; }

        /// <summary>
        /// Gets the largest output report supported by this HID interface.
        /// </summary>
        internal int MaximumOutputReportLength { get; }

        #endregion

        #region Internal

        /// <summary>
        /// Sends one complete HID++ report through the shared transport.
        /// </summary>
        /// <param name="report">The report including its HID report identifier.</param>
        internal void WriteReport(byte[] report)
        {
            Stream.Write(report, 0, report.Length);
        }

        /// <summary>
        /// Adds one battery wrapper as a connection owner.
        /// </summary>
        internal void AddReference()
        {
            lock (SyncRoot)
            {
                ++_references;
            }
        }

        /// <summary>
        /// Releases an owner and closes the stream after the last owner leaves.
        /// </summary>
        internal void ReleaseReference()
        {
            lock (SyncRoot)
            {
                if (--_references == 0)
                {
                    Stream.Dispose();
                }
            }
        }

        #endregion
    }
}
