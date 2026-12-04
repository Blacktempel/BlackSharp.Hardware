// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.FanControl.Models
{
    /// <summary>
    /// Provides the mainboard fan control register implementation used by the hardware monitoring system.
    /// </summary>
    public sealed class MainboardFanControlRegister
    {
        #region Properties

        /// <summary>
        /// Gets or sets the name.
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the value name.
        /// </summary>
        public string ValueName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the register.
        /// </summary>
        public ushort Register { get; set; }

        /// <summary>
        /// Gets or sets the raw value.
        /// </summary>
        public byte? RawValue { get; set; }

        /// <summary>
        /// Gets or sets the value percent.
        /// </summary>
        public double? ValuePercent { get; set; }

        /// <summary>
        /// Gets or sets the value celsius.
        /// </summary>
        public double? ValueCelsius { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether write can be performed.
        /// </summary>
        public bool CanWrite { get; set; }

        #endregion
    }
}
