// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions;
using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Abstractions.Units;
using BlackSharp.Hardware.Cooler.Devices;
using BlackSharp.Hardware.Cooler.Models;
using BlackSharp.Hardware.Cooler.Provider;
using BlackSharp.Hardware.Localization;
using BlackSharp.IO.HID;

namespace BlackSharp.Hardware.Cooler.Protocols.LianLi
{
    /// <summary>
    /// Monitors and controls the four fan groups of supported Lian Li UNI hubs.
    /// </summary>
    /// <remarks>
    /// TL, Galahad II and HydroShift controllers use separate protocols.
    /// </remarks>
    internal sealed class LianLiUNIDevice : HIDCoolerDeviceBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a recognized UNI hub.
        /// </summary>
        /// <param name="device">The HID device.</param>
        /// <param name="options">The cooler provider options.</param>
        /// <param name="connection">The report connection, or null to open the enumerated device.</param>
        internal LianLiUNIDevice(HIDDevice device, CoolerHardwareProviderOptions options, IHIDReportConnection connection = null)
            : base(device, options, "Lian Li", GetModel(device.ProductID), CoolerProtocol.LianLiUNI, connection)
        {
            Name = "Lian Li " + GetModel(device.ProductID);
        }

        #endregion

        #region Fields

        /// <summary>
        /// Identifies Lian Li USB devices.
        /// </summary>
        private const int VendorID = 0x0CF2;

        /// <summary>
        /// Identifies the legacy UNI SL hub.
        /// </summary>
        private const int LegacyUNIProductID = 0x7750;

        /// <summary>
        /// Identifies the UNI SL hub.
        /// </summary>
        private const int UNISLProductID = 0xA100;

        /// <summary>
        /// Identifies the UNI AL hub.
        /// </summary>
        private const int UNIALProductID = 0xA101;

        /// <summary>
        /// Identifies the UNI SL Infinity hub.
        /// </summary>
        private const int UNISLInfinityProductID = 0xA102;

        /// <summary>
        /// Identifies the UNI SL V2 hub.
        /// </summary>
        private const int UNISLV2ProductID = 0xA103;

        /// <summary>
        /// Identifies the UNI AL V2 hub.
        /// </summary>
        private const int UNIALV2ProductID = 0xA104;

        /// <summary>
        /// Identifies the alternate UNI SL V2 hub.
        /// </summary>
        private const int UNISLV2AlternateProductID = 0xA105;

        /// <summary>
        /// Defines the number of physical fan groups.
        /// </summary>
        private const int ChannelCount = 4;

        /// <summary>
        /// Identifies UNI feature and output reports.
        /// </summary>
        private const byte ReportID = 0xE0;

        /// <summary>
        /// Serializes telemetry and control operations.
        /// </summary>
        private readonly object _syncRoot = new();

        /// <summary>
        /// Stores the controls of the four physical fan groups.
        /// </summary>
        private readonly CoolerFanControlChannel[] _controls = new CoolerFanControlChannel[ChannelCount];

        #endregion

        #region Public

        /// <inheritdoc/>
        public override bool Initialize()
        {
            lock (_syncRoot)
            {
                if (!TryReadSpeeds(out var speeds))
                {
                    return false;
                }

                for (int channel = 0; channel < ChannelCount; channel++)
                {
                    var number = channel + 1;

                    var fan = AddSensor(HardwareSensorID.FanPrefix + "Fan" + number,
                        new LocalizedSensorName(SensorNameKey.FanNumber, number),
                        SensorType.Fan, HardwareUnits.RevolutionsPerMinute);

                    _controls[channel] = AddFanControl(
                        HardwareControlID.ControlPrefix + "Fan" + number,
                        new LocalizedSensorName(SensorNameKey.FanControlNumber, number),
                        fan.ID, ControlType.Fan, true, true, Options.EnableFanControlWrites, 0,
                        HardwareTextTranslation.GetText(HardwareTextKey.FanControlWritesLimited));

                    SetSensorValue(HardwareSensorID.FanPrefix + "Fan" + number, speeds[channel]);

                    _controls[channel].CurrentMode = FanControlMode.Automatic;
                }

                return true;
            }
        }

        /// <inheritdoc/>
        public override bool Refresh()
        {
            lock (_syncRoot)
            {
                if (!TryReadSpeeds(out var speeds))
                {
                    ClearSensorValues();
                    return false;
                }

                for (int channel = 0; channel < ChannelCount; ++channel)
                {
                    SetSensorValue(HardwareSensorID.FanPrefix + "Fan" + (channel + 1), speeds[channel]);
                }

                return true;
            }
        }

        /// <inheritdoc/>
        public override bool TrySetManualFanDutyPercent(CoolerFanControlChannel control, int dutyPercent)
        {
            lock (_syncRoot)
            {
                var channel = Array.IndexOf(_controls, control);

                if (channel < 0 || control == null || !control.CanSetManualDuty)
                {
                    return false;
                }

                var duty = ClampDuty(dutyPercent, control.MinimumDutyPercent);

                if (!TryWrite(CreateModeReport(Device.ProductID, channel, false))
                 || !TryWrite(CreateDutyReport(Device.ProductID, channel, duty)))
                {
                    // Leave the controller following its PWM input if the duty command failed.
                    TryWrite(CreateModeReport(Device.ProductID, channel, true));
                    return false;
                }

                control.CurrentMode        = FanControlMode.ManualDuty;
                control.CurrentDutyPercent = duty;

                return true;
            }
        }

        /// <inheritdoc/>
        public override bool TrySetAutomaticFanControl(CoolerFanControlChannel control)
        {
            lock (_syncRoot)
            {
                var channel = Array.IndexOf(_controls, control);

                if (channel < 0 || control == null || !control.CanSetAutomaticMode
                 || !TryWrite(CreateModeReport(Device.ProductID, channel, true)))
                {
                    return false;
                }

                control.CurrentMode        = FanControlMode.Automatic;
                control.CurrentDutyPercent = null;
                return true;
            }
        }

        /// <summary>
        /// Accepts only UNI hub identities with a documented PWM command variant.
        /// </summary>
        /// <param name="device">The HID device.</param>
        /// <returns>Whether the device is a supported UNI hub.</returns>
        public static bool IsSupported(HIDDevice device)
        {
            return device != null && device.VendorID == VendorID && IsKnownProduct(device.ProductID)
                && (!device.InterfaceNumber.HasValue || device.InterfaceNumber.Value == 0);
        }

        #endregion

        #region Internal

        /// <summary>
        /// Extracts four tachometers from one UNI input report.
        /// </summary>
        /// <param name="report">The input report including its report ID.</param>
        /// <param name="productID">The product selecting the report layout.</param>
        /// <param name="speeds">The four measured fan speeds.</param>
        /// <returns>Whether the report is complete and plausible.</returns>
        internal static bool TryDecodeSpeeds(byte[] report, int productID, out int[] speeds)
        {
            speeds = null;

            if (report == null || report.Length < 10 || report[0] != ReportID || !IsKnownProduct(productID))
            {
                return false;
            }

            var offset = IsVersionTwo(productID) ? 2 : 1;
            var parsed = new int[ChannelCount];

            // Reject implausible tachometer values above 10_000 RPM.
            for (int channel = 0; channel < ChannelCount; ++channel)
            {
                var speed = report[offset + channel * 2] << 8 | report[offset + channel * 2 + 1];

                if (speed > 10000)
                {
                    return false;
                }

                parsed[channel] = speed;
            }

            speeds = parsed;
            return true;
        }

        /// <summary>
        /// Builds the UNI PWM synchronization command.
        /// </summary>
        /// <param name="productID">The recognized hub product ID.</param>
        /// <param name="channel">The zero-based fan group.</param>
        /// <param name="automatic">Whether to follow the hub's PWM input.</param>
        /// <returns>The HID command prefix.</returns>
        internal static byte[] CreateModeReport(int productID, int channel, bool automatic)
        {
            ValidateChannel(productID, channel);

            var variant = productID switch
            {
                LegacyUNIProductID or UNISLProductID => (byte)0x31,
                UNIALProductID                       => (byte)0x42,
                _                                    => (byte)0x62,
            };

            return new byte[] { ReportID, 0x10, variant, (byte)((automatic ? 0x11 : 0x10) << channel) };
        }

        /// <summary>
        /// Builds a fixed-duty command for one UNI fan group.
        /// </summary>
        /// <param name="productID">The recognized hub product ID.</param>
        /// <param name="channel">The zero-based fan group.</param>
        /// <param name="duty">The requested duty percentage.</param>
        /// <returns>The HID command prefix.</returns>
        internal static byte[] CreateDutyReport(int productID, int channel, int duty)
        {
            ValidateChannel(productID, channel);

            if (duty < 0 || duty > 100)
            {
                throw new ArgumentOutOfRangeException(nameof(duty));
            }

            int encoded;

            if (duty == 0)
            {
                encoded = productID switch
                {
                    LegacyUNIProductID or UNISLProductID or UNIALProductID => 40,
                    UNISLInfinityProductID                                 => 10,
                    _                                                      => 7,
                };
            }
            else if (productID == LegacyUNIProductID || productID == UNISLProductID || productID == UNIALProductID)
            {
                encoded = (800 + 11 * duty) / 19;
            }
            else if (productID == UNISLInfinityProductID)
            {
                encoded = (int)((250 + 17.5 * duty) / 20);
            }
            else
            {
                encoded = (200 + 19 * duty) / 21;
            }

            return new byte[] { ReportID, (byte)(channel + 32), 0, (byte)encoded };
        }

        #endregion

        #region Private

        /// <summary>
        /// Reads the current fan speeds from the controller.
        /// </summary>
        /// <param name="speeds">The measured speeds.</param>
        /// <returns>Whether a valid report was read.</returns>
        private bool TryReadSpeeds(out int[] speeds)
        {
            speeds = null;

            return TryReadInput(10, out var report)
                && TryDecodeSpeeds(report, Device.ProductID, out speeds);
        }

        /// <summary>
        /// Resolves the model name for a known USB identity.
        /// </summary>
        /// <param name="productID">The USB product ID.</param>
        /// <returns>The model name.</returns>
        private static string GetModel(int productID)
        {
            return productID switch
            {
                UNIALProductID                                => "UNI AL",
                UNISLInfinityProductID                        => "UNI SL Infinity",
                UNISLV2ProductID or UNISLV2AlternateProductID => "UNI SL V2",
                UNIALV2ProductID                              => "UNI AL V2",
                _                                             => "UNI SL",
            };
        }

        /// <summary>
        /// Determines whether the product has a documented UNI layout.
        /// </summary>
        /// <param name="productID">The USB product ID.</param>
        /// <returns>Whether the product is supported.</returns>
        private static bool IsKnownProduct(int productID)
        {
            return productID == LegacyUNIProductID || productID >= UNISLProductID && productID <= UNISLV2AlternateProductID;
        }

        /// <summary>
        /// Determines whether tachometer values begin at byte two.
        /// </summary>
        /// <param name="productID">The USB product ID.</param>
        /// <returns>Whether the second-generation layout applies.</returns>
        private static bool IsVersionTwo(int productID)
        {
            return productID == UNISLV2ProductID || productID == UNIALV2ProductID || productID == UNISLV2AlternateProductID;
        }

        /// <summary>
        /// Rejects unknown products and channels before control report construction.
        /// </summary>
        /// <param name="productID">The USB product ID.</param>
        /// <param name="channel">The zero-based fan group.</param>
        private static void ValidateChannel(int productID, int channel)
        {
            if (!IsKnownProduct(productID))
            {
                throw new ArgumentOutOfRangeException(nameof(productID));
            }

            if (channel < 0 || channel >= ChannelCount)
            {
                throw new ArgumentOutOfRangeException(nameof(channel));
            }
        }

        #endregion
    }
}
