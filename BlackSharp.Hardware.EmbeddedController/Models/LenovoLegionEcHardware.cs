// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Logging;
using BlackSharp.Hardware.Abstractions;
using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Abstractions.Interfaces;
using BlackSharp.Hardware.Abstractions.Models;
using BlackSharp.Hardware.Abstractions.Units;
using BlackSharp.Hardware.EmbeddedController.Access;
using BlackSharp.Hardware.Localization;
using BlackSharp.Hardware.SuperIO.FanControl.Models;
using BlackSharp.Hardware.SuperIO.Identity;
using BlackSharp.Hardware.SuperIO.Models;
using System.Globalization;
using HardwareLog = BlackSharp.Hardware.Abstractions.Logging.HardwareAssemblyLog<BlackSharp.Hardware.EmbeddedController.Provider.EmbeddedControllerHardwareProvider>;

namespace BlackSharp.Hardware.EmbeddedController.Models
{
    /// <summary>
    /// Publishes measurements and session-scoped fan targets from a validated Legion EC.
    /// </summary>
    /// <remarks>
    /// Targets scale the original maximum RPM; they are not measured PWM duty.
    /// The transport retains the original high-temperature curve point and restores changed curves.
    /// </remarks>
    internal sealed class LenovoLegionEcHardware : IHardware, IFanControlController, IFanControlRefreshableHardware
    {
        #region Constructor

        /// <summary>
        /// Creates stable sensors and controls from a validated EC response.
        /// </summary>
        /// <param name="access">The model-gated EC transport.</param>
        /// <param name="mainboard">The mainboard identity used for the hardware name.</param>
        /// <param name="options">The sensor lifecycle settings.</param>
        /// <param name="enableWrites">Whether callers may change fan targets.</param>
        /// <param name="initialState">The first successful EC response.</param>
        /// <exception cref="ArgumentNullException">
        /// The transport, mainboard or initial state is null.
        /// </exception>
        public LenovoLegionEcHardware(
            ILenovoLegionEcAccess access,
            MainboardIdentity mainboard,
            SensorLifecycleOptions options,
            bool enableWrites,
            LenovoLegionEcState initialState)
        {
            _access       = access    ?? throw new ArgumentNullException(nameof(access));
            _mainboard    = mainboard ?? throw new ArgumentNullException(nameof(mainboard));
            _sensors      = new SensorLifecycleCollection(options);
            _enableWrites = enableWrites;
            _controls     = new[]
            {
                CreateControl(0, SensorNameKey.CpuFan),
                CreateControl(1, SensorNameKey.GpuFan),
            };

            Synchronize(initialState ?? throw new ArgumentNullException(nameof(initialState)));
        }

        #endregion

        #region Fields

        /// <summary>
        /// Serializes measurement, write and restore operations for this hardware instance.
        /// </summary>
        private readonly object                        _synchronization = new();

        /// <summary>
        /// Stores the session-scoped EC transport.
        /// </summary>
        private readonly ILenovoLegionEcAccess         _access;

        /// <summary>
        /// Stores the mainboard identity used for hardware metadata.
        /// </summary>
        private readonly MainboardIdentity             _mainboard;

        /// <summary>
        /// Maintains stable sensor instances and missing-reading state.
        /// </summary>
        private readonly SensorLifecycleCollection     _sensors;

        /// <summary>
        /// Stores the CPU and GPU fan controls in native fan-index order.
        /// </summary>
        private readonly MainboardFanControlChannel[]  _controls;

        /// <summary>
        /// Stores the caller's fan-write permission.
        /// </summary>
        private readonly bool                          _enableWrites;

        /// <summary>
        /// Separates this hardware object's writes from other consumers sharing its transport.
        /// </summary>
        private readonly Guid                          _sessionID       = Guid.NewGuid();

        /// <summary>
        /// Tracks the fan curves successfully changed by this instance.
        /// </summary>
        private uint                                   _changedFanMask;

        /// <summary>
        /// Tracks fan write attempts whose native state may still require restoration.
        /// </summary>
        private uint                                   _pendingRestoreFanMask;

        /// <summary>
        /// Prevents new reads and writes once disposal has been requested.
        /// </summary>
        private bool                                   _disposed;

        /// <summary>
        /// Records whether the latest state query succeeded for this hardware instance.
        /// </summary>
        private bool                                   _hasCurrentState;

        #endregion

        #region Properties

        /// <inheritdoc/>
        public string ID => HardwareIDUtilities.CombineSegments(
            HardwareIDSegments.EmbeddedController,
            "lenovo-legion-ec");

        /// <inheritdoc/>
        public string Name => string.IsNullOrWhiteSpace(_mainboard.ProductName) ? Model : _mainboard.ProductName;

        /// <inheritdoc/>
        public HardwareType HardwareType => HardwareType.EmbeddedController;

        /// <inheritdoc/>
        public string Manufacturer => "Lenovo";

        /// <inheritdoc/>
        public string Model => "Lenovo Legion EC";

        /// <inheritdoc/>
        public string SerialNumber => _mainboard.SerialNumber;

        /// <inheritdoc/>
        public IReadOnlyList<IHardwareInformation> Information => Array.Empty<IHardwareInformation>();

        /// <inheritdoc/>
        public IReadOnlyList<ISensor> Sensors => _sensors.Sensors;

        /// <inheritdoc/>
        public IReadOnlyList<IControl> Controls => _controls;

        /// <inheritdoc/>
        public IReadOnlyList<IHardware> SubHardware => Array.Empty<IHardware>();

        #endregion

        #region Public

        /// <inheritdoc/>
        public void Refresh()
        {
            lock (_synchronization)
            {
                if (_disposed)
                {
                    return;
                }

                try
                {
                    if (_access.TryReadState(_sessionID, out var state) && state != null)
                    {
                        Synchronize(state);

                        return;
                    }
                }
                catch (Exception ex)
                {
                    HardwareLog.Log(LogLevel.Warn, "Lenovo Legion EC state query failed.", ex);
                }

                _sensors.MarkAllMissing();
                _hasCurrentState = false;

                // Suspend new targets while retaining restoration for each fan with an owned pending attempt.
                for (int index = 0; index < _controls.Length; ++index)
                {
                    var control    = _controls[index];
                    var canRestore = _enableWrites && (_pendingRestoreFanMask & (1U << index)) != 0;

                    control.CurrentMode         = MainboardFanControlMode.Unknown;
                    control.ManualDutyPercent   = null;
                    control.CanSetManualDuty    = false;
                    control.CanSetAutomaticMode = canRestore;
                    control.IsWriteRestricted   = !canRestore;
                }
            }
        }

        /// <inheritdoc/>
        public void RefreshFanControls()
        {
            Refresh();
        }

        /// <inheritdoc/>
        public bool TrySetManualFanDutyPercent(IFanControl control, int dutyPercent)
        {
            lock (_synchronization)
            {
                if (_disposed || !_enableWrites || dutyPercent < 0 || dutyPercent > 100
                 || !TryGetFanIndex(control, out var fanIndex)
                 || !_controls[fanIndex].CanSetManualDuty)
                {
                    return false;
                }

                bool restorationPending = false;

                try
                {
                    if (!_access.TrySetDuty(_sessionID, fanIndex, (byte)dutyPercent, out restorationPending))
                    {
                        HardwareLog.Warn(
                            $"Lenovo Legion EC rejected fan target: fan={fanIndex}, target={dutyPercent}%.");

                        return false;
                    }

                    _changedFanMask |= 1U << fanIndex;

                    var channel = _controls[fanIndex];

                    channel.CurrentMode       = MainboardFanControlMode.ManualDuty;
                    channel.ManualDutyPercent = dutyPercent;
                    channel.IsWriteRestricted = false;

                    HardwareLog.Info(
                        $"Lenovo Legion EC fan target applied: fan={fanIndex}, "
                      + $"target={dutyPercent}% of the original maximum RPM.");

                    return true;
                }
                catch (Exception ex)
                {
                    HardwareLog.Log(LogLevel.Warn, "Lenovo Legion EC fan target write failed.", ex);

                    return false;
                }
                finally
                {
                    // Retain only attempts that the transport associates with this logical writer.
                    if (restorationPending)
                    {
                        _pendingRestoreFanMask |= 1U << fanIndex;
                    }
                }
            }
        }

        /// <inheritdoc/>
        public bool TrySetFanControlMode(IFanControl control, FanControlMode mode)
        {
            if (mode == FanControlMode.Automatic)
            {
                return TrySetAutomaticFanControl(control);
            }

            lock (_synchronization)
            {
                // Selecting manual mode alone cannot choose a target; an applied manual target is required.
                return !_disposed && _enableWrites && mode == FanControlMode.ManualDuty
                    && TryGetFanIndex(control, out var fanIndex)
                    && !_controls[fanIndex].IsWriteRestricted
                    && (_changedFanMask & (1U << fanIndex)) != 0
                    && _controls[fanIndex].CurrentMode == MainboardFanControlMode.ManualDuty
                    && _controls[fanIndex].ManualDutyPercent.HasValue;
            }
        }

        /// <inheritdoc/>
        public bool TrySetAutomaticFanControl(IFanControl control)
        {
            lock (_synchronization)
            {
                if (_disposed || !_enableWrites || !TryGetFanIndex(control, out var fanIndex)
                 || !_controls[fanIndex].CanSetAutomaticMode)
                {
                    return false;
                }

                if ((_pendingRestoreFanMask & (1U << fanIndex)) == 0)
                {
                    return _controls[fanIndex].CurrentMode == MainboardFanControlMode.AutomaticTemperature;
                }

                return TryRestoreFan(fanIndex);
            }
        }

        /// <summary>
        /// Attempts to restore this instance's changed fan curves and release its native ownership.
        /// </summary>
        /// <remarks>
        /// Failed native operations are logged. Disposal can be retried while restoration remains pending.
        /// The access implementation is not disposed.
        /// </remarks>
        public void Dispose()
        {
            lock (_synchronization)
            {
                _disposed = true;

                if (_pendingRestoreFanMask == 0)
                {
                    return;
                }

                // Restore each fan with an attempted write, including potentially partial failed writes.
                for (byte fanIndex = 0; fanIndex < _controls.Length; ++fanIndex)
                {
                    if ((_pendingRestoreFanMask & (1U << fanIndex)) != 0)
                    {
                        TryRestoreFan(fanIndex);
                    }
                }

                if (_pendingRestoreFanMask == 0)
                {
                    return;
                }

                try
                {
                    if (_access.TryRelease(_sessionID))
                    {
                        _changedFanMask        = 0;
                        _pendingRestoreFanMask = 0;
                    }
                    else
                    {
                        HardwareLog.Error(
                            "Lenovo Legion EC ownership release failed; native changes may still be active.");
                    }
                }
                catch (Exception ex)
                {
                    HardwareLog.Log(LogLevel.Error, "Lenovo Legion EC ownership release failed.", ex);
                }
            }
        }

        #endregion

        #region Private

        /// <summary>
        /// Creates one localized fan control with a stable sensor association.
        /// </summary>
        /// <param name="index">The native fan index.</param>
        /// <param name="name">The translated fan name key.</param>
        /// <returns>The fan control.</returns>
        private MainboardFanControlChannel CreateControl(int index, SensorNameKey name)
        {
            return new MainboardFanControlChannel
            {
                ChannelID           = GetFanSensorID(index),
                SensorID            = GetFanSensorID(index),
                ChannelIndex        = index,
                Name                = SensorNameTranslation.GetInvariantText(name),
                ChipName            = Model,
                ControlFamily       = Model,
                FanControlTransport = "ITE EC",
                SupportedModes      = new[]
                {
                    MainboardFanControlMode.AutomaticTemperature,
                    MainboardFanControlMode.ManualDuty,
                },
                CanSetManualDuty    = _enableWrites,
                CanSetAutomaticMode = _enableWrites,
                IsWriteRestricted   = !_enableWrites,
                WriteSafetyNote     = HardwareTextTranslation.GetText(HardwareTextKey.LegionFanControlSafetyNote),
            };
        }

        /// <summary>
        /// Updates sensors and control targets from a successful EC response.
        /// </summary>
        /// <param name="state">The validated measurements and target state.</param>
        private void Synchronize(LenovoLegionEcState state)
        {
            var readings = new List<ISensor>();

            AddFanSpeed(readings, 0, SensorNameKey.CpuFan, state.Fan1Rpm);
            AddFanSpeed(readings, 1, SensorNameKey.GpuFan, state.Fan2Rpm);

            AddTemperature(readings, 0, SensorNameKey.Cpu, state.CpuTemperature);
            AddTemperature(readings, 1, SensorNameKey.GpuCore, state.GpuTemperature);
            AddTemperature(readings, 2, SensorNameKey.System, state.SystemTemperature);

            _sensors.Synchronize(readings);
            _hasCurrentState = true;

            _pendingRestoreFanMask = state.RestorationPendingMask;
            _changedFanMask       &= state.RestorationPendingMask & state.ManualMask;

            var canSetTargets = _enableWrites && (state.ManualMask == 0 || state.RestorationPendingMask != 0);

            // Apply the reported manual-control mask and target for each native fan index.
            for (int index = 0; index < _controls.Length; ++index)
            {
                var manual  = (state.ManualMask & (1U << index)) != 0;
                var control = _controls[index];
                var target  = index == 0 ? state.Fan1TargetPercent : state.Fan2TargetPercent;

                control.CurrentMode         = manual
                    ? MainboardFanControlMode.ManualDuty
                    : MainboardFanControlMode.AutomaticTemperature;
                control.CurrentDutyPercent  = null;
                control.ManualDutyPercent   = manual ? target : (double?)null;
                control.CanSetManualDuty    = canSetTargets;
                control.CanSetAutomaticMode = _enableWrites && (!manual || (state.RestorationPendingMask & (1U << index)) != 0);
                control.IsWriteRestricted   = !control.CanSetManualDuty && !control.CanSetAutomaticMode;
                control.WriteSafetyNote     =
                    HardwareTextTranslation.GetText(HardwareTextKey.LegionFanControlSafetyNote);
            }

            HardwareLog.Trace(
                $"Lenovo Legion EC state: cpuFan={state.Fan1Rpm} RPM, gpuFan={state.Fan2Rpm} RPM, "
              + $"cpu={state.CpuTemperature} C, gpu={state.GpuTemperature} C, "
              + $"system={state.SystemTemperature} C, manualMask=0x{state.ManualMask:X2}.");
        }

        /// <summary>
        /// Adds an available tachometer reading to the current sensors.
        /// </summary>
        /// <param name="readings">The mutable reading list.</param>
        /// <param name="index">The native fan index.</param>
        /// <param name="name">The translated fan name key.</param>
        /// <param name="value">The measured RPM, or null when unavailable.</param>
        private void AddFanSpeed(List<ISensor> readings, int index, SensorNameKey name, uint? value)
        {
            if (value.HasValue)
            {
                readings.Add(CreateReading(
                    GetFanSensorID(index),
                    name,
                    MainboardSensorType.Fan,
                    value.Value,
                    HardwareUnits.RevolutionsPerMinute));
            }
        }

        /// <summary>
        /// Adds an available temperature to the current sensor readings.
        /// </summary>
        /// <param name="readings">The mutable reading list.</param>
        /// <param name="index">The temperature index.</param>
        /// <param name="name">The translated temperature name key.</param>
        /// <param name="value">The Celsius measurement, or null when unavailable.</param>
        private void AddTemperature(List<ISensor> readings, int index, SensorNameKey name, byte? value)
        {
            if (value.HasValue)
            {
                readings.Add(CreateReading(
                    HardwareIDUtilities.CombineSegments(
                        ID,
                        "temperature",
                        index.ToString(CultureInfo.InvariantCulture)),
                    name,
                    MainboardSensorType.Temperature,
                    value.Value,
                    HardwareUnits.Celsius));
            }
        }

        /// <summary>
        /// Creates a sensor reading from a decoded measurement.
        /// </summary>
        /// <param name="sensorID">The stable sensor identifier.</param>
        /// <param name="name">The translated sensor name key.</param>
        /// <param name="type">The measurement category.</param>
        /// <param name="value">The decoded value.</param>
        /// <param name="unit">The invariant measurement unit.</param>
        /// <returns>The sensor reading.</returns>
        private static MainboardSensorReading CreateReading(
            string sensorID,
            SensorNameKey name,
            MainboardSensorType type,
            uint value,
            string unit)
        {
            return new MainboardSensorReading
            {
                SensorID   = sensorID,
                Name       = SensorNameTranslation.GetInvariantText(name),
                SensorType = type,
                Value      = value,
                RawValue   = value,
                Unit       = unit,
            };
        }

        /// <summary>
        /// Builds a fan sensor's stable identifier.
        /// </summary>
        /// <param name="index">The native fan index.</param>
        /// <returns>The fan sensor identifier.</returns>
        private string GetFanSensorID(int index)
        {
            return HardwareIDUtilities.CombineSegments(ID, "fan", index.ToString(CultureInfo.InvariantCulture));
        }

        /// <summary>
        /// Finds a fan control owned by this hardware instance.
        /// </summary>
        /// <param name="control">The control to check.</param>
        /// <param name="fanIndex">Receives the matching native index.</param>
        /// <returns>Whether this instance owns the supplied control object.</returns>
        private bool TryGetFanIndex(IFanControl control, out byte fanIndex)
        {
            // Match only the stable control objects published by this hardware instance.
            for (byte index = 0; index < _controls.Length; ++index)
            {
                if (ReferenceEquals(control, _controls[index]))
                {
                    fanIndex = index;

                    return true;
                }
            }

            fanIndex = 0;

            return false;
        }

        /// <summary>
        /// Restores one changed fan and clears its local target after a successful write.
        /// </summary>
        /// <param name="fanIndex">The native fan index.</param>
        /// <returns>Whether the native transport restored the original curve.</returns>
        private bool TryRestoreFan(byte fanIndex)
        {
            try
            {
                if (!_access.TryRestore(_sessionID, fanIndex))
                {
                    HardwareLog.Warn($"Lenovo Legion EC original curve restore failed: fan={fanIndex}.");

                    return false;
                }

                _changedFanMask        &= ~(1U << fanIndex);
                _pendingRestoreFanMask &= ~(1U << fanIndex);

                var control = _controls[fanIndex];

                control.CurrentMode         = MainboardFanControlMode.AutomaticTemperature;
                control.ManualDutyPercent   = null;
                control.CanSetManualDuty    = _enableWrites && _hasCurrentState;
                control.CanSetAutomaticMode = _enableWrites;
                control.IsWriteRestricted   = !_enableWrites;

                HardwareLog.Info($"Lenovo Legion EC original fan curve restored: fan={fanIndex}.");

                return true;
            }
            catch (Exception ex)
            {
                HardwareLog.Log(LogLevel.Warn, "Lenovo Legion EC original curve restore failed.", ex);

                return false;
            }
        }

        #endregion
    }
}
