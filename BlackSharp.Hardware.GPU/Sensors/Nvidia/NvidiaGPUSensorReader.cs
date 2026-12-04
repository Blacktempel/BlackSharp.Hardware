// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Converters;
using BlackSharp.Core.Converters.Enums;
using BlackSharp.Core.Numerics;
using BlackSharp.Hardware.Abstractions;
using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.GPU.FanControl;
using BlackSharp.Hardware.GPU.Interop.Nvidia;
using BlackSharp.Hardware.GPU.Interop.Nvidia.Enums;
using BlackSharp.Hardware.GPU.Interop.Nvidia.Structures;
using BlackSharp.Hardware.GPU.Models;
using BlackSharp.Hardware.Localization;
using System.Globalization;

namespace BlackSharp.Hardware.GPU.Sensors.Nvidia
{
    /// <summary>
    /// Reads NVIDIA GPU sensor data from the underlying device or platform.
    /// </summary>
    public sealed class NvidiaGPUSensorReader :
        IGPUSensorReader,
        IGPUFanControlSource
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="NvidiaGPUSensorReader"/> class.
        /// </summary>
        /// <param name="identity">The identity used by the operation.</param>
        public NvidiaGPUSensorReader(GPUDeviceIdentity identity)
            : this(identity, null)
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="NvidiaGPUSensorReader"/> class.
        /// </summary>
        /// <param name="identity">The identity used by the operation.</param>
        /// <param name="nvidiaI2CAccess">The NVIDIA I2C access used by the operation.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="identity"/> is <see langword="null"/>.
        /// </exception>
        internal NvidiaGPUSensorReader(GPUDeviceIdentity identity, INvidiaGpuI2CAccess nvidiaI2CAccess)
        {
            _identity = identity ?? throw new ArgumentNullException(nameof(identity));
            _nvidiaI2CAccess = nvidiaI2CAccess;

            RefreshHandle();
        }

        #endregion

        #region Fields

        /// <summary>
        /// Stores the available state associated with this instance.
        /// </summary>
        private bool                                   _available;

        /// <summary>
        /// Stores the native session generation associated with the current handle.
        /// </summary>
        private int                                    _generation = -1;

        /// <summary>
        /// Stores the handle state associated with this instance.
        /// </summary>
        private NvidiaPhysicalGpuHandle                _handle;

        /// <summary>
        /// Stores the identity state associated with this instance.
        /// </summary>
        private readonly GPUDeviceIdentity             _identity;

        /// <summary>
        /// Stores the name state associated with this instance.
        /// </summary>
        private string                                 _name;

        /// <summary>
        /// Stores optional driver-backed I2C access used when NVAPI cannot service a connector read.
        /// </summary>
        private readonly INvidiaGpuI2CAccess           _nvidiaI2CAccess;

        /// <summary>
        /// Stores the power connector reader state associated with this instance.
        /// </summary>
        private NvidiaGpuPowerConnectorReader          _powerConnectorReader;

        /// <summary>
        /// Stores the power monitor for the current native GPU handle.
        /// </summary>
        private NvidiaGpuPowerMonitorReader            _powerMonitorReader;

        /// <summary>
        /// Stores the validated power-policy request for the current native GPU handle.
        /// </summary>
        private NvidiaGpuPowerPolicyReader             _powerPolicyReader;

        /// <summary>
        /// Stores the GPU thermal policy reader.
        /// </summary>
        private readonly NvidiaGpuThermalPolicyReader  _thermalPolicyReader = new();

        /// <summary>
        /// Stores the clock version state associated with this instance.
        /// </summary>
        private int                                    _clockVersion;

        /// <summary>
        /// Synchronizes handle replacement after a process-wide NVAPI reset.
        /// </summary>
        private readonly object                        _syncRoot = new();

        /// <summary>
        /// Defines the bit mask used to extract thermal sensor mask.
        /// </summary>
        private uint                                   _thermalSensorMask;

        /// <summary>
        /// Defines the fixed fan control source key value used by this component.
        /// </summary>
        private const string FanControlSourceKey          = "NVIDIA";

        /// <summary>
        /// Defines the fixed fan control writes disabled note value used by this component.
        /// </summary>
        private const string FanControlWritesDisabledNote =
            "Fan-control writes are disabled by GPUHardwareProviderOptions.";

        /// <summary>
        /// Defines the fixed fan control writes enabled note value used by this component.
        /// </summary>
        private const string FanControlWritesEnabledNote  =
            "GPU fan-control writes use the NVIDIA display driver API. Restore automatic mode before exiting manual control.";

        /// <summary>
        /// Defines the fixed measured core clock domain value used by this component.
        /// </summary>
        private const uint MeasuredCoreClockDomain     = 0;

        /// <summary>
        /// Defines the fixed measured crossbar clock domain value used by this component.
        /// </summary>
        private const uint MeasuredCrossbarClockDomain = 1;

        /// <summary>
        /// Defines the fixed measured memory clock domain value used by this component.
        /// </summary>
        private const uint MeasuredMemoryClockDomain   = 4;

        #endregion

        #region Public

        /// <inheritdoc/>
        public GPULiveSensorSnapshot Read(int physicalAdapterIndex)
        {
            NvidiaGpuNativeMethods.EnterSession();

            try
            {
                return ReadCore(physicalAdapterIndex);
            }
            finally
            {
                NvidiaGpuNativeMethods.ExitSession();
            }
        }

        /// <summary>
        /// Reads sensor data while holding the process-wide NVAPI session lock.
        /// </summary>
        private GPULiveSensorSnapshot ReadCore(int physicalAdapterIndex)
        {
            var snapshot = new GPULiveSensorSnapshot();

            if (!EnsureCurrentHandle())
            {
                // The driver-backed 12VHPWR reader can remain available even when NVAPI initialization failed.
                _powerConnectorReader.Read(snapshot);

                return snapshot;
            }

            snapshot.DeviceName = _name ?? string.Empty;

            // Every NVAPI sensor family is optional and version-dependent. Readers populate only successful values
            // so one unsupported call does not discard telemetry returned by the others.
            ReadTemperatures(snapshot);

            snapshot.ThermalLimit = _thermalPolicyReader.Read(_handle);

            ReadClocks(snapshot);

            ReadMeasuredClocks(snapshot);

            ReadFan(snapshot);

            ReadLoads(snapshot);

            ReadPower(snapshot);

            _powerPolicyReader?.Read(_handle, snapshot);

            _powerMonitorReader?.Read(_handle, snapshot);

            ReadMemory(snapshot);

            ReadVoltage(snapshot);

            _powerConnectorReader?.Read(snapshot);

            return snapshot;
        }

        /// <inheritdoc/>
        public IReadOnlyList<GPUFanControlChannel> GetFanControls(
            string hardwareID,
            Func<int, string> getFanSensorID,
            bool enableWrites)
        {
            NvidiaGpuNativeMethods.EnterSession();

            try
            {
                return GetFanControlsCore(hardwareID, getFanSensorID, enableWrites);
            }
            finally
            {
                NvidiaGpuNativeMethods.ExitSession();
            }
        }

        /// <summary>
        /// Gets fan controls while holding the process-wide NVAPI session lock.
        /// </summary>
        private IReadOnlyList<GPUFanControlChannel> GetFanControlsCore(
            string hardwareID,
            Func<int, string> getFanSensorID,
            bool enableWrites)
        {
            if (!EnsureCurrentHandle())
            {
                return Array.Empty<GPUFanControlChannel>();
            }

            var controls =
                GetFanControlsFromFanCoolerControl(hardwareID, getFanSensorID, enableWrites);

            // NVIDIA exposes three generations of fan APIs. Prefer the newest writable control structure and fall
            // back only when it reports no channels to avoid duplicate controls for the same physical fan.
            if (controls.Count > 0)
            {
                return controls;
            }

            controls = GetFanControlsFromFanCoolersStatus(hardwareID, getFanSensorID, enableWrites);

            return controls.Count > 0
                 ? controls
                 : GetFanControlsFromCoolerSettings(hardwareID, getFanSensorID, enableWrites);
        }

        /// <inheritdoc/>
        public bool TrySetAutomaticFanControl(GPUFanControlChannel control)
        {
            NvidiaGpuNativeMethods.EnterSession();

            try
            {
                return TrySetAutomaticFanControlCore(control);
            }
            finally
            {
                NvidiaGpuNativeMethods.ExitSession();
            }
        }

        /// <summary>
        /// Attempts to restore automatic fan control while holding the process-wide NVAPI session lock.
        /// </summary>
        private bool TrySetAutomaticFanControlCore(GPUFanControlChannel control)
        {
            if (!EnsureCurrentHandle()
             || !IsFanControl(control)
             || !control.CanSetAutomaticMode)
            {
                return false;
            }

            // Older drivers accept the legacy cooler-level call for automatic policy even when enumeration used a
            // newer API. Try it first because it does not require rewriting the complete fan-control array.
            if (NvidiaGpuNativeMethods.IsOk(NvidiaGpuNativeMethods.SetCoolerLevel(_handle, control.NativeID, 0, NvidiaCoolerPolicy.Auto)))
            {
                return true;
            }

            return TrySetFanCoolerControl(control, 0, NvidiaFanControlMode.Auto);
        }

        /// <inheritdoc/>
        public bool TrySetManualFanDutyPercent(GPUFanControlChannel control, int dutyPercent)
        {
            NvidiaGpuNativeMethods.EnterSession();

            try
            {
                return TrySetManualFanDutyPercentCore(control, dutyPercent);
            }
            finally
            {
                NvidiaGpuNativeMethods.ExitSession();
            }
        }

        /// <summary>
        /// Attempts to set manual fan duty while holding the process-wide NVAPI session lock.
        /// </summary>
        private bool TrySetManualFanDutyPercentCore(GPUFanControlChannel control, int dutyPercent)
        {
            if (!EnsureCurrentHandle()
             || !IsFanControl(control)
             || !control.CanSetManualDuty)
            {
                return false;
            }

            dutyPercent = MathEx.Clamp(dutyPercent, 0, 100);

            // Manual mode prefers the fan-cooler control structure that was used to enumerate modern channels.
            if (TrySetFanCoolerControl(control, (uint)dutyPercent, NvidiaFanControlMode.Manual))
            {
                return true;
            }

            if (NvidiaGpuNativeMethods.IsOk(NvidiaGpuNativeMethods.SetCoolerLevel(_handle, control.NativeID, dutyPercent, NvidiaCoolerPolicy.Manual)))
            {
                return true;
            }

            return false;
        }

        #endregion

        #region Private

        /// <summary>
        /// Ensures that the cached device handle belongs to the current NVAPI session generation.
        /// </summary>
        /// <returns><see langword="true"/> when a current device handle is available; otherwise, <see langword="false"/>.</returns>
        private bool EnsureCurrentHandle()
        {
            var generation = NvidiaGpuNativeMethods.Generation;

            if (_generation == generation)
            {
                return _available;
            }

            lock (_syncRoot)
            {
                if (_generation != NvidiaGpuNativeMethods.Generation)
                {
                    RefreshHandle();
                }

                return _available;
            }
        }

        /// <summary>
        /// Resolves all handle-bound state for the current process-wide NVAPI session.
        /// </summary>
        private void RefreshHandle()
        {
            NvidiaGpuNativeMethods.EnterSession();

            try
            {
                RefreshHandleCore();
            }
            finally
            {
                NvidiaGpuNativeMethods.ExitSession();
            }
        }

        /// <summary>
        /// Resolves handle-bound state while holding the process-wide NVAPI session lock.
        /// </summary>
        private void RefreshHandleCore()
        {
            for (int attempt = 0; attempt < 2; ++attempt)
            {
                var generation = NvidiaGpuNativeMethods.Generation;
                var available  = TryFindHandle(_identity, out var handle, out var name);

                if (generation != NvidiaGpuNativeMethods.Generation)
                {
                    continue;
                }

                _handle               = handle;
                _name                 = name;
                _available            = available;
                _clockVersion         = available ? DetectClockVersion(handle)      : 0;
                _thermalSensorMask    = available ? DetectThermalSensorMask(handle) : 0;
                _powerConnectorReader = new NvidiaGpuPowerConnectorReader(handle, _identity, _nvidiaI2CAccess);
                _powerMonitorReader   = available ? NvidiaGpuPowerMonitorReader.Create(handle) : null;
                _powerPolicyReader    = available && NvidiaGpuPowerPolicyReader.TryCreate(handle, out var policyReader)
                                      ? policyReader
                                      : null;
                _generation           = generation;

                return;
            }

            _handle               = default;
            _name                 = string.Empty;
            _available            = false;
            _clockVersion         = 0;
            _thermalSensorMask    = 0;
            _powerConnectorReader = new NvidiaGpuPowerConnectorReader(_handle, _identity, _nvidiaI2CAccess);
            _powerMonitorReader   = null;
            _powerPolicyReader    = null;
            _generation           = NvidiaGpuNativeMethods.Generation;
        }

        /// <summary>
        /// Detects clock version.
        /// </summary>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <returns>The value produced by detect clock version.</returns>
        private static int DetectClockVersion(NvidiaPhysicalGpuHandle handle)
        {
            // NVAPI encodes the structure version in the call contract. Probe oldest to newest because unsupported
            // versions return an error and some older drivers reject larger structures outright.
            for (int version = 1; version <= 3; ++version)
            {
                var status = NvidiaGpuNativeMethods.GetAllClockFrequencies(handle, version, out var clockFrequencies);

                if (NvidiaGpuNativeMethods.IsOk(status)
                 && clockFrequencies.Clocks != null
                 && clockFrequencies.Clocks.Any(clock => clock.IsPresent))
                {
                    return version;
                }
            }

            return 0;
        }

        /// <summary>
        /// Detects thermal sensor mask.
        /// </summary>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <returns>The value produced by detect thermal sensor mask.</returns>
        private static uint DetectThermalSensorMask(NvidiaPhysicalGpuHandle handle)
        {
            uint mask = 0;

            // The undocumented API accepts a low-bit mask. Grow the tested prefix one bit at a time and stop at the
            // first unsupported sensor index rather than issuing arbitrary all-bits requests.
            for (int bit = 0; bit < 32; ++bit)
            {
                uint candidate = 1u << bit;
                var status = NvidiaGpuNativeMethods.GetThermalSensors(handle, candidate, out _);

                if (NvidiaGpuNativeMethods.IsOk(status))
                {
                    mask = candidate;
                    continue;
                }

                break;
            }

            // Convert the highest successful single bit into a contiguous mask covering all detected sensors.
            return mask == 0 ? 0 : (mask << 1) - 1;
        }

        /// <summary>
        /// Processes device ID matches for the NVIDIA GPU sensor component.
        /// </summary>
        /// <param name="value">The value to use for device ID matches.</param>
        /// <param name="expected">The expected used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool DeviceIDMatches(uint value, ushort expected)
        {
            return (value & 0xFFFFu) == expected
                || ((value >> 16) & 0xFFFFu) == expected;
        }

        /// <summary>
        /// Processes score handle for the NVIDIA GPU sensor component.
        /// </summary>
        /// <param name="identity">The identity used by the operation.</param>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="index">The zero-based index of the target entry.</param>
        /// <returns>The value produced by score handle.</returns>
        private static int ScoreHandle(GPUDeviceIdentity identity, NvidiaPhysicalGpuHandle handle, int index)
        {
            // Enumeration order is only a weak fallback. PCI bus and device IDs receive much larger weights so
            // multi-GPU systems keep the correct native handle when Windows and NVAPI order adapters differently.
            int score = index == identity.Index ? 1 : 0;

            if (NvidiaGpuNativeMethods.IsOk(NvidiaGpuNativeMethods.GetBusID(handle, out var busID))
             && identity.PciAddress != null
             && busID == identity.PciAddress.Bus)
            {
                score += 100;
            }

            if (NvidiaGpuNativeMethods.IsOk(NvidiaGpuNativeMethods.GetPciIdentifiers(
                    handle,
                    out var deviceID,
                    out var subsystemID,
                    out var revisionID,
                    out var externalDeviceID)))
            {
                // NVAPI has returned device IDs in either 16-bit half across driver generations; accept both forms.
                if (DeviceIDMatches(deviceID        , identity.DeviceID)
                 || DeviceIDMatches(externalDeviceID, identity.DeviceID))
                {
                    score += 50;
                }

                if (identity.SubsystemDeviceID.HasValue
                 && DeviceIDMatches(subsystemID, identity.SubsystemDeviceID.Value))
                {
                    score += 10;
                }

                if (identity.SubsystemVendorID.HasValue
                 && DeviceIDMatches(subsystemID, identity.SubsystemVendorID.Value))
                {
                    score += 10;
                }

                if (identity.RevisionID.HasValue
                 && (revisionID & 0xFFu) == identity.RevisionID.Value)
                {
                    score += 5;
                }
            }

            return score;
        }

        /// <summary>
        /// Attempts to find handle.
        /// </summary>
        /// <param name="identity">The identity used by the operation.</param>
        /// <param name="selectedHandle">When this method returns, contains the selected handle result.</param>
        /// <param name="selectedName">When this method returns, contains the selected name result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryFindHandle(
            GPUDeviceIdentity identity,
            out NvidiaPhysicalGpuHandle selectedHandle,
            out string selectedName)
        {
            selectedHandle = default;
            selectedName   = string.Empty;

            if (!NvidiaGpuNativeMethods.EnsureInitialized()
             || !NvidiaGpuNativeMethods.IsOk(NvidiaGpuNativeMethods.EnumPhysicalGpus(out var handles, out var gpuCount)))
            {
                return false;
            }

            int bestScore = 0;

            // Evaluate every native handle and retain only the strongest identity match.
            for (int i = 0; i < gpuCount && i < handles.Length; ++i)
            {
                var score = ScoreHandle(identity, handles[i], i);

                if (score <= bestScore)
                {
                    continue;
                }

                bestScore      = score;
                selectedHandle = handles[i];
            }

            if (bestScore <= 0)
            {
                // Refuse an arbitrary handle when none shares even the weak enumeration-index evidence.
                return false;
            }

            NvidiaGpuNativeMethods.IsOk(NvidiaGpuNativeMethods.GetFullName(selectedHandle, out selectedName));

            return true;
        }

        /// <summary>
        /// Reads clocks from the underlying device or platform.
        /// </summary>
        /// <param name="snapshot">The snapshot used by the operation.</param>
        private void ReadClocks(GPULiveSensorSnapshot snapshot)
        {
            // NVAPI returns per-domain clock entries with presence flags; ignore domains absent from this GPU generation.
            if (_clockVersion <= 0
             || !NvidiaGpuNativeMethods.IsOk(NvidiaGpuNativeMethods.GetAllClockFrequencies(_handle, _clockVersion, out var clockFrequencies))
             || clockFrequencies.Clocks == null)
            {
                return;
            }

            // Decode every present public clock domain into the matching snapshot field.
            for (int i = 0; i < clockFrequencies.Clocks.Length; ++i)
            {
                var clock = clockFrequencies.Clocks[i];

                if (!clock.IsPresent
                 || clock.Frequency == 0)
                {
                    continue;
                }

                double megahertz = clock.Frequency / 1000.0;

                switch ((NvidiaGpuPublicClockID)i)
                {
                    case NvidiaGpuPublicClockID.Graphics:
                    {
                        snapshot.CoreClock = megahertz;
                    } break;
                    case NvidiaGpuPublicClockID.Memory:
                    {
                        snapshot.MemoryClock = megahertz;
                    } break;
                    case NvidiaGpuPublicClockID.Processor:
                    {
                        snapshot.ShaderClock = megahertz;
                    } break;
                    case NvidiaGpuPublicClockID.Video:
                    {
                        snapshot.VideoClock = megahertz;
                    } break;
                }
            }
        }

        /// <summary>
        /// Reads measured clocks from the underlying device or platform.
        /// </summary>
        /// <param name="snapshot">The snapshot used by the operation.</param>
        private void ReadMeasuredClocks(GPULiveSensorSnapshot snapshot)
        {
            // Clock counters require a start and stop sample separated by a short observation window. Start all domains
            // first so they share approximately the same interval.
            var coreMeasurement     = NvidiaClockCounterMeasurement.Create(MeasuredCoreClockDomain    );
            var memoryMeasurement   = NvidiaClockCounterMeasurement.Create(MeasuredMemoryClockDomain  );
            var crossbarMeasurement = NvidiaClockCounterMeasurement.Create(MeasuredCrossbarClockDomain);

            bool coreAvailable     = NvidiaGpuNativeMethods.IsOk(NvidiaGpuNativeMethods.MeasureClockCounter(_handle, ref coreMeasurement    ));
            bool memoryAvailable   = NvidiaGpuNativeMethods.IsOk(NvidiaGpuNativeMethods.MeasureClockCounter(_handle, ref memoryMeasurement  ));
            bool crossbarAvailable = NvidiaGpuNativeMethods.IsOk(NvidiaGpuNativeMethods.MeasureClockCounter(_handle, ref crossbarMeasurement));

            if (!coreAvailable
             && !memoryAvailable
             && !crossbarAvailable)
            {
                return;
            }

            Thread.Sleep(30);

            // Complete only measurements whose initial call succeeded; unsupported domains remain absent independently.
            snapshot.MeasuredCoreClock     = ReadMeasuredClock(coreAvailable    , ref coreMeasurement    );
            snapshot.MeasuredMemoryClock   = ReadMeasuredClock(memoryAvailable  , ref memoryMeasurement  );
            snapshot.MeasuredCrossbarClock = ReadMeasuredClock(crossbarAvailable, ref crossbarMeasurement);
        }

        /// <summary>
        /// Reads measured clock from the underlying device or platform.
        /// </summary>
        /// <param name="available">The available used by the operation.</param>
        /// <param name="measurement">The measurement used by the operation.</param>
        /// <returns>The measured clock value read from the underlying device or platform.</returns>
        private double? ReadMeasuredClock(bool available, ref NvidiaClockCounterMeasurement measurement)
        {
            if (!available
             || !NvidiaGpuNativeMethods.IsOk(NvidiaGpuNativeMethods.MeasureClockCounter(_handle, ref measurement)))
            {
                return null;
            }

            double megahertz = measurement.Frequency / 1000.0;

            return GPUValueDecoder.IsClockValid(megahertz)
                 ? megahertz
                 : (double?)null;
        }

        /// <summary>
        /// Reads fan from the underlying device or platform.
        /// </summary>
        /// <param name="snapshot">The snapshot used by the operation.</param>
        private void ReadFan(GPULiveSensorSnapshot snapshot)
        {
            // The cooler-status API exposes per-fan RPM and duty in one call and is preferred over the legacy aggregate
            // tachometer and cooler-settings fallbacks below.
            if (NvidiaGpuNativeMethods.IsOk(NvidiaGpuNativeMethods.GetFanCoolersStatus(_handle, out var fanStatus))
             && fanStatus.Count > 0
             && fanStatus.Items != null)
            {
                // Publish speed and duty for each fan item returned by the current status API.
                for (int i = 0; i < fanStatus.Count && i < fanStatus.Items.Length; ++i)
                {
                    var item = fanStatus.Items[i];

                    snapshot.SetFan(
                        i,
                        item.CurrentRpm > 0 ? item.CurrentRpm : (double?)null,
                        SensorValueUtilities.NormalizePercentage(item.CurrentLevel));
                }

                return;
            }

            // Older GPUs expose RPM and duty through separate APIs. Merge both into slot zero or their reported cooler
            // slots without discarding a value already collected by the other fallback.
            if (NvidiaGpuNativeMethods.IsOk(NvidiaGpuNativeMethods.GetTachReading(_handle, out var rpm))
             && rpm > 0)
            {
                snapshot.SetFan(0, rpm, null);
            }

            if (NvidiaGpuNativeMethods.IsOk(NvidiaGpuNativeMethods.GetCoolerSettings(_handle, out var coolerSettings))
             && coolerSettings.Count > 0
             && coolerSettings.Cooler != null)
            {
                // Fall back to the legacy cooler settings and publish each available duty level.
                for (int i = 0; i < coolerSettings.Count && i < coolerSettings.Cooler.Length; ++i)
                {
                    snapshot.SetFan(
                        i,
                        null,
                        SensorValueUtilities.NormalizePercentage(coolerSettings.Cooler[i].CurrentLevel));
                }
            }
        }

        /// <summary>
        /// Creates fan control.
        /// </summary>
        /// <param name="hardwareID">The hardware identifier.</param>
        /// <param name="fanSensorID">The fan sensor identifier.</param>
        /// <param name="enableWrites">The enable writes used by the operation.</param>
        /// <param name="channelIndex">The channel index used by the operation.</param>
        /// <param name="nativeID">The native identifier.</param>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <param name="currentDuty">The current duty used by the operation.</param>
        /// <param name="currentMode">The current mode used by the operation.</param>
        /// <param name="supportsManualDuty">The supports manual duty used by the operation.</param>
        /// <param name="supportsAutomaticMode">The supports automatic mode used by the operation.</param>
        /// <returns>A new fan control instance.</returns>
        private GPUFanControlChannel CreateFanControl(
            string hardwareID,
            string fanSensorID,
            bool enableWrites,
            int channelIndex,
            uint nativeID,
            LocalizedSensorName name,
            double? currentDuty,
            FanControlMode currentMode,
            bool supportsManualDuty,
            bool supportsAutomaticMode)
        {
            // Per-cooler capability data is meaningful only when the loaded native API also exports a compatible write
            // entry point.
            bool canWrite =
                NvidiaGpuNativeMethods.HasCoolerLevelWrite()
             || NvidiaGpuNativeMethods.HasFanCoolerControlWrite();

            supportsManualDuty &= canWrite;
            supportsAutomaticMode &= canWrite;

            bool isWriteRestricted =
                !enableWrites
             || (!supportsManualDuty && !supportsAutomaticMode);

            var safetyNote = enableWrites
                ? FanControlWritesEnabledNote
                : FanControlWritesDisabledNote + " " + FanControlWritesEnabledNote;

            return new GPUFanControlChannel(
                FanControlSourceKey,
                channelIndex,
                nativeID,
                HardwareIDUtilities.CombineSegments(hardwareID, HardwareIDSegments.Control, HardwareIDSegments.Fan, channelIndex.ToString(CultureInfo.InvariantCulture)),
                name,
                fanSensorID,
                supportsManualDuty,
                supportsAutomaticMode,
                isWriteRestricted,
                safetyNote)
            {
                CurrentDutyPercent = currentDuty,
                CurrentMode        = currentMode,
            };
        }

        /// <summary>
        /// Retrieves fan controls from fan cooler control.
        /// </summary>
        /// <param name="hardwareID">The hardware identifier.</param>
        /// <param name="getFanSensorID">The get fan sensor identifier.</param>
        /// <param name="enableWrites">The enable writes used by the operation.</param>
        /// <returns>The requested fan controls from fan cooler control entries.</returns>
        private IReadOnlyList<GPUFanControlChannel> GetFanControlsFromFanCoolerControl(
            string hardwareID,
            Func<int, string> getFanSensorID,
            bool enableWrites)
        {
            // Create channels from the reported policy, duty range and matching fan-status entries.
            if (!NvidiaGpuNativeMethods.IsOk(NvidiaGpuNativeMethods.GetFanCoolersControl(_handle, out var fanControl))
             || fanControl.Count == 0
             || fanControl.Items == null)
            {
                return Array.Empty<GPUFanControlChannel>();
            }

            NvidiaGpuNativeMethods.IsOk(NvidiaGpuNativeMethods.GetFanCoolersStatus(_handle, out var fanStatus));

            var controls = new List<GPUFanControlChannel>();

            // Convert the modern fan-control entries and their matching status records into writable channels.
            for (int i = 0; i < fanControl.Count && i < fanControl.Items.Length; ++i)
            {
                var item       = fanControl.Items[i];
                var statusItem = FindFanCoolerStatusItem(fanStatus, item.CoolerID);

                bool hasDutyRange = statusItem.HasValue
                                 && statusItem.Value.CurrentMaxLevel > statusItem.Value.CurrentMinLevel;

                var currentDuty = statusItem.HasValue
                    ? SensorValueUtilities.NormalizePercentage(statusItem.Value.CurrentLevel)
                    : SensorValueUtilities.NormalizePercentage(item.Level);

                controls.Add(CreateFanControl(
                    hardwareID,
                    getFanSensorID(i),
                    enableWrites,
                    i,
                    item.CoolerID,
                    controls.Count == 0
                        ? new LocalizedSensorName(SensorNameKey.GpuFan)
                        : new LocalizedSensorName(SensorNameKey.GpuFanNumber, controls.Count + 1),
                    currentDuty,
                    item.ControlMode == NvidiaFanControlMode.Manual
                        ? FanControlMode.ManualDuty
                        : FanControlMode.Automatic,
                    hasDutyRange || currentDuty.HasValue,
                    true));
            }

            return controls;
        }

        /// <summary>
        /// Retrieves fan controls from cooler settings.
        /// </summary>
        /// <param name="hardwareID">The hardware identifier.</param>
        /// <param name="getFanSensorID">The get fan sensor identifier.</param>
        /// <param name="enableWrites">The enable writes used by the operation.</param>
        /// <returns>The requested fan controls from cooler settings entries.</returns>
        private IReadOnlyList<GPUFanControlChannel> GetFanControlsFromCoolerSettings(
            string hardwareID,
            Func<int, string> getFanSensorID,
            bool enableWrites)
        {
            // Create one writable channel per cooler whose policy reports manual level control.
            if (!NvidiaGpuNativeMethods.IsOk(NvidiaGpuNativeMethods.GetCoolerSettings(_handle, out var coolerSettings))
             || coolerSettings.Count == 0
             || coolerSettings.Cooler == null)
            {
                return Array.Empty<GPUFanControlChannel>();
            }

            var controls = new List<GPUFanControlChannel>();

            // Build legacy cooler controls only for entries that expose a usable duty range or current level.
            for (int i = 0; i < coolerSettings.Count && i < coolerSettings.Cooler.Length; ++i)
            {
                var cooler = coolerSettings.Cooler[i];

                bool hasDutyRange = cooler.CurrentMax > cooler.CurrentMin
                                 || cooler.DefaultMax > cooler.DefaultMin;

                var currentDuty = hasDutyRange || cooler.CurrentLevel > 0
                    ? SensorValueUtilities.NormalizePercentage(cooler.CurrentLevel)
                    : null;

                if (!hasDutyRange
                 && !currentDuty.HasValue)
                {
                    continue;
                }

                var mode =
                    cooler.CurrentPolicy == (int)NvidiaCoolerPolicy.Manual
                        ? FanControlMode.ManualDuty
                        : FanControlMode.Automatic;

                controls.Add(CreateFanControl(
                    hardwareID,
                    getFanSensorID(i),
                    enableWrites,
                    i,
                    (uint)i,
                    controls.Count == 0
                        ? new LocalizedSensorName(SensorNameKey.GpuFan)
                        : new LocalizedSensorName(SensorNameKey.GpuFanNumber, controls.Count + 1),
                    currentDuty,
                    mode,
                    hasDutyRange,
                    hasDutyRange));
            }

            return controls;
        }

        /// <summary>
        /// Retrieves fan controls from fan coolers status.
        /// </summary>
        /// <param name="hardwareID">The hardware identifier.</param>
        /// <param name="getFanSensorID">The get fan sensor identifier.</param>
        /// <param name="enableWrites">The enable writes used by the operation.</param>
        /// <returns>The requested fan controls from fan coolers status entries.</returns>
        private IReadOnlyList<GPUFanControlChannel> GetFanControlsFromFanCoolersStatus(
            string hardwareID,
            Func<int, string> getFanSensorID,
            bool enableWrites)
        {
            if (!NvidiaGpuNativeMethods.IsOk(NvidiaGpuNativeMethods.GetFanCoolersStatus(_handle, out var fanStatus))
             || fanStatus.Count == 0
             || fanStatus.Items == null)
            {
                return Array.Empty<GPUFanControlChannel>();
            }

            var controls = new List<GPUFanControlChannel>();

            // Status arrays can contain unused slots. Require duty range, current duty, or RPM evidence before publishing
            // a control channel for a slot.
            for (int i = 0; i < fanStatus.Count && i < fanStatus.Items.Length; ++i)
            {
                var item = fanStatus.Items[i];

                bool hasDutyRange = item.CurrentMaxLevel > item.CurrentMinLevel;
                var  currentDuty  = hasDutyRange || item.CurrentLevel > 0
                    ? SensorValueUtilities.NormalizePercentage(item.CurrentLevel)
                    : null;

                if (!hasDutyRange
                 && !currentDuty.HasValue
                 && item.CurrentRpm == 0)
                {
                    continue;
                }

                controls.Add(CreateFanControl(
                    hardwareID,
                    getFanSensorID(i),
                    enableWrites,
                    i,
                    item.CoolerID,
                    controls.Count == 0
                        ? new LocalizedSensorName(SensorNameKey.GpuFan)
                        : new LocalizedSensorName(SensorNameKey.GpuFanNumber, controls.Count + 1),
                    currentDuty,
                    FanControlMode.Unknown,
                    hasDutyRange,
                    hasDutyRange));
            }

            return controls;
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
        /// Processes find fan cooler status item for the NVIDIA GPU sensor component.
        /// </summary>
        /// <param name="fanStatus">The fan status used by the operation.</param>
        /// <param name="coolerID">The cooler identifier.</param>
        /// <returns>The value produced by find fan cooler status item.</returns>
        private static NvidiaFanCoolersStatusItem? FindFanCoolerStatusItem(NvidiaFanCoolersStatus fanStatus, uint coolerID)
        {
            if (fanStatus.Count == 0
             || fanStatus.Items == null)
            {
                return null;
            }

            for (int i = 0; i < fanStatus.Count && i < fanStatus.Items.Length; ++i)
            {
                if (fanStatus.Items[i].CoolerID == coolerID)
                {
                    return fanStatus.Items[i];
                }
            }

            return null;
        }

        /// <summary>
        /// Attempts to set fan cooler control.
        /// </summary>
        /// <param name="control">The control used by the operation.</param>
        /// <param name="level">The level used by the operation.</param>
        /// <param name="controlMode">The control mode used by the operation.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private bool TrySetFanCoolerControl(GPUFanControlChannel control, uint level, NvidiaFanControlMode controlMode)
        {
            if (!NvidiaGpuNativeMethods.IsOk(NvidiaGpuNativeMethods.GetFanCoolersControl(_handle, out var fanControl))
             || fanControl.Count == 0
             || fanControl.Items == null)
            {
                return false;
            }

            bool found = false;

            // NVAPI requires the entire control array to be sent back. Change only the matching cooler and preserve
            // all other entries exactly as returned by the driver.
            for (int i = 0; i < fanControl.Count && i < fanControl.Items.Length; ++i)
            {
                var item = fanControl.Items[i];

                if (item.CoolerID != control.NativeID)
                {
                    continue;
                }

                item.ControlMode    = controlMode;
                item.Level          = level;
                fanControl.Items[i] = item;
                found               = true;
            }

            return found
                && NvidiaGpuNativeMethods.IsOk(NvidiaGpuNativeMethods.SetFanCoolersControl(_handle, ref fanControl));
        }

        /// <summary>
        /// Reads loads from the underlying device or platform.
        /// </summary>
        /// <param name="snapshot">The snapshot used by the operation.</param>
        private void ReadLoads(GPULiveSensorSnapshot snapshot)
        {
            // Dynamic P-states expose typed utilization domains and are preferred when supported.
            if (NvidiaGpuNativeMethods.IsOk(NvidiaGpuNativeMethods.GetDynamicPstatesInfoEx(_handle, out var pStates))
             && pStates.Utilizations != null)
            {
                ApplyUtilization(snapshot, pStates.Utilizations);

                return;
            }

            if (!NvidiaGpuNativeMethods.IsOk(NvidiaGpuNativeMethods.GetUsages(_handle, out var usages))
             || usages.Entries == null)
            {
                return;
            }

            // Fall back to the legacy positional usage array. Domain indices are mapped by ApplyUtilization.
            for (int i = 0; i < usages.Entries.Length; ++i)
            {
                var usage = usages.Entries[i];

                if (usage.IsPresent == 0)
                {
                    continue;
                }

                ApplyUtilization(snapshot, i, usage.Percentage);
            }
        }

        /// <summary>
        /// Applies utilization.
        /// </summary>
        /// <param name="snapshot">The snapshot used by the operation.</param>
        /// <param name="states">The states used by the operation.</param>
        private void ApplyUtilization(GPULiveSensorSnapshot snapshot, IReadOnlyList<NvidiaDynamicPState> states)
        {
            for (int i = 0; i < states.Count; ++i)
            {
                var state = states[i];

                if (state.IsPresent)
                {
                    ApplyUtilization(snapshot, i, state.Percentage);
                }
            }
        }

        /// <summary>
        /// Applies utilization.
        /// </summary>
        /// <param name="snapshot">The snapshot used by the operation.</param>
        /// <param name="domain">The domain used by the operation.</param>
        /// <param name="percentage">The percentage used by the operation.</param>
        private static void ApplyUtilization(GPULiveSensorSnapshot snapshot, int domain, double percentage)
        {
            var value = SensorValueUtilities.NormalizePercentage(percentage);

            if (!value.HasValue)
            {
                return;
            }

            switch ((NvidiaUtilizationDomain)domain)
            {
                case NvidiaUtilizationDomain.Gpu:
                {
                    snapshot.CoreLoad = value;
                } break;
                case NvidiaUtilizationDomain.FrameBuffer:
                {
                    snapshot.MemoryLoad = value;
                } break;
                case NvidiaUtilizationDomain.VideoEngine:
                {
                    snapshot.VideoDecodeLoad = value;
                } break;
            }
        }

        /// <summary>
        /// Reads memory from the underlying device or platform.
        /// </summary>
        /// <param name="snapshot">The snapshot used by the operation.</param>
        private void ReadMemory(GPULiveSensorSnapshot snapshot)
        {
            if (!NvidiaGpuNativeMethods.IsOk(NvidiaGpuNativeMethods.GetMemoryInfoEx(_handle, out var memoryInfo))
             || memoryInfo.DedicatedVideoMemory == 0)
            {
                return;
            }

            var totalMB = decimal.ToDouble(DataUnitConverter.ToMegaByte(memoryInfo.DedicatedVideoMemory, DataUnit.Byte));
            var freeMB  = decimal.ToDouble(DataUnitConverter.ToMegaByte(memoryInfo.CurrentAvailableDedicatedVideoMemory, DataUnit.Byte));
            var usedMB  = Math.Max(0, totalMB - freeMB);

            // The API reports total and currently available memory, so usage and load must be derived from the same
            // snapshot to avoid mixing counters captured at different times.
            snapshot.DedicatedMemoryUsedMB = usedMB;

            if (totalMB > 0)
            {
                snapshot.MemoryLoad = SensorValueUtilities.NormalizePercentage(usedMB / totalMB * 100.0);
            }
        }

        /// <summary>
        /// Reads power from the underlying device or platform.
        /// </summary>
        /// <param name="snapshot">The snapshot used by the operation.</param>
        private void ReadPower(GPULiveSensorSnapshot snapshot)
        {
            // A topology can contain several power domains. An empty topology is equivalent to an unsupported sensor.
            if (!NvidiaGpuNativeMethods.IsOk(NvidiaGpuNativeMethods.GetPowerTopology(_handle, out var powerTopology))
             || powerTopology.Count == 0
             || powerTopology.Entries == null)
            {
                return;
            }

            // Decode every valid power domain while preserving the distinction between board and GPU power.
            for (int i = 0; i < powerTopology.Count && i < powerTopology.Entries.Length; ++i)
            {
                var    entry = powerTopology.Entries[i];
                double watts = entry.PowerUsage / 1000.0;

                if (watts <= 0)
                {
                    continue;
                }

                // Preserve the domain distinction so board power is not reported as GPU-core power.
                switch (entry.Domain)
                {
                    case NvidiaPowerTopologyDomain.Board:
                    {
                        snapshot.BoardPower = watts;
                    } break;
                    case NvidiaPowerTopologyDomain.Gpu:
                    {
                        snapshot.CorePower = watts;
                    } break;
                }
            }
        }

        /// <summary>
        /// Reads temperatures from the underlying device or platform.
        /// </summary>
        /// <param name="snapshot">The snapshot used by the operation.</param>
        private void ReadTemperatures(GPULiveSensorSnapshot snapshot)
        {
            // NVAPI may return several thermal targets; retain core, memory, and board readings by target identifier.
            if (NvidiaGpuNativeMethods.IsOk(NvidiaGpuNativeMethods.GetThermalSettings(_handle, out var thermalSettings))
             && thermalSettings.Count > 0
             && thermalSettings.Sensor != null)
            {
                // Route each valid thermal sensor to the snapshot field identified by its NVIDIA target.
                for (int i = 0; i < thermalSettings.Count && i < thermalSettings.Sensor.Length; ++i)
                {
                    var sensor      = thermalSettings.Sensor[i];
                    var temperature = sensor.CurrentTemp;

                    if (!GPUValueDecoder.IsTemperatureValid(temperature))
                    {
                        continue;
                    }

                    switch (sensor.Target)
                    {
                        case NvidiaThermalTarget.Gpu:
                        {
                            snapshot.CoreTemperature = temperature;
                        } break;
                        case NvidiaThermalTarget.Memory:
                        {
                            snapshot.MemoryTemperature = temperature;
                        } break;
                    }

                    snapshot.CoreTemperature ??= temperature;
                }
            }

            if (_thermalSensorMask == 0
             || !NvidiaGpuNativeMethods.IsOk(NvidiaGpuNativeMethods.GetThermalSensors(_handle, _thermalSensorMask, out var thermalSensors))
             || thermalSensors.Temperatures == null)
            {
                return;
            }

            var sensor1 = ReadThermalSensorValue(thermalSensors, 1);
            var sensor2 = ReadThermalSensorValue(thermalSensors, 2);
            var sensor7 = ReadThermalSensorValue(thermalSensors, 7);
            var sensor9 = ReadThermalSensorValue(thermalSensors, 9);

            // Keep the existing common memory-temperature fallback, but expose the NVAPI junction reading separately.
            // The common sensor may later be replaced by the hottest individual memory-chip probe.
            if (_name.IndexOf("RTX 50", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                snapshot.CoreTemperature           ??= sensor1;
                snapshot.MemoryTemperature         ??= sensor2;
                snapshot.MemoryJunctionTemperature   = sensor2;
            }
            else if (_name.IndexOf("RTX 40", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                snapshot.HotSpotTemperature        ??= sensor1;
                snapshot.MemoryTemperature         ??= sensor7;
                snapshot.MemoryJunctionTemperature   = sensor7;
            }
            else
            {
                snapshot.HotSpotTemperature        ??= sensor1;
                snapshot.MemoryTemperature         ??= sensor9;
                snapshot.MemoryJunctionTemperature   = sensor9;
            }
        }

        /// <summary>
        /// Reads thermal sensor value from the underlying device or platform.
        /// </summary>
        /// <param name="thermalSensors">The thermal sensors used by the operation.</param>
        /// <param name="index">The zero-based index of the target entry.</param>
        /// <returns>The thermal sensor value value read from the underlying device or platform.</returns>
        private static double? ReadThermalSensorValue(NvidiaThermalSensors thermalSensors, int index)
        {
            if (thermalSensors.Temperatures == null
             || index < 0
             || index >= thermalSensors.Temperatures.Length)
            {
                return null;
            }

            double temperature = thermalSensors.Temperatures[index] / 256.0;

            return GPUValueDecoder.IsTemperatureValid(temperature) && temperature != 0
                 ? temperature
                 : (double?)null;
        }

        /// <summary>
        /// Reads voltage from the underlying device or platform.
        /// </summary>
        /// <param name="snapshot">The snapshot used by the operation.</param>
        private void ReadVoltage(GPULiveSensorSnapshot snapshot)
        {
            if (!NvidiaGpuNativeMethods.IsOk(NvidiaGpuNativeMethods.GetVoltRailsStatus(_handle, out var status)))
            {
                return;
            }

            ulong  microvolts = ((ulong)status.CoreMicrovoltsHigh << 32) | status.CoreMicrovolts;
            double volts      = microvolts / 1_000_000.0;

            if (GPUValueDecoder.IsVoltageValid(volts))
            {
                snapshot.CoreVoltage = volts;
            }
        }

        #endregion
    }
}
