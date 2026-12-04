// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Converters;
using BlackSharp.Core.Converters.Enums;
using BlackSharp.Hardware.Abstractions;
using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.GPU.FanControl;
using BlackSharp.Hardware.GPU.Interop.Nvidia;
using BlackSharp.Hardware.GPU.Interop.Nvidia.Enums;
using BlackSharp.Hardware.GPU.Interop.Nvidia.Structures;
using BlackSharp.Hardware.GPU.Models;
using BlackSharp.Hardware.Localization;
using System.Diagnostics;
using System.Globalization;
using PlatformOperatingSystem = BlackSharp.Core.Platform.OperatingSystem;

namespace BlackSharp.Hardware.GPU.Sensors.Nvidia
{
    /// <summary>
    /// Reads NVIDIA management library sensor data from the underlying device or platform.
    /// </summary>
    public sealed class NvidiaManagementLibrarySensorReader :
        IGPUSensorReader,
        IGPUFanControlSource
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="NvidiaManagementLibrarySensorReader"/> class.
        /// </summary>
        /// <param name="identity">The identity used by the operation.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="identity"/> is <see langword="null"/>.
        /// </exception>
        public NvidiaManagementLibrarySensorReader(GPUDeviceIdentity identity)
        {
            _identity = identity ?? throw new ArgumentNullException(nameof(identity));

            RefreshHandle();
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed fan control source key value used by this component.
        /// </summary>
        private const string FanControlSourceKey = "NVML";

        /// <summary>
        /// Specifies the retry interval for unavailable power limits in stopwatch ticks.
        /// </summary>
        private static readonly long s_powerLimitRetryInterval = Stopwatch.Frequency * 30;

        /// <summary>
        /// Stores the available state associated with this instance.
        /// </summary>
        private bool                                         _available;

        /// <summary>
        /// Stores the default power limit in watts for the current NVML device handle.
        /// </summary>
        private double?                                      _defaultPowerLimit;

        /// <summary>
        /// Stores the native session generation associated with the current handle.
        /// </summary>
        private int                                          _generation = -1;

        /// <summary>
        /// Stores the handle state associated with this instance.
        /// </summary>
        private NvidiaManagementLibraryDeviceHandle          _handle;

        /// <summary>
        /// Stores the identity state associated with this instance.
        /// </summary>
        private readonly GPUDeviceIdentity                   _identity;

        /// <summary>
        /// Stores the maximum configurable power limit in watts for the current NVML device handle.
        /// </summary>
        private double?                                      _maximumPowerLimit;

        /// <summary>
        /// Stores the name state associated with this instance.
        /// </summary>
        private string                                       _name;

        /// <summary>
        /// Stores the earliest timestamp for retrying an unavailable power limit.
        /// </summary>
        private long                                         _powerLimitRetryTimestamp;

        /// <summary>
        /// Synchronizes handle replacement after a process-wide NVML reset.
        /// </summary>
        private readonly object                              _syncRoot = new();

        #endregion

        #region Public

        /// <inheritdoc/>
        public GPULiveSensorSnapshot Read(int physicalAdapterIndex)
        {
            NvidiaManagementLibraryNativeMethods.EnterSession();

            try
            {
                return ReadCore(physicalAdapterIndex);
            }
            finally
            {
                NvidiaManagementLibraryNativeMethods.ExitSession();
            }
        }

        /// <summary>
        /// Reads sensor data while holding the process-wide NVML session lock.
        /// </summary>
        private GPULiveSensorSnapshot ReadCore(int physicalAdapterIndex)
        {
            var snapshot = new GPULiveSensorSnapshot();

            if (!EnsureCurrentHandle())
            {
                return snapshot;
            }

            snapshot.DeviceName = _name ?? string.Empty;

            // NVML sensor groups fail independently. Populate the snapshot incrementally so one unsupported query does
            // not suppress telemetry returned by the others.
            ReadTemperature(snapshot);

            ReadClocks(snapshot);

            ReadFan(snapshot);

            ReadLoads(snapshot);

            ReadPower(snapshot);

            ReadMemory(snapshot);

            ReadPci(snapshot);

            return snapshot;
        }

        /// <inheritdoc/>
        public IReadOnlyList<GPUFanControlChannel> GetFanControls(
            string hardwareID,
            Func<int, string> getFanSensorID,
            bool enableWrites)
        {
            NvidiaManagementLibraryNativeMethods.EnterSession();

            try
            {
                return GetFanControlsCore(hardwareID, getFanSensorID, enableWrites);
            }
            finally
            {
                NvidiaManagementLibraryNativeMethods.ExitSession();
            }
        }

        /// <summary>
        /// Gets fan controls while holding the process-wide NVML session lock.
        /// </summary>
        private IReadOnlyList<GPUFanControlChannel> GetFanControlsCore(
            string hardwareID,
            Func<int, string> getFanSensorID,
            bool enableWrites)
        {
            // Associate NVML coolers with stable fan indices and omit controls the current driver reports as read-only.
            if (!EnsureCurrentHandle())
            {
                return Array.Empty<GPUFanControlChannel>();
            }

            uint fanCount = 0;

            if (!NvidiaManagementLibraryNativeMethods.TryGetNumFans(_handle, out fanCount))
            {
                fanCount = NvidiaManagementLibraryNativeMethods.TryGetFanSpeed(_handle, out _) ? 1U : 0U;
            }

            fanCount = Math.Min(fanCount, 16U);

            var controls = new List<GPUFanControlChannel>((int)fanCount);

            // Describe every NVML fan channel with its current mode, duty and driver write capabilities.
            for (uint fanIndex = 0; fanIndex < fanCount; ++fanIndex)
            {
                var currentDuty = TryReadFanDutyPercent(fanIndex);
                var currentMode = TryReadFanControlMode(fanIndex);

                var supportsWrites = NvidiaManagementLibraryNativeMethods.SupportsFanControlWrites;

                var channelIndex = (int)fanIndex;

                var control = new GPUFanControlChannel(
                    FanControlSourceKey,
                    channelIndex,
                    fanIndex,
                    HardwareIDUtilities.CombineSegments(
                        hardwareID,
                        HardwareIDSegments.Control,
                        HardwareIDSegments.Fan,
                        channelIndex.ToString(CultureInfo.InvariantCulture)),
                    new LocalizedSensorName(SensorNameKey.GpuFanNumber, channelIndex + 1),
                    getFanSensorID(channelIndex),
                    supportsWrites,
                    supportsWrites,
                    !enableWrites || !supportsWrites,
                    HardwareTextTranslation.GetText(HardwareTextKey.Caution))
                {
                    CurrentDutyPercent = currentDuty,
                    CurrentMode        = currentMode,
                };

                controls.Add(control);
            }

            return controls;
        }

        /// <inheritdoc/>
        public bool TrySetAutomaticFanControl(GPUFanControlChannel control)
        {
            NvidiaManagementLibraryNativeMethods.EnterSession();

            try
            {
                return TrySetAutomaticFanControlCore(control);
            }
            finally
            {
                NvidiaManagementLibraryNativeMethods.ExitSession();
            }
        }

        /// <summary>
        /// Attempts to restore automatic fan control while holding the process-wide NVML session lock.
        /// </summary>
        private bool TrySetAutomaticFanControlCore(GPUFanControlChannel control)
        {
            return EnsureCurrentHandle()
                && IsFanControl(control)
                && control.CanSetAutomaticMode
                && NvidiaManagementLibraryNativeMethods.TrySetDefaultFanSpeed(_handle, control.NativeID);
        }

        /// <inheritdoc/>
        public bool TrySetManualFanDutyPercent(GPUFanControlChannel control, int dutyPercent)
        {
            NvidiaManagementLibraryNativeMethods.EnterSession();

            try
            {
                return TrySetManualFanDutyPercentCore(control, dutyPercent);
            }
            finally
            {
                NvidiaManagementLibraryNativeMethods.ExitSession();
            }
        }

        /// <summary>
        /// Attempts to set manual fan duty while holding the process-wide NVML session lock.
        /// </summary>
        private bool TrySetManualFanDutyPercentCore(GPUFanControlChannel control, int dutyPercent)
        {
            if (!EnsureCurrentHandle()
             || !IsFanControl(control)
             || !control.CanSetManualDuty)
            {
                return false;
            }

            dutyPercent = Math.Max(0, Math.Min(100, dutyPercent));

            return NvidiaManagementLibraryNativeMethods.TrySetFanSpeed(_handle, control.NativeID, (uint)dutyPercent);
        }

        #endregion

        #region Private

        /// <summary>
        /// Ensures that the cached device handle belongs to the current NVML session generation.
        /// </summary>
        /// <returns><see langword="true"/> when a current device handle is available; otherwise, <see langword="false"/>.</returns>
        private bool EnsureCurrentHandle()
        {
            var generation = NvidiaManagementLibraryNativeMethods.Generation;

            if (_generation == generation)
            {
                return _available;
            }

            lock (_syncRoot)
            {
                if (_generation != NvidiaManagementLibraryNativeMethods.Generation)
                {
                    RefreshHandle();
                }

                return _available;
            }
        }

        /// <summary>
        /// Resolves a device handle for the current process-wide NVML session.
        /// </summary>
        private void RefreshHandle()
        {
            NvidiaManagementLibraryNativeMethods.EnterSession();

            try
            {
                RefreshHandleCore();
            }
            finally
            {
                NvidiaManagementLibraryNativeMethods.ExitSession();
            }
        }

        /// <summary>
        /// Resolves a device handle while holding the process-wide NVML session lock.
        /// </summary>
        private void RefreshHandleCore()
        {
            _defaultPowerLimit        = null;
            _maximumPowerLimit        = null;
            _powerLimitRetryTimestamp = 0;

            // Resolve the GPU handle for the current NVML generation.
            for (int attempt = 0; attempt < 2; ++attempt)
            {
                var generation = NvidiaManagementLibraryNativeMethods.Generation;
                var available  = TryFindHandle(_identity, out var handle, out var name);

                if (generation != NvidiaManagementLibraryNativeMethods.Generation)
                {
                    continue;
                }

                _handle     = handle;
                _name       = name;
                _available  = available;
                _generation = generation;

                return;
            }

            _handle     = default;
            _name       = string.Empty;
            _available  = false;
            _generation = NvidiaManagementLibraryNativeMethods.Generation;
        }

        /// <summary>
        /// Formats PCI bus ID.
        /// </summary>
        /// <param name="address">The address used by the operation.</param>
        /// <returns>The formatted PCI bus ID text.</returns>
        private static string FormatPciBusID(GPUPciAddress address)
        {
            return address.Segment.ToString("X4", CultureInfo.InvariantCulture) +
                ":" +
                address.Bus.ToString("X2", CultureInfo.InvariantCulture) +
                ":" +
                address.Device.ToString("X2", CultureInfo.InvariantCulture) +
                "." +
                address.Function.ToString(CultureInfo.InvariantCulture);
        }

        /// <summary>
        /// Attempts to find handle.
        /// </summary>
        /// <param name="identity">The identity used by the operation.</param>
        /// <param name="handle">When this method returns, contains the handle result.</param>
        /// <param name="name">When this method returns, contains the name result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryFindHandle(
            GPUDeviceIdentity identity,
            out NvidiaManagementLibraryDeviceHandle handle,
            out string name)
        {
            handle = default;
            name   = string.Empty;

            if (!NvidiaManagementLibraryNativeMethods.EnsureInitialized())
            {
                return false;
            }

            if (identity.PciAddress != null
             && NvidiaManagementLibraryNativeMethods.TryGetDeviceByPciBusID(
                    FormatPciBusID(identity.PciAddress),
                    out handle))
            {
                // PCI identity remains stable when NVML enumeration order changes and is therefore the preferred lookup.
                NvidiaManagementLibraryNativeMethods.TryGetName(handle, out name);

                return true;
            }

            if (PlatformOperatingSystem.IsWindows()
             && NvidiaManagementLibraryNativeMethods.TryGetDeviceByIndex(identity.Index, out handle))
            {
                // The display index is a Windows-only fallback for drivers that do not expose PCI lookup successfully.
                NvidiaManagementLibraryNativeMethods.TryGetName(handle, out name);

                return true;
            }

            return false;
        }

        /// <summary>
        /// Reads clocks from the underlying device or platform.
        /// </summary>
        /// <param name="snapshot">The snapshot used by the operation.</param>
        private void ReadClocks(GPULiveSensorSnapshot snapshot)
        {
            // Query each NVML clock domain independently because support varies by GPU generation and driver.
            if (NvidiaManagementLibraryNativeMethods.TryGetClockInfo(
                    _handle,
                    NvidiaManagementLibraryClockType.Graphics,
                    out var coreClock)
             && coreClock > 0)
            {
                // Zero is an unavailable or idle sentinel and must not replace a valid measurement.
                snapshot.CoreClock = coreClock;
            }

            if (NvidiaManagementLibraryNativeMethods.TryGetClockInfo(
                    _handle,
                    NvidiaManagementLibraryClockType.Memory,
                    out var memoryClock)
             && memoryClock > 0)
            {
                snapshot.MemoryClock = memoryClock;
            }

            if (NvidiaManagementLibraryNativeMethods.TryGetClockInfo(
                    _handle,
                    NvidiaManagementLibraryClockType.Shader,
                    out var shaderClock)
             && shaderClock > 0)
            {
                snapshot.ShaderClock = shaderClock;
            }

            if (NvidiaManagementLibraryNativeMethods.TryGetClockInfo(
                    _handle,
                    NvidiaManagementLibraryClockType.Video,
                    out var videoClock)
             && videoClock > 0)
            {
                snapshot.VideoClock = videoClock;
            }
        }

        /// <summary>
        /// Reads fan from the underlying device or platform.
        /// </summary>
        /// <param name="snapshot">The snapshot used by the operation.</param>
        private void ReadFan(GPULiveSensorSnapshot snapshot)
        {
            if (NvidiaManagementLibraryNativeMethods.TryGetNumFans(_handle, out var fanCount))
            {
                fanCount = Math.Min(fanCount, 16U);

                for (uint fanIndex = 0; fanIndex < fanCount; ++fanIndex)
                {
                    bool hasPercent = NvidiaManagementLibraryNativeMethods.TryGetFanSpeed   (_handle, fanIndex, out var fanPercent);
                    bool hasRpm     = NvidiaManagementLibraryNativeMethods.TryGetFanSpeedRPM(_handle, fanIndex, out var fanRpm    );

                    if (hasPercent || hasRpm)
                    {
                        snapshot.SetFan((int)fanIndex,
                            hasRpm ? fanRpm : null,
                            hasPercent ? SensorValueUtilities.NormalizePercentage(fanPercent) : null);
                    }
                }

                return;
            }

            bool hasSingleFanPercent = NvidiaManagementLibraryNativeMethods.TryGetFanSpeed   (_handle,    out var percent);
            bool hasSingleFanRpm     = NvidiaManagementLibraryNativeMethods.TryGetFanSpeedRPM(_handle, 0, out var rpm    );

            if (hasSingleFanPercent || hasSingleFanRpm)
            {
                snapshot.SetFan(0,
                    hasSingleFanRpm ? rpm : null,
                    hasSingleFanPercent ? SensorValueUtilities.NormalizePercentage(percent) : null);
            }
        }

        /// <summary>
        /// Determines whether fan control.
        /// </summary>
        /// <param name="control">The control used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private bool IsFanControl(GPUFanControlChannel control)
        {
            return control != null
                && StringComparer.Ordinal.Equals(control.SourceKey, FanControlSourceKey);
        }

        /// <summary>
        /// Attempts to read fan control mode.
        /// </summary>
        /// <param name="fanIndex">The fan index used by the operation.</param>
        /// <returns>The value produced by try read fan control mode.</returns>
        private FanControlMode TryReadFanControlMode(uint fanIndex)
        {
            if (!NvidiaManagementLibraryNativeMethods.TryGetFanControlPolicy(_handle, fanIndex, out var policy))
            {
                return FanControlMode.Unknown;
            }

            return policy == NvidiaManagementLibraryFanControlPolicy.Manual
                 ? FanControlMode.ManualDuty
                 : FanControlMode.Automatic;
        }

        /// <summary>
        /// Attempts to read fan duty percent.
        /// </summary>
        /// <param name="fanIndex">The fan index used by the operation.</param>
        /// <returns>The value produced by try read fan duty percent.</returns>
        private double? TryReadFanDutyPercent(uint fanIndex)
        {
            if (NvidiaManagementLibraryNativeMethods.TryGetFanSpeed(_handle, fanIndex, out var percent))
            {
                return SensorValueUtilities.NormalizePercentage(percent);
            }

            return fanIndex == 0
                && NvidiaManagementLibraryNativeMethods.TryGetFanSpeed(_handle, out percent)
                    ? SensorValueUtilities.NormalizePercentage(percent)
                    : null;
        }

        /// <summary>
        /// Reads the GPU, memory, encoder and decoder utilization percentages.
        /// </summary>
        /// <param name="snapshot">The snapshot used by the operation.</param>
        private void ReadLoads(GPULiveSensorSnapshot snapshot)
        {
            if (NvidiaManagementLibraryNativeMethods.TryGetUtilization(_handle, out var utilization))
            {
                snapshot.CoreLoad   = SensorValueUtilities.NormalizePercentage(utilization.Gpu);
                snapshot.MemoryLoad = SensorValueUtilities.NormalizePercentage(utilization.Memory);
            }

            if (NvidiaManagementLibraryNativeMethods.TryGetVideoUtilization(_handle, true, out var encoder))
            {
                snapshot.VideoEncodeLoad = encoder;
            }

            if (NvidiaManagementLibraryNativeMethods.TryGetVideoUtilization(_handle, false, out var decoder))
            {
                snapshot.VideoDecodeLoad = decoder;
            }
        }

        /// <summary>
        /// Reads memory from the underlying device or platform.
        /// </summary>
        /// <param name="snapshot">The snapshot used by the operation.</param>
        private void ReadMemory(GPULiveSensorSnapshot snapshot)
        {
            if (!NvidiaManagementLibraryNativeMethods.TryGetMemoryInfo(_handle, out var memoryInfo)
             || memoryInfo.Total == 0)
            {
                return;
            }

            var usedMB  = decimal.ToDouble(DataUnitConverter.ToMegaByte(memoryInfo.Used , DataUnit.Byte));
            var totalMB = decimal.ToDouble(DataUnitConverter.ToMegaByte(memoryInfo.Total, DataUnit.Byte));

            snapshot.DedicatedMemoryUsedMB = usedMB;
            snapshot.MemoryLoad            = SensorValueUtilities.NormalizePercentage(usedMB / totalMB * 100.0);
        }

        /// <summary>
        /// Reads PCI from the underlying device or platform.
        /// </summary>
        /// <param name="snapshot">The snapshot used by the operation.</param>
        private void ReadPci(GPULiveSensorSnapshot snapshot)
        {
            if (NvidiaManagementLibraryNativeMethods.TryGetPcieThroughput(
                    _handle,
                    NvidiaManagementLibraryPcieCounter.RxBytes,
                    out var rxKiBPerSecond))
            {
                snapshot.PciRxThroughputMBPerSecond = decimal.ToDouble(DataUnitConverter.ToMegaByte(rxKiBPerSecond, DataUnit.KibiByte));
            }

            if (NvidiaManagementLibraryNativeMethods.TryGetPcieThroughput(
                    _handle,
                    NvidiaManagementLibraryPcieCounter.TxBytes,
                    out var txKiBPerSecond))
            {
                snapshot.PciTxThroughputMBPerSecond = decimal.ToDouble(DataUnitConverter.ToMegaByte(txKiBPerSecond, DataUnit.KibiByte));
            }
        }

        /// <summary>
        /// Reads the GPU power limits and power consumption.
        /// </summary>
        /// <param name="snapshot">The snapshot that receives power values in watts.</param>
        private void ReadPower(GPULiveSensorSnapshot snapshot)
        {
            RefreshFixedPowerLimits();

            snapshot.DefaultPowerLimit = _defaultPowerLimit;
            snapshot.MaximumPowerLimit = _maximumPowerLimit;

            if (NvidiaManagementLibraryNativeMethods.TryGetPowerLimit(_handle, out var limitMilliwatts)
             && limitMilliwatts > 0)
            {
                snapshot.PowerLimit = limitMilliwatts / 1000.0;
            }

            if (NvidiaManagementLibraryNativeMethods.TryGetPowerUsage(_handle, out var milliwatts)
             && milliwatts > 0)
            {
                double watts = milliwatts / 1000.0;

                snapshot.PackagePower = watts;
            }
        }

        /// <summary>
        /// Queries missing default and maximum limits at the configured retry interval.
        /// </summary>
        private void RefreshFixedPowerLimits()
        {
            if (_defaultPowerLimit.HasValue && _maximumPowerLimit.HasValue)
            {
                return;
            }

            var now = Stopwatch.GetTimestamp();
            if (now < _powerLimitRetryTimestamp)
            {
                return;
            }

            _powerLimitRetryTimestamp = now + s_powerLimitRetryInterval;

            if (!_defaultPowerLimit.HasValue
             && NvidiaManagementLibraryNativeMethods.TryGetDefaultPowerLimit(_handle, out var defaultMilliwatts))
            {
                _defaultPowerLimit = defaultMilliwatts / 1000.0;
            }

            if (!_maximumPowerLimit.HasValue
             && NvidiaManagementLibraryNativeMethods.TryGetMaximumPowerLimit(_handle, out var maximumMilliwatts))
            {
                _maximumPowerLimit = maximumMilliwatts / 1000.0;
            }
        }

        /// <summary>
        /// Reads temperature from the underlying device or platform.
        /// </summary>
        /// <param name="snapshot">The snapshot used by the operation.</param>
        private void ReadTemperature(GPULiveSensorSnapshot snapshot)
        {
            if (NvidiaManagementLibraryNativeMethods.TryGetTemperature(_handle, out var temperature)
             && GPUValueDecoder.IsTemperatureValid(temperature))
            {
                snapshot.CoreTemperature = temperature;
            }

            // This is NVIDIA's dedicated device-memory temperature. Keep it separate from the generic thermal
            // target and the hottest individual memory chip; unsupported field results simply leave it absent.
            if (NvidiaManagementLibraryNativeMethods.TryGetMemoryTemperature(_handle, out var memoryTemperature)
             && GPUValueDecoder.IsTemperatureValid(memoryTemperature)
             && memoryTemperature != 0)
            {
                snapshot.MemoryJunctionTemperature = memoryTemperature;
            }
        }

        #endregion
    }
}
