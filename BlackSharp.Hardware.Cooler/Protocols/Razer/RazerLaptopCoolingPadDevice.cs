// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions;
using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Cooler.Devices;
using BlackSharp.Hardware.Cooler.Models;
using BlackSharp.Hardware.Cooler.Provider;
using BlackSharp.Hardware.Localization;
using BlackSharp.IO.HID;

namespace BlackSharp.Hardware.Cooler.Protocols.Razer
{
    /// <summary>
    /// Controls a Razer Laptop Cooling Pad through its vendor HID feature report.
    /// </summary>
    /// <remarks>
    /// The report contains only the requested speed; this device does not expose a measured fan RPM.
    /// </remarks>
    internal sealed class RazerLaptopCoolingPadDevice : HIDCoolerDeviceBase, ICoolerDeviceFanControlState
    {
        #region Constructor

        /// <summary>
        /// Initializes the device transport and stable identity.
        /// </summary>
        /// <param name="device">The HID interface zero of the cooling pad.</param>
        /// <param name="options">The cooler provider options.</param>
        /// <param name="connection">The optional HID report connection.</param>
        public RazerLaptopCoolingPadDevice(
            HIDDevice device,
            CoolerHardwareProviderOptions options,
            IHIDReportConnection connection = null)
            : base(device, options, "Razer", "Laptop Cooling Pad", CoolerProtocol.RazerLaptopCoolingPad, connection)
        {
            Name = "Razer Laptop Cooling Pad";
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the device vendor identifier.
        /// </summary>
        private const int VendorID = 0x1532;

        /// <summary>
        /// Defines the cooling pad product identifier.
        /// </summary>
        private const int ProductID = 0x0F43;

        /// <summary>
        /// Defines the complete feature report length, including the report ID.
        /// </summary>
        private const int ReportLength = 91;

        /// <summary>
        /// Defines the lowest nonzero target speed supported by the pad.
        /// </summary>
        private const int MinimumRPM = 500;

        /// <summary>
        /// Defines the highest target speed supported by the pad.
        /// </summary>
        private const int MaximumRPM = 3200;

        /// <summary>
        /// Defines the target speed increment encoded in a feature report.
        /// </summary>
        private const int RPMIncrement = 50;

        /// <summary>
        /// The shared lock for cooler refresh and control operations.
        /// </summary>
        private readonly object _syncRoot = new();

        /// <summary>
        /// Stores the one available fan control.
        /// </summary>
        private CoolerFanControlChannel _fanControl;

        /// <summary>
        /// Retains the exact original target for lossless restoration on shutdown.
        /// </summary>
        private int? _originalTargetRPM;

        #endregion

        #region Public

        /// <inheritdoc/>
        public override bool Initialize()
        {
            // Read the current RPM target for later restoration.
            if (!TryReadTargetRPM(out var rpm))
            {
                return false;
            }

            _fanControl = AddFanControl(
                HardwareControlID.ControlPrefix + "Fan",
                new LocalizedSensorName(SensorNameKey.FanControl),
                string.Empty,
                ControlType.Fan,
                true,
                false,
                Options.EnableFanControlWrites,
                0,
                HardwareTextTranslation.GetText(HardwareTextKey.FanControlWritesLimited));

            UpdateControl(rpm);

            return true;
        }

        /// <inheritdoc/>
        public override bool Refresh()
        {
            if (_fanControl == null || !TryReadTargetRPM(out var rpm))
            {
                return false;
            }

            UpdateControl(rpm);

            return true;
        }

        /// <inheritdoc/>
        public override bool TrySetManualFanDutyPercent(CoolerFanControlChannel control, int dutyPercent)
        {
            if (!ReferenceEquals(control, _fanControl) || !control.CanSetManualDuty)
            {
                return false;
            }

            var percent = ClampDuty(dutyPercent, 0);
            var rpm = percent == 0
                ? 0
                : (int)Math.Round((MinimumRPM + (percent - 1) / 99D * (MaximumRPM - MinimumRPM)) / RPMIncrement) * RPMIncrement;

            if (!TryWriteTargetRPM(rpm))
            {
                return false;
            }

            UpdateControl(rpm);
            return true;
        }

        /// <summary>
        /// Checks the exact HID identity and report length of the control interface.
        /// </summary>
        /// <param name="device">The enumerated HID interface.</param>
        /// <returns>Whether it matches the cooling pad control interface.</returns>
        public static bool IsSupported(HIDDevice device)
        {
            return device != null
                && device.VendorID == VendorID
                && device.ProductID == ProductID
                && (!device.InterfaceNumber.HasValue || device.InterfaceNumber.Value == 0)
                && device.MaximumFeatureReportLength >= ReportLength;
        }

        #endregion

        #region Internal

        /// <summary>
        /// Builds a validated target-speed feature report.
        /// </summary>
        /// <param name="rpm">The requested RPM, or zero to stop the pad fan.</param>
        /// <returns>The complete feature report.</returns>
        internal static byte[] CreateTargetReport(int rpm)
        {
            if (rpm != 0 && (rpm < MinimumRPM || rpm > MaximumRPM || rpm % RPMIncrement != 0))
            {
                throw new ArgumentOutOfRangeException(nameof(rpm));
            }

            var report = new byte[ReportLength];

            report[2] = 0x02;
            report[6] = 0x03;
            report[7] = 0x0D;

            if (rpm == 0)
            {
                report[8]  = 0x10;
                report[10] = 0x06;
                report[89] = 0x18;
            }
            else
            {
                report[8]  = 0x01;
                report[9]  = 0x01;
                report[10] = 0x05;
                report[11] = (byte)(rpm / RPMIncrement);
                report[89] = (byte)(report[11] ^ 0x0B);
            }

            return report;
        }

        /// <summary>
        /// Decodes the target fan speed reported by the device.
        /// </summary>
        /// <param name="report">A device feature report.</param>
        /// <param name="rpm">The requested target RPM.</param>
        /// <returns>Whether the report contains a valid target.</returns>
        internal static bool TryDecodeTargetReport(byte[] report, out int rpm)
        {
            rpm = 0;

            if (report == null || report.Length < ReportLength || report[0] != 0)
            {
                return false;
            }

            // A GET_FEATURE response need not echo the command header used for SET_FEATURE.
            var raw = report[11] | report[12] << 8;
            rpm = raw * RPMIncrement;

            return rpm == 0 || rpm >= MinimumRPM && rpm <= MaximumRPM;
        }

        #endregion

        #region Private

        /// <summary>
        /// Sends one validated target report to the cooling pad.
        /// </summary>
        /// <param name="rpm">The target speed or zero for off.</param>
        /// <returns>Whether the HID transport accepted the report.</returns>
        private bool TryWriteTargetRPM(int rpm)
        {
            lock (_syncRoot)
            {
                if (!TryOpenFeatureStream(out var stream))
                {
                    return false;
                }

                using (stream)
                {
                    try
                    {
                        var report = CreateTargetReport(rpm);

                        SetFeatureReport(stream, report);
                        return true;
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
                }
            }
        }

        /// <summary>
        /// Reads one feature report from the control interface.
        /// </summary>
        /// <param name="rpm">The returned target RPM.</param>
        /// <returns>Whether the target could be read and validated.</returns>
        private bool TryReadTargetRPM(out int rpm)
        {
            rpm = 0;

            lock (_syncRoot)
            {
                if (!TryOpenFeatureStream(out var stream))
                {
                    return false;
                }

                using (stream)
                {
                    try
                    {
                        var report = new byte[ReportLength];

                        GetFeatureReport(stream, report);
                        return TryDecodeTargetReport(report, out rpm);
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
                }
            }
        }

        /// <summary>
        /// Converts the device target into the common percentage control model.
        /// </summary>
        /// <param name="rpm">The target RPM reported by the pad.</param>
        private void UpdateControl(int rpm)
        {
            _fanControl.CurrentDutyPercent = rpm == 0 ? 0 : 1 + (rpm - MinimumRPM) * 99D / (MaximumRPM - MinimumRPM);
            _fanControl.CurrentMode        = FanControlMode.ManualDuty;
        }

        #endregion

        #region Interface Implementations

        /// <inheritdoc/>
        bool ICoolerDeviceFanControlState.TryCaptureFanControlState(CoolerFanControlChannel control)
        {
            if (!ReferenceEquals(control, _fanControl) || !control.CanSetManualDuty)
            {
                return false;
            }

            if (_originalTargetRPM.HasValue)
            {
                return true;
            }

            if (!TryReadTargetRPM(out var originalRPM))
            {
                return false;
            }

            _originalTargetRPM = originalRPM;

            return true;
        }

        /// <inheritdoc/>
        bool ICoolerDeviceFanControlState.TryRestoreFanControlState()
        {
            if (!_originalTargetRPM.HasValue)
            {
                return true;
            }

            if (!TryWriteTargetRPM(_originalTargetRPM.Value))
            {
                return false;
            }

            UpdateControl(_originalTargetRPM.Value);

            _originalTargetRPM = null;

            return true;
        }

        #endregion
    }
}
