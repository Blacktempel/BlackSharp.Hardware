// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Display.Models;
using System.Diagnostics;

namespace BlackSharp.Hardware.Display.Monitoring
{
    /// <summary>
    /// Limits opt-in DDC/CI requests while retaining the last values between display refreshes.
    /// </summary>
    internal sealed class DisplayVCPQueryCache
    {
        #region Fields

        /// <summary>
        /// Defines the shortest interval between VCP requests to the same display.
        /// </summary>
        private const int MinimumQueryIntervalSeconds = 60;

        /// <summary>
        /// Stores the last VCP response and monotonic query time for each display.
        /// </summary>
        private readonly Dictionary<string, DisplayVCPQueryResult> _entries = new(StringComparer.OrdinalIgnoreCase);

        #endregion

        #region Internal

        /// <summary>
        /// Applies a recent result to a newly enumerated display, including unsupported features.
        /// </summary>
        /// <param name="display">The display whose values are restored.</param>
        /// <returns><see langword="true"/> when another monitor request is not yet due.</returns>
        internal bool TryApply(DisplayDeviceInfo display)
        {
            lock (_entries)
            {
                if (!_entries.TryGetValue(display.ID, out var entry)
                 || !StringComparer.OrdinalIgnoreCase.Equals(entry.ManufacturerID, display.ManufacturerID)
                 || entry.ProductCode != display.ProductCode
                 || !StringComparer.OrdinalIgnoreCase.Equals(entry.SerialNumber, display.SerialNumber)
                 || HasMinimumQueryIntervalElapsed(entry.Timestamp))
                {
                    return false;
                }

                display.VCPBrightness        = entry.Brightness;
                display.VCPBrightnessMaximum = entry.BrightnessMaximum;
                display.VCPPowerMode         = entry.PowerMode;
                return true;
            }
        }

        /// <summary>
        /// Stores the values obtained by one DDC/CI query attempt.
        /// </summary>
        /// <param name="display">The queried display.</param>
        internal void Store(DisplayDeviceInfo display)
        {
            lock (_entries)
            {
                _entries[display.ID] = new DisplayVCPQueryResult(display);
            }
        }

        /// <summary>
        /// Invalidates values for a disconnected display.
        /// </summary>
        /// <param name="displayID">The stable display identity.</param>
        internal void Remove(string displayID)
        {
            lock (_entries)
            {
                _entries.Remove(displayID);
            }
        }

        #endregion

        #region Private

        /// <summary>
        /// Determines whether another VCP request is due.
        /// </summary>
        /// <param name="timestamp">The timestamp of the previous request.</param>
        /// <returns><see langword="true"/> when the minimum interval has elapsed.</returns>
        private static bool HasMinimumQueryIntervalElapsed(long timestamp)
        {
            return (Stopwatch.GetTimestamp() - timestamp) / (double)Stopwatch.Frequency >= MinimumQueryIntervalSeconds;
        }

        #endregion

        #region Nested types

        /// <summary>
        /// Stores one DDC/CI query result and the identity of the monitor that supplied it.
        /// </summary>
        private sealed class DisplayVCPQueryResult
        {
            #region Constructor

            /// <summary>
            /// Initializes a new instance of the <see cref="DisplayVCPQueryResult"/> class.
            /// </summary>
            /// <param name="display">The display that supplied the VCP values.</param>
            public DisplayVCPQueryResult(DisplayDeviceInfo display)
            {
                Timestamp         = Stopwatch.GetTimestamp();
                ManufacturerID    = display.ManufacturerID;
                ProductCode       = display.ProductCode;
                SerialNumber      = display.SerialNumber;
                Brightness        = display.VCPBrightness;
                BrightnessMaximum = display.VCPBrightnessMaximum;
                PowerMode         = display.VCPPowerMode;
            }

            #endregion

            #region Properties

            /// <summary>
            /// Gets the monotonic timestamp at which the result was obtained.
            /// </summary>
            public long Timestamp { get; }

            /// <summary>
            /// Gets the manufacturer ID reported by the monitor.
            /// </summary>
            public string ManufacturerID { get; }

            /// <summary>
            /// Gets the product code reported by the monitor.
            /// </summary>
            public ushort? ProductCode { get; }

            /// <summary>
            /// Gets the serial number reported by the monitor.
            /// </summary>
            public string SerialNumber { get; }

            /// <summary>
            /// Gets the current VCP brightness value.
            /// </summary>
            public uint? Brightness { get; }

            /// <summary>
            /// Gets the maximum VCP brightness value.
            /// </summary>
            public uint? BrightnessMaximum { get; }

            /// <summary>
            /// Gets the VCP power-mode value.
            /// </summary>
            public uint? PowerMode { get; }

            #endregion
        }

        #endregion
    }
}
