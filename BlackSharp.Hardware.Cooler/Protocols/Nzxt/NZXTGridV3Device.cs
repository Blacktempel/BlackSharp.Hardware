// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Extensions;
using BlackSharp.Hardware.Abstractions;
using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Abstractions.Units;
using BlackSharp.Hardware.Cooler.Devices;
using BlackSharp.Hardware.Cooler.Models;
using BlackSharp.Hardware.Cooler.Provider;
using BlackSharp.Hardware.Localization;
using BlackSharp.IO.HID;

namespace BlackSharp.Hardware.Cooler.Protocols.Nzxt
{
    /// <summary>
    /// Provides the NZXT grid V 3 device implementation used by the hardware monitoring system.
    /// </summary>
    internal sealed class NZXTGridV3Device : HIDCoolerDeviceBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="NZXTGridV3Device"/> class.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="options">The options that control the operation.</param>
        /// <param name="connection">The report connection, or null to open the enumerated device.</param>
        public NZXTGridV3Device(HIDDevice device, CoolerHardwareProviderOptions options, IHIDReportConnection connection = null)
            : base(device, options, "NZXT", "GRID+ V3", CoolerProtocol.NZXTGridV3, connection)
        {
            Name = "NZXT GRID+ V3";
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the expected size of fan count.
        /// </summary>
        private const int FanCount                = 6;

        /// <summary>
        /// Defines the expected size of report length.
        /// </summary>
        private const int ReportLength            = 21;

        /// <summary>
        /// Defines the expected size of set fan speed report length.
        /// </summary>
        private const int SetFanSpeedReportLength = 65;

        /// <summary>
        /// Stores the known initialize 1 entries used by this component.
        /// </summary>
        private static readonly byte[] s_initialize1 = { 0x01, 0x5C };

        /// <summary>
        /// Stores the known initialize 2 entries used by this component.
        /// </summary>
        private static readonly byte[] s_initialize2 = { 0x01, 0x5D };

        /// <summary>
        /// Stores the known initialize 3 entries used by this component.
        /// </summary>
        private static readonly byte[] s_initialize3 = { 0x01, 0x59 };

        /// <summary>
        /// Stores the known fan controls entries used by this component.
        /// </summary>
        private readonly CoolerFanControlChannel[] _fanControls     = new CoolerFanControlChannel[FanCount];

        /// <summary>
        /// Stores the known last duty percent entries used by this component.
        /// </summary>
        private readonly double?[]                 _lastDutyPercent = new double?[FanCount];

        #endregion

        #region Public

        /// <inheritdoc/>
        public override bool Initialize()
        {
            if (!Connection.TryOpenStream(out var stream))
            {
                return false;
            }

            using (stream)
            {
                // Complete the device handshake and consume its initial reports before publishing channels.
                SendInitialization(stream);

                if (!ReadGridReports(stream, true))
                {
                    return false;
                }
            }

            InitializeSensorModel();

            Refresh();

            return true;
        }

        /// <inheritdoc/>
        public override bool Refresh()
        {
            if (!Connection.TryOpenStream(out var stream))
            {
                ClearSensorValues();

                return false;
            }

            using (stream)
            {
                // Each newly opened stream requires the short initialization exchange before reports are readable.
                SendInitialization(stream);

                var read = ReadGridReports(stream, false);

                if (!read)
                {
                    ClearSensorValues();

                    return false;
                }
            }

            // Duty is write-cached because GRID reports do not reliably echo every channel's current setting.
            UpdateDutySensors();

            return true;
        }

        /// <inheritdoc/>
        public override bool TrySetManualFanDutyPercent(CoolerFanControlChannel control, int dutyPercent)
        {
            var channel = _fanControls.IndexOfReference(control);

            if (channel < 0 || !control.CanSetManualDuty)
            {
                return false;
            }

            var duty = (byte)ClampDuty(dutyPercent, control.MinimumDutyPercent);

            if (!WriteFanDuty(channel, duty))
            {
                return false;
            }

            _lastDutyPercent[channel]  = duty;
            control.CurrentDutyPercent = duty;
            control.CurrentMode        = FanControlMode.ManualDuty;

            SetSensorValue(HardwareSensorID.DutyPrefix + "Fan" + (channel + 1), duty);

            return true;
        }

        /// <summary>
        /// Determines whether supported.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        public static bool IsSupported(HIDDevice device)
        {
            return device != null
                && device.VendorID  == 0x1E71
                && device.ProductID == 0x1711;
        }

        #endregion

        #region Internal

        /// <summary>
        /// Creates the fixed GRID sensor and control topology after its handshake succeeds.
        /// </summary>
        internal void InitializeSensorModel()
        {
            // Register the telemetry sensors and initial control state for every GRID+ fan channel.
            for (int i = 1; i <= FanCount; ++i)
            {
                var fanSensor = AddFanSensor(i);

                AddSensor(HardwareSensorID.VoltagePrefix + "Fan" + i, new LocalizedSensorName(SensorNameKey.GridFanNumber       , i), SensorType.Voltage, HardwareUnits.Volts  );
                AddSensor(HardwareSensorID.CurrentPrefix + "Fan" + i, new LocalizedSensorName(SensorNameKey.GridFanNumber       , i), SensorType.Current, HardwareUnits.Amperes);
                AddSensor(HardwareSensorID.PowerPrefix   + "Fan" + i, new LocalizedSensorName(SensorNameKey.GridFanNumber       , i), SensorType.Power  , HardwareUnits.Watts  );
                AddSensor(HardwareSensorID.DutyPrefix    + "Fan" + i, new LocalizedSensorName(SensorNameKey.GridFanControlNumber, i), SensorType.Level  , HardwareUnits.Percent);

                var fanControl = AddFanControl(
                    HardwareControlID.ControlPrefix + "Fan" + i,
                    new LocalizedSensorName(SensorNameKey.GridFanControlNumber, i),
                    fanSensor.ID,
                    ControlType.Fan,
                    true,
                    false,
                    Options.EnableFanControlWrites,
                    0,
                    "NZXT GRID+ V3 does not expose an automatic restore command; manual duty writes are direct channel writes.");

                _fanControls[i - 1]     = fanControl;
                _lastDutyPercent[i - 1] = 40;

                fanControl.CurrentDutyPercent = 40;
                fanControl.CurrentMode        = FanControlMode.ManualDuty;
            }

            AddSensor(HardwareSensorID.NoisePrefix + "Grid", SensorNameKey.GridNoise, SensorType.Noise, HardwareUnits.DecibelsAWeighted);
        }

        /// <summary>
        /// Applies one GRID fan report to its channel sensors.
        /// </summary>
        /// <param name="data">The raw GRID report.</param>
        internal void UpdateFanData(byte[] data)
        {
            int fanIndex = data[15] >> 4 & 0x0F;

            if (fanIndex < 0 || fanIndex >= FanCount)
            {
                return;
            }

            int    fanNumber = fanIndex + 1;
            double voltage   = data[7] + data[8] / 100.0;
            double current   = data[9] + data[10] / 100.0;

            SetSensorValue(HardwareSensorID.FanPrefix     + "Fan" + fanNumber, data.ToUInt16BigEndian(3));
            SetSensorValue(HardwareSensorID.VoltagePrefix + "Fan" + fanNumber, voltage                  );
            SetSensorValue(HardwareSensorID.CurrentPrefix + "Fan" + fanNumber, current                  );
            SetSensorValue(HardwareSensorID.PowerPrefix   + "Fan" + fanNumber, voltage * current        );

            if (fanIndex == 2)
            {
                SetSensorValue(HardwareSensorID.NoisePrefix + "Grid", data[1]);
            }
        }

        /// <summary>
        /// Publishes the write-cached duty values for every GRID channel.
        /// </summary>
        internal void UpdateDutySensors()
        {
            for (int i = 0; i < _lastDutyPercent.Length; ++i)
            {
                SetSensorValue(HardwareSensorID.DutyPrefix + "Fan" + (i + 1), _lastDutyPercent[i]);
            }
        }

        #endregion

        #region Private

        /// <summary>
        /// Adds fan sensor.
        /// </summary>
        /// <param name="index">The zero-based index of the target entry.</param>
        /// <returns>The value produced by add fan sensor.</returns>
        private CoolerSensor AddFanSensor(int index)
        {
            return AddSensor(HardwareSensorID.FanPrefix + "Fan" + index, new LocalizedSensorName(SensorNameKey.GridFanNumber, index), SensorType.Fan, HardwareUnits.RevolutionsPerMinute);
        }

        /// <summary>
        /// Reads grid reports from the underlying device or platform.
        /// </summary>
        /// <param name="stream">The stream used by the operation.</param>
        /// <param name="requireFirmware">The require firmware used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private bool ReadGridReports(Stream stream, bool requireFirmware)
        {
            // Collect the multipart Grid status response by report identifier before decoding individual fan channels.
            bool foundFirmware     = false;
            bool foundSensorReport = false;
            var  originalTimeout   = stream.ReadTimeout;

            stream.ReadTimeout = Math.Min(originalTimeout, 300);

            try
            {
                // Drain startup reports until both live sensor data and firmware metadata have been observed.
                for (int attempt = 0; attempt < 20; ++attempt)
                {
                    if (!TryReadInput(stream, ReportLength, out var data)
                     || data[0] != 0x04)
                    {
                        continue;
                    }

                    foundSensorReport = true;

                    if (!string.IsNullOrEmpty(FirmwareVersion)
                     || data[11] != 0
                     || data[14] != 0)
                    {
                        FirmwareVersion = data[11] + "." + data[14];
                        foundFirmware   = true;
                    }

                    UpdateFanData(data);
                }
            }
            finally
            {
                stream.ReadTimeout = originalTimeout;
            }

            return requireFirmware ? foundFirmware : foundSensorReport;
        }

        /// <summary>
        /// Sends initialization.
        /// </summary>
        /// <param name="stream">The stream used by the operation.</param>
        private void SendInitialization(Stream stream)
        {
            TryWrite(stream, s_initialize1);
            TryWrite(stream, s_initialize2);
            TryWrite(stream, s_initialize3);
        }

        /// <summary>
        /// Writes fan duty to the underlying device or platform.
        /// </summary>
        /// <param name="channel">The channel used by the operation.</param>
        /// <param name="duty">The duty used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private bool WriteFanDuty(int channel, byte duty)
        {
            var report = new byte[SetFanSpeedReportLength];

            report[0] = 0x02;
            report[1] = 0x4D;
            report[2] = (byte)channel;
            report[3] = 0x00;
            report[4] = duty;

            return TryWrite(report);
        }

        #endregion
    }
}
