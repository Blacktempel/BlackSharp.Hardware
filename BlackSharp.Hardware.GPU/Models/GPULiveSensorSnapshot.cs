// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Utilities;
using BlackSharp.Hardware.Localization;

namespace BlackSharp.Hardware.GPU.Models
{
    /// <summary>
    /// Provides the GPU live sensor snapshot implementation used by the hardware monitoring system.
    /// </summary>
    public sealed class GPULiveSensorSnapshot
    {
        #region Fields

        private readonly List<GPUFanSensorSnapshot>               _fans                      = new();

        private readonly List<double?>                            _hotSpotTemperatureSensors = new();

        private readonly List<GPUMemoryTemperatureSensorSnapshot> _memoryTemperatureSensors  = new();

        private readonly List<double?>                            _powerConnectorPinCurrents = new();

        private readonly List<double?>                            _powerConnectorPinPowers   = new();

        private readonly List<double?>                            _powerConnectorPinVoltages = new();

        private readonly List<GPUPowerPolicySensorSnapshot>       _powerPolicySensors        = new();

        /// <summary>
        /// Holds electrical rail samples reported by the GPU power monitor.
        /// </summary>
        private readonly List<GPUPowerRailSnapshot> _powerRails = new();

        #endregion

        #region Properties

        /// <summary>
        /// Gets or sets whether PCI contention deferred the driver-backed hotspot reading.
        /// </summary>
        internal bool HotSpotTemperatureSampleSkipped { get; set; }

        /// <summary>
        /// Gets or sets whether PCI contention deferred the driver-backed memory temperature reading.
        /// </summary>
        internal bool MemoryTemperatureSampleSkipped { get; set; }

        /// <summary>
        /// Gets or sets the device name.
        /// </summary>
        public string DeviceName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the core temperature.
        /// </summary>
        public double? CoreTemperature { get; set; }

        /// <summary>
        /// Gets or sets the configured GPU thermal policy target in degrees Celsius.
        /// </summary>
        public double? ThermalLimit { get; set; }

        /// <summary>
        /// Gets or sets the hot spot temperature.
        /// </summary>
        public double? HotSpotTemperature { get; set; }

        /// <summary>
        /// Gets the hot spot temperature sensors associated with this instance.
        /// </summary>
        public IList<double?> HotSpotTemperatureSensors => _hotSpotTemperatureSensors;

        /// <summary>
        /// Gets or sets the memory temperature.
        /// </summary>
        public double? MemoryTemperature { get; set; }

        /// <summary>
        /// Gets or sets the GPU memory junction temperature reported by the driver.
        /// </summary>
        public double? MemoryJunctionTemperature { get; set; }

        /// <summary>
        /// Gets the memory temperature sensors associated with this instance.
        /// </summary>
        public IList<GPUMemoryTemperatureSensorSnapshot> MemoryTemperatureSensors => _memoryTemperatureSensors;

        /// <summary>
        /// Gets or sets the soc temperature.
        /// </summary>
        public double? SocTemperature { get; set; }

        /// <summary>
        /// Gets or sets the board temperature.
        /// </summary>
        public double? BoardTemperature { get; set; }

        /// <summary>
        /// Gets or sets the TS0 (DispIO) temperature in degrees Celsius, or null when unavailable.
        /// </summary>
        public double? DispIOTemperature { get; set; }

        /// <summary>
        /// Gets or sets the GPU thermal diode temperature in degrees Celsius, or null when unavailable.
        /// </summary>
        public double? ThermalDiodeTemperature { get; set; }

        /// <summary>
        /// Gets or sets the voltage regulator temperature.
        /// </summary>
        public double? VoltageRegulatorTemperature { get; set; }

        /// <summary>
        /// Gets or sets the memory voltage regulator temperature.
        /// </summary>
        public double? MemoryVoltageRegulatorTemperature { get; set; }

        /// <summary>
        /// Gets or sets the soc voltage regulator temperature.
        /// </summary>
        public double? SocVoltageRegulatorTemperature { get; set; }

        /// <summary>
        /// Gets or sets the liquid temperature.
        /// </summary>
        public double? LiquidTemperature { get; set; }

        /// <summary>
        /// Gets or sets the plx temperature.
        /// </summary>
        public double? PlxTemperature { get; set; }

        /// <summary>
        /// Gets or sets the fan RPM.
        /// </summary>
        public double? FanRpm { get; set; }

        /// <summary>
        /// Gets or sets the fan duty.
        /// </summary>
        public double? FanDuty { get; set; }

        /// <summary>
        /// Gets the fans associated with this instance.
        /// </summary>
        public IList<GPUFanSensorSnapshot> Fans => _fans;

        /// <summary>
        /// Gets or sets the package power.
        /// </summary>
        public double? PackagePower { get; set; }

        /// <summary>
        /// Gets or sets the board power.
        /// </summary>
        public double? BoardPower { get; set; }

        /// <summary>
        /// Gets or sets the active GPU power limit in watts.
        /// </summary>
        public double? PowerLimit { get; set; }

        /// <summary>
        /// Gets or sets the default GPU power limit in watts.
        /// </summary>
        public double? DefaultPowerLimit { get; set; }

        /// <summary>
        /// Gets or sets the maximum configurable GPU power limit in watts.
        /// </summary>
        public double? MaximumPowerLimit { get; set; }

        /// <summary>
        /// Gets the electrical rail samples reported by the GPU power monitor.
        /// </summary>
        public IList<GPUPowerRailSnapshot> PowerRails => _powerRails;

        /// <summary>
        /// Gets the additional NVIDIA power-policy domain measurements.
        /// </summary>
        public IList<GPUPowerPolicySensorSnapshot> PowerPolicySensors => _powerPolicySensors;

        /// <summary>
        /// Gets or sets the core power.
        /// </summary>
        public double? CorePower { get; set; }

        /// <summary>
        /// Gets or sets the soc power.
        /// </summary>
        public double? SocPower { get; set; }

        /// <summary>
        /// Gets or sets the core clock in megahertz.
        /// </summary>
        public double? CoreClock { get; set; }

        /// <summary>
        /// Gets or sets the memory clock in megahertz.
        /// </summary>
        public double? MemoryClock { get; set; }

        /// <summary>
        /// Gets or sets the measured core clock in megahertz.
        /// </summary>
        public double? MeasuredCoreClock { get; set; }

        /// <summary>
        /// Gets or sets the measured memory clock in megahertz.
        /// </summary>
        public double? MeasuredMemoryClock { get; set; }

        /// <summary>
        /// Gets or sets the measured crossbar clock in megahertz.
        /// </summary>
        public double? MeasuredCrossbarClock { get; set; }

        /// <summary>
        /// Gets or sets the shader clock in megahertz.
        /// </summary>
        public double? ShaderClock { get; set; }

        /// <summary>
        /// Gets or sets the video clock in megahertz.
        /// </summary>
        public double? VideoClock { get; set; }

        /// <summary>
        /// Gets or sets the SoC clock in megahertz.
        /// </summary>
        public double? SocClock { get; set; }

        /// <summary>
        /// Gets or sets the GPU core's requested voltage in volts, or null when unavailable.
        /// </summary>
        public double? CoreVID { get; set; }

        /// <summary>
        /// Gets or sets the core voltage.
        /// </summary>
        public double? CoreVoltage { get; set; }

        /// <summary>
        /// Gets or sets the memory voltage.
        /// </summary>
        public double? MemoryVoltage { get; set; }

        /// <summary>
        /// Gets or sets the soc voltage.
        /// </summary>
        public double? SocVoltage { get; set; }

        /// <summary>
        /// Gets or sets the core load.
        /// </summary>
        public double? CoreLoad { get; set; }

        /// <summary>
        /// Gets or sets the memory load.
        /// </summary>
        public double? MemoryLoad { get; set; }

        /// <summary>
        /// Gets or sets the three D load.
        /// </summary>
        public double? ThreeDLoad { get; set; }

        /// <summary>
        /// Gets or sets the compute load.
        /// </summary>
        public double? ComputeLoad { get; set; }

        /// <summary>
        /// Gets or sets the copy load.
        /// </summary>
        public double? CopyLoad { get; set; }

        /// <summary>
        /// Gets or sets GPU media engine utilization as a percentage.
        /// </summary>
        public double? MediaLoad { get; set; }

        /// <summary>
        /// Gets or sets GT slice utilization in percent, or null when unavailable.
        /// </summary>
        public double? GTLoad { get; set; }

        /// <summary>
        /// Gets or sets the video decode load.
        /// </summary>
        public double? VideoDecodeLoad { get; set; }

        /// <summary>
        /// Gets or sets the video encode load.
        /// </summary>
        public double? VideoEncodeLoad { get; set; }

        /// <summary>
        /// Gets or sets the dedicated memory used MB.
        /// </summary>
        public double? DedicatedMemoryUsedMB { get; set; }

        /// <summary>
        /// Gets or sets the shared memory used MB.
        /// </summary>
        public double? SharedMemoryUsedMB { get; set; }

        /// <summary>
        /// Gets or sets the memory read bandwidth MB per second.
        /// </summary>
        public double? MemoryReadBandwidthMBPerSecond { get; set; }

        /// <summary>
        /// Gets or sets the memory write bandwidth MB per second.
        /// </summary>
        public double? MemoryWriteBandwidthMBPerSecond { get; set; }

        /// <summary>
        /// Gets or sets the memory bandwidth MB per second.
        /// </summary>
        public double? MemoryBandwidthMBPerSecond { get; set; }

        /// <summary>
        /// Gets or sets the PCI rx throughput MB per second.
        /// </summary>
        public double? PciRxThroughputMBPerSecond { get; set; }

        /// <summary>
        /// Gets or sets the PCI tx throughput MB per second.
        /// </summary>
        public double? PciTxThroughputMBPerSecond { get; set; }

        /// <summary>
        /// Gets or sets the PCI link bandwidth MB per second.
        /// </summary>
        public double? PciLinkBandwidthMBPerSecond { get; set; }

        /// <summary>
        /// Gets or sets the PCI link width.
        /// </summary>
        public double? PciLinkWidth { get; set; }

        /// <summary>
        /// Gets or sets the PCI link status.
        /// </summary>
        public double? PciLinkStatus { get; set; }

        /// <summary>
        /// Gets or sets the power supply temperature.
        /// </summary>
        public double? PowerSupplyTemperature { get; set; }

        /// <summary>
        /// Gets or sets the power supply current.
        /// </summary>
        public double? PowerSupplyCurrent { get; set; }

        /// <summary>
        /// Gets or sets the power supply fan fault.
        /// </summary>
        public double? PowerSupplyFanFault { get; set; }

        /// <summary>
        /// Gets or sets the power supply voltage status.
        /// </summary>
        public double? PowerSupplyVoltageStatus { get; set; }

        /// <summary>
        /// Gets the power connector pin currents associated with this instance.
        /// </summary>
        public IList<double?> PowerConnectorPinCurrents => _powerConnectorPinCurrents;

        /// <summary>
        /// Gets the power connector pin powers associated with this instance.
        /// </summary>
        public IList<double?> PowerConnectorPinPowers => _powerConnectorPinPowers;

        /// <summary>
        /// Gets the power connector pin voltages associated with this instance.
        /// </summary>
        public IList<double?> PowerConnectorPinVoltages => _powerConnectorPinVoltages;

        /// <summary>
        /// Gets or sets the power connector total power.
        /// </summary>
        public double? PowerConnectorTotalPower { get; set; }

        /// <summary>
        /// Gets or sets the device reset reasons.
        /// </summary>
        public double? DeviceResetReasons { get; set; }

        /// <summary>
        /// Gets or sets the device repair status.
        /// </summary>
        public double? DeviceRepairStatus { get; set; }

        /// <summary>
        /// Gets a value indicating whether this instance has any value.
        /// </summary>
        public bool HasAnyValue =>
            CoreTemperature.HasValue
         || ThermalLimit.HasValue
         || HotSpotTemperature.HasValue
         || HotSpotTemperatureSensors.Any(value => value.HasValue)
         || MemoryTemperature.HasValue
         || MemoryJunctionTemperature.HasValue
         || MemoryTemperatureSensors.Any(sensor => sensor != null && sensor.Temperature.HasValue)
         || SocTemperature.HasValue
         || BoardTemperature.HasValue
         || VoltageRegulatorTemperature.HasValue
         || MemoryVoltageRegulatorTemperature.HasValue
         || SocVoltageRegulatorTemperature.HasValue
         || LiquidTemperature.HasValue
         || PlxTemperature.HasValue
         || DispIOTemperature.HasValue
         || ThermalDiodeTemperature.HasValue
         || FanRpm.HasValue
         || FanDuty.HasValue
         || Fans.Any(fan => fan != null && fan.HasAnyValue)
         || PackagePower.HasValue
         || BoardPower.HasValue
         || PowerLimit.HasValue
         || DefaultPowerLimit.HasValue
         || MaximumPowerLimit.HasValue
         || PowerRails.Count > 0
         || PowerPolicySensors.Count > 0
         || CorePower.HasValue
         || SocPower.HasValue
         || CoreClock.HasValue
         || MemoryClock.HasValue
         || MeasuredCoreClock.HasValue
         || MeasuredMemoryClock.HasValue
         || MeasuredCrossbarClock.HasValue
         || ShaderClock.HasValue
         || VideoClock.HasValue
         || SocClock.HasValue
         || CoreVID.HasValue
         || CoreVoltage.HasValue
         || MemoryVoltage.HasValue
         || SocVoltage.HasValue
         || CoreLoad.HasValue
         || MemoryLoad.HasValue
         || ThreeDLoad.HasValue
         || ComputeLoad.HasValue
         || CopyLoad.HasValue
         || MediaLoad.HasValue
         || GTLoad.HasValue
         || VideoDecodeLoad.HasValue
         || VideoEncodeLoad.HasValue
         || DedicatedMemoryUsedMB.HasValue
         || SharedMemoryUsedMB.HasValue
         || MemoryReadBandwidthMBPerSecond.HasValue
         || MemoryWriteBandwidthMBPerSecond.HasValue
         || MemoryBandwidthMBPerSecond.HasValue
         || PciRxThroughputMBPerSecond.HasValue
         || PciTxThroughputMBPerSecond.HasValue
         || PciLinkBandwidthMBPerSecond.HasValue
         || PciLinkWidth.HasValue
         || PciLinkStatus.HasValue
         || PowerSupplyTemperature.HasValue
         || PowerSupplyCurrent.HasValue
         || PowerSupplyFanFault.HasValue
         || PowerSupplyVoltageStatus.HasValue
         || PowerConnectorPinCurrents.Any(value => value.HasValue)
         || PowerConnectorPinPowers.Any(value => value.HasValue)
         || PowerConnectorPinVoltages.Any(value => value.HasValue)
         || PowerConnectorTotalPower.HasValue
         || DeviceResetReasons.HasValue
         || DeviceRepairStatus.HasValue;

        #endregion

        #region Public

        /// <summary>
        /// Updates fan.
        /// </summary>
        /// <param name="index">The zero-based index of the target entry.</param>
        /// <param name="rpm">The RPM used by the operation.</param>
        /// <param name="duty">The duty used by the operation.</param>
        /// <exception cref="ArgumentOutOfRangeException">
        /// Thrown when <paramref name="index"/> is outside the supported range.
        /// </exception>
        public void SetFan(int index, double? rpm, double? duty)
        {
            if (index < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(index));
            }

            var fan = GetOrCreateFan(index);

            if (rpm.HasValue)
            {
                fan.Rpm = rpm;
            }

            if (duty.HasValue)
            {
                fan.Duty = duty;
            }

            ApplyFirstFanToLegacyProperties();
        }

        /// <summary>
        /// Updates hot spot temperature sensor.
        /// </summary>
        /// <param name="index">The zero-based index of the target entry.</param>
        /// <param name="temperature">The temperature used by the operation.</param>
        /// <exception cref="ArgumentOutOfRangeException">
        /// Thrown when <paramref name="index"/> is outside the supported range.
        /// </exception>
        public void SetHotSpotTemperatureSensor(int index, double? temperature)
        {
            if (index < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(index));
            }

            while (_hotSpotTemperatureSensors.Count <= index)
            {
                _hotSpotTemperatureSensors.Add(null);
            }

            if (temperature.HasValue)
            {
                _hotSpotTemperatureSensors[index] = temperature;
                HotSpotTemperature                = SelectMaximum(_hotSpotTemperatureSensors);
            }
        }

        /// <summary>
        /// Updates memory temperature sensor.
        /// </summary>
        /// <param name="sensorID">The sensor identifier.</param>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <param name="temperature">The temperature used by the operation.</param>
        /// <exception cref="ArgumentException">Thrown when <paramref name="sensorID"/> is invalid.</exception>
        public void SetMemoryTemperatureSensor(string sensorID, LocalizedSensorName name, double? temperature)
        {
            if (string.IsNullOrWhiteSpace(sensorID))
            {
                throw new ArgumentException(null, nameof(sensorID));
            }

            var sensor = _memoryTemperatureSensors.FirstOrDefault(
                candidate => candidate != null
                          && StringComparer.Ordinal.Equals(candidate.ID, sensorID));

            if (sensor == null)
            {
                _memoryTemperatureSensors.Add(new GPUMemoryTemperatureSensorSnapshot(sensorID, name, temperature));

                MemoryTemperature = _memoryTemperatureSensors.Max(candidate => candidate?.Temperature) ?? MemoryTemperature;

                return;
            }

            // Multiple provider APIs may describe the same physical sensor. Keep the richer label while preserving an
            // existing reading when the later provider has no value.
            if (name != null
             && name.Text.Length > sensor.Name.Text.Length)
            {
                sensor.Name = name;
            }

            if (temperature.HasValue)
            {
                sensor.Temperature = temperature;

                MemoryTemperature = _memoryTemperatureSensors.Max(candidate => candidate?.Temperature);
            }
        }

        /// <summary>
        /// Updates power connector pin.
        /// </summary>
        /// <param name="index">The zero-based index of the target entry.</param>
        /// <param name="voltage">The voltage used by the operation.</param>
        /// <param name="current">The current used by the operation.</param>
        /// <param name="power">The power used by the operation.</param>
        /// <exception cref="ArgumentOutOfRangeException">
        /// Thrown when <paramref name="index"/> is outside the supported range.
        /// </exception>
        public void SetPowerConnectorPin(int index, double? voltage, double? current, double? power)
        {
            if (index < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(index));
            }

            EnsurePowerConnectorPinSlots(index);

            if (voltage.HasValue)
            {
                _powerConnectorPinVoltages[index] = voltage;
            }

            if (current.HasValue)
            {
                _powerConnectorPinCurrents[index] = current;
            }

            if (power.HasValue)
            {
                _powerConnectorPinPowers[index] = power;
            }
        }

        /// <summary>
        /// Processes fill missing from for the GPU live sensor snapshot component.
        /// </summary>
        /// <param name="other">The value to compare with this instance.</param>
        public void FillMissingFrom(GPULiveSensorSnapshot other)
        {
            if (other == null)
            {
                return;
            }

            HotSpotTemperatureSampleSkipped |= other.HotSpotTemperatureSampleSkipped;
            MemoryTemperatureSampleSkipped  |= other.MemoryTemperatureSampleSkipped;

            // Preserve every value supplied by the primary provider. The secondary snapshot only fills gaps, including
            // gaps in indexed collections that cannot be handled by scalar null-coalescing assignments.
            NormalizeFanSlots();
            other.NormalizeFanSlots();

            // Merge temperature collections before their aggregate values so the aggregate can be reconstructed from
            // the most complete per-sensor data when necessary.
            CoreTemperature    ??= other.CoreTemperature;
            HotSpotTemperature ??= other.HotSpotTemperature;
            ThermalLimit       ??= other.ThermalLimit;

            MergeMissingHotSpotTemperatureSensorsFrom(other);

            MergeMissingMemoryTemperatureSensorsFrom(other);

            MemoryTemperature                 ??= other.MemoryTemperature;
            MemoryJunctionTemperature         ??= other.MemoryJunctionTemperature;
            SocTemperature                    ??= other.SocTemperature;
            BoardTemperature                  ??= other.BoardTemperature;
            VoltageRegulatorTemperature       ??= other.VoltageRegulatorTemperature;
            MemoryVoltageRegulatorTemperature ??= other.MemoryVoltageRegulatorTemperature;
            SocVoltageRegulatorTemperature    ??= other.SocVoltageRegulatorTemperature;
            LiquidTemperature                 ??= other.LiquidTemperature;
            PlxTemperature                    ??= other.PlxTemperature;
            DispIOTemperature                 ??= other.DispIOTemperature;
            ThermalDiodeTemperature           ??= other.ThermalDiodeTemperature;
            FanRpm                            ??= other.FanRpm;
            FanDuty                           ??= other.FanDuty;

            // Per-fan slots coexist with legacy aggregate fan properties; the merge helper keeps both views aligned.
            MergeMissingFansFrom(other);

            // The remaining scalar telemetry is already normalized by the provider readers and can therefore be merged
            // directly without vendor-specific precedence rules.
            PackagePower                    ??= other.PackagePower;
            BoardPower                      ??= other.BoardPower;
            PowerLimit                      ??= other.PowerLimit;
            DefaultPowerLimit               ??= other.DefaultPowerLimit;
            MaximumPowerLimit               ??= other.MaximumPowerLimit;

            MergeMissingPowerRailsFrom(other);
            MergeMissingPowerPolicySensorsFrom(other);

            CorePower                       ??= other.CorePower;
            SocPower                        ??= other.SocPower;
            CoreClock                       ??= other.CoreClock;
            MemoryClock                     ??= other.MemoryClock;
            MeasuredCoreClock               ??= other.MeasuredCoreClock;
            MeasuredMemoryClock             ??= other.MeasuredMemoryClock;
            MeasuredCrossbarClock           ??= other.MeasuredCrossbarClock;
            ShaderClock                     ??= other.ShaderClock;
            VideoClock                      ??= other.VideoClock;
            SocClock                        ??= other.SocClock;
            CoreVID                         ??= other.CoreVID;
            CoreVoltage                     ??= other.CoreVoltage;
            MemoryVoltage                   ??= other.MemoryVoltage;
            SocVoltage                      ??= other.SocVoltage;
            CoreLoad                        ??= other.CoreLoad;
            MemoryLoad                      ??= other.MemoryLoad;
            ThreeDLoad                      ??= other.ThreeDLoad;
            ComputeLoad                     ??= other.ComputeLoad;
            CopyLoad                        ??= other.CopyLoad;
            MediaLoad                       ??= other.MediaLoad;
            GTLoad                          ??= other.GTLoad;
            VideoDecodeLoad                 ??= other.VideoDecodeLoad;
            VideoEncodeLoad                 ??= other.VideoEncodeLoad;
            DedicatedMemoryUsedMB           ??= other.DedicatedMemoryUsedMB;
            SharedMemoryUsedMB              ??= other.SharedMemoryUsedMB;
            MemoryReadBandwidthMBPerSecond  ??= other.MemoryReadBandwidthMBPerSecond;
            MemoryWriteBandwidthMBPerSecond ??= other.MemoryWriteBandwidthMBPerSecond;
            MemoryBandwidthMBPerSecond      ??= other.MemoryBandwidthMBPerSecond;
            PciRxThroughputMBPerSecond      ??= other.PciRxThroughputMBPerSecond;
            PciTxThroughputMBPerSecond      ??= other.PciTxThroughputMBPerSecond;
            PciLinkBandwidthMBPerSecond     ??= other.PciLinkBandwidthMBPerSecond;
            PciLinkWidth                    ??= other.PciLinkWidth;
            PciLinkStatus                   ??= other.PciLinkStatus;
            PowerSupplyTemperature          ??= other.PowerSupplyTemperature;
            PowerSupplyCurrent              ??= other.PowerSupplyCurrent;
            PowerSupplyFanFault             ??= other.PowerSupplyFanFault;
            PowerSupplyVoltageStatus        ??= other.PowerSupplyVoltageStatus;

            // Connector pin arrays may have different lengths between providers, so they require an index-aware merge
            // before the aggregate connector and diagnostic values are considered.
            MergeMissingPowerConnectorPinsFrom(other);

            PowerConnectorTotalPower ??= other.PowerConnectorTotalPower;
            DeviceResetReasons       ??= other.DeviceResetReasons;
            DeviceRepairStatus       ??= other.DeviceRepairStatus;
            DeviceName               = SelectMoreCompleteText(DeviceName, other.DeviceName);
        }

        /// <summary>
        /// Normalizes fan slots.
        /// </summary>
        public void NormalizeFanSlots()
        {
            // Older providers expose only one aggregate fan. Mirror it into slot zero so newer consumers can use the
            // indexed representation without losing backwards compatibility.
            if (FanRpm.HasValue || FanDuty.HasValue)
            {
                var firstFan = GetOrCreateFan(0);

                firstFan.Rpm  ??= FanRpm;
                firstFan.Duty ??= FanDuty;
            }

            ApplyFirstFanToLegacyProperties();
        }

        #endregion

        #region Private

        /// <summary>
        /// Applies first fan to legacy properties.
        /// </summary>
        private void ApplyFirstFanToLegacyProperties()
        {
            if (_fans.Count == 0
             || _fans[0] == null)
            {
                return;
            }

            FanRpm  ??= _fans[0].Rpm;
            FanDuty ??= _fans[0].Duty;
        }

        /// <summary>
        /// Retrieves or create fan.
        /// </summary>
        /// <param name="index">The zero-based index of the target entry.</param>
        /// <returns>The requested or create fan.</returns>
        private GPUFanSensorSnapshot GetOrCreateFan(int index)
        {
            while (_fans.Count <= index)
            {
                _fans.Add(new GPUFanSensorSnapshot());
            }

            return _fans[index] ??= new GPUFanSensorSnapshot();
        }

        /// <summary>
        /// Processes merge missing fans from for the GPU live sensor snapshot component.
        /// </summary>
        /// <param name="other">The value to compare with this instance.</param>
        private void MergeMissingFansFrom(GPULiveSensorSnapshot other)
        {
            // Fill missing fan fields from every usable fan record in the secondary snapshot.
            for (int i = 0; i < other.Fans.Count; ++i)
            {
                var otherFan = other.Fans[i];

                if (otherFan == null
                 || !otherFan.HasAnyValue)
                {
                    continue;
                }

                var fan = GetOrCreateFan(i);

                fan.Rpm  ??= otherFan.Rpm;
                fan.Duty ??= otherFan.Duty;
            }

            ApplyFirstFanToLegacyProperties();
        }

        /// <summary>
        /// Ensures power connector pin slots.
        /// </summary>
        /// <param name="index">The zero-based index of the target entry.</param>
        private void EnsurePowerConnectorPinSlots(int index)
        {
            while (_powerConnectorPinVoltages.Count <= index)
            {
                _powerConnectorPinVoltages.Add(null);
                _powerConnectorPinCurrents.Add(null);
                _powerConnectorPinPowers.Add(null);
            }
        }

        /// <summary>
        /// Processes merge missing hot spot temperature sensors from for the GPU live sensor snapshot component.
        /// </summary>
        /// <param name="other">The value to compare with this instance.</param>
        private void MergeMissingHotSpotTemperatureSensorsFrom(GPULiveSensorSnapshot other)
        {
            // Extend and populate the indexed hot-spot list with values absent from the primary snapshot.
            for (int i = 0; i < other.HotSpotTemperatureSensors.Count; ++i)
            {
                var otherTemperature = other.HotSpotTemperatureSensors[i];

                if (!otherTemperature.HasValue)
                {
                    continue;
                }

                while (_hotSpotTemperatureSensors.Count <= i)
                {
                    _hotSpotTemperatureSensors.Add(null);
                }

                _hotSpotTemperatureSensors[i] ??= otherTemperature;
            }

            HotSpotTemperature = SelectMaximum(_hotSpotTemperatureSensors) ?? HotSpotTemperature;
        }

        /// <summary>
        /// Processes merge missing memory temperature sensors from for the GPU live sensor snapshot component.
        /// </summary>
        /// <param name="other">The value to compare with this instance.</param>
        private void MergeMissingMemoryTemperatureSensorsFrom(GPULiveSensorSnapshot other)
        {
            // Sensor IDs are stable across providers even when ordering and localized names differ.
            foreach (var otherSensor in other.MemoryTemperatureSensors)
            {
                if (otherSensor == null)
                {
                    continue;
                }

                var sensor = _memoryTemperatureSensors.FirstOrDefault(
                    candidate => candidate != null
                              && StringComparer.Ordinal.Equals(candidate.ID, otherSensor.ID));

                if (sensor == null)
                {
                    _memoryTemperatureSensors.Add(new GPUMemoryTemperatureSensorSnapshot(otherSensor.ID, otherSensor.Name, otherSensor.Temperature));

                    continue;
                }

                sensor.Temperature ??= otherSensor.Temperature;

                // Prefer the more descriptive provider label without replacing an already populated temperature.
                if (otherSensor.Name.Text.Length > sensor.Name.Text.Length)
                {
                    sensor.Name = otherSensor.Name;
                }
            }

            MemoryTemperature = _memoryTemperatureSensors.Max(sensor => sensor?.Temperature) ?? MemoryTemperature;
        }

        /// <summary>
        /// Processes merge missing power connector pins from for the GPU live sensor snapshot component.
        /// </summary>
        /// <param name="other">The value to compare with this instance.</param>
        private void MergeMissingPowerConnectorPinsFrom(GPULiveSensorSnapshot other)
        {
            var pinCount = Math.Max(
                other.PowerConnectorPinVoltages.Count,
                Math.Max(other.PowerConnectorPinCurrents.Count, other.PowerConnectorPinPowers.Count));

            // Merge voltage, current and power for every connector pin represented by either snapshot.
            for (int i = 0; i < pinCount; ++i)
            {
                EnsurePowerConnectorPinSlots(i);

                if (i < other.PowerConnectorPinVoltages.Count)
                {
                    _powerConnectorPinVoltages[i] ??= other.PowerConnectorPinVoltages[i];
                }

                if (i < other.PowerConnectorPinCurrents.Count)
                {
                    _powerConnectorPinCurrents[i] ??= other.PowerConnectorPinCurrents[i];
                }

                if (i < other.PowerConnectorPinPowers.Count)
                {
                    _powerConnectorPinPowers[i] ??= other.PowerConnectorPinPowers[i];
                }
            }
        }

        /// <summary>
        /// Adds power-policy domains not already supplied by the preferred provider.
        /// </summary>
        /// <param name="other">The secondary snapshot.</param>
        private void MergeMissingPowerPolicySensorsFrom(GPULiveSensorSnapshot other)
        {
            foreach (var otherSensor in other.PowerPolicySensors)
            {
                if (otherSensor == null
                 || _powerPolicySensors.Any(sensor => sensor.Domain == otherSensor.Domain))
                {
                    continue;
                }

                _powerPolicySensors.Add(otherSensor);
            }
        }

        /// <summary>
        /// Merges missing measurements for matching rail channels and adds new channels.
        /// </summary>
        /// <param name="other">The secondary snapshot.</param>
        private void MergeMissingPowerRailsFrom(GPULiveSensorSnapshot other)
        {
            // Keep independent samples for channels that share a rail ID.
            foreach (var sample in other.PowerRails)
            {
                var index = _powerRails.FindIndex(current => current.ChannelIndex == sample.ChannelIndex
                                                         && current.RailID == sample.RailID);

                if (index < 0)
                {
                    _powerRails.Add(sample);
                }
                else
                {
                    var current = _powerRails[index];

                    _powerRails[index] = new GPUPowerRailSnapshot(
                        current.ChannelIndex,
                        current.RailID,
                        current.HasDuplicateRailID || sample.HasDuplicateRailID,
                        current.IsSummation,
                        current.IsEstimated,
                        current.Power ?? sample.Power,
                        current.Current ?? sample.Current,
                        current.Voltage ?? sample.Voltage);
                }
            }
        }

        /// <summary>
        /// Processes select maximum for the GPU live sensor snapshot component.
        /// </summary>
        /// <param name="values">The values used by the operation.</param>
        /// <returns>The value produced by select maximum.</returns>
        private static double? SelectMaximum(IEnumerable<double?> values)
        {
            double? result = null;

            foreach (var value in values)
            {
                result = SelectMaximum(result, value);
            }

            return result;
        }

        /// <summary>
        /// Processes select maximum for the GPU live sensor snapshot component.
        /// </summary>
        /// <param name="first">The first used by the operation.</param>
        /// <param name="second">The second used by the operation.</param>
        /// <returns>The value produced by select maximum.</returns>
        private static double? SelectMaximum(double? first, double? second)
        {
            if (!first.HasValue)
            {
                return second;
            }

            if (!second.HasValue)
            {
                return first;
            }

            return Math.Max(first.Value, second.Value);
        }

        /// <summary>
        /// Processes select more complete text for the GPU live sensor snapshot component.
        /// </summary>
        /// <param name="current">The current used by the operation.</param>
        /// <param name="candidate">The candidate used by the operation.</param>
        /// <returns>The value produced by select more complete text.</returns>
        private static string SelectMoreCompleteText(string current, string candidate)
        {
            current   = StringUtilities.TrimNullPadding(current);
            candidate = StringUtilities.TrimNullPadding(candidate);

            if (candidate.Length > current.Length)
            {
                return candidate;
            }

            return current;
        }

        #endregion
    }
}
