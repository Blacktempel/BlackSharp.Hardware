// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Memory.Models;

namespace BlackSharp.Hardware.Memory.Reading
{
    /// <summary>
    /// Provides cached DDR5 PMIC telemetry and round-robin selector state.
    /// </summary>
    internal sealed class PMICTelemetryCache
    {
        #region Properties

        /// <summary>
        /// Gets the cached voltage telemetry by ADC selector.
        /// </summary>
        public Dictionary<byte, MemoryPMICTelemetryData> VoltageTelemetry { get; } = new();

        /// <summary>
        /// Gets or sets the cached total power telemetry.
        /// </summary>
        public MemoryPMICTelemetryData TotalPowerTelemetry { get; set; }

        /// <summary>
        /// Gets or sets the next voltage selector index.
        /// </summary>
        public int NextVoltageSelectorIndex { get; set; }

        #endregion
    }
}
