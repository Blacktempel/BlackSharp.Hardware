// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Extensions;
using BlackSharp.Core.Threading;
using BlackSharp.Hardware.Abstractions;
using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Abstractions.Units;
using BlackSharp.Hardware.Cooler.Devices;
using BlackSharp.Hardware.Cooler.Models;
using BlackSharp.Hardware.Cooler.Provider;
using BlackSharp.Hardware.Localization;
using BlackSharp.IO.HID;
using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.Cooler.Protocols.MSI
{
    /// <summary>
    /// Provides the MSI core liquid device implementation used by the hardware monitoring system.
    /// </summary>
    internal sealed class MSICoreLiquidDevice : HIDCoolerDeviceBase, ICoolerDeviceFanControlState
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MSICoreLiquidDevice"/> class.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="options">The options that control the operation.</param>
        /// <param name="profile">The hardware or device profile that controls interpretation of the data.</param>
        /// <param name="connection">The report connection to use for the controller.</param>
        private MSICoreLiquidDevice(
            HIDDevice device,
            CoolerHardwareProviderOptions options,
            MSICoreLiquidProfile profile,
            IHIDReportConnection connection)
            : base(device, options, "MSI", profile.Name, CoolerProtocol.MSICoreLiquid, connection)
        {
            _profile = profile;
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the expected size of data length.
        /// </summary>
        private const int DataLength = 64;

        /// <summary>
        /// Defines the stable prefix used when creating request prefix identifiers.
        /// </summary>
        private const byte RequestPrefix = 0xD0;

        /// <summary>
        /// Defines the fixed status command value used by this component.
        /// </summary>
        private const byte StatusCommand = 0x31;

        /// <summary>
        /// Defines the fixed fan duty configuration command value used by this component.
        /// </summary>
        private const byte FanDutyConfigurationCommand = 0x32;

        /// <summary>
        /// Defines the fixed fan temperature configuration command value used by this component.
        /// </summary>
        private const byte FanTemperatureConfigurationCommand = 0x33;

        /// <summary>
        /// Defines the fixed set fan duty configuration command value used by this component.
        /// </summary>
        private const byte SetFanDutyConfigurationCommand = 0x40;

        /// <summary>
        /// Defines the fixed set fan temperature configuration command value used by this component.
        /// </summary>
        private const byte SetFanTemperatureConfigurationCommand = 0x41;

        /// <summary>
        /// Identifies the USB vendor used by most CoreLiquid models.
        /// </summary>
        private const int CoreLiquidVendorID = 0x0DB0;

        /// <summary>
        /// Identifies the S360 USB product shared by its variants.
        /// </summary>
        private const int S360ProductID = 0x9BA6;

        /// <summary>
        /// Identifies the S360 controller shared by its variants.
        /// </summary>
        private const int S360ControllerProductID = 0x6A05;

        /// <summary>
        /// Synchronizes access to state shared by concurrent operations.
        /// </summary>
        private static readonly object s_usbLock = new();

        /// <summary>
        /// Stores the known profiles entries used by this component.
        /// </summary>
        private static readonly MSICoreLiquidProfile[] s_profiles =
        {
            new MSICoreLiquidProfile(MSICoreLiquidDeviceType.S280   , CoreLiquidVendorID, 0x75B6       , 0x6A04                 , "MSI CoreLiquid S280"    ),
            new MSICoreLiquidProfile(MSICoreLiquidDeviceType.S360   , CoreLiquidVendorID, S360ProductID, S360ControllerProductID, "MSI CoreLiquid S360"    ),
            new MSICoreLiquidProfile(MSICoreLiquidDeviceType.S360MEG, 0x1462            , S360ProductID, S360ControllerProductID, "MSI CoreLiquid S360 MEG"),
            new MSICoreLiquidProfile(MSICoreLiquidDeviceType.X360   , CoreLiquidVendorID, 0x5259       , 0x6A11                 , "MSI CoreLiquid X360"    ),
            new MSICoreLiquidProfile(MSICoreLiquidDeviceType.X240   , CoreLiquidVendorID, 0xC7B2       , 0x6A10                 , "MSI CoreLiquid X240"    ),
            new MSICoreLiquidProfile(MSICoreLiquidDeviceType.D360   , CoreLiquidVendorID, 0x8DBF       , 0x6A15                 , "MSI CoreLiquid D360"    ),
            new MSICoreLiquidProfile(MSICoreLiquidDeviceType.D240   , CoreLiquidVendorID, 0xD085       , 0x6A16                 , "MSI CoreLiquid D240"    ),
        };

        /// <summary>
        /// Stores the profile state associated with this instance.
        /// </summary>
        private readonly MSICoreLiquidProfile _profile;

        /// <summary>
        /// Stores the known controls entries used by this component.
        /// </summary>
        private CoolerFanControlChannel[] _controls = Array.Empty<CoolerFanControlChannel>();

        /// <summary>
        /// Preserves each changed fan's complete original duty configuration, including its firmware mode.
        /// </summary>
        private readonly MsiFanConfigure?[] _originalDutyConfigurations = new MsiFanConfigure?[5];

        /// <summary>
        /// Preserves the original temperature curve for each changed fan.
        /// </summary>
        private readonly MsiFanConfigure?[] _originalTemperatureConfigurations = new MsiFanConfigure?[5];

        /// <summary>
        /// Tracks channels for which a device write was attempted after capturing the original configuration.
        /// </summary>
        private readonly bool[] _changedFanConfigurations = new bool[5];

        /// <summary>
        /// Stores the disposed state associated with this instance.
        /// </summary>
        private bool _disposed;

        /// <summary>
        /// Stores the initial configuration read state associated with this instance.
        /// </summary>
        private bool _initialConfigurationRead;

        /// <summary>
        /// Stores the initial status state associated with this instance.
        /// </summary>
        private MSICoreLiquidStatus _initialStatus;

        #endregion

        #region Public

        /// <inheritdoc/>
        public override bool Initialize()
        {
            // Prime protocol state and capability-dependent channels before the first status exchange is decoded.
            var  status = new MSICoreLiquidStatus();
            bool configurationRead = false;

            if (!TryExecuteTransaction(StatusCommand, status))
            {
                return false;
            }

            configurationRead = TryExecuteTransaction(FanDutyConfigurationCommand, status);

            _initialConfigurationRead = configurationRead;
            _initialStatus = status;

            InitializeSensorModel();

            return true;
        }

        /// <inheritdoc/>
        public override void Dispose()
        {
            lock (s_usbLock)
            {
                if (_disposed)
                {
                    return;
                }

                _disposed = true;

                _initialStatus = null;
                _initialConfigurationRead = false;
            }

            base.Dispose();
        }

        /// <inheritdoc/>
        public override bool Refresh()
        {
            var status = _initialStatus;
            var configurationRead = status != null && _initialConfigurationRead;

            _initialConfigurationRead = false;
            _initialStatus = null;

            // Consume the initialization snapshot once, then request fresh status for every subsequent refresh.
            if (status == null)
            {
                status = new MSICoreLiquidStatus();

                if (!TryExecuteTransaction(StatusCommand, status))
                {
                    ClearSensorValues();

                    return false;
                }

                configurationRead = TryExecuteTransaction(FanDutyConfigurationCommand, status);
            }

            UpdateStatus(status, configurationRead);

            return true;
        }

        /// <inheritdoc/>
        public override bool TrySetAutomaticFanControl(CoolerFanControlChannel control)
        {
            return TrySetAutomaticFanControlCore(control, targetControl =>
            {
                lock (s_usbLock)
                {
                    // Preserve the last live duty.
                    byte currentDuty = targetControl.CurrentDutyPercent is >= 0 and <= 100
                        ? (byte)Math.Round(targetControl.CurrentDutyPercent.Value)
                        : (byte)0;

                    var status = new MSICoreLiquidStatus();

                    if (!TryReadFanConfigurations(status))
                    {
                        return null;
                    }

                    var fan = GetFanFromControl(status, targetControl);

                    if (fan == null)
                    {
                        return null;
                    }

                    fan.ConfigureDuty.Mode = MsiFanMode.Bios;

                    var index = Array.IndexOf(_controls, targetControl);

                    if (index < 0 || !_originalDutyConfigurations[index].HasValue)
                    {
                        return null;
                    }

                    _changedFanConfigurations[index] = true;

                    if (!TryExecuteTransaction(SetFanDutyConfigurationCommand, status))
                    {
                        RollBackFailedFanControlWrite(index);

                        return null;
                    }

                    // An OS-level write can succeed even when firmware ignores the command.
                    var verified = new MSICoreLiquidStatus();

                    if (!TryExecuteTransaction(FanDutyConfigurationCommand, verified)
                     || verified.Fans[index].ConfigureDuty.Mode != MsiFanMode.Bios)
                    {
                        RollBackFailedFanControlWrite(index);

                        return null;
                    }

                    return currentDuty;
                }
            });
        }

        /// <inheritdoc/>
        public override bool TrySetFanControlMode(CoolerFanControlChannel control, FanControlMode mode)
        {
            if (mode == FanControlMode.Automatic)
            {
                return TrySetAutomaticFanControl(control);
            }

            if (mode != FanControlMode.ManualDuty
             || control == null
             || !control.CurrentDutyPercent.HasValue)
            {
                return false;
            }

            return TrySetManualFanDutyPercent(control, (int)Math.Round(control.CurrentDutyPercent.Value));
        }

        /// <inheritdoc/>
        public override bool TrySetManualFanDutyPercent(CoolerFanControlChannel control, int dutyPercent)
        {
            return TrySetManualFanDutyPercentCore(control, dutyPercent, (targetControl, value) =>
            {
                lock (s_usbLock)
                {
                    var index = Array.IndexOf(_controls, targetControl);

                    if (index < 0 || !_originalDutyConfigurations[index].HasValue)
                    {
                        return false;
                    }

                    var status = new MSICoreLiquidStatus();

                    if (!TryReadFanConfigurations(status))
                    {
                        return false;
                    }

                    var fan = GetFanFromControl(status, targetControl);

                    if (fan == null)
                    {
                        return false;
                    }

                    // Switch the device to Custom first, then read
                    // its new configuration before writing the duty and temperature curves.
                    fan.ConfigureDuty.Mode = MsiFanMode.Custom;
                    _changedFanConfigurations[index] = true;

                    if (!TryExecuteTransaction(SetFanDutyConfigurationCommand, status))
                    {
                        return RollBackFailedFanControlWrite(index);
                    }

                    status = new MSICoreLiquidStatus();

                    if (!TryReadFanConfigurations(status))
                    {
                        return RollBackFailedFanControlWrite(index);
                    }

                    fan = status.Fans[index];

                    if (fan.ConfigureDuty.Mode != MsiFanMode.Custom)
                    {
                        return RollBackFailedFanControlWrite(index);
                    }

                    fan.ConfigureDuty.Item0 = value;
                    fan.ConfigureTemperature.Item0 = 0;

                    fan.ConfigureDuty.Item1 = value;
                    fan.ConfigureTemperature.Item1 = 90;

                    fan.ConfigureDuty.Item2 = 100;
                    fan.ConfigureTemperature.Item2 = 91;

                    fan.ConfigureDuty.Item3 = 100;
                    fan.ConfigureTemperature.Item3 = 95;

                    if (!TryExecuteTransaction(SetFanDutyConfigurationCommand, status)
                     || !TryExecuteTransaction(SetFanTemperatureConfigurationCommand, status))
                    {
                        return RollBackFailedFanControlWrite(index);
                    }

                    var verified = new MSICoreLiquidStatus();

                    if (!TryReadFanConfigurations(verified))
                    {
                        return RollBackFailedFanControlWrite(index);
                    }

                    var verifiedFan = verified.Fans[index];

                    if (verifiedFan.ConfigureDuty.Mode == MsiFanMode.Custom
                     && verifiedFan.ConfigureDuty.Item0 == value
                     && verifiedFan.ConfigureDuty.Item1 == value
                     && verifiedFan.ConfigureDuty.Item2 == 100
                     && verifiedFan.ConfigureDuty.Item3 == 100
                     && verifiedFan.ConfigureTemperature.Item0 == 0
                     && verifiedFan.ConfigureTemperature.Item1 == 90
                     && verifiedFan.ConfigureTemperature.Item2 == 91
                     && verifiedFan.ConfigureTemperature.Item3 == 95)
                    {
                        return true;
                    }

                    return RollBackFailedFanControlWrite(index);
                }
            });
        }

        /// <summary>
        /// Attempts to create.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="options">The options that control the operation.</param>
        /// <param name="cooler">When this method returns, contains the cooler result.</param>
        /// <param name="connection">The optional report connection for the controller.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        public static bool TryCreate(
            HIDDevice device,
            CoolerHardwareProviderOptions options,
            out MSICoreLiquidDevice cooler,
            IHIDReportConnection connection = null)
        {
            cooler = null;

            if (device == null)
            {
                return false;
            }

            // Select the protocol layout whose controller identity matches the attached MSI cooler.
            foreach (var profile in s_profiles)
            {
                // Select the report layout using the controller product ID.
                if (device.VendorID  == profile.VendorID
                 && device.ProductID == profile.ControllerProductID)
                {
                    cooler = new MSICoreLiquidDevice(device, options, profile, connection);

                    return true;
                }
            }

            return false;
        }

        #endregion

        #region Internal

        /// <summary>
        /// Applies automatic fan control through a caller-provided protocol transaction.
        /// </summary>
        internal bool TrySetAutomaticFanControlCore(
            CoolerFanControlChannel control,
            Func<CoolerFanControlChannel, byte?> writeConfiguration)
        {
            if (!IsFanControl(control)
             || !control.CanSetAutomaticMode
             || writeConfiguration == null)
            {
                return false;
            }

            var currentDuty = writeConfiguration(control);

            if (!currentDuty.HasValue)
            {
                return false;
            }

            control.CurrentMode        = FanControlMode.Automatic;
            control.CurrentDutyPercent = currentDuty.Value;

            return true;
        }

        /// <summary>
        /// Applies manual fan control through a caller-provided protocol transaction.
        /// </summary>
        internal bool TrySetManualFanDutyPercentCore(
            CoolerFanControlChannel control,
            int dutyPercent,
            Func<CoolerFanControlChannel, byte, bool> writeConfiguration)
        {
            if (!IsFanControl(control)
             || !control.CanSetManualDuty
             || writeConfiguration == null)
            {
                return false;
            }

            var value = (byte)ClampDuty(dutyPercent, control.MinimumDutyPercent);

            if (!writeConfiguration(control, value))
            {
                return false;
            }

            control.CurrentMode        = FanControlMode.ManualDuty;
            control.CurrentDutyPercent = value;

            return true;
        }

        /// <summary>
        /// Writes an MSI command at its protocol-defined report length.
        /// </summary>
        /// <param name="write">Writes the complete report.</param>
        /// <param name="command">The 64-byte MSI command.</param>
        /// <returns><see langword="true"/> when the report was written.</returns>
        internal static bool TryWriteCommandCore(Action<byte[]> write, byte[] command)
        {
            return TryWriteCore(write, command, DataLength);
        }

        /// <summary>
        /// Creates the profile-specific MSI sensor and control topology.
        /// </summary>
        internal void InitializeSensorModel()
        {
            if (_profile.DeviceType == MSICoreLiquidDeviceType.S360)
            {
                AddFan("Fan1", SensorNameKey.RadiatorFan, 1, ControlType.Fan );
                AddFan("Fan4", SensorNameKey.PumpFan    , 4, ControlType.Pump);
                AddFan("Fan5", SensorNameKey.Pump       , 5, ControlType.Pump);
            }
            else
            {
                for (int fan = 1; fan <= 5; ++fan)
                {
                    AddFan("Fan" + fan, SensorNameKey.FanSpaceNumber, fan, ControlType.Fan, fan);
                }
            }

            AddSensor(HardwareSensorID.TemperaturePrefix + "Inlet"  , SensorNameKey.InletTemperature  , SensorType.Temperature, HardwareUnits.Celsius);
            AddSensor(HardwareSensorID.TemperaturePrefix + "Liquid" , SensorNameKey.LiquidTemperature , SensorType.Temperature, HardwareUnits.Celsius);
            AddSensor(HardwareSensorID.TemperaturePrefix + "Sensor1", SensorNameKey.TemperatureSensor1, SensorType.Temperature, HardwareUnits.Celsius);
            AddSensor(HardwareSensorID.TemperaturePrefix + "Sensor2", SensorNameKey.TemperatureSensor2, SensorType.Temperature, HardwareUnits.Celsius);
        }

        /// <summary>
        /// Applies MSI status data. Applies the duty configuration when present.
        /// </summary>
        /// <param name="statusData">The raw status response.</param>
        /// <param name="configurationData">The optional raw duty-configuration response.</param>
        /// <returns><see langword="true"/> when the status response is valid; otherwise, <see langword="false"/>.</returns>
        internal bool ApplyStatus(byte[] statusData, byte[] configurationData)
        {
            var status = new MSICoreLiquidStatus();

            if (!TryDecodeStatus(statusData, status))
            {
                return false;
            }

            var configurationRead = configurationData != null
                                 && TryDecodeFanConfigurations(
                                        configurationData,
                                        status,
                                        FanDutyConfigurationCommand,
                                        false,
                                        (fan, configuration) => fan.ConfigureDuty = configuration);

            UpdateStatus(status, configurationRead);

            return true;
        }

        #endregion

        #region Private

        /// <inheritdoc/>
        bool ICoolerDeviceFanControlState.TryCaptureFanControlState(CoolerFanControlChannel control)
        {
            lock (s_usbLock)
            {
                var index = Array.IndexOf(_controls, control);

                if (_disposed || control == null || !control.CanWrite || index < 0)
                {
                    return false;
                }

                if (_originalDutyConfigurations[index].HasValue)
                {
                    return true;
                }

                // Read both protocol records immediately before the first write. The common fan-control
                // modes cannot represent MSI's Silent, Game, Smart, or custom temperature curves.
                var status = new MSICoreLiquidStatus();

                if (!TryReadFanConfigurations(status))
                {
                    return false;
                }

                _originalDutyConfigurations[index]        = status.Fans[index].ConfigureDuty;
                _originalTemperatureConfigurations[index] = status.Fans[index].ConfigureTemperature;

                return true;
            }
        }

        /// <inheritdoc/>
        bool ICoolerDeviceFanControlState.TryRestoreFanControlState()
        {
            lock (s_usbLock)
            {
                if (_disposed)
                {
                    return false;
                }

                if (!_changedFanConfigurations.Any(changed => changed))
                {
                    return true;
                }

                return TryRestoreFanConfigurations(null);
            }
        }

        /// <summary>
        /// Restores the captured configuration of one fan or all changed fans using fresh device state.
        /// </summary>
        /// <param name="targetIndex">The zero-based fan index, or <see langword="null"/> for all changed fans.</param>
        /// <returns><see langword="true"/> when the original configurations were written.</returns>
        private bool TryRestoreFanConfigurations(int? targetIndex)
        {
            // Merge only changed channels into a fresh snapshot so unrelated fan settings are preserved.
            var status = new MSICoreLiquidStatus();

            if (!TryReadFanConfigurations(status))
            {
                return false;
            }

            for (int index = 0; index < status.Fans.Count; ++index)
            {
                if (!_changedFanConfigurations[index]
                 || (targetIndex.HasValue && targetIndex.Value != index)
                 || !_originalDutyConfigurations[index].HasValue
                 || !_originalTemperatureConfigurations[index].HasValue)
                {
                    continue;
                }

                status.Fans[index].ConfigureDuty        = _originalDutyConfigurations[index].Value;
                status.Fans[index].ConfigureTemperature = _originalTemperatureConfigurations[index].Value;
            }

            return TryExecuteTransaction(SetFanDutyConfigurationCommand, status)
                && TryExecuteTransaction(SetFanTemperatureConfigurationCommand, status);
        }

        /// <summary>
        /// Restores the saved state of the fan whose control write failed.
        /// </summary>
        /// <param name="index">The zero-based fan index.</param>
        /// <returns><see langword="false"/> so the failed write is never reported as successful.</returns>
        private bool RollBackFailedFanControlWrite(int index)
        {
            if (TryRestoreFanConfigurations(index))
            {
                _changedFanConfigurations[index] = false;
            }

            return false;
        }

        /// <summary>
        /// Adds fan.
        /// </summary>
        /// <param name="localID">The local identifier.</param>
        /// <param name="nameKey">The name key used by the operation.</param>
        /// <param name="fanIndex">The fan index used by the operation.</param>
        /// <param name="controlType">The control type used by the operation.</param>
        /// <param name="nameIndex">The name index used by the operation.</param>
        private void AddFan(string localID, SensorNameKey nameKey, int fanIndex, ControlType controlType, int nameIndex = 0)
        {
            var name = nameIndex > 0
                ? new LocalizedSensorName(nameKey, nameIndex)
                : new LocalizedSensorName(nameKey);

            var sensor = AddSensor(localID, name, SensorType.Fan, HardwareUnits.RevolutionsPerMinute);

            var controls = _controls;

            // Profiles can expose fewer channels, but the status packet has five fixed fan slots. Keep the lookup
            // array aligned with those one-based protocol indexes.
            if (controls.Length < 5)
            {
                Array.Resize(ref controls, 5);

                _controls = controls;
            }

            var index = fanIndex - 1;

            controls[index] =
                AddFanControl(
                    HardwareControlID.ControlPrefix + "Fan" + fanIndex,
                    new LocalizedSensorName(SensorNameKey.ControlName, name),
                    sensor.ID,
                    controlType,
                    true,
                    true,
                    Options.EnableFanControlWrites,
                    0,
                    "MSI CoreLiquid fan-control writes update the device curve and add a high-temperature fail-safe at 91 C and 95 C.");
        }

        /// <summary>
        /// Retrieves fan from control.
        /// </summary>
        /// <param name="status">The status used by the operation.</param>
        /// <param name="control">The control used by the operation.</param>
        /// <returns>The requested fan from control.</returns>
        private MsiFan GetFanFromControl(MSICoreLiquidStatus status, CoolerFanControlChannel control)
        {
            // Reference identity is intentional: each control is created for exactly one status slot and display
            // names are not guaranteed to be unique.
            if (ReferenceEquals(control, _controls[0]))
            {
                return status.Fan1;
            }

            if (ReferenceEquals(control, _controls[1]))
            {
                return status.Fan2;
            }

            if (ReferenceEquals(control, _controls[2]))
            {
                return status.Fan3;
            }

            if (ReferenceEquals(control, _controls[3]))
            {
                return status.Fan4;
            }

            if (ReferenceEquals(control, _controls[4]))
            {
                return status.Fan5;
            }

            return null;
        }

        /// <summary>
        /// Reads both MSI configuration reports using separate HID streams.
        /// </summary>
        /// <param name="status">Receives the duty and temperature configurations.</param>
        /// <returns><see langword="true"/> when both reports were read.</returns>
        private bool TryReadFanConfigurations(MSICoreLiquidStatus status)
        {
            return TryExecuteTransaction(FanDutyConfigurationCommand, status)
                && TryExecuteTransaction(FanTemperatureConfigurationCommand, status);
        }

        /// <summary>
        /// Reads fan configuration from the underlying device or platform.
        /// </summary>
        /// <param name="stream">The stream used by the operation.</param>
        /// <param name="status">The status used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private bool ReadFanConfiguration(Stream stream, MSICoreLiquidStatus status)
        {
            return ReadFanConfigurations(
                stream,
                status,
                FanDutyConfigurationCommand,
                false,
                (fan, configuration) => fan.ConfigureDuty = configuration);
        }

        /// <summary>
        /// Reads fan temperature configuration from the underlying device or platform.
        /// </summary>
        /// <param name="stream">The stream used by the operation.</param>
        /// <param name="status">The status used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private bool ReadFanTemperatureConfiguration(Stream stream, MSICoreLiquidStatus status)
        {
            return ReadFanConfigurations(
                stream,
                status,
                FanTemperatureConfigurationCommand,
                true,
                (fan, configuration) => fan.ConfigureTemperature = configuration);
        }

        /// <summary>
        /// Reads fan configurations from the underlying device or platform.
        /// </summary>
        /// <param name="stream">The stream used by the operation.</param>
        /// <param name="status">The status used by the operation.</param>
        /// <param name="command">The command used by the operation.</param>
        /// <param name="allowDutyResponse">The allow duty response used by the operation.</param>
        /// <param name="applyConfiguration">The apply configuration used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private bool ReadFanConfigurations(
            Stream stream,
            MSICoreLiquidStatus status,
            byte command,
            bool allowDutyResponse,
            Action<MsiFan, MsiFanConfigure> applyConfiguration)
        {
            if (!Exchange(stream, command, allowDutyResponse, out var data))
            {
                return false;
            }

            return TryDecodeFanConfigurations(
                data,
                status,
                command,
                allowDutyResponse,
                applyConfiguration);
        }

        /// <summary>
        /// Decodes the five fixed MSI fan-configuration records from a validated response.
        /// </summary>
        private static bool TryDecodeFanConfigurations(
            byte[] data,
            MSICoreLiquidStatus status,
            byte command,
            bool allowDutyResponse,
            Action<MsiFan, MsiFanConfigure> applyConfiguration)
        {
            if (data == null
             || data.Length < 2 + status.Fans.Count * MsiFanConfigure.Size
             || (data[1] != command
              && (!allowDutyResponse || data[1] != FanDutyConfigurationCommand)))
            {
                return false;
            }

            int offset = 2;

            // Decode and apply the fixed-size configuration record belonging to each fan channel.
            foreach (var fan in status.Fans)
            {
                var configuration =
                    MarshalExtensions.FromBytes<MsiFanConfigure>(data, offset);

                applyConfiguration(fan, configuration);

                offset += MsiFanConfigure.Size;
            }

            return true;
        }

        /// <summary>
        /// Reads status from the underlying device or platform.
        /// </summary>
        /// <param name="stream">The stream used by the operation.</param>
        /// <param name="status">The status used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private bool ReadStatus(Stream stream, MSICoreLiquidStatus status)
        {
            if (!Exchange(stream, StatusCommand, false, out var data))
            {
                return false;
            }

            return TryDecodeStatus(data, status);
        }

        /// <summary>
        /// Decodes a complete MSI status response.
        /// </summary>
        private static bool TryDecodeStatus(byte[] data, MSICoreLiquidStatus status)
        {
            if (data == null || data.Length < 32 || data[1] != StatusCommand)
            {
                return false;
            }

            for (int index = 0; index < status.Fans.Count; ++index)
            {
                status.Fans[index].Speed = ReadUInt16LittleEndian(data,  2 + index * 2);
                status.Fans[index].Duty  = ReadUInt16LittleEndian(data, 22 + index * 2);
            }

            status.TemperatureInlet  = data[12];
            status.TemperatureOutlet = data[14];

            status.TemperatureSensor1 = ReadUInt16LittleEndian(data, 16);
            status.TemperatureSensor2 = ReadUInt16LittleEndian(data, 18);

            return true;
        }

        /// <summary>
        /// Applies a decoded MSI status snapshot to the registered sensor and control model.
        /// </summary>
        private void UpdateStatus(MSICoreLiquidStatus status, bool configurationRead)
        {
            SetSensorValue("Fan1", status.Fan1.Speed);
            SetSensorValue("Fan2", status.Fan2.Speed);
            SetSensorValue("Fan3", status.Fan3.Speed);
            SetSensorValue("Fan4", status.Fan4.Speed);
            SetSensorValue("Fan5", status.Fan5.Speed);

            SetSensorValue(HardwareSensorID.TemperaturePrefix + "Inlet" , status.TemperatureInlet );
            SetSensorValue(HardwareSensorID.TemperaturePrefix + "Liquid", status.TemperatureOutlet);

            SetSensorValue(
                HardwareSensorID.TemperaturePrefix + "Sensor1",
                status.TemperatureSensor1 == 125 ? null : (double?)status.TemperatureSensor1);
            SetSensorValue(
                HardwareSensorID.TemperaturePrefix + "Sensor2",
                status.TemperatureSensor2 == 125 ? null : (double?)status.TemperatureSensor2);

            UpdateControl(_controls, 0, status.Fan1, configurationRead);
            UpdateControl(_controls, 1, status.Fan2, configurationRead);
            UpdateControl(_controls, 2, status.Fan3, configurationRead);
            UpdateControl(_controls, 3, status.Fan4, configurationRead);
            UpdateControl(_controls, 4, status.Fan5, configurationRead);
        }

        /// <summary>
        /// Writes fan configuration to the underlying device or platform.
        /// </summary>
        /// <param name="stream">The stream used by the operation.</param>
        /// <param name="status">The status used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private bool WriteFanConfiguration(Stream stream, MSICoreLiquidStatus status)
        {
            return WriteFanConfigurations(stream, status, SetFanDutyConfigurationCommand, fan => fan.ConfigureDuty);
        }

        /// <summary>
        /// Writes fan temperature configuration to the underlying device or platform.
        /// </summary>
        /// <param name="stream">The stream used by the operation.</param>
        /// <param name="status">The status used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private bool WriteFanTemperatureConfiguration(Stream stream, MSICoreLiquidStatus status)
        {
            return WriteFanConfigurations(
                stream,
                status,
                SetFanTemperatureConfigurationCommand,
                fan => fan.ConfigureTemperature);
        }

        /// <summary>
        /// Writes fan configurations to the underlying device or platform.
        /// </summary>
        /// <param name="stream">The stream used by the operation.</param>
        /// <param name="status">The status used by the operation.</param>
        /// <param name="command">The command used by the operation.</param>
        /// <param name="getConfiguration">The get configuration used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private bool WriteFanConfigurations(
            Stream stream,
            MSICoreLiquidStatus status,
            byte command,
            Func<MsiFan, MsiFanConfigure> getConfiguration)
        {
            var data = CreateCommand(command);
            int offset = 2;

            foreach (var fan in status.Fans)
            {
                MarshalExtensions.CopyToBytes(getConfiguration(fan), data, offset);

                offset += MsiFanConfigure.Size;
            }

            return WriteCommand(stream, data);
        }

        /// <summary>
        /// Processes exchange for the MSI core liquid device component.
        /// </summary>
        /// <param name="stream">The stream used by the operation.</param>
        /// <param name="command">The command used by the operation.</param>
        /// <param name="allowDutyResponse">The allow duty response used by the operation.</param>
        /// <param name="response">When this method returns, contains the response result.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private bool Exchange(Stream stream, byte command, bool allowDutyResponse, out byte[] response)
        {
            // Pair each command with its matching response report; unrelated asynchronous HID reports must not satisfy the exchange.
            response = null;

            var request = CreateCommand(command);

            if (!WriteCommand(stream, request))
            {
                return false;
            }

            Thread.Sleep(10);

            var started = Environment.TickCount;

            // Read reports until the requested MSI response arrives or the connection timeout is exhausted.
            while (true)
            {
                var remaining = TimeoutUtilities.GetRemainingMilliseconds(started, IOTimeoutMilliseconds);

                if (remaining == 0)
                {
                    return false;
                }

                stream.ReadTimeout = remaining;

                if (!TryReadInput(stream, DataLength, out var input))
                {
                    return false;
                }

                if (input.Length > 1
                 && (input[1] == command
                  || (allowDutyResponse
                   && input[1] == FanDutyConfigurationCommand)))
                {
                    stream.ReadTimeout = IOTimeoutMilliseconds;
                    response = input;

                    return true;
                }
            }
        }

        /// <summary>
        /// Executes one MSI command under the shared USB lock.
        /// </summary>
        /// <param name="command">The protocol command to execute.</param>
        /// <param name="status">The status read or sent by the command.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private bool TryExecuteTransaction(byte command, MSICoreLiquidStatus status)
        {
            // MSI coolers share one USB command endpoint, so serialize complete open/write/read exchanges across instances.
            lock (s_usbLock)
            {
                if (_disposed || !Connection.TryOpenStream(out var stream))
                {
                    return false;
                }

                using (stream)
                {
                    try
                    {
                        return command switch
                        {
                            StatusCommand                         => ReadStatus(stream, status),
                            FanDutyConfigurationCommand           => ReadFanConfiguration(stream, status),
                            FanTemperatureConfigurationCommand    => ReadFanTemperatureConfiguration(stream, status),
                            SetFanDutyConfigurationCommand        => WriteFanConfiguration(stream, status),
                            SetFanTemperatureConfigurationCommand => WriteFanTemperatureConfiguration(stream, status),
                            _                                     => false,
                        };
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
                    catch (NotSupportedException)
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
        /// Writes command to the underlying device or platform.
        /// </summary>
        /// <param name="stream">The stream used by the operation.</param>
        /// <param name="command">The command used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private bool WriteCommand(Stream stream, byte[] command)
        {
            // MSI commands are fixed 64-byte reports. The generic HID writer pads to the
            // descriptor's maximum report size, which may describe a different report ID.
            return TryWriteCommandCore(report => stream.Write(report, 0, report.Length), command);
        }

        /// <summary>
        /// Creates command.
        /// </summary>
        /// <param name="command">The command used by the operation.</param>
        /// <returns>The newly created command entries.</returns>
        private static byte[] CreateCommand(byte command)
        {
            var data = new byte[DataLength];

            data[0] = RequestPrefix;
            data[1] = command;

            return data;
        }

        /// <summary>
        /// Updates control.
        /// </summary>
        /// <param name="controls">The controls used by the operation.</param>
        /// <param name="index">The zero-based index of the target entry.</param>
        /// <param name="fan">The decoded fan status and optional configuration.</param>
        /// <param name="configurationRead">Whether the firmware mode was read successfully.</param>
        private static void UpdateControl(CoolerFanControlChannel[] controls, int index, MsiFan fan, bool configurationRead)
        {
            if (controls == null || index < 0 || index >= controls.Length)
            {
                return;
            }

            var control = controls[index];

            if (control == null)
            {
                return;
            }

            // Item0 is only the first configured curve point; the live duty is in the status report.
            control.CurrentDutyPercent = fan.Duty <= 100 ? fan.Duty : null;

            if (!configurationRead)
            {
                return;
            }

            // MSI reports the active firmware mode separately from the duty byte exposed to the UI.
            switch (fan.ConfigureDuty.Mode)
            {
                case MsiFanMode.Custom:
                {
                    control.CurrentMode = FanControlMode.ManualDuty;
                } break;
                case MsiFanMode.Bios:
                {
                    control.CurrentMode = FanControlMode.Automatic;
                } break;
                default:
                {
                    control.CurrentMode = FanControlMode.Unknown;
                } break;
            }
        }

        #endregion

        #region Nested Types

        /// <summary>
        /// Defines the supported MSI core liquid device type values.
        /// </summary>
        private enum MSICoreLiquidDeviceType
        {
            /// <summary>
            /// Identifies the S280 MSI core liquid device type option.
            /// </summary>
            S280,

            /// <summary>
            /// Identifies the S360 MSI core liquid device type option.
            /// </summary>
            S360,

            /// <summary>
            /// Identifies the S360 MEG MSI core liquid device type option.
            /// </summary>
            S360MEG,

            /// <summary>
            /// Identifies the X360 MSI core liquid device type option.
            /// </summary>
            X360,

            /// <summary>
            /// Identifies the X240 MSI core liquid device type option.
            /// </summary>
            X240,

            /// <summary>
            /// Identifies the D360 MSI core liquid device type option.
            /// </summary>
            D360,

            /// <summary>
            /// Identifies the D240 MSI core liquid device type option.
            /// </summary>
            D240,
        }

        /// <summary>
        /// Defines the supported MSI fan mode values.
        /// </summary>
        private enum MsiFanMode : byte
        {
            /// <summary>
            /// Identifies the silent MSI fan mode option.
            /// </summary>
            Silent = 0,

            /// <summary>
            /// Identifies the BIOS MSI fan mode option.
            /// </summary>
            Bios = 1,

            /// <summary>
            /// Identifies the game MSI fan mode option.
            /// </summary>
            Game = 2,

            /// <summary>
            /// Identifies the custom MSI fan mode option.
            /// </summary>
            Custom = 3,

            /// <summary>
            /// Indicates that the MSI fan mode value could not be determined.
            /// </summary>
            Unknown = 4,

            /// <summary>
            /// Identifies the SMART MSI fan mode option.
            /// </summary>
            Smart = 5,
        }

        /// <summary>
        /// Represents MSI fan configuration data.
        /// </summary>
        [StructLayout(LayoutKind.Sequential, Pack = 1)]
        private struct MsiFanConfigure
        {
            #region Fields

            /// <summary>
            /// Defines the expected size of size.
            /// </summary>
            public const int Size = 8;

            /// <summary>
            /// Carries the mode value exchanged with the native API.
            /// </summary>
            public MsiFanMode Mode;

            /// <summary>
            /// Carries the item 0 value exchanged with the native API.
            /// </summary>
            public byte Item0;

            /// <summary>
            /// Carries the item 1 value exchanged with the native API.
            /// </summary>
            public byte Item1;

            /// <summary>
            /// Carries the item 2 value exchanged with the native API.
            /// </summary>
            public byte Item2;

            /// <summary>
            /// Carries the item 3 value exchanged with the native API.
            /// </summary>
            public byte Item3;

            /// <summary>
            /// Carries the item 4 value exchanged with the native API.
            /// </summary>
            public byte Item4;

            /// <summary>
            /// Carries the item 5 value exchanged with the native API.
            /// </summary>
            public byte Item5;

            /// <summary>
            /// Carries the item 6 value exchanged with the native API.
            /// </summary>
            public byte Item6;

            #endregion
        }

        /// <summary>
        /// Provides the MSI fan implementation used by the hardware monitoring system.
        /// </summary>
        private sealed class MsiFan
        {
            #region Fields

            /// <summary>
            /// Stores the configure duty state associated with this instance.
            /// </summary>
            public MsiFanConfigure ConfigureDuty;

            /// <summary>
            /// Stores the configure temperature state associated with this instance.
            /// </summary>
            public MsiFanConfigure ConfigureTemperature;

            #endregion

            #region Properties

            /// <summary>
            /// Gets or sets the speed.
            /// </summary>
            public int Speed { get; set; }

            /// <summary>
            /// Gets or sets the duty.
            /// </summary>
            public int Duty { get; set; }

            #endregion
        }

        /// <summary>
        /// Provides the MSI core liquid status implementation used by the hardware monitoring system.
        /// </summary>
        private sealed class MSICoreLiquidStatus
        {
            #region Constructor

            /// <summary>
            /// Initializes a new instance of the <see cref="MSICoreLiquidStatus"/> class.
            /// </summary>
            public MSICoreLiquidStatus()
            {
                Fans = new[]
                {
                    new MsiFan(),
                    new MsiFan(),
                    new MsiFan(),
                    new MsiFan(),
                    new MsiFan(),
                };
            }

            #endregion

            #region Properties

            /// <summary>
            /// Gets the fans associated with this instance.
            /// </summary>
            public IReadOnlyList<MsiFan> Fans { get; }

            /// <summary>
            /// Gets the fan 1.
            /// </summary>
            public MsiFan Fan1 => Fans[0];

            /// <summary>
            /// Gets the fan 2.
            /// </summary>
            public MsiFan Fan2 => Fans[1];

            /// <summary>
            /// Gets the fan 3.
            /// </summary>
            public MsiFan Fan3 => Fans[2];

            /// <summary>
            /// Gets the fan 4.
            /// </summary>
            public MsiFan Fan4 => Fans[3];

            /// <summary>
            /// Gets the fan 5.
            /// </summary>
            public MsiFan Fan5 => Fans[4];

            /// <summary>
            /// Gets or sets the temperature inlet.
            /// </summary>
            public int TemperatureInlet { get; set; }

            /// <summary>
            /// Gets or sets the temperature outlet.
            /// </summary>
            public int TemperatureOutlet { get; set; }

            /// <summary>
            /// Gets or sets the temperature sensor 1.
            /// </summary>
            public int TemperatureSensor1 { get; set; }

            /// <summary>
            /// Gets or sets the temperature sensor 2.
            /// </summary>
            public int TemperatureSensor2 { get; set; }

            #endregion
        }

        /// <summary>
        /// Provides the MSI core liquid profile implementation used by the hardware monitoring system.
        /// </summary>
        private sealed class MSICoreLiquidProfile
        {
            #region Constructor

            /// <summary>
            /// Initializes a new instance of the <see cref="MSICoreLiquidProfile"/> class.
            /// </summary>
            /// <param name="deviceType">The device type involved in the operation.</param>
            /// <param name="vendorID">The vendor identifier.</param>
            /// <param name="productID">The product identifier.</param>
            /// <param name="controllerProductID">The controller product identifier.</param>
            /// <param name="name">The human-readable name associated with the target object.</param>
            public MSICoreLiquidProfile(
                MSICoreLiquidDeviceType deviceType,
                int vendorID,
                int productID,
                int controllerProductID,
                string name)
            {
                DeviceType = deviceType;
                VendorID = vendorID;
                ProductID = productID;
                ControllerProductID = controllerProductID;
                Name = name;
            }

            #endregion

            #region Properties

            /// <summary>
            /// Gets the device type.
            /// </summary>
            public MSICoreLiquidDeviceType DeviceType { get; }

            /// <summary>
            /// Gets the vendor identifier.
            /// </summary>
            public int VendorID { get; }

            /// <summary>
            /// Gets the product identifier.
            /// </summary>
            public int ProductID { get; }

            /// <summary>
            /// Gets the controller product identifier.
            /// </summary>
            public int ControllerProductID { get; }

            /// <summary>
            /// Gets the name.
            /// </summary>
            public string Name { get; }

            #endregion
        }

        #endregion
    }
}
