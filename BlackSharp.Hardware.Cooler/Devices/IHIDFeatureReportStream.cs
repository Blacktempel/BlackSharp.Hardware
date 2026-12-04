// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.Cooler.Devices
{
    /// <summary>
    /// Defines the feature-report capability of a HID data stream.
    /// </summary>
    internal interface IHIDFeatureReportStream
    {
        /// <summary>
        /// Reads a feature report whose identifier is already set in the first byte.
        /// </summary>
        /// <param name="report">The destination for the complete feature report.</param>
        void GetFeature(byte[] report);

        /// <summary>
        /// Sends a complete feature report.
        /// </summary>
        /// <param name="report">The feature report to send.</param>
        void SetFeature(byte[] report);
    }
}
