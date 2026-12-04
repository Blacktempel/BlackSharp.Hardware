// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Extensions;
using BlackSharp.Hardware.Abstractions;
using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Abstractions.Interfaces;
using BlackSharp.Hardware.Abstractions.Models;
using BlackSharp.Hardware.Abstractions.Units;
using BlackSharp.Hardware.Localization;
using BlackSharp.Hardware.PSU.Enums;
using BlackSharp.Hardware.PSU.Models;

namespace BlackSharp.Hardware.PSU.Devices
{
    /// <summary>
    /// Provides a base implementation for PSU device.
    /// </summary>
    internal abstract class PSUDeviceBase :
        HardwareDeviceBase<PSUProtocol>,
        IPSUDevice
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="PSUDeviceBase"/> class.
        /// </summary>
        /// <param name="id">The stable identifier associated with the target object.</param>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <param name="manufacturer">The manufacturer used by the operation.</param>
        /// <param name="model">The model used by the operation.</param>
        /// <param name="serialNumber">The serial number used by the operation.</param>
        /// <param name="protocol">The protocol used by the operation.</param>
        protected PSUDeviceBase(
            string id,
            string name,
            string manufacturer,
            string model,
            string serialNumber,
            PSUProtocol protocol)
            : base(id, name, manufacturer, model, serialNumber, HardwareType.PSU, protocol)
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Stores the sensors state associated with this instance.
        /// </summary>
        private readonly SensorRegistry<PSUSensor>  _sensors     = new();
        private readonly List<PSUFanControlChannel> _fanControls = new();

        #endregion

        #region Properties

        /// <inheritdoc/>
        public override IReadOnlyList<ISensor> Sensors => _sensors.Sensors;

        /// <inheritdoc/>
        public IReadOnlyList<PSUFanControlChannel> FanControls => _fanControls;

        #endregion

        #region Public

        /// <inheritdoc/>
        public abstract override bool Refresh();

        /// <inheritdoc/>
        public virtual bool TrySetManualFanDutyPercent(PSUFanControlChannel control, int dutyPercent)
        {
            return false;
        }

        /// <inheritdoc/>
        public virtual bool TrySetFanControlMode(PSUFanControlChannel control, FanControlMode mode)
        {
            return false;
        }

        /// <inheritdoc/>
        public virtual bool TrySetAutomaticFanControl(PSUFanControlChannel control)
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
        protected PSUSensor AddSensor(string localID, LocalizedSensorName name, SensorType sensorType, string unit)
        {
            var sensorID = HardwareIDUtilities.CombineSegments(ID, localID);
            var sensor   = new PSUSensor(sensorID, name, sensorType, unit);

            return _sensors.Add(localID, sensor);
        }

        /// <summary>
        /// Adds rail sensors.
        /// </summary>
        /// <param name="localID">The local identifier.</param>
        /// <param name="name">The human-readable name associated with the target object.</param>
        protected void AddRailSensors(string localID, string name)
        {
            AddSensor(localID + "Voltage", new LocalizedSensorName(SensorNameKey.RailVoltage, name), SensorType.Voltage, HardwareUnits.Volts  );
            AddSensor(localID + "Current", new LocalizedSensorName(SensorNameKey.RailCurrent, name), SensorType.Current, HardwareUnits.Amperes);
            AddSensor(localID + "Power"  , new LocalizedSensorName(SensorNameKey.RailPower  , name), SensorType.Power  , HardwareUnits.Watts  );
        }

        /// <summary>
        /// Adds fan control.
        /// </summary>
        /// <param name="localID">The local identifier.</param>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <param name="sensorID">The sensor identifier.</param>
        /// <param name="enableWrites">The enable writes used by the operation.</param>
        /// <param name="zeroRPMDutyThresholdPercent">The zero RPM duty threshold percent used by the operation.</param>
        /// <param name="enabledSafetyNote">The enabled safety note used by the operation.</param>
        /// <returns>The value produced by add fan control.</returns>
        protected PSUFanControlChannel AddFanControl(
            string localID,
            LocalizedSensorName name,
            string sensorID,
            bool enableWrites,
            int zeroRPMDutyThresholdPercent,
            string enabledSafetyNote)
        {
            var disabledSafetyNote = "Fan-control writes are disabled by PSUHardwareProviderOptions.";

            var control = new PSUFanControlChannel(
                HardwareIDUtilities.CombineSegments(ID, localID),
                name,
                sensorID,
                true,
                true,
                !enableWrites,
                zeroRPMDutyThresholdPercent,
                enableWrites ? enabledSafetyNote : disabledSafetyNote + " " + enabledSafetyNote);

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
        protected bool IsFanControl(PSUFanControlChannel control)
        {
            return _fanControls.IndexOfReference(control) >= 0;
        }

        /// <summary>
        /// Updates sensor metadata.
        /// </summary>
        /// <param name="localID">The local identifier.</param>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <param name="sensorType">The sensor type used by the operation.</param>
        /// <param name="unit">The unit used by the operation.</param>
        protected void UpdateSensorMetadata(string localID, string name, SensorType sensorType, string unit)
        {
            if (!_sensors.TryGet(localID, out var sensor))
            {
                return;
            }

            sensor.Name       = name ?? sensor.Name;
            sensor.SensorType = sensorType;
            sensor.Unit       = unit ?? string.Empty;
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

        /// <summary>
        /// Updates rail sensor values.
        /// </summary>
        /// <param name="localID">The local identifier.</param>
        /// <param name="voltage">The voltage used by the operation.</param>
        /// <param name="current">The current used by the operation.</param>
        protected void SetRailSensorValues(string localID, double? voltage, double? current)
        {
            SetSensorValue(localID + "Voltage", voltage);
            SetSensorValue(localID + "Current", current);
            SetSensorValue(
                localID + "Power",
                voltage.HasValue && current.HasValue
                    ? voltage.Value * current.Value
                    : (double?)null);
        }

        #endregion
    }
}
