// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.GPU.Models
{
    /// <summary>
    /// Provides the GPU fan sensor snapshot implementation used by the hardware monitoring system.
    /// </summary>
    public sealed class GPUFanSensorSnapshot
    {
        #region Properties

        /// <summary>
        /// Gets or sets the RPM.
        /// </summary>
        public double? Rpm { get; set; }

        /// <summary>
        /// Gets or sets the duty.
        /// </summary>
        public double? Duty { get; set; }

        /// <summary>
        /// Gets a value indicating whether this instance has any value.
        /// </summary>
        public bool HasAnyValue =>
            Rpm.HasValue
         || Duty.HasValue;

        #endregion
    }
}
