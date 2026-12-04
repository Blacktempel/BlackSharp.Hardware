// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions;
using BlackSharp.Hardware.Abstractions.Models;
using BlackSharp.Hardware.GPU.Interop.Intel;
using BlackSharp.Hardware.GPU.Interop.Intel.Enums;
using BlackSharp.Hardware.GPU.Interop.Intel.Structures;
using BlackSharp.Hardware.GPU.Models;

namespace BlackSharp.Hardware.GPU.Sensors.Intel
{
    /// <summary>
    /// Reads Intel GPU sensor data from the underlying device or platform.
    /// </summary>
    public sealed class IntelGPUSensorReader : IGPUSensorReader
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="IntelGPUSensorReader"/> class.
        /// </summary>
        /// <param name="identity">The identity used by the operation.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="identity"/> is <see langword="null"/>.
        /// </exception>
        public IntelGPUSensorReader(GPUDeviceIdentity identity)
            : this(identity, new NativeIntelGpuControlApi())
        {
        }

        /// <summary>
        /// Initializes a new instance with the supplied Intel Control API implementation.
        /// </summary>
        /// <param name="identity">The GPU identity to match.</param>
        /// <param name="api">The Intel Control API implementation.</param>
        internal IntelGPUSensorReader(GPUDeviceIdentity identity, IIntelGpuControlApi api)
        {
            identity = identity ?? throw new ArgumentNullException(nameof(identity));
            _api     = api ?? throw new ArgumentNullException(nameof(api));

            _available = TryFindHandle(identity, out _handle, out _properties);

            _frequencyHandles = _available
                ? GetFrequencyHandles(_handle)
                : Array.Empty<IntelFrequencyHandleInfo>();

            _fanHandles = _available
                ? GetFanHandles(_handle)
                : Array.Empty<IntelControlFanHandle>();
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed memory clock divisor value used by this component.
        /// </summary>
        private const double MemoryClockDivisor = 8.0;

        /// <summary>
        /// Provides access to the Intel Control API used by this reader.
        /// </summary>
        private readonly IIntelGpuControlApi _api;

        /// <summary>
        /// Stores the available state associated with this instance.
        /// </summary>
        private readonly bool                                _available;

        /// <summary>
        /// Stores the known fan handles entries used by this component.
        /// </summary>
        private readonly IntelControlFanHandle[]             _fanHandles;

        /// <summary>
        /// Stores the known frequency handles entries used by this component.
        /// </summary>
        private readonly IntelFrequencyHandleInfo[]          _frequencyHandles;

        /// <summary>
        /// Stores the handle state associated with this instance.
        /// </summary>
        private readonly IntelControlDeviceHandle            _handle;

        /// <summary>
        /// Stores the properties state associated with this instance.
        /// </summary>
        private readonly IntelControlDeviceAdapterProperties _properties;

        /// <summary>
        /// Stores the last global activity counter state associated with this instance.
        /// </summary>
        private double? _lastGlobalActivityCounter;

        /// <summary>
        /// Stores the last GPU energy counter state associated with this instance.
        /// </summary>
        private double? _lastGpuEnergyCounter;

        /// <summary>
        /// Stores the last media activity counter state associated with this instance.
        /// </summary>
        private double? _lastMediaActivityCounter;

        /// <summary>
        /// Stores the last render compute activity counter state associated with this instance.
        /// </summary>
        private double? _lastRenderComputeActivityCounter;

        /// <summary>
        /// Stores the last timestamp state associated with this instance.
        /// </summary>
        private double? _lastTimestamp;

        /// <summary>
        /// Stores the last total energy counter state associated with this instance.
        /// </summary>
        private double? _lastTotalEnergyCounter;

        #endregion

        #region Public

        /// <inheritdoc/>
        public GPULiveSensorSnapshot Read(int physicalAdapterIndex)
        {
            var snapshot = new GPULiveSensorSnapshot();

            if (!_available)
            {
                return snapshot;
            }

            snapshot.DeviceName = _properties.Name ?? string.Empty;

            ReadTelemetry(snapshot);

            ReadFrequencies(snapshot);

            ReadFans(snapshot);

            return snapshot;
        }

        #endregion

        #region Internal

        /// <summary>
        /// Retrieves telemetry raw value.
        /// </summary>
        /// <param name="item">The item used by the operation.</param>
        /// <returns>The requested telemetry raw value.</returns>
        internal static double GetTelemetryRawValue(IntelControlTelemetryItem item)
        {
            // The native value is a tagged union. Read only the field selected by the data-type discriminator to avoid
            // interpreting the same bytes with the wrong width or signedness.
            switch (item.Type)
            {
                case IntelControlDataType.Int8:
                    return item.Value.Int8;
                case IntelControlDataType.UInt8:
                    return item.Value.UInt8;
                case IntelControlDataType.Int16:
                    return item.Value.Int16;
                case IntelControlDataType.UInt16:
                    return item.Value.UInt16;
                case IntelControlDataType.Int32:
                    return item.Value.Int32;
                case IntelControlDataType.UInt32:
                    return item.Value.UInt32;
                case IntelControlDataType.Int64:
                    return item.Value.Int64;
                case IntelControlDataType.UInt64:
                    return item.Value.UInt64;
                case IntelControlDataType.Float:
                    return item.Value.Float;
                case IntelControlDataType.Double:
                    return item.Value.Double;
                default:
                    return double.NaN;
            }
        }

        /// <summary>
        /// Reads counter power from the underlying device or platform.
        /// </summary>
        /// <param name="previousEnergy">The previous energy used by the operation.</param>
        /// <param name="previousTimestamp">The previous timestamp used by the operation.</param>
        /// <param name="currentEnergy">The current energy used by the operation.</param>
        /// <param name="currentTimestamp">The current timestamp used by the operation.</param>
        /// <returns>The counter power value read from the underlying device or platform.</returns>
        internal static double? ReadCounterPower(
            double? previousEnergy,
            double? previousTimestamp,
            double currentEnergy,
            double currentTimestamp)
        {
            if (!previousEnergy.HasValue
             || !previousTimestamp.HasValue)
            {
                return null;
            }

            // Energy and timestamp counters are cumulative. A decreasing value indicates reset or wraparound, so this
            // sample cannot produce a trustworthy interval power value.
            double deltaTime = currentTimestamp - previousTimestamp.Value;

            if (deltaTime <= 0)
            {
                return null;
            }

            double deltaEnergy = currentEnergy - previousEnergy.Value;

            if (deltaEnergy < 0)
            {
                return null;
            }

            double watts = deltaEnergy / deltaTime;

            return GPUValueDecoder.IsPowerValid(watts)
                 ? watts
                 : null;
        }

        /// <summary>
        /// Reads counter usage from the underlying device or platform.
        /// </summary>
        /// <param name="previousCounter">The previous counter used by the operation.</param>
        /// <param name="previousTimestamp">The previous timestamp used by the operation.</param>
        /// <param name="currentCounter">The current counter used by the operation.</param>
        /// <param name="currentTimestamp">The current timestamp used by the operation.</param>
        /// <returns>The counter usage value read from the underlying device or platform.</returns>
        internal static double? ReadCounterUsage(
            double? previousCounter,
            double? previousTimestamp,
            double currentCounter,
            double currentTimestamp)
        {
            if (!previousCounter.HasValue
             || !previousTimestamp.HasValue)
            {
                return null;
            }

            // Calculate the elapsed time between the activity samples.
            double deltaTime = currentTimestamp - previousTimestamp.Value;

            if (deltaTime <= 0)
            {
                return null;
            }

            double deltaCounter = currentCounter - previousCounter.Value;

            if (deltaCounter < 0)
            {
                return null;
            }

            return SensorValueUtilities.NormalizePercentage(deltaCounter / deltaTime * 100.0);
        }

        #endregion

        #region Private

        /// <summary>
        /// Retrieves fan handles.
        /// </summary>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <returns>The requested fan handles entries.</returns>
        private IntelControlFanHandle[] GetFanHandles(IntelControlDeviceHandle handle)
        {
            return _api.TryGetFanHandles(handle, out var fanHandles)
                 ? fanHandles
                 : Array.Empty<IntelControlFanHandle>();
        }

        /// <summary>
        /// Retrieves frequency handles.
        /// </summary>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <returns>The requested frequency handles entries.</returns>
        private IntelFrequencyHandleInfo[] GetFrequencyHandles(IntelControlDeviceHandle handle)
        {
            if (!_api.TryGetFrequencyHandles(handle, out var frequencyHandles))
            {
                return Array.Empty<IntelFrequencyHandleInfo>();
            }

            var result = new List<IntelFrequencyHandleInfo>();

            // Frequency handles are opaque; query each one for its domain and keep the usable subset when a driver
            // returns stale or unsupported handles alongside valid ones.
            foreach (var frequencyHandle in frequencyHandles)
            {
                if (!_api.TryGetFrequencyProperties(frequencyHandle, out var properties))
                {
                    continue;
                }

                result.Add(new IntelFrequencyHandleInfo(frequencyHandle, properties.Type));
            }

            return result.ToArray();
        }

        /// <summary>
        /// Normalizes voltage value.
        /// </summary>
        /// <param name="item">The item used by the operation.</param>
        /// <returns>The normalized voltage value value.</returns>
        private static double NormalizeVoltageValue(IntelControlTelemetryItem item)
        {
            var value = GetTelemetryRawValue(item);

            return item.Units == IntelControlUnits.VoltageMillivolts
                 ? value / 1000.0
                 : value;
        }

        /// <summary>
        /// Compares PCI vendor and device IDs and checks subsystem IDs and bus addresses where supplied.
        /// </summary>
        /// <param name="identity">The enumerated GPU identity.</param>
        /// <param name="properties">The Intel Control adapter properties.</param>
        /// <returns><see langword="true"/> when the required IDs and comparable optional fields agree.</returns>
        private static bool MatchesPciIdentity(GPUDeviceIdentity identity, IntelControlDeviceAdapterProperties properties)
        {
            return properties.PciVendorID == identity.VendorID
                && properties.PciDeviceID == identity.DeviceID
                && (!identity.SubsystemDeviceID.HasValue
                    || properties.PciSubsystemID == 0
                    || properties.PciSubsystemID == identity.SubsystemDeviceID.Value)
                && (!identity.SubsystemVendorID.HasValue
                    || properties.PciSubsystemVendorID == 0
                    || properties.PciSubsystemVendorID == identity.SubsystemVendorID.Value)
                && !HasConflictingPciAddress(identity, properties.AdapterBdf);
        }

        /// <summary>
        /// Compares the bus, device and function reported by Intel Control with the enumerated PCI address.
        /// </summary>
        /// <param name="identity">The enumerated GPU identity.</param>
        /// <param name="address">The bus, device, and function reported by Intel Control.</param>
        /// <returns><see langword="true"/> when both addresses are available and differ.</returns>
        private static bool HasConflictingPciAddress(GPUDeviceIdentity identity, IntelControlAdapterBdf address)
        {
            var expected = identity.PciAddress;

            return expected != null
                && (address.Bus != 0 || address.Device != 0 || address.Function != 0)
                && (address.Bus != expected.Bus || address.Device != expected.Device || address.Function != expected.Function);
        }

        /// <summary>
        /// Selects a unique Intel Control handle by Windows LUID or PCI identity.
        /// </summary>
        /// <param name="identity">The enumerated GPU identity.</param>
        /// <param name="selectedHandle">Receives the selected Intel Control handle on success.</param>
        /// <param name="selectedProperties">Receives the selected adapter's properties on success.</param>
        /// <returns><see langword="true"/> when the highest-priority match identifies one handle.</returns>
        private bool TryFindHandle(
            GPUDeviceIdentity identity,
            out IntelControlDeviceHandle selectedHandle,
            out IntelControlDeviceAdapterProperties selectedProperties)
        {
            selectedHandle     = default;
            selectedProperties = default;

            var handles = _api.GetDeviceHandles();

            if (handles.Length == 0)
            {
                return false;
            }

            var expectedLuid = identity.WindowsAdapter?.Luid;

            bool found       = false;
            bool matchedLuid = false;
            bool ambiguous   = false;

            // Compare each handle's identity and track ties at the strongest match level.
            foreach (var handle in handles)
            {
                if (!_api.TryGetDeviceProperties(handle, out var properties, out var luid))
                {
                    continue;
                }

                bool compareLuid = expectedLuid.HasValue && luid.HasValue;

                if (compareLuid)
                {
                    if (expectedLuid != luid || HasConflictingPciAddress(identity, properties.AdapterBdf))
                    {
                        continue;
                    }
                }
                else if (!MatchesPciIdentity(identity, properties) || matchedLuid)
                {
                    continue;
                }

                if (found && matchedLuid == compareLuid)
                {
                    ambiguous = true;

                    continue;
                }

                found              = true;
                matchedLuid        = compareLuid;
                ambiguous          = false;
                selectedHandle     = handle;
                selectedProperties = properties;
            }

            return found && !ambiguous;
        }

        /// <summary>
        /// Attempts to read telemetry value.
        /// </summary>
        /// <param name="item">The item used by the operation.</param>
        /// <param name="value">When this method returns, contains the value result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryReadTelemetryValue(IntelControlTelemetryItem item, out double value)
        {
            value = double.NaN;

            if (!item.Supported)
            {
                return false;
            }

            value = GetTelemetryRawValue(item);

            return SensorValue.IsValid(value);
        }

        /// <summary>
        /// Applies clock.
        /// </summary>
        /// <param name="item">The item used by the operation.</param>
        /// <param name="apply">The apply used by the operation.</param>
        private void ApplyClock(IntelControlTelemetryItem item, Action<double> apply)
        {
            if (!item.Supported)
            {
                return;
            }

            var value = GetTelemetryRawValue(item);

            if (GPUValueDecoder.IsClockValid(value))
            {
                apply(value);
            }
        }

        /// <summary>
        /// Applies temperature.
        /// </summary>
        /// <param name="item">The item used by the operation.</param>
        /// <param name="apply">The apply used by the operation.</param>
        private void ApplyTemperature(IntelControlTelemetryItem item, Action<double> apply)
        {
            if (!TryReadTelemetryValue(item, out var value)
             || !GPUValueDecoder.IsTemperatureValid(value))
            {
                return;
            }

            apply(value);
        }

        /// <summary>
        /// Applies voltage.
        /// </summary>
        /// <param name="item">The item used by the operation.</param>
        /// <param name="apply">The apply used by the operation.</param>
        private void ApplyVoltage(IntelControlTelemetryItem item, Action<double> apply)
        {
            if (!item.Supported)
            {
                return;
            }

            var value = NormalizeVoltageValue(item);

            if (GPUValueDecoder.IsVoltageValid(value))
            {
                apply(value);
            }
        }

        /// <summary>
        /// Reads fans from the underlying device or platform.
        /// </summary>
        /// <param name="snapshot">The snapshot used by the operation.</param>
        private void ReadFans(GPULiveSensorSnapshot snapshot)
        {
            if (_fanHandles.Length == 0)
            {
                return;
            }

            // Query RPM and duty separately because drivers can expose only one unit for a channel.
            for (int i = 0; i < _fanHandles.Length; ++i)
            {
                var     fanHandle = _fanHandles[i];
                double? fanRpm    = null;
                double? fanDuty   = null;

                if (_api.TryGetFanState(fanHandle, IntelControlFanSpeedUnits.Rpm, out var rpm)
                 && rpm > 0)
                {
                    fanRpm = rpm;
                }

                if (_api.TryGetFanState(
                        fanHandle,
                        IntelControlFanSpeedUnits.Percent,
                        out var percent))
                {
                    fanDuty = SensorValueUtilities.NormalizePercentage(percent);
                }

                // Preserve nulls per measurement so partial fan telemetry remains visible.
                snapshot.SetFan(i, fanRpm, fanDuty);
            }
        }

        /// <summary>
        /// Reads frequencies from the underlying device or platform.
        /// </summary>
        /// <param name="snapshot">The snapshot used by the operation.</param>
        private void ReadFrequencies(GPULiveSensorSnapshot snapshot)
        {
            // Multiple handles may describe the same domain; retain the first usable reading for each snapshot.
            foreach (var frequency in _frequencyHandles)
            {
                if (!_api.TryGetFrequencyState(frequency.Handle, out var state)
                 || state.Actual <= 0)
                {
                    continue;
                }

                switch (frequency.Domain)
                {
                    case IntelControlFrequencyDomain.Gpu:
                    {
                        snapshot.CoreClock ??= state.Actual;
                    } break;
                    case IntelControlFrequencyDomain.Memory:
                    {
                        // The control API reports the effective memory clock at a domain-specific multiplier.
                        snapshot.MemoryClock ??= state.Actual / MemoryClockDivisor;
                    } break;
                    case IntelControlFrequencyDomain.Media:
                    {
                        snapshot.VideoClock ??= state.Actual;
                    } break;
                }
            }
        }

        /// <summary>
        /// Reads telemetry from the underlying device or platform.
        /// </summary>
        /// <param name="snapshot">The snapshot used by the operation.</param>
        private void ReadTelemetry(GPULiveSensorSnapshot snapshot)
        {
            if (!_api.TryGetTelemetry(_handle, out var telemetry))
            {
                return;
            }

            // Prefer current clocks and use effective frequencies only when the direct value is unavailable.
            ApplyTemperature(telemetry.GpuCurrentTemperature , value => snapshot.CoreTemperature   = value);
            ApplyTemperature(telemetry.VramCurrentTemperature, value => snapshot.MemoryTemperature = value);

            ApplyClock(telemetry.GpuCurrentClockFrequency     , value => snapshot.CoreClock     = value);
            ApplyClock(telemetry.GpuEffectiveClock            , value => snapshot.CoreClock   ??= value);
            ApplyClock(telemetry.VramCurrentClockFrequency    , value => snapshot.MemoryClock   = value);
            ApplyClock(telemetry.VramCurrentEffectiveFrequency, value => snapshot.MemoryClock ??= value);

            ApplyVoltage(telemetry.GpuVoltage , value => snapshot.CoreVoltage   = value);
            ApplyVoltage(telemetry.VramVoltage, value => snapshot.MemoryVoltage = value);

            if (telemetry.FanSpeed != null)
            {
                // Add each valid fan-speed sample in revolutions per minute.
                for (int i = 0; i < telemetry.FanSpeed.Length; ++i)
                {
                    if (TryReadTelemetryValue(telemetry.FanSpeed[i], out var telemetryFanRpm)
                     && telemetryFanRpm > 0)
                    {
                        snapshot.SetFan(i, telemetryFanRpm, null);
                    }
                }
            }

            double timestamp = TryReadTelemetryValue(telemetry.TimeStamp, out var telemetryTimestamp)
                ? telemetryTimestamp
                : DateTime.UtcNow.Ticks / (double)TimeSpan.TicksPerSecond;

            if (TryReadTelemetryValue(telemetry.GpuEnergyCounter, out var gpuEnergy))
            {
                snapshot.CorePower = ReadCounterPower(_lastGpuEnergyCounter, _lastTimestamp, gpuEnergy, timestamp);
                snapshot.PackagePower ??= snapshot.CorePower;
                _lastGpuEnergyCounter = gpuEnergy;
            }

            if (TryReadTelemetryValue(telemetry.TotalCardEnergyCounter, out var totalEnergy))
            {
                snapshot.BoardPower = ReadCounterPower(_lastTotalEnergyCounter, _lastTimestamp, totalEnergy, timestamp);
                snapshot.PackagePower   ??= snapshot.BoardPower;
                _lastTotalEnergyCounter = totalEnergy;
            }

            if (TryReadTelemetryValue(telemetry.GlobalActivityCounter, out var globalActivity))
            {
                snapshot.CoreLoad = ReadCounterUsage(_lastGlobalActivityCounter, _lastTimestamp, globalActivity, timestamp);
                _lastGlobalActivityCounter = globalActivity;
            }

            if (TryReadTelemetryValue(telemetry.RenderComputeActivityCounter, out var renderComputeActivity))
            {
                snapshot.ComputeLoad = ReadCounterUsage(_lastRenderComputeActivityCounter, _lastTimestamp, renderComputeActivity, timestamp);
                snapshot.ThreeDLoad               ??= snapshot.ComputeLoad;
                _lastRenderComputeActivityCounter = renderComputeActivity;
            }

            if (TryReadTelemetryValue(telemetry.MediaActivityCounter, out var mediaActivity))
            {
                snapshot.VideoDecodeLoad = ReadCounterUsage(_lastMediaActivityCounter, _lastTimestamp, mediaActivity, timestamp);
                _lastMediaActivityCounter = mediaActivity;
            }

            _lastTimestamp = timestamp;
        }

        #endregion

        #region Nested Types

        /// <summary>
        /// Represents Intel frequency handle info data.
        /// </summary>
        readonly struct IntelFrequencyHandleInfo
        {
            #region Constructor

            /// <summary>
            /// Initializes a new instance of the <see cref="IntelFrequencyHandleInfo"/> class.
            /// </summary>
            /// <param name="handle">The native handle used by the operation.</param>
            /// <param name="domain">The domain used by the operation.</param>
            public IntelFrequencyHandleInfo(IntelControlFrequencyHandle handle, IntelControlFrequencyDomain domain)
            {
                Handle = handle;
                Domain = domain;
            }

            #endregion

            #region Properties

            /// <summary>
            /// Gets the domain.
            /// </summary>
            public IntelControlFrequencyDomain Domain { get; }

            /// <summary>
            /// Gets the native handle owned or referenced by this instance.
            /// </summary>
            public IntelControlFrequencyHandle Handle { get; }

            #endregion
        }

        #endregion
    }
}
