// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.GPU.Models
{
    /// <summary>
    /// Provides the GPU registry data implementation used by the hardware monitoring system.
    /// </summary>
    public sealed class GPURegistryData
    {
        #region Properties

        /// <summary>
        /// Gets or sets the adapter string.
        /// </summary>
        public string AdapterString { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the BIOS string.
        /// </summary>
        public string BiosString { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the chip type.
        /// </summary>
        public string ChipType { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the dac type.
        /// </summary>
        public string DacType { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the memory size bytes.
        /// </summary>
        public ulong? MemorySizeBytes { get; set; }

        #endregion
    }
}
