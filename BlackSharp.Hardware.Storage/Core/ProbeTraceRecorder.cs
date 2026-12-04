// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Storage.Devices;

namespace BlackSharp.Hardware.Storage.Core
{
    /// <summary>
    /// Provides the probe trace recorder implementation used by the hardware monitoring system.
    /// </summary>
    public static class ProbeTraceRecorder
    {
        #region Public

        /// <summary>
        /// Processes add for the probe trace recorder component.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="message">The message used by the operation.</param>
        public static void Add(StorageDevice device, string message)
        {
            if (device == null || string.IsNullOrWhiteSpace(message))
            {
                return;
            }

            if (device.ProbeTrace == null)
            {
                device.ProbeTrace = new List<string>();
            }

            device.ProbeTrace.Add(message);
        }

        #endregion
    }
}
