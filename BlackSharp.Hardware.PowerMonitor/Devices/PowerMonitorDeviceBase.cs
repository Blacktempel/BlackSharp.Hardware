// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Extensions;
using BlackSharp.Hardware.Abstractions;
using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Abstractions.Interfaces;
using BlackSharp.Hardware.Abstractions.Models;
using BlackSharp.Hardware.Localization;
using BlackSharp.Hardware.PowerMonitor.Enums;
using BlackSharp.Hardware.PowerMonitor.Models;

namespace BlackSharp.Hardware.PowerMonitor.Devices
{
    /// <summary>
    /// Provides a base implementation for power monitor device.
    /// </summary>
    internal abstract class PowerMonitorDeviceBase :
        HardwareDeviceBase<PowerMonitorProtocol>,
        IPowerMonitorDevice
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="PowerMonitorDeviceBase"/> class.
        /// </summary>
        /// <param name="id">The stable identifier associated with the target object.</param>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <param name="manufacturer">The manufacturer used by the operation.</param>
        /// <param name="model">The model used by the operation.</param>
        /// <param name="serialNumber">The serial number used by the operation.</param>
        /// <param name="protocol">The protocol used by the operation.</param>
        protected PowerMonitorDeviceBase(
            string id,
            string name,
            string manufacturer,
            string model,
            string serialNumber,
            PowerMonitorProtocol protocol)
            : base(id, name, manufacturer, model, serialNumber, HardwareType.PowerMonitor, protocol)
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Stores the sensors state associated with this instance.
        /// </summary>
        private readonly SensorRegistry<PowerMonitorSensor>  _sensors     = new();
        private readonly List<PowerMonitorFanControlChannel> _fanControls = new();

        #endregion

        #region Properties

        /// <inheritdoc/>
        public override IReadOnlyList<ISensor> Sensors => _sensors.Sensors;

        /// <inheritdoc/>
        public IReadOnlyList<PowerMonitorFanControlChannel> FanControls => _fanControls;

        #endregion

        #region Public

        /// <inheritdoc/>
        public abstract override bool Refresh();

        /// <inheritdoc/>
        public virtual bool TrySetManualFanDutyPercent(PowerMonitorFanControlChannel control, int dutyPercent)
        {
            return false;
        }

        /// <inheritdoc/>
        public virtual bool TrySetFanControlMode(PowerMonitorFanControlChannel control, FanControlMode mode)
        {
            if (!IsFanControl(control))
            {
                return false;
            }

            // Route the common mode request through the protocol-specific write operation.
            switch (mode)
            {
                case FanControlMode.ManualDuty:
                    return TrySetManualFanDutyPercent(control, (int)Math.Round(control.CurrentDutyPercent ?? 100));
                case FanControlMode.Automatic:
                    return TrySetAutomaticFanControl(control);
                default:
                    return false;
            }
        }

        /// <inheritdoc/>
        public virtual bool TrySetAutomaticFanControl(PowerMonitorFanControlChannel control)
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
        protected PowerMonitorSensor AddSensor(string localID, LocalizedSensorName name, SensorType sensorType, string unit)
        {
            var sensorID = HardwareIDUtilities.CombineSegments(ID, HardwareIDSegments.Sensor, localID);
            var sensor   = new PowerMonitorSensor(sensorID, name, sensorType, unit);

            return _sensors.Add(localID, sensor);
        }

        /// <summary>
        /// Adds fan control.
        /// </summary>
        /// <param name="localID">The local identifier.</param>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <param name="sensorID">The sensor identifier.</param>
        /// <param name="enableWrites">The enable writes used by the operation.</param>
        /// <param name="enabledSafetyNote">The enabled safety note used by the operation.</param>
        /// <returns>The value produced by add fan control.</returns>
        protected PowerMonitorFanControlChannel AddFanControl(
            string localID,
            LocalizedSensorName name,
            string sensorID,
            bool enableWrites,
            string enabledSafetyNote)
        {
            const string DisabledSafetyNote = "Fan-control writes are disabled by PowerMonitorHardwareProviderOptions.";

            // Keep supported hardware capabilities visible while separately enforcing the provider's write restriction.
            var control = new PowerMonitorFanControlChannel(
                HardwareIDUtilities.CombineSegments(ID, HardwareIDSegments.Control, localID),
                name,
                sensorID,
                true,
                true,
                !enableWrites,
                enableWrites
                    ? enabledSafetyNote
                    : DisabledSafetyNote + " " + enabledSafetyNote);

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
        protected bool IsFanControl(PowerMonitorFanControlChannel control)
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
        protected void UpdateSensorMetadata(string localID, LocalizedSensorName name, SensorType sensorType, string unit)
        {
            if (!_sensors.TryGet(localID, out var sensor))
            {
                return;
            }

            sensor.LocalizedName = name ?? sensor.LocalizedName;
            sensor.SensorType    = sensorType;
            sensor.Unit          = unit ?? string.Empty;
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
