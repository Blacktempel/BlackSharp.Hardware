// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions;
using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Abstractions.Units;
using BlackSharp.Hardware.Cooler.Devices;
using BlackSharp.Hardware.Cooler.Models;
using BlackSharp.Hardware.Cooler.Provider;
using BlackSharp.Hardware.Localization;
using BlackSharp.IO.HID;

namespace BlackSharp.Hardware.Cooler.Protocols.Corsair
{
    /// <summary>
    /// Provides the Corsair platinum device implementation used by the hardware monitoring system.
    /// </summary>
    internal sealed class CorsairPlatinumDevice : HIDCoolerDeviceBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="CorsairPlatinumDevice"/> class.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="options">The options that control the operation.</param>
        public CorsairPlatinumDevice(HIDDevice device, CoolerHardwareProviderOptions options)
            : base(device, options, "Corsair", GetModelName(device), CoolerProtocol.CorsairPlatinum)
        {
            ProductID = device.ProductID;
            Name      = "Corsair " + Model;
        }

        #endregion

        #region Fields

        /// <summary>
        /// Identifies Corsair USB devices.
        /// </summary>
        private const int VendorID = 0x1B1C;

        /// <summary>
        /// Identifies the dual-loop Corsair One cooler.
        /// </summary>
        private const int CorsairOneProductID = 0x0C14;

        /// <summary>
        /// Identifies the H115i Platinum.
        /// </summary>
        private const int H115iPlatinumProductID = 0x0C17;

        /// <summary>
        /// Identifies the H100i Platinum.
        /// </summary>
        private const int H100iPlatinumProductID = 0x0C18;

        /// <summary>
        /// Identifies the H100i Platinum SE.
        /// </summary>
        private const int H100iPlatinumSEProductID = 0x0C19;

        /// <summary>
        /// Identifies the H100i RGB Pro XT.
        /// </summary>
        private const int H100iRGBProXTProductID = 0x0C20;

        /// <summary>
        /// Identifies the H115i RGB Pro XT.
        /// </summary>
        private const int H115iRGBProXTProductID = 0x0C21;

        /// <summary>
        /// Identifies the H150i RGB Pro XT.
        /// </summary>
        private const int H150iRGBProXTProductID = 0x0C22;

        /// <summary>
        /// Identifies the Elite cooler.
        /// </summary>
        private const int EliteProductID = 0x0C34;

        /// <summary>
        /// Defines the expected size of report length.
        /// </summary>
        private const int    ReportLength         = 65;

        /// <summary>
        /// Defines the fixed temperature scale value used by this component.
        /// </summary>
        private const double TemperatureScale     = 256.0;

        /// <summary>
        /// Defines the fixed maximum reasonable RPM value used by this component.
        /// </summary>
        private const int    MaximumReasonableRPM = 5000;

        /// <summary>
        /// Stores the sequence ID state associated with this instance.
        /// </summary>
        private byte                               _sequenceID;

        /// <summary>
        /// Stores the known fan controls entries used by this component.
        /// </summary>
        private readonly CoolerFanControlChannel[] _fanControls = new CoolerFanControlChannel[4];

        #endregion

        #region Properties

        /// <summary>
        /// Gets the product identifier.
        /// </summary>
        public int ProductID { get; }

        #endregion

        #region Public

        /// <inheritdoc/>
        public override bool Initialize()
        {
            if (!TryReadStatus(out var status))
            {
                return false;
            }

            // Use the Corsair One channel layout for its combined CPU and GPU loops.
            AddSensor(HardwareSensorID.TemperaturePrefix + "Coolant", ProductID == CorsairOneProductID ? SensorNameKey.CpuCoolerCoolant : SensorNameKey.Coolant, SensorType.Temperature, HardwareUnits.Celsius);

            if (ProductID == CorsairOneProductID)
            {
                AddSensor(HardwareSensorID.TemperaturePrefix + "GPUCoolant", SensorNameKey.GpuCoolerCoolant, SensorType.Temperature, HardwareUnits.Celsius);
            }

            AddFan(0, ProductID == CorsairOneProductID ? SensorNameKey.SystemFan : SensorNameKey.FanNumber, 1, ControlType.Fan                                                      );
            AddFan(1, ProductID == CorsairOneProductID ? SensorNameKey.GpuPump   : SensorNameKey.FanNumber, 2, ProductID == CorsairOneProductID ? ControlType.Pump : ControlType.Fan);
            AddFan(2, SensorNameKey.CpuPump                                                  , 0, ControlType.Pump                                        );
            AddFan(3, SensorNameKey.FanNumber                                                , 3, ControlType.Fan                                         );

            // Seed all registered sensors from the status block already read during detection.
            Update(status);

            return true;
        }

        /// <inheritdoc/>
        public override bool Refresh()
        {
            if (!TryReadStatus(out var status))
            {
                ClearSensorValues();

                return false;
            }

            Update(status);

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
            if (device == null || device.VendorID != VendorID)
            {
                return false;
            }

            switch (device.ProductID)
            {
                case CorsairOneProductID:
                case H115iPlatinumProductID:
                case H100iPlatinumProductID:
                case H100iPlatinumSEProductID:
                case H100iRGBProXTProductID:
                case H115iRGBProXTProductID:
                case H150iRGBProXTProductID:
                case 0x0C2D:
                case 0x0C2E:
                case 0x0C2F:
                case 0x0C30:
                case EliteProductID:
                case 0x0C35:
                case 0x0C36:
                case 0x0C37:
                case 0x0C40:
                case 0x0C41:
                    return true;
                default:
                    return false;
            }
        }

        #endregion

        #region Internal

        /// <summary>
        /// Reads temperature from the underlying device or platform.
        /// </summary>
        /// <param name="status">The status used by the operation.</param>
        /// <param name="offset">The zero-based byte offset at which processing begins.</param>
        /// <returns>The temperature value read from the underlying device or platform.</returns>
        internal static double? ReadTemperature(byte[] status, int offset)
        {
            var raw = ReadUInt16LittleEndian(status, offset);

            if (raw == ushort.MaxValue)
            {
                return null;
            }

            double value = raw / TemperatureScale;

            return value < 120 ? value : (double?)null;
        }

        /// <summary>
        /// Calculates crc 8.
        /// </summary>
        /// <param name="data">The raw data to process.</param>
        /// <param name="offset">The zero-based byte offset at which processing begins.</param>
        /// <param name="count">The number of entries to process.</param>
        /// <returns>The calculated crc 8 value.</returns>
        internal static byte CalculateCrc8(byte[] data, int offset, int count)
        {
            byte crc = 0;

            // Corsair uses CRC-8/ATM (polynomial 0x07) over the selected report bytes, processed most-significant bit
            // first.
            for (int i = offset; i < offset + count; ++i)
            {
                crc ^= data[i];

                for (int bit = 0; bit < 8; ++bit)
                {
                    crc = (byte)((crc & 0x80) != 0 ? (crc << 1) ^ 0x07 : crc << 1);
                }
            }

            return crc;
        }

        #endregion

        #region Private

        /// <summary>
        /// Retrieves model name.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <returns>The requested model name.</returns>
        private static string GetModelName(HIDDevice device)
        {
            // Resolve the display model from the USB identity. Use the generic model for unknown identities.
            if (device == null)
            {
                return "RGB Platinum AIO";
            }

            switch (device.ProductID)
            {
                case CorsairOneProductID:
                    return "H100i Platinum Corsair One";
                case H115iPlatinumProductID:
                    return "H115i Platinum";
                case H100iPlatinumProductID:
                    return "H100i Platinum";
                case H100iPlatinumSEProductID:
                    return "H100i Platinum SE";
                case H100iRGBProXTProductID:
                    return "H100i RGB PRO XT";
                case H115iRGBProXTProductID:
                    return "H115i RGB PRO XT";
                case H150iRGBProXTProductID:
                    return "H150i RGB PRO XT";
                case EliteProductID:
                    return "Elite";
                default:
                    return "RGB Platinum AIO";
            }
        }

        /// <summary>
        /// Adds fan.
        /// </summary>
        /// <param name="index">The zero-based index of the target entry.</param>
        /// <param name="nameKey">The name key used by the operation.</param>
        /// <param name="nameIndex">The name index used by the operation.</param>
        /// <param name="controlType">The control type used by the operation.</param>
        private void AddFan(int index, SensorNameKey nameKey, int nameIndex, ControlType controlType)
        {
            var displayIndex = index + 1;

            var name = nameIndex > 0
                ? new LocalizedSensorName(nameKey, nameIndex)
                : new LocalizedSensorName(nameKey);

            var fanSensor = AddSensor(HardwareSensorID.FanPrefix + displayIndex, name, SensorType.Fan, HardwareUnits.RevolutionsPerMinute);

            _fanControls[index] = AddReadOnlyFanControl(HardwareControlID.ControlPrefix + displayIndex, new LocalizedSensorName(SensorNameKey.ControlName, name), fanSensor.ID, controlType);
        }

        /// <summary>
        /// Processes update for the Corsair platinum device component.
        /// </summary>
        /// <param name="status">The status used by the operation.</param>
        private void Update(byte[] status)
        {
            bool valid = status.Length >= 64 && status[4] == 0;

            SetSensorValue(HardwareSensorID.TemperaturePrefix + "Coolant", valid ? ReadTemperature(status, 7) : null);

            if (ProductID == CorsairOneProductID)
            {
                SetSensorValue(
                    HardwareSensorID.TemperaturePrefix + "GPUCoolant",
                    valid ? ReadTemperature(status, 49) : null);
            }

            SetFan(status, 0, 15, valid);
            SetFan(status, 1, 22, valid);
            SetFan(status, 2, 29, valid);
            SetFan(status, 3, 43, valid);
        }

        /// <summary>
        /// Updates fan.
        /// </summary>
        /// <param name="status">The status used by the operation.</param>
        /// <param name="index">The zero-based index of the target entry.</param>
        /// <param name="offset">The zero-based byte offset at which processing begins.</param>
        /// <param name="valid">The valid used by the operation.</param>
        private void SetFan(byte[] status, int index, int offset, bool valid)
        {
            double? rpm = null;

            if (valid)
            {
                var raw = ReadUInt16LittleEndian(status, offset);

                // Disconnected channels and corrupt reports can contain large sentinel-like values; do not expose
                // them as plausible fan speeds.
                if (raw < MaximumReasonableRPM)
                {
                    rpm = raw;
                }
            }

            SetSensorValue(HardwareSensorID.FanPrefix + (index + 1), rpm);

            if (_fanControls[index] != null)
            {
                _fanControls[index].CurrentMode = FanControlMode.Unknown;
            }
        }

        /// <summary>
        /// Attempts to read status.
        /// </summary>
        /// <param name="status">When this method returns, contains the status result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private bool TryReadStatus(out byte[] status)
        {
            status = null;

            // The status request carries a rolling sequence ID and CRC over the protocol payload;
            // both are required for the cooler to accept the frame.
            if (!Connection.TryOpenStream(out var stream))
            {
                return false;
            }

            using (stream)
            {
                try
                {
                    var request = new byte[ReportLength];

                    request[1]  = 0x3F;
                    request[2]  = NextSequenceID();
                    request[3]  = 0xFF;
                    request[64] = CalculateCrc8(request, 2, 62);

                    stream.Write(request, 0, request.Length);

                    var response = new byte[ReportLength];

                    var bytesRead = stream.Read(response, 0, response.Length);

                    if (bytesRead < ReportLength)
                    {
                        return false;
                    }

                    status = new byte[64];

                    Buffer.BlockCopy(response, 1, status, 0, status.Length);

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

        /// <summary>
        /// Processes next sequence ID for the Corsair platinum device component.
        /// </summary>
        /// <returns>The value produced by next sequence ID.</returns>
        private byte NextSequenceID()
        {
            _sequenceID += 0x08;

            if (_sequenceID == 0)
            {
                _sequenceID = 0x08;
            }

            return _sequenceID;
        }

        #endregion
    }
}
