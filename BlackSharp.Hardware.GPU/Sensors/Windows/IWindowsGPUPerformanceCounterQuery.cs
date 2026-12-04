// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.GPU.Sensors.Windows
{
    /// <summary>
    /// Supplies one family of Windows GPU performance-counter values.
    /// </summary>
    internal interface IWindowsGPUPerformanceCounterQuery : IDisposable
    {
        /// <summary>
        /// Reads the latest values for all current counter instances.
        /// </summary>
        /// <returns>The current counter values.</returns>
        IReadOnlyList<WindowsGPUPerformanceCounterValue> ReadValues();
    }
}
