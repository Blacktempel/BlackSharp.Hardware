// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Converters;
using BlackSharp.Core.Converters.Enums;
using BlackSharp.Core.Numerics;
using BlackSharp.Hardware.Abstractions;
using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.GPU.FanControl;
using BlackSharp.Hardware.GPU.Interop.AMD;
using BlackSharp.Hardware.GPU.Interop.AMD.Enums;
using BlackSharp.Hardware.GPU.Interop.AMD.Structures;
using BlackSharp.Hardware.GPU.Models;
using BlackSharp.Hardware.Localization;
using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.GPU.Sensors.AMD
{
    /// <summary>
    /// Reads AMD GPU sensor data from the underlying device or platform.
    /// </summary>
    public sealed class AmdGPUSensorReader :
        IGPUSensorReader,
        IGPUFanControlSource,
        IGPUVendorApiRecovery,
        IDisposable
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="AmdGPUSensorReader"/> class.
        /// </summary>
        /// <param name="identity">The identity used by the operation.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="identity"/> is <see langword="null"/>.
        /// </exception>
        public AmdGPUSensorReader(GPUDeviceIdentity identity)
            : this(identity, NativeAmdDisplayLibraryApi.Instance)
        {
        }

        /// <summary>
        /// Initializes a reader with an explicit AMD Display Library boundary.
        /// </summary>
        internal AmdGPUSensorReader(GPUDeviceIdentity identity, AmdDisplayLibraryApi api)
        {
            _identity = identity ?? throw new ArgumentNullException(nameof(identity));
            _api      = api      ?? throw new ArgumentNullException(nameof(api     ));

            _available = TryInitialize(identity);
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed pm log sample rate value used by this component.
        /// </summary>
        private const uint   PmLogSampleRate              = 1000;

        /// <summary>
        /// Defines the fixed fan control source key value used by this component.
        /// </summary>
        private const string FanControlSourceKey          = "AMD";

        /// <summary>
        /// Defines the fixed fan control writes disabled note value used by this component.
        /// </summary>
        private const string FanControlWritesDisabledNote = "Fan-control writes are disabled by GPUHardwareProviderOptions.";

        /// <summary>
        /// Defines the fixed fan control writes enabled note value used by this component.
        /// </summary>
        private const string FanControlWritesEnabledNote  = "GPU fan-control writes use the AMD display driver API. Restore automatic mode before exiting manual control.";

        /// <summary>
        /// Stores the identity state associated with this instance.
        /// </summary>
        private readonly GPUDeviceIdentity        _identity;

        /// <summary>
        /// Provides the native AMD Display Library operations used by this reader.
        /// </summary>
        private readonly AmdDisplayLibraryApi     _api;

        /// <summary>
        /// Stores the adapter info state associated with this instance.
        /// </summary>
        private AmdDisplayLibraryAdapterInfo      _adapterInfo;

        /// <summary>
        /// Stores the available state associated with this instance.
        /// </summary>
        private bool                              _available;

        /// <summary>
        /// Counts consecutive empty samples after ADL has previously returned usable telemetry.
        /// </summary>
        private int                               _emptyReadCount;

        /// <summary>
        /// Stores the context state associated with this instance.
        /// </summary>
        private IntPtr                            _context;

        /// <summary>
        /// Stores the separately matched adapter index in the process-wide ADL 1 context.
        /// </summary>
        private int?                              _legacyAdapterIndex;

        /// <summary>
        /// Records whether legacy adapter enumeration was attempted in the current session.
        /// </summary>
        private bool                              _legacyInitializationAttempted;

        /// <summary>
        /// Stores the device state associated with this instance.
        /// </summary>
        private uint                              _device;

        /// <summary>
        /// Stores the disposed state associated with this instance.
        /// </summary>
        private bool                              _disposed;

        /// <summary>
        /// Stores the gcn info state associated with this instance.
        /// </summary>
        private AmdDisplayLibraryGcnInfo          _gcnInfo;

        /// <summary>
        /// Stores whether this reader has observed usable ADL telemetry in the current session.
        /// </summary>
        private bool                              _hasSuccessfulSample;

        /// <summary>
        /// Stores the overdrive version state associated with this instance.
        /// </summary>
        private int                               _overdriveVersion = -1;

        /// <summary>
        /// Stores the pm log started state associated with this instance.
        /// </summary>
        private bool                              _pmLogStarted;

        /// <summary>
        /// Stores the pm log start output state associated with this instance.
        /// </summary>
        private AmdDisplayLibraryPmLogStartOutput _pmLogStartOutput;

        /// <summary>
        /// Stores the pm log support info state associated with this instance.
        /// </summary>
        private AmdDisplayLibraryPmLogSupportInfo _pmLogSupportInfo;

        /// <summary>
        /// Stores whether the current ADL context should be rebuilt during GPU rediscovery.
        /// </summary>
        private bool                              _recoveryRequired;

        #endregion

        #region Public

        /// <inheritdoc/>
        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;

            ReleaseNativeResources();
        }

        /// <inheritdoc/>
        void IGPUVendorApiRecovery.PrepareForRediscovery()
        {
            if (_disposed
             || _available && !_recoveryRequired)
            {
                return;
            }

            ReleaseNativeResources();

            _recoveryRequired    = false;
            _emptyReadCount      = 0;
            _hasSuccessfulSample = false;
            _available           = TryInitialize(_identity);
        }

        /// <inheritdoc/>
        public GPULiveSensorSnapshot Read(int physicalAdapterIndex)
        {
            var snapshot = new GPULiveSensorSnapshot();

            if (_disposed
             || !_available)
            {
                return snapshot;
            }

            snapshot.DeviceName = _adapterInfo.AdapterName ?? string.Empty;

            // Overdrive generations overlap across driver releases and PMLog supplies newer sensors. Allow later,
            // validated sources to enrich or supersede fields populated by older APIs.
            if (_context == IntPtr.Zero)
            {
                ReadOverdrive5Temperature(snapshot);
                ReadOverdrive5Fan(snapshot);
                ReadOverdrive5Activity(snapshot);
            }
            else
            {
                ReadMemory(snapshot);
                ReadOverdrive(snapshot);
                ReadPmLog(snapshot);
            }

            if (snapshot.HasAnyValue)
            {
                _hasSuccessfulSample = true;
                _emptyReadCount      = 0;
            }
            else if (_hasSuccessfulSample)
            {
                // A single empty sample can be a normal power-state transition. Repeated total loss after prior
                // success is the useful signal that a driver restart invalidated this reader's ADL context.
                _recoveryRequired = ++_emptyReadCount >= 2;
            }

            return snapshot;
        }

        /// <inheritdoc/>
        public IReadOnlyList<GPUFanControlChannel> GetFanControls(
            string hardwareID,
            Func<int, string> getFanSensorID,
            bool enableWrites)
        {
            if (_disposed
             || !_available
             || _context == IntPtr.Zero
             || !TryReadFanControlState(
                    out var currentDuty,
                    out var currentMode,
                    out var supportsManualDuty,
                    out var supportsAutomaticMode))
            {
                return Array.Empty<GPUFanControlChannel>();
            }

            _hasSuccessfulSample = true;
            _emptyReadCount      = 0;

            bool isWriteRestricted =
                !enableWrites
             || (!supportsManualDuty && !supportsAutomaticMode);

            // Surface capability and policy separately: hardware may support writes while application policy keeps
            // the control read-only.
            var safetyNote = enableWrites
                ? FanControlWritesEnabledNote
                : FanControlWritesDisabledNote + " " + FanControlWritesEnabledNote;

            var control = new GPUFanControlChannel(
                FanControlSourceKey,
                0,
                0,
                HardwareIDUtilities.CombineSegments(hardwareID, HardwareIDSegments.Control, HardwareIDSegments.Fan, "0"),
                SensorNameKey.GpuFan,
                getFanSensorID(0),
                supportsManualDuty,
                supportsAutomaticMode,
                isWriteRestricted,
                safetyNote)
            {
                CurrentDutyPercent = currentDuty,
                CurrentMode        = currentMode,
            };

            return new[] { control };
        }

        /// <inheritdoc/>
        public bool TrySetAutomaticFanControl(GPUFanControlChannel control)
        {
            if (!IsFanControl(control)
             || _context == IntPtr.Zero
             || !control.CanSetAutomaticMode)
            {
                return false;
            }

            return TryResetOverdrive6FanSpeed(control.ChannelIndex)
                || TryResetOverdrive5FanSpeed(control.ChannelIndex);
        }

        /// <inheritdoc/>
        public bool TrySetManualFanDutyPercent(GPUFanControlChannel control, int dutyPercent)
        {
            if (!IsFanControl(control)
             || _context == IntPtr.Zero
             || !control.CanSetManualDuty)
            {
                return false;
            }

            dutyPercent = MathEx.Clamp(dutyPercent, 0, 100);

            return TrySetOverdrive6ManualFanDutyPercent(control.ChannelIndex, dutyPercent)
                || TrySetOverdrive5ManualFanDutyPercent(control.ChannelIndex, dutyPercent);
        }

        #endregion

        #region Private

        /// <summary>
        /// Releases native resources so the managed reader can initialize them again.
        /// </summary>
        private void ReleaseNativeResources()
        {
            // Tear down in reverse creation order. Each cleanup step is isolated so one vendor call failing does not
            // prevent the remaining native resources from being released.
            try
            {
                if (_pmLogStarted && _device != 0)
                {
                    _api.ADL2_Adapter_PMLog_Stop(_context, _adapterInfo.AdapterIndex, _device);
                }
            }
            catch
            {
            }

            try
            {
                if (_device != 0)
                {
                    _api.ADL2_Device_PMLog_Device_Destroy(_context, _device);
                }
            }
            catch
            {
            }
            finally
            {
                _pmLogStarted = false;
                _device       = 0;
            }

            try
            {
                if (_context != IntPtr.Zero)
                {
                    _api.ADL2_Main_Control_Destroy(_context);
                }
            }
            catch
            {
            }
            finally
            {
                ReleaseLegacyResources();

                _context          = IntPtr.Zero;
                _available        = false;
                _adapterInfo      = default;
                _gcnInfo          = default;
                _overdriveVersion = -1;
                _pmLogStartOutput = default;
                _pmLogSupportInfo = default;
            }
        }

        /// <summary>
        /// Releases the legacy ADL session held by this reader and clears its adapter selection.
        /// </summary>
        private void ReleaseLegacyResources()
        {
            try
            {
                if (_legacyAdapterIndex.HasValue)
                {
                    _api.ReleaseLegacySession();
                }
            }
            catch
            {
            }
            finally
            {
                _legacyAdapterIndex = null;
                _legacyInitializationAttempted = false;
            }
        }

        /// <summary>
        /// Creates pm log data output.
        /// </summary>
        /// <returns>A new pm log data output instance.</returns>
        private AmdDisplayLibraryPmLogDataOutput CreatePmLogDataOutput()
        {
            return new AmdDisplayLibraryPmLogDataOutput
            {
                Size    = Marshal.SizeOf<AmdDisplayLibraryPmLogDataOutput>(),
                Sensors = new AmdDisplayLibrarySingleSensorData[_api.MaxPmLogSensors],
            };
        }

        /// <summary>
        /// Creates pm log support info.
        /// </summary>
        /// <returns>A new pm log support info instance.</returns>
        private AmdDisplayLibraryPmLogSupportInfo CreatePmLogSupportInfo()
        {
            return new AmdDisplayLibraryPmLogSupportInfo
            {
                Sensors  = new ushort[_api.MaxPmLogSensors],
                Reserved = new int[16],
            };
        }

        /// <summary>
        /// Creates pm log start input.
        /// </summary>
        /// <returns>A new pm log start input instance.</returns>
        private AmdDisplayLibraryPmLogStartInput CreatePmLogStartInput()
        {
            return new AmdDisplayLibraryPmLogStartInput
            {
                Sensors    = new ushort[_api.MaxPmLogSensors],
                SampleRate = PmLogSampleRate,
                Reserved   = new int[15],
            };
        }

        /// <summary>
        /// Processes score adapter for the AMD GPU sensor component.
        /// </summary>
        /// <param name="identity">The identity used by the operation.</param>
        /// <param name="adapter">The adapter used by the operation.</param>
        /// <param name="index">The zero-based index of the target entry.</param>
        /// <returns>The value produced by score adapter.</returns>
        private int ScoreAdapter(GPUDeviceIdentity identity, AmdDisplayLibraryAdapterInfo adapter, int index)
        {
            // PnP path is strongest, PCI coordinates are next, and enumeration index is only a weak fallback. ADL
            // ordering can differ from Windows physical-adapter ordering on hybrid and multi-GPU systems.
            int score = index == identity.Index ? 1 : 0;

            if (adapter.VendorID == _api.VendorID)
            {
                score += 10;
            }

            if (identity.PciAddress != null)
            {
                if (adapter.BusNumber == identity.PciAddress.Bus)
                {
                    score += 50;
                }

                if (adapter.DeviceNumber == identity.PciAddress.Device)
                {
                    score += 25;
                }

                if (adapter.FunctionNumber == identity.PciAddress.Function)
                {
                    score += 10;
                }
            }

            if (HardwareIDUtilities.DevicePathsMatch(adapter.PNPString, identity.DeviceInstanceID))
            {
                score += 100;
            }

            if (adapter.Present != 0 || adapter.Exist != 0)
            {
                score += 5;
            }

            return score;
        }

        /// <summary>
        /// Attempts to initialize.
        /// </summary>
        /// <param name="identity">The identity used by the operation.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private bool TryInitialize(GPUDeviceIdentity identity)
        {
            return TryInitializeAdl2(identity) || TryGetLegacyAdapterIndex(out _);
        }

        /// <summary>
        /// Opens an ADL 2 context and initializes the matching adapter for telemetry.
        /// </summary>
        /// <param name="identity">The GPU to match against the enumerated adapters.</param>
        /// <returns>Whether a matching adapter was initialized.</returns>
        private bool TryInitializeAdl2(GPUDeviceIdentity identity)
        {
            // ADL is optional telemetry. Contain native loader/ABI failures and leave the reader unavailable rather
            // than failing GPU discovery as a whole.
            bool initialized = false;

            try
            {
                var status = _api.ADL2_Main_Control_Create(
                    _api.MemoryAlloc,
                    1,
                    ref _context);

                if (!_api.IsOk(status)
                 || _context == IntPtr.Zero)
                {
                    return false;
                }

                int adapterCount = 0;

                if (!_api.IsOk(_api.ADL2_Adapter_NumberOfAdapters_Get(_context, ref adapterCount))
                 || adapterCount <= 0)
                {
                    return false;
                }

                adapterCount = Math.Min(adapterCount, _api.MaxAdapters);

                // The native call fills fixed-size structures whose Size fields are initialized by the interop helper.
                var adapters = new AmdDisplayLibraryAdapterInfo[adapterCount];

                if (!_api.IsOk(_api.GetAdapterInfo(_context, adapters)))
                {
                    return false;
                }

                int bestScore = 0;

                // Select by identity evidence instead of trusting ADL enumeration order.
                for (int i = 0; i < adapters.Length; ++i)
                {
                    var score = ScoreAdapter(identity, adapters[i], i);

                    if (score <= bestScore)
                    {
                        continue;
                    }

                    bestScore    = score;
                    _adapterInfo = adapters[i];
                }

                if (bestScore <= 0)
                {
                    return false;
                }

                InitializeAdapterCapabilities();

                // PMLog is generation-specific and optional; legacy Overdrive readers remain available if it fails.
                TryStartPmLog();

                initialized = true;

                return true;
            }
            catch
            {
                return false;
            }
            finally
            {
                if (!initialized)
                {
                    // Roll back every partially initialized native resource, but keep the reader reusable. A later
                    // serialized GPU rediscovery may succeed after the AMD driver has been installed or restarted.
                    ReleaseNativeResources();
                }
            }
        }

        /// <summary>
        /// Opens the process-wide ADL 1 context once per session and locates the requested GPU.
        /// </summary>
        /// <param name="adapterIndex">Receives the matching native ADL 1 adapter index.</param>
        /// <returns>Whether the legacy context contains the requested GPU.</returns>
        private bool TryGetLegacyAdapterIndex(out int adapterIndex)
        {
            adapterIndex = _legacyAdapterIndex.GetValueOrDefault();

            if (_legacyInitializationAttempted)
            {
                return _legacyAdapterIndex.HasValue;
            }

            _legacyInitializationAttempted = true;
            bool acquired = false;

            try
            {
                acquired = _api.TryAcquireLegacySession();
                int adapterCount = 0;

                if (!acquired || !_api.IsOk(_api.ADL_Adapter_NumberOfAdapters_Get(ref adapterCount))
                 || adapterCount <= 0 || adapterCount > _api.MaxAdapters)
                {
                    return false;
                }

                var adapters = new AmdDisplayLibraryAdapterInfo[adapterCount];

                if (!_api.IsOk(_api.GetLegacyAdapterInfo(adapters)))
                {
                    return false;
                }

                // Non-context adapter indices can differ from ADL 2 and Windows indices; match physical identity.
                foreach (var adapter in adapters)
                {
                    if (!MatchesLegacyAdapter(adapter))
                    {
                        continue;
                    }

                    adapterIndex = adapter.AdapterIndex;
                    _legacyAdapterIndex = adapterIndex;

                    if (_context == IntPtr.Zero)
                    {
                        _adapterInfo = adapter;
                    }

                    return true;
                }

                return false;
            }
            catch
            {
                return false;
            }
            finally
            {
                if (acquired && !_legacyAdapterIndex.HasValue)
                {
                    try
                    {
                        _api.ReleaseLegacySession();
                    }
                    catch
                    {
                    }
                }
            }
        }

        /// <summary>
        /// Matches an AMD legacy adapter by its PCI address or its Windows device instance path.
        /// </summary>
        /// <param name="adapter">The ADL 1 adapter descriptor.</param>
        /// <returns>Whether the descriptor identifies the reader's GPU.</returns>
        private bool MatchesLegacyAdapter(AmdDisplayLibraryAdapterInfo adapter)
        {
            if (adapter.AdapterIndex < 0 || adapter.VendorID != _api.VendorID)
            {
                return false;
            }

            var pciAddress = _identity.PciAddress;

            if (pciAddress != null && adapter.BusNumber >= 0 && adapter.DeviceNumber >= 0 && adapter.FunctionNumber >= 0)
            {
                if (adapter.BusNumber != pciAddress.Bus || adapter.DeviceNumber != pciAddress.Device
                 || adapter.FunctionNumber != pciAddress.Function)
                {
                    return false;
                }

                if (pciAddress.Segment == 0)
                {
                    return true;
                }
            }

            return HardwareIDUtilities.DevicePathsMatch(adapter.PNPString, _identity.DeviceInstanceID);
        }

        /// <summary>
        /// Initializes adapter capabilities.
        /// </summary>
        private void InitializeAdapterCapabilities()
        {
            // ASIC family determines whether the streaming PMLog interface is expected to exist.
            try
            {
                _api.ADL2_GcnAsicInfo_Get(_context, _adapterInfo.AdapterIndex, ref _gcnInfo);
            }
            catch
            {
            }

            try
            {
                // Overdrive version selects compatible temperature, fan and power structure layouts.
                int supported = 0;
                int enabled   = 0;
                int version   = 0;

                if (_api.IsOk(_api.ADL2_Overdrive_Caps(
                        _context,
                        _adapterInfo.AdapterIndex,
                        ref supported,
                        ref enabled,
                        ref version))
                 && supported != 0)
                {
                    _overdriveVersion = version;
                }
            }
            catch
            {
            }
        }

        /// <summary>
        /// Determines whether pm log sensor supported.
        /// </summary>
        /// <param name="sensor">The sensor used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private bool IsPmLogSensorSupported(AmdDisplayLibraryPmLogSensor sensor)
        {
            if (!_pmLogStarted
             || _pmLogSupportInfo.Sensors == null)
            {
                return false;
            }

            var sensorID = (ushort)sensor;

            // The native support list is terminated by MaxTypes and may have unused array capacity afterwards.
            foreach (var current in _pmLogSupportInfo.Sensors)
            {
                if (current == (ushort)AmdDisplayLibraryPmLogSensor.MaxTypes)
                {
                    break;
                }

                if (current == sensorID)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Reads memory from the underlying device or platform.
        /// </summary>
        /// <param name="snapshot">The snapshot used by the operation.</param>
        private void ReadMemory(GPULiveSensorSnapshot snapshot)
        {
            // Usage and total capacity come from separate ADL calls. Preserve usage even when capacity lookup fails.
            try
            {
                if (_api.IsOk(_api.ADL2_Adapter_DedicatedVRAMUsage_Get(
                        _context,
                        _adapterInfo.AdapterIndex,
                        out var usedMB))
                 && usedMB >= 0)
                {
                    snapshot.DedicatedMemoryUsedMB = usedMB;
                }
            }
            catch
            {
            }

            try
            {
                if (snapshot.DedicatedMemoryUsedMB.HasValue
                 && _api.IsOk(_api.ADL2_Adapter_MemoryInfoX4_Get(
                        _context,
                        _adapterInfo.AdapterIndex,
                        out var memoryInfo))
                 && memoryInfo.MemorySize > 0)
                {
                    // Compute load only with a positive capacity; zero is an unsupported/invalid native response.
                    var totalMB = decimal.ToDouble(DataUnitConverter.ToMegaByte(memoryInfo.MemorySize, DataUnit.Byte));

                    snapshot.MemoryLoad = SensorValueUtilities.NormalizePercentage(snapshot.DedicatedMemoryUsedMB.Value / totalMB * 100.0);
                }
            }
            catch
            {
            }
        }

        /// <summary>
        /// Reads overdrive from the underlying device or platform.
        /// </summary>
        /// <param name="snapshot">The snapshot used by the operation.</param>
        private void ReadOverdrive(GPULiveSensorSnapshot snapshot)
        {
            // Query all supported API generations. Individual readers validate their native results, and later
            // generations can fill sensors that earlier structures do not expose.
            ReadOverdrive5Temperature(snapshot);

            ReadOverdrive6Temperature(snapshot);

            ReadOverdrive5Fan(snapshot);

            ReadOverdrive6Fan(snapshot);

            ReadOverdrive5Activity(snapshot);

            ReadOverdriveNPerformance(snapshot);

            ReadOverdriveNTemperatures(snapshot);

            ReadOverdrive6Power(snapshot);
        }

        /// <summary>
        /// Reads Overdrive5 activity from the underlying device or platform.
        /// </summary>
        /// <param name="snapshot">The snapshot used by the operation.</param>
        private void ReadOverdrive5Activity(GPULiveSensorSnapshot snapshot)
        {
            try
            {
                // ADL requires the caller to initialize the native structure size before the driver
                // selects the compatible Overdrive5 layout.
                var activity = new AmdDisplayLibraryActivity
                {
                    Size = Marshal.SizeOf<AmdDisplayLibraryActivity>(),
                };

                if (!TryReadOverdrive5Activity(ref activity))
                {
                    return;
                }

                if (activity.EngineClock > 0)
                {
                    snapshot.CoreClock = activity.EngineClock * 0.01;
                }

                if (activity.MemoryClock > 0)
                {
                    snapshot.MemoryClock = activity.MemoryClock * 0.01;
                }

                if (activity.Vddc > 0)
                {
                    double volts = activity.Vddc * 0.001;

                    if (GPUValueDecoder.IsVoltageValid(volts))
                    {
                        snapshot.CoreVoltage = volts;
                    }
                }

                snapshot.CoreLoad = SensorValueUtilities.NormalizePercentage(activity.ActivityPercent);
            }
            catch
            {
            }
        }

        /// <summary>
        /// Retrieves Overdrive 5 activity from the context API or the matched legacy adapter.
        /// </summary>
        /// <param name="activity">Receives the native clock and activity values.</param>
        /// <returns>Whether either API returned activity.</returns>
        private bool TryReadOverdrive5Activity(ref AmdDisplayLibraryActivity activity)
        {
            if (_context != IntPtr.Zero)
            {
                try
                {
                    if (_api.IsOk(_api.ADL2_Overdrive5_CurrentActivity_Get(_context, _adapterInfo.AdapterIndex, ref activity)))
                    {
                        return true;
                    }
                }
                catch
                {
                }
            }

            activity = new AmdDisplayLibraryActivity { Size = Marshal.SizeOf<AmdDisplayLibraryActivity>() };

            return _overdriveVersion <= 5
                && TryGetLegacyAdapterIndex(out var adapterIndex)
                && _api.IsOk(_api.ADL_Overdrive5_CurrentActivity_Get(adapterIndex, ref activity));
        }

        /// <summary>
        /// Reads Overdrive5 fan from the underlying device or platform.
        /// </summary>
        /// <param name="snapshot">The snapshot used by the operation.</param>
        private void ReadOverdrive5Fan(GPULiveSensorSnapshot snapshot)
        {
            if (TryReadOverdrive5FanSpeedValue(0, _api.FanSpeedTypeRpm, out var rpm)
             && rpm.FanSpeed > 0)
            {
                snapshot.SetFan(0, rpm.FanSpeed, null);
            }

            if (TryReadOverdrive5FanSpeedValue(0, _api.FanSpeedTypePercent, out var percentage)
             && percentage.FanSpeed >= 0 && percentage.FanSpeed <= 100)
            {
                snapshot.SetFan(0, null, percentage.FanSpeed);
            }
        }

        /// <summary>
        /// Reads Overdrive5 temperature from the underlying device or platform.
        /// </summary>
        /// <param name="snapshot">The snapshot used by the operation.</param>
        private void ReadOverdrive5Temperature(GPULiveSensorSnapshot snapshot)
        {
            try
            {
                var temperature = new AmdDisplayLibraryTemperature
                {
                    Size = Marshal.SizeOf<AmdDisplayLibraryTemperature>(),
                };

                if (TryReadOverdrive5Temperature(ref temperature))
                {
                    double value = temperature.Temperature * 0.001;

                    if (GPUValueDecoder.IsTemperatureValid(value))
                    {
                        snapshot.CoreTemperature = value;
                    }
                }
            }
            catch
            {
            }
        }

        /// <summary>
        /// Retrieves the primary temperature from the context API or the matched legacy adapter.
        /// </summary>
        /// <param name="temperature">Receives the native temperature in millidegrees Celsius.</param>
        /// <returns>Whether either API returned a temperature.</returns>
        private bool TryReadOverdrive5Temperature(ref AmdDisplayLibraryTemperature temperature)
        {
            if (_context != IntPtr.Zero)
            {
                try
                {
                    if (_api.IsOk(_api.ADL2_Overdrive5_Temperature_Get(_context, _adapterInfo.AdapterIndex, 0, ref temperature)))
                    {
                        return true;
                    }
                }
                catch
                {
                }
            }

            temperature = new AmdDisplayLibraryTemperature { Size = Marshal.SizeOf<AmdDisplayLibraryTemperature>() };

            return _overdriveVersion <= 5
                && TryGetLegacyAdapterIndex(out var adapterIndex)
                && _api.IsOk(_api.ADL_Overdrive5_Temperature_Get(adapterIndex, 0, ref temperature));
        }

        /// <summary>
        /// Reads Overdrive6 temperature from the underlying device or platform.
        /// </summary>
        /// <param name="snapshot">The snapshot used by the operation.</param>
        private void ReadOverdrive6Temperature(GPULiveSensorSnapshot snapshot)
        {
            try
            {
                int rawTemperature = 0;

                if (!_api.IsOk(_api.ADL_Overdrive6_Temperature_Get(
                        _adapterInfo.AdapterIndex,
                        ref rawTemperature)))
                {
                    return;
                }

                double value = rawTemperature * 0.001;

                if (GPUValueDecoder.IsTemperatureValid(value))
                {
                    snapshot.CoreTemperature ??= value;
                }
            }
            catch
            {
            }
        }

        /// <summary>
        /// Reads Overdrive6 power from the underlying device or platform.
        /// </summary>
        /// <param name="snapshot">The snapshot used by the operation.</param>
        private void ReadOverdrive6Power(GPULiveSensorSnapshot snapshot)
        {
            TryReadOverdrive6Power(AmdDisplayLibraryPowerType.Total , value => snapshot.PackagePower = value);
            TryReadOverdrive6Power(AmdDisplayLibraryPowerType.Ppt   , value => snapshot.BoardPower   = value);
            TryReadOverdrive6Power(AmdDisplayLibraryPowerType.Socket, value => snapshot.SocPower     = value);
            TryReadOverdrive6Power(AmdDisplayLibraryPowerType.Chip  , value => snapshot.CorePower    = value);
        }

        /// <summary>
        /// Reads Overdrive6 fan from the underlying device or platform.
        /// </summary>
        /// <param name="snapshot">The snapshot used by the operation.</param>
        private void ReadOverdrive6Fan(GPULiveSensorSnapshot snapshot)
        {
            if (!TryReadOverdrive6FanSpeed(out var fanSpeed))
            {
                return;
            }

            // ADL flags declare which fields are valid; RPM and percentage may arrive independently.
            if ((fanSpeed.SpeedType & _api.FanSpeedTypeRpm) != 0
             && fanSpeed.FanSpeedRpm > 0)
            {
                snapshot.SetFan(0, fanSpeed.FanSpeedRpm, null);
            }

            if ((fanSpeed.SpeedType & _api.FanSpeedTypePercent) != 0)
            {
                var fanDuty = SensorValueUtilities.NormalizePercentage(fanSpeed.FanSpeedPercent);

                if (fanDuty.HasValue)
                {
                    // SetFan merges nullable measurements, preserving RPM already written above.
                    snapshot.SetFan(0, null, fanDuty);
                }
            }
        }

        /// <summary>
        /// Reads overdrive N performance from the underlying device or platform.
        /// </summary>
        /// <param name="snapshot">The snapshot used by the operation.</param>
        private void ReadOverdriveNPerformance(GPULiveSensorSnapshot snapshot)
        {
            try
            {
                // OverdriveN exposes both generation-specific GFX clock and legacy core clock
                // fields; prefer the former whenever the driver populated it.
                if (!_api.IsOk(_api.ADL2_OverdriveN_PerformanceStatus_Get(
                        _context,
                        _adapterInfo.AdapterIndex,
                        out var status)))
                {
                    return;
                }

                if (status.GfxClock > 0)
                {
                    snapshot.CoreClock = status.GfxClock;
                }
                else if (status.CoreClock > 0)
                {
                    snapshot.CoreClock = status.CoreClock;
                }

                if (status.MemoryClock > 0)
                {
                    snapshot.MemoryClock = status.MemoryClock;
                }

                if (status.DcefClock > 0)
                {
                    snapshot.SocClock = status.DcefClock;
                }

                snapshot.CoreLoad = SensorValueUtilities.NormalizePercentage(status.GpuActivityPercent);

                double coreVoltage = status.Vddc * 0.001;

                if (GPUValueDecoder.IsVoltageValid(coreVoltage))
                {
                    snapshot.CoreVoltage = coreVoltage;
                }
            }
            catch
            {
            }
        }

        /// <summary>
        /// Reads overdrive N temperatures from the underlying device or platform.
        /// </summary>
        /// <param name="snapshot">The snapshot used by the operation.</param>
        private void ReadOverdriveNTemperatures(GPULiveSensorSnapshot snapshot)
        {
            TryReadOverdriveNTemperature(AmdDisplayLibraryTemperatureType.Edge   , 0.001, value => snapshot.CoreTemperature                   = value);
            TryReadOverdriveNTemperature(AmdDisplayLibraryTemperatureType.Memory , 1    , value => snapshot.MemoryTemperature                 = value);
            TryReadOverdriveNTemperature(AmdDisplayLibraryTemperatureType.Vrvddc , 1    , value => snapshot.VoltageRegulatorTemperature       = value);
            TryReadOverdriveNTemperature(AmdDisplayLibraryTemperatureType.Vrmvdd , 1    , value => snapshot.MemoryVoltageRegulatorTemperature = value);
            TryReadOverdriveNTemperature(AmdDisplayLibraryTemperatureType.Liquid , 1    , value => snapshot.LiquidTemperature                 = value);
            TryReadOverdriveNTemperature(AmdDisplayLibraryTemperatureType.Plx    , 1    , value => snapshot.PlxTemperature                    = value);
            TryReadOverdriveNTemperature(AmdDisplayLibraryTemperatureType.HotSpot, 1    , value => snapshot.HotSpotTemperature                = value);
        }

        /// <summary>
        /// Reads pm log from the underlying device or platform.
        /// </summary>
        /// <param name="snapshot">The snapshot used by the operation.</param>
        private void ReadPmLog(GPULiveSensorSnapshot snapshot)
        {
            // New_QueryPMLogData is a snapshot API available on some drivers even without a started shared-memory
            // stream. Read it independently so either PMLog delivery mechanism can supply values.
            var  output    = CreatePmLogDataOutput();
            bool hasOutput = false;

            try
            {
                hasOutput = _api.IsOk(_api.ADL2_New_QueryPMLogData_Get(
                    _context,
                    _adapterInfo.AdapterIndex,
                    ref output));
            }
            catch
            {
            }

            AmdDisplayLibraryPmLogData data = default;
            bool hasStartedData = false;

            if (_pmLogStarted && _pmLogStartOutput.LoggingAddress != IntPtr.Zero)
            {
                // The started PMLog writes a native structure into shared memory owned by ADL. Copy the current
                // structure without retaining managed references to that memory.
                try
                {
                    data           = Marshal.PtrToStructure<AmdDisplayLibraryPmLogData>(_pmLogStartOutput.LoggingAddress);
                    hasStartedData = data.Values != null && data.Values.Length > 0;
                }
                catch
                {
                    hasStartedData = false;
                }
            }

            void ApplySensor(AmdDisplayLibraryPmLogSensor sensor, Action<double> apply, double factor = 1)
            {
                // Prefer the started stream, then fall back to the one-shot output for the same sensor.
                ApplyPmLogValue(snapshot, data, hasStartedData, output, hasOutput, sensor, factor, apply);
            }

            double? PreserveTemperature(double value, double? current)
            {
                // Invalid PMLog sentinels must not erase a valid value read through Overdrive earlier in this cycle.
                return GPUValueDecoder.IsTemperatureValid(value) ? value : current;
            }

            double? PreserveVoltage(double value, double? current)
            {
                return GPUValueDecoder.IsVoltageValid(value) ? value : current;
            }

            ApplySensor(AmdDisplayLibraryPmLogSensor.GfxClock             , value => snapshot.CoreClock                           = value);
            ApplySensor(AmdDisplayLibraryPmLogSensor.MemoryClock          , value => snapshot.MemoryClock                         = value);
            ApplySensor(AmdDisplayLibraryPmLogSensor.SocClock             , value => snapshot.SocClock                            = value);
            ApplySensor(AmdDisplayLibraryPmLogSensor.VideoClock           , value => snapshot.VideoClock                          = value);
            ApplySensor(AmdDisplayLibraryPmLogSensor.TemperatureEdge      , value => snapshot.CoreTemperature                     = value);
            ApplySensor(AmdDisplayLibraryPmLogSensor.TemperatureMemory    , value => snapshot.MemoryTemperature                   = value);
            ApplySensor(AmdDisplayLibraryPmLogSensor.TemperatureVrvddc    , value => snapshot.VoltageRegulatorTemperature         = PreserveTemperature(value, snapshot.VoltageRegulatorTemperature));
            ApplySensor(AmdDisplayLibraryPmLogSensor.TemperatureVrmvdd    , value => snapshot.MemoryVoltageRegulatorTemperature   = PreserveTemperature(value, snapshot.MemoryVoltageRegulatorTemperature));
            ApplySensor(AmdDisplayLibraryPmLogSensor.TemperatureVrsoc     , value => snapshot.SocVoltageRegulatorTemperature      = PreserveTemperature(value, snapshot.SocVoltageRegulatorTemperature));
            ApplySensor(AmdDisplayLibraryPmLogSensor.TemperatureVrmvdd0   , value => snapshot.MemoryVoltageRegulatorTemperature   = MathEx.Max(snapshot.MemoryVoltageRegulatorTemperature, PreserveTemperature(value, null)));
            ApplySensor(AmdDisplayLibraryPmLogSensor.TemperatureVrmvdd1   , value => snapshot.MemoryVoltageRegulatorTemperature   = MathEx.Max(snapshot.MemoryVoltageRegulatorTemperature, PreserveTemperature(value, null)));
            ApplySensor(AmdDisplayLibraryPmLogSensor.TemperatureLiquid    , value => snapshot.LiquidTemperature                   = PreserveTemperature(value, snapshot.LiquidTemperature));
            ApplySensor(AmdDisplayLibraryPmLogSensor.TemperatureLiquid0   , value => snapshot.LiquidTemperature                   = MathEx.Max(snapshot.LiquidTemperature, PreserveTemperature(value, null)));
            ApplySensor(AmdDisplayLibraryPmLogSensor.TemperatureLiquid1   , value => snapshot.LiquidTemperature                   = MathEx.Max(snapshot.LiquidTemperature, PreserveTemperature(value, null)));
            ApplySensor(AmdDisplayLibraryPmLogSensor.TemperaturePlx       , value => snapshot.PlxTemperature                      = PreserveTemperature(value, snapshot.PlxTemperature));
            ApplySensor(AmdDisplayLibraryPmLogSensor.TemperatureHotSpot   , value => snapshot.HotSpotTemperature                  = value);
            ApplySensor(AmdDisplayLibraryPmLogSensor.HotSpotGcdTemperature, value => snapshot.HotSpotTemperature                  = MathEx.Max(snapshot.HotSpotTemperature, PreserveTemperature(value, null)));
            ApplySensor(AmdDisplayLibraryPmLogSensor.HotSpotMcdTemperature, value => snapshot.HotSpotTemperature                  = MathEx.Max(snapshot.HotSpotTemperature, PreserveTemperature(value, null)));
            ApplySensor(AmdDisplayLibraryPmLogSensor.TemperatureGfx       , value => snapshot.CoreTemperature                   ??= value);
            ApplySensor(AmdDisplayLibraryPmLogSensor.TemperatureSoc       , value => snapshot.SocTemperature                      = value);
            ApplySensor(AmdDisplayLibraryPmLogSensor.FanRpm               , value => snapshot.SetFan(0, value, null));
            ApplySensor(AmdDisplayLibraryPmLogSensor.FanPercentage        , value => snapshot.SetFan(0, null, SensorValueUtilities.NormalizePercentage(value)));
            ApplySensor(AmdDisplayLibraryPmLogSensor.GfxVoltage           , value => snapshot.CoreVoltage                         = PreserveVoltage(value, snapshot.CoreVoltage), 0.001);
            ApplySensor(AmdDisplayLibraryPmLogSensor.MemoryVoltage        , value => snapshot.MemoryVoltage                       = PreserveVoltage(value, snapshot.MemoryVoltage), 0.001);
            ApplySensor(AmdDisplayLibraryPmLogSensor.SocVoltage           , value => snapshot.SocVoltage                          = PreserveVoltage(value, snapshot.SocVoltage), 0.001);
            ApplySensor(AmdDisplayLibraryPmLogSensor.GfxActivity          , value => snapshot.CoreLoad                            = SensorValueUtilities.NormalizePercentage(value));
            ApplySensor(AmdDisplayLibraryPmLogSensor.MemoryActivity       , value => snapshot.MemoryLoad                          = SensorValueUtilities.NormalizePercentage(value));
            ApplySensor(AmdDisplayLibraryPmLogSensor.AsicPower            , value => snapshot.PackagePower                        = value);
            ApplySensor(AmdDisplayLibraryPmLogSensor.BoardPower           , value => snapshot.BoardPower                          = value);
            ApplySensor(AmdDisplayLibraryPmLogSensor.GfxPower             , value => snapshot.CorePower                           = value);
            ApplySensor(AmdDisplayLibraryPmLogSensor.SocPower             , value => snapshot.SocPower                            = value);
        }

        /// <summary>
        /// Applies pm log value.
        /// </summary>
        /// <param name="snapshot">The snapshot used by the operation.</param>
        /// <param name="data">The raw data to process.</param>
        /// <param name="hasStartedData">The has started data used by the operation.</param>
        /// <param name="output">The output used by the operation.</param>
        /// <param name="hasOutput">The has output used by the operation.</param>
        /// <param name="sensor">The sensor used by the operation.</param>
        /// <param name="factor">The factor used by the operation.</param>
        /// <param name="apply">The apply used by the operation.</param>
        private void ApplyPmLogValue(
            GPULiveSensorSnapshot snapshot,
            AmdDisplayLibraryPmLogData data,
            bool hasStartedData,
            AmdDisplayLibraryPmLogDataOutput output,
            bool hasOutput,
            AmdDisplayLibraryPmLogSensor sensor,
            double factor,
            Action<double> apply)
        {
            // Started and one-shot formats encode data differently; hide that distinction from the field mappings.
            if (TryReadStartedPmLogValue(data, hasStartedData, sensor, out var value)
             || TryReadOutputPmLogValue(output, hasOutput, sensor, out value))
            {
                apply(value * factor);
            }
        }

        /// <summary>
        /// Attempts to read output pm log value.
        /// </summary>
        /// <param name="output">The output used by the operation.</param>
        /// <param name="hasOutput">The has output used by the operation.</param>
        /// <param name="sensor">The sensor used by the operation.</param>
        /// <param name="value">When this method returns, contains the value result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private bool TryReadOutputPmLogValue(
            AmdDisplayLibraryPmLogDataOutput output,
            bool hasOutput,
            AmdDisplayLibraryPmLogSensor sensor,
            out double value)
        {
            value = 0;

            var index = (int)sensor;

            if (!hasOutput
             || output.Sensors == null
             || index <= 0
             || index >= output.Sensors.Length
             || output.Sensors[index].Supported == 0)
            {
                return false;
            }

            value = output.Sensors[index].Value;

            return true;
        }

        /// <summary>
        /// Attempts to read started pm log value.
        /// </summary>
        /// <param name="data">The raw data to process.</param>
        /// <param name="hasStartedData">The has started data used by the operation.</param>
        /// <param name="sensor">The sensor used by the operation.</param>
        /// <param name="value">When this method returns, contains the value result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private bool TryReadStartedPmLogValue(
            AmdDisplayLibraryPmLogData data,
            bool hasStartedData,
            AmdDisplayLibraryPmLogSensor sensor,
            out double value)
        {
            value = 0;

            if (!hasStartedData
             || !IsPmLogSensorSupported(sensor)
             || data.Values == null)
            {
                return false;
            }

            var sensorID = (uint)sensor;

            // Started PM log data is an ID/value stream terminated by MaxTypes. Step by pairs so a truncated trailing ID
            // can never be read as a complete sensor entry.
            for (int i = 0; i + 1 < data.Values.Length; i += 2)
            {
                if (data.Values[i] == (uint)AmdDisplayLibraryPmLogSensor.MaxTypes)
                {
                    break;
                }

                if (data.Values[i] == sensorID)
                {
                    value = data.Values[i + 1];

                    return true;
                }
            }

            return false;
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
                && StringComparer.Ordinal.Equals(control.SourceKey, FanControlSourceKey)
                && control.ChannelIndex == 0;
        }

        /// <summary>
        /// Attempts to read Overdrive6 power.
        /// </summary>
        /// <param name="type">The type used by the operation.</param>
        /// <param name="apply">The apply used by the operation.</param>
        private void TryReadOverdrive6Power(AmdDisplayLibraryPowerType type, Action<double> apply)
        {
            // Older ADL builds can throw while resolving optional Overdrive exports. Keep that incompatibility local so
            // the remaining sensor families continue to refresh.
            try
            {
                int rawValue = 0;

                if (_api.IsOk(_api.ADL2_Overdrive6_CurrentPower_Get(
                        _context,
                        _adapterInfo.AdapterIndex,
                        type,
                        ref rawValue))
                 && rawValue > 0)
                {
                    // Overdrive 6 expresses watts as an 8.8 fixed-point value.
                    apply(rawValue / 256.0);
                }
            }
            catch
            {
            }
        }

        /// <summary>
        /// Attempts to read fan control state.
        /// </summary>
        /// <param name="currentDuty">When this method returns, contains the current duty result.</param>
        /// <param name="currentMode">When this method returns, contains the current mode result.</param>
        /// <param name="supportsManualDuty">When this method returns, contains the supports manual duty result.</param>
        /// <param name="supportsAutomaticMode">
        /// When this method returns, contains the supports automatic mode result.
        /// </param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private bool TryReadFanControlState(
            out double? currentDuty,
            out FanControlMode currentMode,
            out bool supportsManualDuty,
            out bool supportsAutomaticMode)
        {
            // Read both Overdrive generations because capability metadata and current duty are not consistently
            // exposed by the same API on all driver versions.
            currentDuty           = null;
            currentMode           = FanControlMode.Unknown;
            supportsManualDuty    = false;
            supportsAutomaticMode = false;

            var hasOverdrive6Duty = TryReadOverdrive6FanDutyPercentage(out var overdrive6Duty);
            var hasFanInfo        = TryReadFanSpeedInfo(out var fanInfo);
            var hasCurrentDuty    = TryReadFanDutyPercentage(out currentDuty, out var fanFlags);

            if (hasOverdrive6Duty)
            {
                // Overdrive6 is newer and takes precedence when both APIs return a duty percentage.
                currentDuty = overdrive6Duty;
            }

            if (!hasFanInfo
             && !hasCurrentDuty
             && !hasOverdrive6Duty)
            {
                return false;
            }

            supportsManualDuty =
                hasOverdrive6Duty
             || (hasFanInfo
              && ((fanInfo.Flags & _api.FanControlSupportsPercentWrite) != 0
               || fanInfo.MaxPercent > fanInfo.MinPercent));
            supportsAutomaticMode = supportsManualDuty;

            if ((fanFlags & _api.FanControlFlagUserDefinedSpeed) != 0)
            {
                // Overdrive5 flags are the only reliable indication that firmware automatic control was overridden.
                currentMode = FanControlMode.ManualDuty;
            }
            else if (supportsAutomaticMode)
            {
                currentMode = FanControlMode.Automatic;
            }

            return supportsManualDuty
                || supportsAutomaticMode
                || hasCurrentDuty;
        }

        /// <summary>
        /// Attempts to read fan duty percentage.
        /// </summary>
        /// <param name="currentDuty">When this method returns, contains the current duty result.</param>
        /// <param name="flags">When this method returns, contains the flags result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private bool TryReadFanDutyPercentage(out double? currentDuty, out int flags)
        {
            currentDuty = null;
            flags       = 0;

            if (!TryReadOverdrive5FanSpeedValue(0, _api.FanSpeedTypePercent, out var percentage))
            {
                return false;
            }

            flags       = percentage.Flags;
            currentDuty = SensorValueUtilities.NormalizePercentage(percentage.FanSpeed);

            return currentDuty.HasValue;
        }

        /// <summary>
        /// Attempts to read fan speed info.
        /// </summary>
        /// <param name="fanInfo">When this method returns, contains the fan info result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private bool TryReadFanSpeedInfo(out AmdDisplayLibraryFanSpeedInfo fanInfo)
        {
            fanInfo = new AmdDisplayLibraryFanSpeedInfo
            {
                Size = Marshal.SizeOf<AmdDisplayLibraryFanSpeedInfo>(),
            };

            // Try the legacy global ADL entry point first; older drivers expose it even when ADL2 is incomplete.
            try
            {
                if (_api.IsOk(
                    _api.ADL_Overdrive5_FanSpeedInfo_Get(
                        _adapterInfo.AdapterIndex,
                        0,
                        ref fanInfo)))
                {
                    return true;
                }
            }
            catch
            {
            }

            fanInfo = new AmdDisplayLibraryFanSpeedInfo
            {
                Size = Marshal.SizeOf<AmdDisplayLibraryFanSpeedInfo>(),
            };

            // Newer drivers may expose only the context-based ADL2 variant.
            try
            {
                // Reinitialize the size-bearing structure before the context-based fallback call.
                return _api.IsOk(
                    _api.ADL2_Overdrive5_FanSpeedInfo_Get(
                        _context,
                        _adapterInfo.AdapterIndex,
                        0,
                        ref fanInfo));
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// Attempts to read Overdrive5 fan speed value.
        /// </summary>
        /// <param name="channelIndex">The channel index used by the operation.</param>
        /// <param name="speedType">The speed type used by the operation.</param>
        /// <param name="fanSpeed">When this method returns, contains the fan speed result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private bool TryReadOverdrive5FanSpeedValue(int channelIndex, int speedType, out AmdDisplayLibraryFanSpeedValue fanSpeed)
        {
            // ADL expects the caller to initialize the size and the requested unit for each call.
            fanSpeed = new AmdDisplayLibraryFanSpeedValue
            {
                Size      = Marshal.SizeOf<AmdDisplayLibraryFanSpeedValue>(),
                SpeedType = speedType,
            };

            if (_context != IntPtr.Zero)
            {
                try
                {
                    if (_api.IsOk(_api.ADL2_Overdrive5_FanSpeed_Get(_context, _adapterInfo.AdapterIndex, channelIndex, ref fanSpeed))
                     && fanSpeed.SpeedType == speedType)
                    {
                        return true;
                    }
                }
                catch
                {
                }
            }

            if (!TryGetLegacyAdapterIndex(out var adapterIndex))
            {
                return false;
            }

            fanSpeed = new AmdDisplayLibraryFanSpeedValue
            {
                Size      = Marshal.SizeOf<AmdDisplayLibraryFanSpeedValue>(),
                SpeedType = speedType,
            };

            try
            {
                return _api.IsOk(_api.ADL_Overdrive5_FanSpeed_Get(adapterIndex, channelIndex, ref fanSpeed))
                    && fanSpeed.SpeedType == speedType;
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// Attempts to read Overdrive6 fan duty percentage.
        /// </summary>
        /// <param name="currentDuty">When this method returns, contains the current duty result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private bool TryReadOverdrive6FanDutyPercentage(out double? currentDuty)
        {
            currentDuty = null;

            if (!TryReadOverdrive6FanSpeed(out var fanSpeed)
             || (fanSpeed.SpeedType & _api.FanSpeedTypePercent) == 0)
            {
                return false;
            }

            currentDuty = SensorValueUtilities.NormalizePercentage(fanSpeed.FanSpeedPercent);

            return currentDuty.HasValue;
        }

        /// <summary>
        /// Attempts to read Overdrive6 fan speed.
        /// </summary>
        /// <param name="fanSpeed">When this method returns, contains the fan speed result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private bool TryReadOverdrive6FanSpeed(out AmdDisplayLibraryOverdrive6FanSpeedValue fanSpeed)
        {
            fanSpeed = new AmdDisplayLibraryOverdrive6FanSpeedValue
            {
                SpeedType =
                    _api.FanSpeedTypePercent |
                    _api.FanSpeedTypeRpm,
            };

            try
            {
                return AmdDisplayLibraryNativeMethods.IsOk(
                    _api.ADL_Overdrive6_FanSpeed_Get(_adapterInfo.AdapterIndex, ref fanSpeed));
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// Attempts to reset Overdrive5 fan speed.
        /// </summary>
        /// <param name="channelIndex">The channel index used by the operation.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private bool TryResetOverdrive5FanSpeed(int channelIndex)
        {
            try
            {
                // Prefer the legacy reset entry point because older drivers may not implement its ADL2 counterpart.
                if (AmdDisplayLibraryNativeMethods.IsOk(
                    _api.ADL_Overdrive5_FanSpeedToDefault_Set(
                        _adapterInfo.AdapterIndex,
                        channelIndex)))
                {
                    return true;
                }
            }
            catch
            {
            }

            try
            {
                return AmdDisplayLibraryNativeMethods.IsOk(
                    _api.ADL2_Overdrive5_FanSpeedToDefault_Set(
                        _context,
                        _adapterInfo.AdapterIndex,
                        channelIndex));
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// Attempts to reset Overdrive6 fan speed.
        /// </summary>
        /// <param name="channelIndex">The channel index used by the operation.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private bool TryResetOverdrive6FanSpeed(int channelIndex)
        {
            if (channelIndex != 0)
            {
                return false;
            }

            try
            {
                return AmdDisplayLibraryNativeMethods.IsOk(
                    _api.ADL_Overdrive6_FanSpeed_Reset(_adapterInfo.AdapterIndex));
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// Attempts to set Overdrive5 manual fan duty percent.
        /// </summary>
        /// <param name="channelIndex">The channel index used by the operation.</param>
        /// <param name="dutyPercent">The duty percent used by the operation.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private bool TrySetOverdrive5ManualFanDutyPercent(int channelIndex, int dutyPercent)
        {
            var fanSpeed = new AmdDisplayLibraryFanSpeedValue
            {
                Size      = Marshal.SizeOf<AmdDisplayLibraryFanSpeedValue>(),
                SpeedType = _api.FanSpeedTypePercent,
                FanSpeed  = dutyPercent,
                Flags     = _api.FanControlFlagUserDefinedSpeed,
            };

            // Mark the value as user-defined so firmware does not immediately restore its automatic curve.
            try
            {
                if (AmdDisplayLibraryNativeMethods.IsOk(
                    _api.ADL_Overdrive5_FanSpeed_Set(
                        _adapterInfo.AdapterIndex,
                        channelIndex,
                        ref fanSpeed)))
                {
                    return true;
                }
            }
            catch
            {
            }

            fanSpeed = new AmdDisplayLibraryFanSpeedValue
            {
                Size      = Marshal.SizeOf<AmdDisplayLibraryFanSpeedValue>(),
                SpeedType = AmdDisplayLibraryNativeMethods.FanSpeedTypePercent,
                FanSpeed  = dutyPercent,
                Flags     = AmdDisplayLibraryNativeMethods.FanControlFlagUserDefinedSpeed,
            };

            try
            {
                // Recreate the structure before ADL2 because the first native call may modify its fields.
                return AmdDisplayLibraryNativeMethods.IsOk(
                    _api.ADL2_Overdrive5_FanSpeed_Set(
                        _context,
                        _adapterInfo.AdapterIndex,
                        channelIndex,
                        ref fanSpeed));
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// Attempts to set Overdrive6 manual fan duty percent.
        /// </summary>
        /// <param name="channelIndex">The channel index used by the operation.</param>
        /// <param name="dutyPercent">The duty percent used by the operation.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private bool TrySetOverdrive6ManualFanDutyPercent(int channelIndex, int dutyPercent)
        {
            if (channelIndex != 0)
            {
                return false;
            }

            var fanSpeed = new AmdDisplayLibraryOverdrive6FanSpeedValue
            {
                SpeedType       = _api.FanSpeedTypePercent,
                FanSpeedPercent = dutyPercent,
            };

            try
            {
                return AmdDisplayLibraryNativeMethods.IsOk(
                    _api.ADL_Overdrive6_FanSpeed_Set(_adapterInfo.AdapterIndex, ref fanSpeed));
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// Attempts to read overdrive N temperature.
        /// </summary>
        /// <param name="type">The type used by the operation.</param>
        /// <param name="scale">The scale used by the operation.</param>
        /// <param name="apply">The apply used by the operation.</param>
        private void TryReadOverdriveNTemperature(AmdDisplayLibraryTemperatureType type, double scale, Action<double> apply)
        {
            try
            {
                int rawValue = 0;

                if (_api.IsOk(_api.ADL2_OverdriveN_Temperature_Get(
                        _context,
                        _adapterInfo.AdapterIndex,
                        type,
                        ref rawValue)))
                {
                    double value = rawValue * scale;

                    if (GPUValueDecoder.IsTemperatureValid(value))
                    {
                        apply(value);
                    }
                }
            }
            catch
            {
            }
        }

        /// <summary>
        /// Attempts to start pm log.
        /// </summary>
        private void TryStartPmLog()
        {
            if (!_api.UsesPmLog(_gcnInfo.FamilyID))
            {
                // Avoid device creation on ASIC families that use only the legacy Overdrive telemetry paths.
                return;
            }

            try
            {
                _pmLogSupportInfo = CreatePmLogSupportInfo();
                _pmLogStartOutput = new AmdDisplayLibraryPmLogStartOutput();

                if (!_api.IsOk(_api.ADL2_Device_PMLog_Device_Create(
                        _context,
                        _adapterInfo.AdapterIndex,
                        ref _device))
                 || _device == 0
                 || !_api.IsOk(_api.ADL2_Adapter_PMLog_Support_Get(
                        _context,
                        _adapterInfo.AdapterIndex,
                        ref _pmLogSupportInfo))
                 || _pmLogSupportInfo.Sensors == null)
                {
                    // Partial PMLog initialization is cleaned up later by Dispose using the handles that succeeded.
                    return;
                }

                var startInput = CreatePmLogStartInput();
                int index      = 0;

                while (index < _pmLogSupportInfo.Sensors.Length
                    && _pmLogSupportInfo.Sensors[index] != (ushort)AmdDisplayLibraryPmLogSensor.MaxTypes)
                {
                    // Request exactly the sensors advertised by the driver and retain the native terminator format.
                    startInput.Sensors[index] = _pmLogSupportInfo.Sensors[index];
                    ++index;
                }

                if (index < startInput.Sensors.Length)
                {
                    startInput.Sensors[index] = (ushort)AmdDisplayLibraryPmLogSensor.MaxTypes;
                }

                _pmLogStarted = _api.IsOk(_api.ADL2_Adapter_PMLog_Start(
                    _context,
                    _adapterInfo.AdapterIndex,
                    ref startInput,
                    ref _pmLogStartOutput,
                    _device));
            }
            catch
            {
                _pmLogStarted = false;
            }
        }

        #endregion
    }
}
