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

namespace BlackSharp.Hardware.Cooler.Protocols.Arctic
{
    /// <summary>
    /// Provides the arctic fan controller device implementation used by the hardware monitoring system.
    /// </summary>
    internal sealed class ArcticFanControllerDevice : HIDCoolerDeviceBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="ArcticFanControllerDevice"/> class.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="options">The options that control the operation.</param>
        /// <param name="connection">The report connection, or null to open the enumerated device.</param>
        public ArcticFanControllerDevice(HIDDevice device, CoolerHardwareProviderOptions options, IHIDReportConnection connection = null)
            : base(device, options, "ARCTIC", "Fan Controller", CoolerProtocol.ArcticFanController, connection)
        {
            Name = "ARCTIC Fan Controller";
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the expected size of channel count.
        /// </summary>
        private const int ChannelCount       = 10;

        /// <summary>
        /// Defines the expected size of report length.
        /// </summary>
        private const int ReportLength       = 32;

        /// <summary>
        /// Defines the default fan duty percentage.
        /// </summary>
        private const int DefaultDutyPercent = 30;

        /// <summary>
        /// Stores the known fan controls entries used by this component.
        /// </summary>
        private readonly CoolerFanControlChannel[] _fanControls     = new CoolerFanControlChannel[ChannelCount];

        /// <summary>
        /// Stores the known last duty percent entries used by this component.
        /// </summary>
        private readonly double?[]                 _lastDutyPercent = new double?[ChannelCount];

        /// <summary>
        /// Stores the duty values initialized state associated with this instance.
        /// </summary>
        private bool                               _dutyValuesInitialized;

        #endregion

        #region Public

        /// <inheritdoc/>
        public override bool Initialize()
        {
            if (!Connection.TryOpenStream(out var stream))
            {
                return false;
            }

            stream.Dispose();

            for (int i = 1; i <= ChannelCount; ++i)
            {
                var fanSensor = AddSensor(
                    HardwareSensorID.FanPrefix + "Fan" + i,
                    new LocalizedSensorName(SensorNameKey.FanNumber, i),
                    SensorType.Fan,
                    HardwareUnits.RevolutionsPerMinute);

                AddSensor(HardwareSensorID.DutyPrefix + "Fan" + i, new LocalizedSensorName(SensorNameKey.FanControlNumber, i), SensorType.Level, HardwareUnits.Percent);

                _fanControls[i - 1] =
                    AddFanControl(
                        HardwareControlID.ControlPrefix + "Fan" + i,
                        new LocalizedSensorName(SensorNameKey.FanControlNumber, i),
                        fanSensor.ID,
                        ControlType.Fan,
                        true,
                        false,
                        Options.EnableFanControlWrites,
                        0,
                        "ARCTIC fan writes send all ten duty slots; this implementation preserves the last reported duties when available.");
            }

            Refresh();

            return true;
        }

        /// <inheritdoc/>
        public override bool Refresh()
        {
            if (!TryReadStatus(out var data))
            {
                ClearSensorValues();

                return false;
            }

            // Decode duty and speed values for all fan channels from the shared status report.
            for (int i = 0; i < ChannelCount; ++i)
            {
                double duty = data[1 + i];

                int rpmOffset = 11 + i * 2;
                var rpm       = data.ToUInt16LittleEndian(rpmOffset);

                _lastDutyPercent[i] = duty;

                _fanControls[i].CurrentDutyPercent = duty;
                _fanControls[i].CurrentMode        = FanControlMode.ManualDuty;

                SetSensorValue(HardwareSensorID.DutyPrefix + "Fan" + (i + 1), duty);
                SetSensorValue(HardwareSensorID.FanPrefix  + "Fan" + (i + 1), rpm );
            }

            _dutyValuesInitialized = true;

            return true;
        }

        /// <inheritdoc/>
        public override bool TrySetManualFanDutyPercent(CoolerFanControlChannel control, int dutyPercent)
        {
            // Clamp and encode the requested duty cycle only after confirming that the selected Arctic channel supports manual mode.
            var channel = _fanControls.IndexOfReference(control);

            if (channel < 0 || !control.CanSetManualDuty)
            {
                return false;
            }

            if (!_dutyValuesInitialized)
            {
                Refresh();
            }

            var report = new byte[ReportLength];

            report[0] = 0x01;

            for (int i = 0; i < ChannelCount; ++i)
            {
                report[1 + i] = (byte)Math.Round(_lastDutyPercent[i] ?? DefaultDutyPercent);
            }

            var duty = (byte)ClampDuty(dutyPercent, control.MinimumDutyPercent);

            report[1 + channel] = duty;

            if (!TryWrite(report))
            {
                return false;
            }

            _lastDutyPercent[channel] = duty;
            _dutyValuesInitialized    = true;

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
                && device.VendorID == 0x3904
                && device.ProductID == 0xF001;
        }

        #endregion

        #region Private

        /// <summary>
        /// Attempts to read status.
        /// </summary>
        /// <param name="data">When this method returns, contains the data result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private bool TryReadStatus(out byte[] data)
        {
            data = null;

            if (!Connection.TryOpenStream(out var stream))
            {
                return false;
            }

            // Use a fresh stream for the complete request/response exchange so a failed HID transaction cannot poison later refreshes.
            using (stream)
            {
                var originalTimeout = stream.ReadTimeout;

                stream.ReadTimeout = Math.Min(originalTimeout, 250);

                try
                {
                    // Retry the short status read to tolerate stale or incomplete HID reports.
                    for (int attempt = 0; attempt < 3; ++attempt)
                    {
                        var report = new byte[ReportLength];

                        var bytesRead = stream.Read(report, 0, report.Length);

                        if (bytesRead >= ReportLength && report[0] == 0x01)
                        {
                            data = report;

                            return true;
                        }
                    }
                }
                catch (IOException)
                {
                    return false;
                }
                catch (TimeoutException)
                {
                    return false;
                }
                catch (UnauthorizedAccessException)
                {
                    return false;
                }
                catch (ObjectDisposedException)
                {
                    return false;
                }
                finally
                {
                    stream.ReadTimeout = originalTimeout;
                }
            }

            return false;
        }

        #endregion
    }
}
