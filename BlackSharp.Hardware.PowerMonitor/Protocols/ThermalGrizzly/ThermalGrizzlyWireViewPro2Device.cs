// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Abstractions.Units;
using BlackSharp.Hardware.Localization;
using BlackSharp.Hardware.PowerMonitor.Enums;
using BlackSharp.Hardware.PowerMonitor.Interop;
using BlackSharp.Hardware.PowerMonitor.Models;
using BlackSharp.Hardware.PowerMonitor.Protocols.ThermalGrizzly.Enums;
using BlackSharp.Hardware.PowerMonitor.Protocols.ThermalGrizzly.Structures;
using BlackSharp.Hardware.PowerMonitor.Provider;
using BlackSharp.IO.Ports.Models;

namespace BlackSharp.Hardware.PowerMonitor.Protocols.ThermalGrizzly
{
    /// <summary>
    /// Provides support for WireView Pro II and WireView Pro II Noctua Edition devices.
    /// </summary>
    internal sealed class ThermalGrizzlyWireViewPro2Device : ThermalGrizzlyWireViewDeviceBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a standard WireView Pro II device.
        /// </summary>
        /// <param name="deviceInfo">The serial device information.</param>
        /// <param name="options">The provider options.</param>
        public ThermalGrizzlyWireViewPro2Device(SerialDeviceInfo deviceInfo, PowerMonitorHardwareProviderOptions options)
            : this(deviceInfo, options, WireViewProduct.Pro2)
        {
        }

        /// <summary>
        /// Initializes a WireView Pro II product variant.
        /// </summary>
        /// <param name="deviceInfo">The serial device information.</param>
        /// <param name="options">The provider options.</param>
        /// <param name="product">The detected product variant.</param>
        /// <param name="portFactory">The serial port source, or null to open system ports.</param>
        internal ThermalGrizzlyWireViewPro2Device(
            SerialDeviceInfo deviceInfo,
            PowerMonitorHardwareProviderOptions options,
            WireViewProduct product,
            IPowerMonitorSerialPortFactory portFactory = null)
            : base(
                deviceInfo,
                options,
                GetModelName(product),
                product,
                PowerMonitorProtocol.ThermalGrizzlyWireViewPro2,
                portFactory)
        {
            // Extend the common WireView channels with the Pro model's external probes and configurable fan output.
            AddSensor("ExternalTemperature1", SensorNameKey.Ext1, SensorType.Temperature, HardwareUnits.Celsius);
            AddSensor("ExternalTemperature2", SensorNameKey.Ext2, SensorType.Temperature, HardwareUnits.Celsius);

            var fanDuty = AddSensor("FanDuty", SensorNameKey.FanDuty, SensorType.Load, HardwareUnits.Percent);

            _fanControl = AddFanControl(
                "Fan",
                SensorNameKey.Fan,
                fanDuty.ID,
                options.EnableFanControlWrites,
                "Changing the WireView fan configuration writes the complete device configuration. "
              + "Automatic mode restores the Thermal Grizzly default curve.");
        }

        #endregion

        #region Fields

        /// <summary>
        /// The base model name shared by WireView Pro II variants.
        /// </summary>
        private const string ModelName = "WireView Pro II";

        /// <summary>
        /// The configurable fan channel exposed by the device.
        /// </summary>
        private readonly PowerMonitorFanControlChannel _fanControl;

        #endregion

        #region Public

        /// <inheritdoc/>
        public override bool Refresh()
        {
            lock (SyncRoot)
            {
                ClearSensorValues();

                // Read the sensor values and parse the response.
                if (!TryReadCommand(
                        WireViewCommand.ReadSensorValues,
                        WireViewStructureMarshal.SizeOf<WireViewPro2SensorFrame>(),
                        out var frameBytes)
                 || !TryParseFrame(frameBytes, out var reportedFanDuty))
                {
                    return false;
                }

                // Read the configuration and apply the fan configuration to the fan control channel.
                if (TryReadConfiguration(out var configuration))
                {
                    ApplyFanConfiguration(configuration, reportedFanDuty);
                }

                return true;
            }
        }

        /// <inheritdoc/>
        public override bool TrySetManualFanDutyPercent(PowerMonitorFanControlChannel control, int dutyPercent)
        {
            if (!IsFanControl(control) || !control.CanSetManualDuty || dutyPercent < 0 || dutyPercent > 100)
            {
                return false;
            }

            lock (SyncRoot)
            {
                // Preserve every unrelated configuration byte by modifying a freshly read record in place.
                if (!TryReadConfiguration(out var configuration)
                 || !WireViewPro2Configuration.TryApplyManualDuty(configuration, dutyPercent)
                 || !TryWriteConfiguration(configuration, WireViewPro2Configuration.GetLength(ConfigurationVersion)))
                {
                    return false;
                }

                control.CurrentMode        = FanControlMode.ManualDuty;
                control.CurrentDutyPercent = dutyPercent;

                SetSensorValue("FanDuty", dutyPercent);

                return true;
            }
        }

        /// <inheritdoc/>
        public override bool TrySetAutomaticFanControl(PowerMonitorFanControlChannel control)
        {
            if (!IsFanControl(control) || !control.CanSetAutomaticMode)
            {
                return false;
            }

            lock (SyncRoot)
            {
                // Restore the vendor curve through the same read-modify-write path used for manual control.
                if (!TryReadConfiguration(out var configuration)
                 || !WireViewPro2Configuration.TryApplyAutomaticDefaults(configuration)
                 || !TryWriteConfiguration(configuration, WireViewPro2Configuration.GetLength(ConfigurationVersion)))
                {
                    return false;
                }

                control.CurrentMode = FanControlMode.Automatic;

                return true;
            }
        }

        #endregion

        #region Internal

        /// <summary>
        /// Parses a packed WireView Pro II telemetry response.
        /// </summary>
        /// <param name="frameBytes">The packed response.</param>
        /// <returns><see langword="true"/> when the response has the expected structure; otherwise, <see langword="false"/>.</returns>
        internal bool ParseFrame(byte[] frameBytes)
        {
            return TryParseFrame(frameBytes, out _);
        }

        /// <summary>
        /// Synchronizes the public fan-control state with the packed device configuration.
        /// </summary>
        /// <param name="configuration">The packed configuration bytes.</param>
        /// <param name="reportedDuty">The live fan duty, when telemetry supplied one.</param>
        internal void ApplyFanConfiguration(byte[] configuration, byte? reportedDuty)
        {
            if (!WireViewPro2Configuration.TryReadFanConfiguration(configuration, out var fanConfiguration))
            {
                _fanControl.CurrentMode        = FanControlMode.Unknown;
                _fanControl.CurrentDutyPercent = reportedDuty;

                return;
            }

            // Translate the protocol-specific control mode into the common hardware abstraction.
            switch (fanConfiguration.Mode)
            {
                case WireViewFanMode.Fixed:
                    _fanControl.CurrentMode = FanControlMode.ManualDuty;
                    break;
                case WireViewFanMode.Curve:
                    _fanControl.CurrentMode = FanControlMode.Automatic;
                    break;
                default:
                    _fanControl.CurrentMode = FanControlMode.Unknown;
                    break;
            }

            _fanControl.CurrentDutyPercent = reportedDuty ?? fanConfiguration.MinimumDuty;
        }

        /// <summary>
        /// Reads the complete configuration using the layout length selected during initialization.
        /// </summary>
        /// <param name="configuration">Receives the packed configuration bytes.</param>
        /// <returns><see langword="true"/> when the configuration version is supported and all bytes were read; otherwise, <see langword="false"/>.</returns>
        internal bool TryReadConfiguration(out byte[] configuration)
        {
            int length = WireViewPro2Configuration.GetLength(ConfigurationVersion);

            if (length <= 0)
            {
                configuration = null;

                return false;
            }

            return TryReadCommand(WireViewCommand.ReadConfiguration, length, out configuration);
        }

        #endregion

        #region Protected

        /// <inheritdoc/>
        protected override void OnInitialized()
        {
            if (TryReadConfiguration(out var configuration))
            {
                ApplyFanConfiguration(configuration, null);
            }
        }

        #endregion

        #region Private

        /// <summary>
        /// Resolves the public model name for a WireView Pro II product identifier.
        /// </summary>
        /// <param name="product">The product identifier to resolve.</param>
        /// <returns>The model name associated with <paramref name="product"/>.</returns>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="product"/> is not a supported WireView Pro II variant.</exception>
        private static string GetModelName(WireViewProduct product)
        {
            switch (product)
            {
                case WireViewProduct.Pro2:
                    return ModelName;
                case WireViewProduct.Pro2Noctua:
                    return ModelName + " Noctua Edition";
                default:
                    throw new ArgumentOutOfRangeException(nameof(product));
            }
        }

        /// <summary>
        /// Parses a packed telemetry frame and updates all WireView Pro II sensors.
        /// </summary>
        /// <param name="frameBytes">The packed telemetry response.</param>
        /// <param name="reportedFanDuty">Receives the fan duty reported by the current telemetry frame.</param>
        /// <returns><see langword="true"/> when the frame has the expected structure; otherwise, <see langword="false"/>.</returns>
        private bool TryParseFrame(byte[] frameBytes, out byte reportedFanDuty)
        {
            reportedFanDuty = 0;

            if (!WireViewStructureMarshal.TryRead(frameBytes, out WireViewPro2SensorFrame frame)
             || frame.Temperatures == null
             || frame.Temperatures.Length != 4
             || frame.PowerReadings == null
             || frame.PowerReadings.Length != PowerReadingCount)
            {
                return false;
            }

            // The protocol reports temperatures in tenths of a degree and supply voltage in millivolts.
            SetSensorValue("InputTemperature"     , frame.Temperatures[0]       /   10.0);
            SetSensorValue("OutputTemperature"    , frame.Temperatures[1]       /   10.0);
            SetSensorValue("ExternalTemperature1" , frame.Temperatures[2]       /   10.0);
            SetSensorValue("ExternalTemperature2" , frame.Temperatures[3]       /   10.0);
            SetSensorValue("InternalSupplyVoltage", frame.InternalSupplyVoltage / 1000.0);
            SetSensorValue("FanDuty"              , frame.FanDuty                       );

            reportedFanDuty = frame.FanDuty;

            SetCommonSensorValues(
                frame.PowerReadings,
                frame.TotalPower,
                frame.TotalCurrent,
                frame.AverageVoltage,
                frame.PowerCapability,
                frame.FaultStatus,
                frame.FaultLog);

            return true;
        }

        #endregion
    }
}
