// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Abstractions.Interfaces;
using BlackSharp.Hardware.Localization;

namespace BlackSharp.Hardware.PowerMonitor.Models
{
    /// <summary>
    /// Provides the power monitor fan control channel implementation used by the hardware monitoring system.
    /// </summary>
    public sealed class PowerMonitorFanControlChannel : IFanControl
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="PowerMonitorFanControlChannel"/> class.
        /// </summary>
        /// <param name="id">The stable identifier associated with the target object.</param>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <param name="sensorID">The sensor identifier.</param>
        /// <param name="supportsManualDuty">The supports manual duty used by the operation.</param>
        /// <param name="supportsAutomaticMode">The supports automatic mode used by the operation.</param>
        /// <param name="isWriteRestricted">The is write restricted used by the operation.</param>
        /// <param name="writeSafetyNote">The write safety note used by the operation.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="id"/> is <see langword="null"/>.
        /// </exception>
        internal PowerMonitorFanControlChannel(
            string id,
            LocalizedSensorName name,
            string sensorID,
            bool supportsManualDuty,
            bool supportsAutomaticMode,
            bool isWriteRestricted,
            string writeSafetyNote)
        {
            ID = id ?? throw new ArgumentNullException(nameof(id));

            SensorID = sensorID ?? string.Empty;

            _name = name ?? throw new ArgumentNullException(nameof(name));

            _supportsManualDuty    = supportsManualDuty;
            _supportsAutomaticMode = supportsAutomaticMode;

            IsWriteRestricted = isWriteRestricted;
            WriteSafetyNote   = writeSafetyNote ?? string.Empty;

            var supportedModes = new List<FanControlMode>();

            // Build the hardware capability list before the provider-level write restriction is applied.
            if (supportsManualDuty)
            {
                supportedModes.Add(FanControlMode.ManualDuty);
            }

            if (supportsAutomaticMode)
            {
                supportedModes.Add(FanControlMode.Automatic);
            }

            SupportedModes = isWriteRestricted
                ? Array.Empty<FanControlMode>()
                : supportedModes.ToArray();
        }

        #endregion

        #region Fields

        /// <summary>
        /// Stores the name state associated with this instance.
        /// </summary>
        private readonly LocalizedSensorName _name;

        /// <summary>
        /// Stores the supports manual duty state associated with this instance.
        /// </summary>
        private readonly bool                _supportsManualDuty;

        /// <summary>
        /// Stores the supports automatic mode state associated with this instance.
        /// </summary>
        private readonly bool                _supportsAutomaticMode;

        #endregion

        #region Properties

        /// <inheritdoc/>
        public string ID { get; }

        /// <inheritdoc/>
        public string Name => _name.Text;

        /// <inheritdoc/>
        public ControlType ControlType => ControlType.Fan;

        /// <inheritdoc/>
        public bool CanWrite => CanSetManualDuty || CanSetAutomaticMode;

        /// <inheritdoc/>
        public bool IsWriteRestricted { get; }

        /// <inheritdoc/>
        public string WriteSafetyNote { get; }

        /// <inheritdoc/>
        public string SensorID { get; }

        /// <inheritdoc/>
        public double? CurrentDutyPercent { get; internal set; }

        /// <inheritdoc/>
        public double? ManualDutyPercent => null;

        /// <inheritdoc/>
        public FanControlMode CurrentMode { get; internal set; } = FanControlMode.Unknown;

        /// <inheritdoc/>
        public IReadOnlyList<FanControlMode> SupportedModes { get; }

        /// <inheritdoc/>
        public bool CanSetManualDuty => !IsWriteRestricted && _supportsManualDuty;

        /// <inheritdoc/>
        public bool CanSetAutomaticMode => !IsWriteRestricted && _supportsAutomaticMode;

        /// <inheritdoc/>
        public bool CanSetCurvePoints => false;

        /// <inheritdoc/>
        public bool CanSetConfiguration => false;

        #endregion
    }
}
