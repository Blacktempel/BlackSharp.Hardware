// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions.Models;
using BlackSharp.Hardware.Abstractions.Units;
using BlackSharp.Hardware.SuperIO.Access;
using BlackSharp.Hardware.SuperIO.Models;

namespace BlackSharp.Hardware.SuperIO.SMBus
{
    /// <summary>
    /// Reads Nuvoton NCT75 SMBus sensor data from the underlying device or platform.
    /// </summary>
    internal sealed class NuvotonNct75SMBusSensorReader
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="NuvotonNct75SMBusSensorReader"/> class.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="access"/> is <see langword="null"/>.
        /// </exception>
        public NuvotonNct75SMBusSensorReader(ISMBusAccess access)
        {
            _access = access ?? throw new ArgumentNullException(nameof(access));
        }

        #endregion

        #region Fields

        /// <summary>
        /// Identifies the hardware register used for chip ID register.
        /// </summary>
        private const byte   ChipIDRegister                  = 0xFF;

        /// <summary>
        /// Identifies the hardware register used for fan low bits register.
        /// </summary>
        private const byte   FanLowBitsRegister              = 0x13;

        /// <summary>
        /// Synchronizes access to state shared by concurrent operations.
        /// </summary>
        private const double FanCounterClock                 = 1350000.0;

        /// <summary>
        /// Defines the fixed invalid fan counter value value used by this component.
        /// </summary>
        private const ushort InvalidFanCounterValue          = 0x1FF8;

        /// <summary>
        /// Identifies the hardware register used for vendor ID register.
        /// </summary>
        private const byte   VendorIDRegister                = 0xFE;

        /// <summary>
        /// Defines the fixed peci temperature fraction step value used by this component.
        /// </summary>
        private const double PeciTemperatureFractionStep     = 0.25;

        /// <summary>
        /// Defines the fixed standard temperature fraction step value used by this component.
        /// </summary>
        private const double StandardTemperatureFractionStep = 0.125;

        /// <summary>
        /// Defines the fixed voltage step value used by this component.
        /// </summary>
        private const double VoltageStep                     = 0.002;

        /// <summary>
        /// Stores the known candidate addresses entries used by this component.
        /// </summary>
        private static readonly byte[] s_candidateAddresses =
        {
            0x18, 0x19, 0x1A,
            0x28, 0x29, 0x2A, 0x2B, 0x2C, 0x2D, 0x2E, 0x2F,
            0x4C, 0x4D, 0x4E,
        };

        /// <summary>
        /// Stores the known voltage descriptors entries used by this component.
        /// </summary>
        private static readonly VoltageDescriptor[] s_voltageDescriptors =
        {
            new("VCC"  , 0x09, true , "VCC"  ),
            new("Vcore", 0x0A, false, "VCORE"),
            new("VSEN1", 0x0C, false, "VSEN1"),
            new("VSEN2", 0x0D, false, "VSEN2"),
            new("VSEN3", 0x0E, false, "VSEN3"),
        };

        /// <summary>
        /// Stores the known temperature descriptors entries used by this component.
        /// </summary>
        private static readonly TemperatureDescriptor[] s_temperatureDescriptors =
        {
            new("Motherboard", 0x04, 0x05, 5, StandardTemperatureFractionStep, "TEMP0"),
            new("CPU"        , 0x01, 0x05, 5, StandardTemperatureFractionStep, "TEMP1"),
            new("External2"  , 0x02, 0x05, 5, StandardTemperatureFractionStep, "TEMP2"),
            new("External3"  , 0x03, 0x05, 5, StandardTemperatureFractionStep, "TEMP3"),
            new("PECI0"      , 0x06, 0x08, 6, PeciTemperatureFractionStep    , "TEMP4"),
            new("PECI1"      , 0x07, 0x08, 6, PeciTemperatureFractionStep    , "TEMP5"),
        };

        /// <summary>
        /// Stores the known fan descriptors entries used by this component.
        /// </summary>
        private static readonly FanDescriptor[] s_fanDescriptors =
        {
            new("Fan #1", 0x10, "FAN1"),
            new("Fan #2", 0x11, "FAN2"),
            new("Fan #3", 0x12, "FAN3"),
        };

        /// <summary>
        /// Stores the access state associated with this instance.
        /// </summary>
        private readonly ISMBusAccess _access;

        #endregion

        #region Public

        /// <summary>
        /// Discovers devices.
        /// </summary>
        /// <returns>The discover devices entries.</returns>
        public IReadOnlyList<SMBusSuperIOChipDevice> DiscoverDevices()
        {
            // Without an accessible SMBus controller this optional reader simply exposes no DIMM sensors.
            if (!_access.TryGetSMBusControllers(out var controllers, out _))
            {
                return Array.Empty<SMBusSuperIOChipDevice>();
            }

            var result = new List<SMBusSuperIOChipDevice>();

            // Probe every SMBus controller for supported NCT75-family sensor devices.
            foreach (var controller in controllers)
            {
                if (!controller.IsIOEnabled)
                {
                    continue;
                }

                foreach (var address in s_candidateAddresses)
                {
                    if (TryDetect(controller.DriverIndex, address, out var device))
                    {
                        result.Add(device);
                    }
                }
            }

            return result;
        }

        /// <summary>
        /// Reads sensors from the underlying device or platform.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <returns>The sensors entries read from the underlying device or platform.</returns>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="device"/> is <see langword="null"/>.
        /// </exception>
        public IReadOnlyList<MainboardSensorReading> ReadSensors(SMBusSuperIOChipDevice device)
        {
            if (device == null)
            {
                throw new ArgumentNullException(nameof(device));
            }

            var readings = new List<MainboardSensorReading>();

            AddVoltageReadings(device, readings);

            AddTemperatureReadings(device, readings);

            AddFanReadings(device, readings);

            return readings;
        }

        /// <summary>
        /// Attempts to read register.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="register">The hardware register addressed by the operation.</param>
        /// <param name="value">When this method returns, contains the value result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        public bool TryReadRegister(SMBusSuperIOChipDevice device, byte register, out byte value)
        {
            if (device == null)
            {
                value = 0;

                return false;
            }

            try
            {
                return _access.TryReadByte(device.ControllerIndex, device.Address, register, out value, out _);
            }
            catch
            {
                value = 0;

                return false;
            }
        }

        #endregion

        #region Private

        /// <summary>
        /// Adds fan readings.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="readings">The readings used by the operation.</param>
        private void AddFanReadings(SMBusSuperIOChipDevice device, List<MainboardSensorReading> readings)
        {
            // The tachometer's low five bits are shared in one register; combine them with each
            // channel high byte before applying the inverse counter-to-RPM conversion.
            if (!TryReadRegister(device, FanLowBitsRegister, out var lowBits))
            {
                return;
            }

            // Read and decode every configured SMBus fan-speed channel.
            foreach (var descriptor in s_fanDescriptors)
            {
                if (!TryReadRegister(device, descriptor.Register, out var high))
                {
                    continue;
                }

                var     counter = (ushort)((high << 5) | (lowBits >> 3));
                double? value   = null;

                if (counter != 0 && counter < InvalidFanCounterValue)
                {
                    value = FanCounterClock / counter;
                }

                AddReading(
                    readings,
                    device,
                    MainboardSensorType.Fan,
                    descriptor.SensorID,
                    descriptor.Name,
                    descriptor.Register,
                    (uint)((high << 8) | lowBits),
                    value,
                    HardwareUnits.RevolutionsPerMinute);
            }
        }

        /// <summary>
        /// Adds temperature readings.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="readings">The readings used by the operation.</param>
        private void AddTemperatureReadings(SMBusSuperIOChipDevice device, List<MainboardSensorReading> readings)
        {
            // Read and decode every configured SMBus temperature channel.
            foreach (var descriptor in s_temperatureDescriptors)
            {
                if (!TryReadRegister(device, descriptor.Register, out var raw)
                 || !TryReadRegister(device, descriptor.FractionRegister, out var fractionRaw))
                {
                    continue;
                }

                double? value = null;

                // Combine the signed integer register with the descriptor-specific fractional bits.
                if (IsValidTemperature(raw))
                {
                    value = raw + ((fractionRaw >> descriptor.FractionShift) * descriptor.FractionStep);
                }

                AddReading(
                    readings,
                    device,
                    MainboardSensorType.Temperature,
                    descriptor.SensorID,
                    descriptor.Name,
                    descriptor.Register,
                    (uint)((raw << 8) | fractionRaw),
                    value,
                    HardwareUnits.Celsius);
            }
        }

        /// <summary>
        /// Adds voltage readings.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="readings">The readings used by the operation.</param>
        private void AddVoltageReadings(SMBusSuperIOChipDevice device, List<MainboardSensorReading> readings)
        {
            // Register 0x0F packs the two low ADC bits shared by the voltage channels; combine them
            // with each channel's high byte before applying its board-level input scaling.
            if (!TryReadRegister(device, 0x0F, out var lowBits))
            {
                return;
            }

            // Read and decode every configured SMBus voltage channel.
            foreach (var descriptor in s_voltageDescriptors)
            {
                if (!TryReadRegister(device, descriptor.Register, out var high))
                {
                    continue;
                }

                int raw = (high << 2) | (lowBits >> 6);

                if (descriptor.DoubleInput)
                {
                    raw *= 2;
                }

                double? value = raw == 0 ? null : raw * VoltageStep;

                AddReading(
                    readings,
                    device,
                    MainboardSensorType.Voltage,
                    descriptor.SensorID,
                    descriptor.Name,
                    descriptor.Register,
                    (uint)((high << 8) | lowBits),
                    value,
                    HardwareUnits.Volts);
            }
        }

        /// <summary>
        /// Adds reading.
        /// </summary>
        /// <param name="readings">The readings used by the operation.</param>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="sensorType">The sensor type used by the operation.</param>
        /// <param name="sensorID">The sensor identifier.</param>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <param name="register">The hardware register addressed by the operation.</param>
        /// <param name="rawValue">The raw value used by the operation.</param>
        /// <param name="value">The value to use for add reading.</param>
        /// <param name="unit">The unit used by the operation.</param>
        private static void AddReading(
            List<MainboardSensorReading> readings,
            SMBusSuperIOChipDevice device,
            MainboardSensorType sensorType,
            string sensorID,
            string name,
            byte register,
            uint rawValue,
            double? value,
            string unit)
        {
            if (!SensorValue.IsValid(value))
            {
                return;
            }

            var chip = device.Chip;

            readings.Add(new MainboardSensorReading
            {
                ChipIndex  = chip.Index,
                Vendor     = chip.Identity.Vendor,
                Chip       = chip.Identity.Chip,
                VendorName = chip.Identity.VendorName,
                ChipName   = chip.Identity.ChipName,
                SensorType = sensorType,
                SensorID   = SMBusSuperIOChipDevice.SensorIDPrefix + "." + sensorID,
                Name       = name,
                Register   = register,
                RawValue   = rawValue,
                Value      = value,
                Unit       = unit,
            });
        }

        /// <summary>
        /// Determines whether supported ID.
        /// </summary>
        /// <param name="vendorID">The vendor identifier.</param>
        /// <param name="chipID">The chip identifier.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool IsSupportedID(byte vendorID, byte chipID)
        {
            return vendorID == 0xC3 && (chipID & 0xF0) == 0x20;
        }

        /// <summary>
        /// Determines whether valid temperature.
        /// </summary>
        /// <param name="raw">The raw used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool IsValidTemperature(byte raw)
        {
            if (raw == 0x7F || raw == 0x80)
            {
                return false;
            }

            return raw < 0xC0;
        }

        /// <summary>
        /// Attempts to detect.
        /// </summary>
        /// <param name="controllerIndex">The controller index used by the operation.</param>
        /// <param name="address">The address used by the operation.</param>
        /// <param name="device">When this method returns, contains the device result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private bool TryDetect(uint controllerIndex, byte address, out SMBusSuperIOChipDevice device)
        {
            device = null;

            if (!ReadIDRegister(controllerIndex, address, VendorIDRegister, out var vendorID)
             || !ReadIDRegister(controllerIndex, address, ChipIDRegister  , out var chipID  )
             || !IsSupportedID(vendorID, chipID))
            {
                return false;
            }

            device = new SMBusSuperIOChipDevice(controllerIndex, address, vendorID, chipID);

            return true;
        }

        /// <summary>
        /// Reads ID register from the underlying device or platform.
        /// </summary>
        /// <param name="controllerIndex">The controller index used by the operation.</param>
        /// <param name="address">The address used by the operation.</param>
        /// <param name="register">The hardware register addressed by the operation.</param>
        /// <param name="value">When this method returns, contains the value result.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private bool ReadIDRegister(uint controllerIndex, byte address, byte register, out byte value)
        {
            try
            {
                return _access.TryReadByte(controllerIndex, address, register, out value, out _);
            }
            catch
            {
                value = 0;

                return false;
            }
        }

        #endregion

        #region Nested Types

        /// <summary>
        /// Represents fan descriptor data.
        /// </summary>
        readonly struct FanDescriptor
        {
            #region Constructor

            /// <summary>
            /// Initializes a new instance of the <see cref="FanDescriptor"/> class.
            /// </summary>
            /// <param name="name">The human-readable name associated with the target object.</param>
            /// <param name="register">The hardware register addressed by the operation.</param>
            /// <param name="sensorID">The sensor identifier.</param>
            public FanDescriptor(string name, byte register, string sensorID)
            {
                Name     = name;
                Register = register;
                SensorID = sensorID;
            }

            #endregion

            #region Properties

            /// <summary>
            /// Gets the name.
            /// </summary>
            public string Name { get; }

            /// <summary>
            /// Gets the register.
            /// </summary>
            public byte Register { get; }

            /// <summary>
            /// Gets the sensor identifier.
            /// </summary>
            public string SensorID { get; }

            #endregion
        }

        /// <summary>
        /// Represents temperature descriptor data.
        /// </summary>
        readonly struct TemperatureDescriptor
        {
            #region Constructor

            /// <summary>
            /// Initializes a new instance of the <see cref="TemperatureDescriptor"/> class.
            /// </summary>
            /// <param name="name">The human-readable name associated with the target object.</param>
            /// <param name="register">The hardware register addressed by the operation.</param>
            /// <param name="fractionRegister">The fraction register used by the operation.</param>
            /// <param name="fractionShift">The fraction shift used by the operation.</param>
            /// <param name="fractionStep">The fraction step used by the operation.</param>
            /// <param name="sensorID">The sensor identifier.</param>
            public TemperatureDescriptor(
                string name,
                byte register,
                byte fractionRegister,
                int fractionShift,
                double fractionStep,
                string sensorID)
            {
                Name             = name;
                Register         = register;
                FractionRegister = fractionRegister;
                FractionShift    = fractionShift;
                FractionStep     = fractionStep;
                SensorID         = sensorID;
            }

            #endregion

            #region Properties

            /// <summary>
            /// Gets the name.
            /// </summary>
            public string Name { get; }

            /// <summary>
            /// Gets the register.
            /// </summary>
            public byte Register { get; }

            /// <summary>
            /// Gets the fraction register.
            /// </summary>
            public byte FractionRegister { get; }

            /// <summary>
            /// Gets the fraction shift.
            /// </summary>
            public int FractionShift { get; }

            /// <summary>
            /// Gets the fraction step.
            /// </summary>
            public double FractionStep { get; }

            /// <summary>
            /// Gets the sensor identifier.
            /// </summary>
            public string SensorID { get; }

            #endregion
        }

        /// <summary>
        /// Represents voltage descriptor data.
        /// </summary>
        readonly struct VoltageDescriptor
        {
            #region Constructor

            /// <summary>
            /// Initializes a new instance of the <see cref="VoltageDescriptor"/> class.
            /// </summary>
            /// <param name="name">The human-readable name associated with the target object.</param>
            /// <param name="register">The hardware register addressed by the operation.</param>
            /// <param name="doubleInput">The double input used by the operation.</param>
            /// <param name="sensorID">The sensor identifier.</param>
            public VoltageDescriptor(string name, byte register, bool doubleInput, string sensorID)
            {
                Name        = name;
                Register    = register;
                DoubleInput = doubleInput;
                SensorID    = sensorID;
            }

            #endregion

            #region Properties

            /// <summary>
            /// Gets the name.
            /// </summary>
            public string Name { get; }

            /// <summary>
            /// Gets the register.
            /// </summary>
            public byte Register { get; }

            /// <summary>
            /// Gets the double input.
            /// </summary>
            public bool DoubleInput { get; }

            /// <summary>
            /// Gets the sensor identifier.
            /// </summary>
            public string SensorID { get; }

            #endregion
        }

        #endregion
    }
}
