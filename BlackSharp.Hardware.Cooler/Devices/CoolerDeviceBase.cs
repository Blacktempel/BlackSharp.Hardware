// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Extensions;
using BlackSharp.Hardware.Abstractions;
using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Abstractions.Interfaces;
using BlackSharp.Hardware.Abstractions.Models;
using BlackSharp.Hardware.Cooler.Models;
using BlackSharp.Hardware.Localization;

namespace BlackSharp.Hardware.Cooler.Devices
{
    /// <summary>
    /// Provides a base implementation for cooler device.
    /// </summary>
    internal abstract class CoolerDeviceBase :
        HardwareDeviceBase<CoolerProtocol>,
        ICoolerDevice
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="CoolerDeviceBase"/> class.
        /// </summary>
        /// <param name="id">The stable identifier associated with the target object.</param>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <param name="manufacturer">The manufacturer used by the operation.</param>
        /// <param name="model">The model used by the operation.</param>
        /// <param name="serialNumber">The serial number used by the operation.</param>
        /// <param name="protocol">The protocol used by the operation.</param>
        protected CoolerDeviceBase(
            string id,
            string name,
            string manufacturer,
            string model,
            string serialNumber,
            CoolerProtocol protocol)
            : base(id, name, manufacturer, model, serialNumber, HardwareType.Cooling, protocol)
        {
        }

        #endregion

        #region Fields

        private readonly List<CoolerFanControlChannel> _fanControls = new();

        /// <summary>
        /// Stores the sensors state associated with this instance.
        /// </summary>
        private readonly SensorRegistry<CoolerSensor>  _sensors     = new();

        #endregion

        #region Properties

        /// <inheritdoc/>
        public override IReadOnlyList<ISensor> Sensors => _sensors.Sensors;

        /// <inheritdoc/>
        public IReadOnlyList<CoolerFanControlChannel> FanControls => _fanControls;

        #endregion

        #region Public

        /// <inheritdoc/>
        public abstract override bool Refresh();

        /// <inheritdoc/>
        public virtual bool TrySetManualFanDutyPercent(CoolerFanControlChannel control, int dutyPercent)
        {
            return false;
        }

        /// <inheritdoc/>
        public virtual bool TrySetFanControlMode(CoolerFanControlChannel control, FanControlMode mode)
        {
            if (mode == FanControlMode.Automatic)
            {
                return TrySetAutomaticFanControl(control);
            }

            if (mode == FanControlMode.ManualDuty
             && control != null
             && control.CurrentDutyPercent.HasValue)
            {
                return TrySetManualFanDutyPercent(control, (int)Math.Round(control.CurrentDutyPercent.Value));
            }

            return false;
        }

        /// <inheritdoc/>
        public virtual bool TrySetAutomaticFanControl(CoolerFanControlChannel control)
        {
            return false;
        }

        #endregion

        #region Protected

        /// <summary>
        /// Adds sensor.
        /// </summary>
        /// <param name="localID">The local identifier.</param>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <param name="sensorType">The sensor type used by the operation.</param>
        /// <param name="unit">The unit used by the operation.</param>
        /// <returns>The value produced by add sensor.</returns>
        protected CoolerSensor AddSensor(string localID, LocalizedSensorName name, SensorType sensorType, string unit)
        {
            var sensorID = HardwareIDUtilities.CombineSegments(ID, localID);
            var sensor   = new CoolerSensor(sensorID, name, sensorType, unit);

            return _sensors.Add(localID, sensor);
        }

        /// <summary>
        /// Adds fan control.
        /// </summary>
        /// <param name="localID">The local identifier.</param>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <param name="sensorID">The sensor identifier.</param>
        /// <param name="controlType">The control type used by the operation.</param>
        /// <param name="supportsManualDuty">The supports manual duty used by the operation.</param>
        /// <param name="supportsAutomaticMode">The supports automatic mode used by the operation.</param>
        /// <param name="enableWrites">The enable writes used by the operation.</param>
        /// <param name="minimumDutyPercent">The minimum duty percent used by the operation.</param>
        /// <param name="enabledSafetyNote">The enabled safety note used by the operation.</param>
        /// <returns>The value produced by add fan control.</returns>
        protected CoolerFanControlChannel AddFanControl(
            string localID,
            LocalizedSensorName name,
            string sensorID,
            ControlType controlType,
            bool supportsManualDuty,
            bool supportsAutomaticMode,
            bool enableWrites,
            int minimumDutyPercent,
            string enabledSafetyNote)
        {
            var disabledSafetyNote = HardwareTextTranslation.GetText(HardwareTextKey.FanControlWritesDisabledByOptions);

            var control = new CoolerFanControlChannel(
                HardwareIDUtilities.CombineSegments(ID, localID),
                name,
                sensorID,
                controlType,
                supportsManualDuty,
                supportsAutomaticMode,
                !enableWrites,
                minimumDutyPercent,
                enableWrites ? enabledSafetyNote : disabledSafetyNote + " " + enabledSafetyNote);

            _fanControls.Add(control);

            return control;
        }

        /// <summary>
        /// Adds read only fan control.
        /// </summary>
        /// <param name="localID">The local identifier.</param>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <param name="sensorID">The sensor identifier.</param>
        /// <param name="controlType">The control type used by the operation.</param>
        /// <returns>The value produced by add read only fan control.</returns>
        protected CoolerFanControlChannel AddReadOnlyFanControl(
            string localID,
            LocalizedSensorName name,
            string sensorID,
            ControlType controlType)
        {
            var control = new CoolerFanControlChannel(
                HardwareIDUtilities.CombineSegments(ID, localID),
                name,
                sensorID,
                controlType,
                false,
                false,
                true,
                0,
                HardwareTextTranslation.GetText(HardwareTextKey.FanControlWritesUnavailable));

            _fanControls.Add(control);

            return control;
        }

        /// <summary>
        /// Clears sensor values.
        /// </summary>
        protected void ClearSensorValues()
        {
            _sensors.ForEach(sensor => sensor.Value = null);
        }

        /// <summary>
        /// Determines whether fan control.
        /// </summary>
        /// <param name="control">The control used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        protected bool IsFanControl(CoolerFanControlChannel control)
        {
            return _fanControls.IndexOfReference(control) >= 0;
        }

        /// <summary>
        /// Processes clamp duty for the cooler device component.
        /// </summary>
        /// <param name="value">The value to use for clamp duty.</param>
        /// <param name="minimum">The minimum used by the operation.</param>
        /// <returns>The value produced by clamp duty.</returns>
        protected static int ClampDuty(int value, int minimum)
        {
            if (value < minimum)
            {
                return minimum;
            }

            if (value > 100)
            {
                return 100;
            }

            return value;
        }

        /// <summary>
        /// Updates sensor value.
        /// </summary>
        /// <param name="localID">The local identifier.</param>
        /// <param name="value">The value to use for set sensor value.</param>
        protected void SetSensorValue(string localID, double? value)
        {
            if (!_sensors.TryGet(localID, out var sensor))
            {
                return;
            }

            sensor.Value = SensorValueUtilities.NormalizeFinite(value);
        }

        #endregion
    }
}
