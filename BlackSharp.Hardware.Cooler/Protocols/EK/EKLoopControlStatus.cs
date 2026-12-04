// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.Cooler.Protocols.EK
{
    /// <summary>
    /// Provides the EK loop control status implementation used by the hardware monitoring system.
    /// </summary>
    internal sealed class EKLoopControlStatus
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="EKLoopControlStatus"/> class.
        /// </summary>
        public EKLoopControlStatus()
        {
            FansRpm  = new int[4];
            PumpsRpm = new int[2];
        }

        #endregion

        #region Properties

        /// <summary>
        /// Gets or sets the temperature sensor 1 celsius.
        /// </summary>
        public double? TemperatureSensor1Celsius { get; set; }

        /// <summary>
        /// Gets or sets the chip temperature celsius.
        /// </summary>
        public double? ChipTemperatureCelsius { get; set; }

        /// <summary>
        /// Gets or sets the supply voltage.
        /// </summary>
        public double? SupplyVoltage { get; set; }

        /// <summary>
        /// Gets the fans RPM associated with this instance.
        /// </summary>
        public int[] FansRpm { get; }

        /// <summary>
        /// Gets the pumps RPM associated with this instance.
        /// </summary>
        public int[] PumpsRpm { get; }

        /// <summary>
        /// Gets or sets the fault status mask.
        /// </summary>
        public uint FaultStatusMask { get; set; }

        /// <summary>
        /// Gets or sets the fault log mask.
        /// </summary>
        public uint FaultLogMask { get; set; }

        #endregion
    }
}
