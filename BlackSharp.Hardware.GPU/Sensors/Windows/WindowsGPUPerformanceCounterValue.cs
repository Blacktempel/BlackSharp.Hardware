// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.GPU.Sensors.Windows
{
    /// <summary>
    /// Represents Windows GPU performance counter value data.
    /// </summary>
    internal readonly struct WindowsGPUPerformanceCounterValue
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="WindowsGPUPerformanceCounterValue"/> class.
        /// </summary>
        /// <param name="instanceName">The instance name used by the operation.</param>
        /// <param name="value">The value to use for Windows GPU performance counter value.</param>
        public WindowsGPUPerformanceCounterValue(string instanceName, double value)
        {
            InstanceName = instanceName ?? string.Empty;
            Value        = value;
        }

        #endregion

        #region Properties

        /// <summary>
        /// Gets the instance name.
        /// </summary>
        public string InstanceName { get; }

        /// <summary>
        /// Gets the value.
        /// </summary>
        public double Value { get; }

        #endregion
    }
}
