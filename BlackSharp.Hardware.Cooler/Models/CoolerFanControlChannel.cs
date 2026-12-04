// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Numerics;
using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Abstractions.Interfaces;
using BlackSharp.Hardware.Localization;

namespace BlackSharp.Hardware.Cooler.Models
{
    /// <summary>
    /// Provides the cooler fan control channel implementation used by the hardware monitoring system.
    /// </summary>
    public sealed class CoolerFanControlChannel : IFanControl
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="CoolerFanControlChannel"/> class.
        /// </summary>
        /// <param name="id">The stable identifier associated with the target object.</param>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <param name="sensorID">The sensor identifier.</param>
        /// <param name="controlType">The control type used by the operation.</param>
        /// <param name="supportsManualDuty">The supports manual duty used by the operation.</param>
        /// <param name="supportsAutomaticMode">The supports automatic mode used by the operation.</param>
        /// <param name="isWriteRestricted">The is write restricted used by the operation.</param>
        /// <param name="minimumDutyPercent">The minimum duty percent used by the operation.</param>
        /// <param name="writeSafetyNote">The write safety note used by the operation.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="id"/> is <see langword="null"/>.
        /// </exception>
        internal CoolerFanControlChannel(
            string id,
            LocalizedSensorName name,
            string sensorID,
            ControlType controlType,
            bool supportsManualDuty,
            bool supportsAutomaticMode,
            bool isWriteRestricted,
            int minimumDutyPercent,
            string writeSafetyNote)
        {
            ID    = id   ?? throw new ArgumentNullException(nameof(id  ));
            _name = name ?? throw new ArgumentNullException(nameof(name));

            SensorID    = sensorID ?? string.Empty;
            ControlType = controlType;

            _supportsManualDuty    = supportsManualDuty;
            _supportsAutomaticMode = supportsAutomaticMode;

            IsWriteRestricted  = isWriteRestricted;

            // Clamp protocol metadata before it becomes a UI constraint.
            MinimumDutyPercent = MathEx.Clamp(minimumDutyPercent, 0, 100);
            WriteSafetyNote    = writeSafetyNote ?? string.Empty;

            var supportedModes = new List<FanControlMode>();

            if (supportsManualDuty)
            {
                supportedModes.Add(FanControlMode.ManualDuty);
            }

            if (supportsAutomaticMode)
            {
                supportedModes.Add(FanControlMode.Automatic);
            }

            // Restricted channels remain observable but intentionally advertise no executable write modes.
            SupportedModes = isWriteRestricted ? Array.Empty<FanControlMode>() : supportedModes.ToArray();
        }

        #endregion

        #region Fields

        /// <summary>
        /// Stores the name state associated with this instance.
        /// </summary>
        private readonly LocalizedSensorName _name;

        /// <summary>
        /// Stores the supports automatic mode state associated with this instance.
        /// </summary>
        private readonly bool                _supportsAutomaticMode;

        /// <summary>
        /// Stores the supports manual duty state associated with this instance.
        /// </summary>
        private readonly bool                _supportsManualDuty;

        #endregion

        #region Properties

        /// <inheritdoc/>
        public string ID { get; }

        /// <inheritdoc/>
        public string Name => _name.Text;

        /// <inheritdoc/>
        public ControlType ControlType { get; }

        /// <inheritdoc/>
        public bool CanWrite => CanSetManualDuty || CanSetAutomaticMode;

        /// <inheritdoc/>
        public bool IsWriteRestricted { get; }

        /// <inheritdoc/>
        public string WriteSafetyNote { get; }

        /// <inheritdoc/>
        public string SensorID { get; }

        /// <summary>
        /// Gets the minimum duty percent.
        /// </summary>
        public int MinimumDutyPercent { get; }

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
