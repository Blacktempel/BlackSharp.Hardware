// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Converters;
using BlackSharp.Core.Converters.Enums;
using BlackSharp.Core.Numerics;
using BlackSharp.Hardware.Abstractions;
using BlackSharp.Hardware.GPU.Interop.Intel;
using BlackSharp.Hardware.GPU.Interop.Intel.Enums;
using BlackSharp.Hardware.GPU.Interop.Intel.Structures;
using BlackSharp.Hardware.GPU.Models;

namespace BlackSharp.Hardware.GPU.Sensors.Intel
{
    /// <summary>
    /// Reads Intel GPU system management sensor data from the underlying device or platform.
    /// </summary>
    public sealed class IntelGpuSystemManagementSensorReader : IGPUSensorReader
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="IntelGpuSystemManagementSensorReader"/> class.
        /// </summary>
        /// <param name="identity">The identity used by the operation.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="identity"/> is <see langword="null"/>.
        /// </exception>
        public IntelGpuSystemManagementSensorReader(GPUDeviceIdentity identity)
            : this(identity, new NativeIntelGpuSystemManagementApi())
        {
        }

        /// <summary>
        /// Initializes a new instance with the supplied Intel system-management API implementation.
        /// </summary>
        /// <param name="identity">The GPU identity to match.</param>
        /// <param name="api">The Intel system-management API implementation.</param>
        internal IntelGpuSystemManagementSensorReader(GPUDeviceIdentity identity, IIntelGpuSystemManagementApi api)
        {
            // Treat native telemetry as optional and retain only values returned by a validated adapter handle.
            identity = identity ?? throw new ArgumentNullException(nameof(identity));
            _api     = api ?? throw new ArgumentNullException(nameof(api));

            _available = TryFindDevice(identity, out _device);

            _temperatureHandles = _available && _api.TryGetTemperatureHandles(
                    _device,
                    out var temperatureHandles)
                ? temperatureHandles
                : Array.Empty<IntelSystemManagementTemperatureHandleInfo>();

            _frequencyHandles = _available && _api.TryGetFrequencyHandles(
                    _device,
                    out var frequencyHandles)
                ? frequencyHandles
                : Array.Empty<IntelSystemManagementFrequencyHandleInfo>();

            _fanHandles = _available && _api.TryGetFanHandles(_device, out var fanHandles)
                ? fanHandles
                : Array.Empty<IntPtr>();

            _engineHandles = _available && _api.TryGetEngineHandles(_device, out var engineHandles)
                ? engineHandles
                : Array.Empty<IntelSystemManagementEngineHandleInfo>();

            _memoryHandles = _available && _api.TryGetMemoryHandles(_device, out var memoryHandles)
                ? memoryHandles
                : Array.Empty<IntPtr>();

            _powerHandles = _available && _api.TryGetPowerHandles(_device, out var powerHandles)
                ? powerHandles
                : Array.Empty<IntPtr>();

            _psuHandles = _available && _api.TryGetPsuHandles(_device, out var psuHandles)
                ? psuHandles
                : Array.Empty<IntPtr>();

            _firmwareHandles = _available && _api.TryGetFirmwareHandles(_device, out var firmwareHandles)
                ? firmwareHandles
                : Array.Empty<IntPtr>();
        }

        #endregion

        #region Fields

        /// <summary>
        /// Provides access to the Intel system-management API used by this reader.
        /// </summary>
        private readonly IIntelGpuSystemManagementApi _api;

        /// <summary>
        /// Stores the available state associated with this instance.
        /// </summary>
        private readonly bool                                                        _available;

        /// <summary>
        /// Stores the device state associated with this instance.
        /// </summary>
        private readonly IntPtr                                                      _device;

        /// <summary>
        /// Stores the known engine handles entries used by this component.
        /// </summary>
        private readonly IntelSystemManagementEngineHandleInfo[]                     _engineHandles;

        /// <summary>
        /// Stores the known fan handles entries used by this component.
        /// </summary>
        private readonly IntPtr[]                                                    _fanHandles;

        /// <summary>
        /// Stores the known firmware handles entries used by this component.
        /// </summary>
        private readonly IntPtr[]                                                    _firmwareHandles;

        /// <summary>
        /// Stores the known frequency handles entries used by this component.
        /// </summary>
        private readonly IntelSystemManagementFrequencyHandleInfo[]                  _frequencyHandles;

        /// <summary>
        /// Stores the known memory handles entries used by this component.
        /// </summary>
        private readonly IntPtr[]                                                    _memoryHandles;

        /// <summary>
        /// Stores the known power handles entries used by this component.
        /// </summary>
        private readonly IntPtr[]                                                    _powerHandles;

        /// <summary>
        /// Stores the known PSU handles entries used by this component.
        /// </summary>
        private readonly IntPtr[]                                                    _psuHandles;

        /// <summary>
        /// Stores the known temperature handles entries used by this component.
        /// </summary>
        private readonly IntelSystemManagementTemperatureHandleInfo[]                _temperatureHandles;

        /// <summary>
        /// Stores the known last engine stats entries used by this component.
        /// </summary>
        private readonly Dictionary<IntPtr, IntelSystemManagementEngineStats>        _lastEngineStats     = new();

        /// <summary>
        /// Stores the known last memory bandwidth entries used by this component.
        /// </summary>
        private readonly Dictionary<IntPtr, IntelSystemManagementMemoryBandwidth>    _lastMemoryBandwidth = new();

        /// <summary>
        /// Stores the known last power counters entries used by this component.
        /// </summary>
        private readonly Dictionary<IntPtr, IntelSystemManagementPowerEnergyCounter> _lastPowerCounters   = new();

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

            // Read independent sensor families even when one native query fails; each helper leaves unsupported values
            // absent and maintains only the counters needed for its next interval.
            ReadTemperatures(snapshot);

            ReadFrequencies(snapshot);

            ReadFans(snapshot);

            ReadMemory(snapshot);

            ReadMemoryBandwidth(snapshot);

            ReadPower(snapshot);

            ReadPsu(snapshot);

            ReadPci(snapshot);

            ReadDeviceState(snapshot);

            ReadFirmwareProperties();

            ReadEngines(snapshot);

            return snapshot;
        }

        #endregion

        #region Internal

        /// <summary>
        /// Calculates counter ratio.
        /// </summary>
        /// <param name="previousValue">The previous value used by the operation.</param>
        /// <param name="previousTimestamp">The previous timestamp used by the operation.</param>
        /// <param name="currentValue">The current value used by the operation.</param>
        /// <param name="currentTimestamp">The current timestamp used by the operation.</param>
        /// <returns>The calculated counter ratio value.</returns>
        internal static double? CalculateCounterRatio(
            ulong previousValue,
            ulong previousTimestamp,
            ulong currentValue,
            ulong currentTimestamp)
        {
            if (currentTimestamp <= previousTimestamp
             || currentValue < previousValue)
            {
                return null;
            }

            ulong deltaTimestamp = currentTimestamp - previousTimestamp;

            return (currentValue - previousValue) / (double)deltaTimestamp;
        }

        /// <summary>
        /// Calculates memory bandwidth MB per second.
        /// </summary>
        /// <param name="previousValue">The previous value used by the operation.</param>
        /// <param name="previousTimestamp">The previous timestamp used by the operation.</param>
        /// <param name="currentValue">The current value used by the operation.</param>
        /// <param name="currentTimestamp">The current timestamp used by the operation.</param>
        /// <returns>The calculated memory bandwidth MB per second value.</returns>
        internal static double? CalculateMemoryBandwidthMBPerSecond(
            ulong previousValue,
            ulong previousTimestamp,
            ulong currentValue,
            ulong currentTimestamp)
        {
            if (currentTimestamp <= previousTimestamp
             || currentValue < previousValue)
            {
                return null;
            }

            // The native counter advances in 32-byte units and timestamps are microseconds. Convert both deltas before
            // expressing the result in the common MB/s unit.
            ulong deltaTimestamp = currentTimestamp - previousTimestamp;

            double bytes   = (currentValue - previousValue) * 32.0;
            double seconds = deltaTimestamp / 1000000.0;

            return decimal.ToDouble(DataUnitConverter.ToMegaByte((decimal)bytes, DataUnit.Byte)) / seconds;
        }

        #endregion

        #region Private

        /// <summary>
        /// Finds the unique Sysman device with the display adapter's PCI address.
        /// </summary>
        /// <param name="identity">The enumerated display adapter identity.</param>
        /// <param name="selectedDevice">Receives the matching Sysman handle, or zero when the match fails.</param>
        /// <returns><see langword="true"/> when one Sysman handle matches the full PCI address.</returns>
        private bool TryFindDevice(GPUDeviceIdentity identity, out IntPtr selectedDevice)
        {
            selectedDevice = IntPtr.Zero;

            var address = identity.PciAddress;
            if (address == null)
            {
                return false;
            }

            // Compare each Sysman device's full PCI address and check for a second matching handle.
            foreach (var device in _api.GetDeviceHandles())
            {
                if (device == IntPtr.Zero
                 || !_api.TryGetPciProperties(device, out var properties)
                 || properties.Address.Domain   != address.Segment
                 || properties.Address.Bus      != address.Bus
                 || properties.Address.Device   != address.Device
                 || properties.Address.Function != address.Function)
                {
                    continue;
                }

                if (selectedDevice != IntPtr.Zero && selectedDevice != device)
                {
                    selectedDevice = IntPtr.Zero;

                    return false;
                }

                selectedDevice = device;
            }

            return selectedDevice != IntPtr.Zero;
        }

        /// <summary>
        /// Applies engine load.
        /// </summary>
        /// <param name="snapshot">The snapshot used by the operation.</param>
        /// <param name="type">The type used by the operation.</param>
        /// <param name="load">The load used by the operation.</param>
        private void ApplyEngineLoad(GPULiveSensorSnapshot snapshot, IntelSystemManagementEngineGroup type, double load)
        {
            // Map engine samples by stable engine identity, then aggregate only engines represented by the public sensor model.
            var value = SensorValueUtilities.NormalizePercentage(load);

            if (!value.HasValue)
            {
                return;
            }

            switch (type)
            {
                case IntelSystemManagementEngineGroup.ComputeAll:
                case IntelSystemManagementEngineGroup.ComputeSingle:
                {
                    snapshot.ComputeLoad = MathEx.Max(snapshot.ComputeLoad, value);
                } break;
                case IntelSystemManagementEngineGroup.CopyAll:
                case IntelSystemManagementEngineGroup.CopySingle:
                {
                    snapshot.CopyLoad = MathEx.Max(snapshot.CopyLoad, value);
                } break;
                case IntelSystemManagementEngineGroup.MediaAll:
                case IntelSystemManagementEngineGroup.MediaCodecSingle:
                case IntelSystemManagementEngineGroup.MediaDecodeSingle:
                case IntelSystemManagementEngineGroup.MediaEncodeSingle:
                case IntelSystemManagementEngineGroup.MediaEnhancementSingle:
                {
                    snapshot.VideoDecodeLoad = MathEx.Max(snapshot.VideoDecodeLoad, value);
                } break;
                case IntelSystemManagementEngineGroup.RenderAll:
                case IntelSystemManagementEngineGroup.RenderSingle:
                case IntelSystemManagementEngineGroup.ThreeDAll:
                case IntelSystemManagementEngineGroup.ThreeDRenderComputeAll:
                case IntelSystemManagementEngineGroup.ThreeDSingle:
                {
                    snapshot.ThreeDLoad = MathEx.Max(snapshot.ThreeDLoad, value);
                    snapshot.CoreLoad   = MathEx.Max(snapshot.CoreLoad  , value);
                } break;
                case IntelSystemManagementEngineGroup.All:
                {
                    snapshot.CoreLoad = MathEx.Max(snapshot.CoreLoad, value);
                } break;
            }
        }

        /// <summary>
        /// Applies temperature.
        /// </summary>
        /// <param name="snapshot">The snapshot used by the operation.</param>
        /// <param name="type">The type used by the operation.</param>
        /// <param name="temperature">The temperature used by the operation.</param>
        private void ApplyTemperature(
            GPULiveSensorSnapshot snapshot,
            IntelSystemManagementTemperatureSensorType type,
            double temperature)
        {
            // Accept only valid temperature domains and keep the previous sample when the management API reports an unavailable reading.
            if (!GPUValueDecoder.IsTemperatureValid(temperature))
            {
                return;
            }

            switch (type)
            {
                case IntelSystemManagementTemperatureSensorType.Gpu:
                {
                    snapshot.CoreTemperature = temperature;
                } break;
                case IntelSystemManagementTemperatureSensorType.Memory:
                {
                    snapshot.MemoryTemperature = temperature;
                } break;
                case IntelSystemManagementTemperatureSensorType.GpuBoard:
                {
                    snapshot.BoardTemperature = temperature;
                } break;
                case IntelSystemManagementTemperatureSensorType.VoltageRegulator:
                {
                    snapshot.VoltageRegulatorTemperature = temperature;
                } break;
                case IntelSystemManagementTemperatureSensorType.Global:
                case IntelSystemManagementTemperatureSensorType.Unknown:
                {
                    snapshot.CoreTemperature ??= temperature;
                } break;
            }
        }

        /// <summary>
        /// Reads device state from the underlying device or platform.
        /// </summary>
        /// <param name="snapshot">The snapshot used by the operation.</param>
        private void ReadDeviceState(GPULiveSensorSnapshot snapshot)
        {
            if (!_api.TryGetDeviceState(_device, out var state))
            {
                return;
            }

            if (state.ResetReasons != 0)
            {
                // Zero means no diagnostic event and is left absent to avoid publishing a meaningless status sensor.
                snapshot.DeviceResetReasons = state.ResetReasons;
            }

            if (state.Repaired == IntelSystemManagementRepairStatus.Performed)
            {
                snapshot.DeviceRepairStatus = (double)state.Repaired;
            }
        }

        /// <summary>
        /// Reads engines from the underlying device or platform.
        /// </summary>
        /// <param name="snapshot">The snapshot used by the operation.</param>
        private void ReadEngines(GPULiveSensorSnapshot snapshot)
        {
            // Sample each engine handle and convert counter deltas into the corresponding utilization domain.
            foreach (var engine in _engineHandles)
            {
                if (!_api.TryGetEngineActivity(engine.Handle, out var current))
                {
                    continue;
                }

                if (_lastEngineStats.TryGetValue(engine.Handle, out var previous))
                {
                    var ratio = CalculateCounterRatio(
                        previous.ActiveTime,
                        previous.Timestamp,
                        current.ActiveTime,
                        current.Timestamp);

                    if (ratio.HasValue)
                    {
                        ApplyEngineLoad(snapshot, engine.Type, ratio.Value * 100.0);
                    }
                }

                _lastEngineStats[engine.Handle] = current;
            }
        }

        /// <summary>
        /// Reads firmware properties from the underlying device or platform.
        /// </summary>
        private void ReadFirmwareProperties()
        {
            // Query the properties of each firmware handle.
            foreach (var firmwareHandle in _firmwareHandles)
            {
                _api.TryGetFirmwareProperties(firmwareHandle, out _);
            }
        }

        /// <summary>
        /// Reads fans from the underlying device or platform.
        /// </summary>
        /// <param name="snapshot">The snapshot used by the operation.</param>
        private void ReadFans(GPULiveSensorSnapshot snapshot)
        {
            // Read both speed units for every Intel fan handle and publish the available values together.
            for (int i = 0; i < _fanHandles.Length; ++i)
            {
                double? fanRpm  = null;
                double? fanDuty = null;

                if (_api.TryGetFanState(
                        _fanHandles[i],
                        IntelSystemManagementFanSpeedUnits.Rpm,
                        out var rpm)
                 && rpm >= 0)
                {
                    fanRpm = rpm;
                }

                if (_api.TryGetFanState(
                        _fanHandles[i],
                        IntelSystemManagementFanSpeedUnits.Percent,
                        out var percent)
                 && percent >= 0)
                {
                    fanDuty = SensorValueUtilities.NormalizePercentage(percent);
                }

                snapshot.SetFan(i, fanRpm, fanDuty);
            }
        }

        /// <summary>
        /// Reads frequencies from the underlying device or platform.
        /// </summary>
        /// <param name="snapshot">The snapshot used by the operation.</param>
        private void ReadFrequencies(GPULiveSensorSnapshot snapshot)
        {
            // Frequency handles represent separate GPU domains; map each reported domain into its matching snapshot field.
            foreach (var frequency in _frequencyHandles)
            {
                if (!_api.TryGetFrequencyState(frequency.Handle, out var state))
                {
                    continue;
                }

                switch (frequency.Type)
                {
                    case IntelSystemManagementFrequencyDomain.Gpu:
                    {
                        if (GPUValueDecoder.IsClockValid(state.Actual))
                        {
                            snapshot.CoreClock ??= state.Actual;
                        }

                        if (GPUValueDecoder.IsVoltageValid(state.CurrentVoltage))
                        {
                            snapshot.CoreVoltage ??= state.CurrentVoltage;
                        }
                    } break;
                    case IntelSystemManagementFrequencyDomain.Memory:
                    {
                        if (GPUValueDecoder.IsClockValid(state.Actual))
                        {
                            snapshot.MemoryClock ??= state.Actual;
                        }

                        if (GPUValueDecoder.IsVoltageValid(state.CurrentVoltage))
                        {
                            snapshot.MemoryVoltage ??= state.CurrentVoltage;
                        }
                    } break;
                    case IntelSystemManagementFrequencyDomain.Media:
                    {
                        if (GPUValueDecoder.IsClockValid(state.Actual))
                        {
                            snapshot.VideoClock ??= state.Actual;
                        }
                    } break;
                }
            }
        }

        /// <summary>
        /// Reads memory from the underlying device or platform.
        /// </summary>
        /// <param name="snapshot">The snapshot used by the operation.</param>
        private void ReadMemory(GPULiveSensorSnapshot snapshot)
        {
            double totalBytes = 0;
            double usedBytes  = 0;

            // Combine the valid memory-module states into adapter-wide capacity and usage totals.
            foreach (var memoryHandle in _memoryHandles)
            {
                if (!_api.TryGetMemoryState(memoryHandle, out var state)
                 || state.Size == 0
                 || state.Free > state.Size)
                {
                    continue;
                }

                totalBytes += state.Size;
                usedBytes  += state.Size - state.Free;
            }

            if (totalBytes <= 0)
            {
                return;
            }

            snapshot.DedicatedMemoryUsedMB ??= decimal.ToDouble(DataUnitConverter.ToMegaByte((decimal)usedBytes, DataUnit.Byte));
            snapshot.MemoryLoad            ??= SensorValueUtilities.NormalizePercentage(usedBytes / totalBytes * 100.0);
        }

        /// <summary>
        /// Reads memory bandwidth from the underlying device or platform.
        /// </summary>
        /// <param name="snapshot">The snapshot used by the operation.</param>
        private void ReadMemoryBandwidth(GPULiveSensorSnapshot snapshot)
        {
            double readMBPerSecond  = 0;
            double writeMBPerSecond = 0;
            bool   hasRead          = false;
            bool   hasWrite         = false;

            // Sample each memory module and sum its available read and write bandwidth.
            foreach (var memoryHandle in _memoryHandles)
            {
                if (!_api.TryGetMemoryBandwidth(memoryHandle, out var current))
                {
                    continue;
                }

                if (_lastMemoryBandwidth.TryGetValue(memoryHandle, out var previous))
                {
                    var read = CalculateMemoryBandwidthMBPerSecond(
                        previous.ReadCounter,
                        previous.Timestamp,
                        current.ReadCounter,
                        current.Timestamp);

                    var write = CalculateMemoryBandwidthMBPerSecond(
                        previous.WriteCounter,
                        previous.Timestamp,
                        current.WriteCounter,
                        current.Timestamp);

                    if (read.HasValue)
                    {
                        readMBPerSecond += read.Value;
                        hasRead         = true;
                    }

                    if (write.HasValue)
                    {
                        writeMBPerSecond += write.Value;
                        hasWrite         = true;
                    }
                }

                _lastMemoryBandwidth[memoryHandle] = current;
            }

            if (hasRead)
            {
                snapshot.MemoryReadBandwidthMBPerSecond = readMBPerSecond;
            }

            if (hasWrite)
            {
                snapshot.MemoryWriteBandwidthMBPerSecond = writeMBPerSecond;
            }

            if (hasRead || hasWrite)
            {
                snapshot.MemoryBandwidthMBPerSecond = readMBPerSecond + writeMBPerSecond;
            }
        }

        /// <summary>
        /// Reads PCI from the underlying device or platform.
        /// </summary>
        /// <param name="snapshot">The snapshot used by the operation.</param>
        private void ReadPci(GPULiveSensorSnapshot snapshot)
        {
            if (!_api.TryGetPciState(_device, out var state))
            {
                return;
            }

            if (state.Speed.MaxBandwidth > 0)
            {
                snapshot.PciLinkBandwidthMBPerSecond = decimal.ToDouble(DataUnitConverter.ToMegaByte((decimal)state.Speed.MaxBandwidth, DataUnit.Byte));
            }

            if (state.Speed.Width > 0)
            {
                snapshot.PciLinkWidth = state.Speed.Width;
            }

            if (state.Status != IntelSystemManagementPciLinkStatus.Unknown
             && state.Status != IntelSystemManagementPciLinkStatus.Good)
            {
                snapshot.PciLinkStatus = (double)state.Status;
            }
        }

        /// <summary>
        /// Reads power from the underlying device or platform.
        /// </summary>
        /// <param name="snapshot">The snapshot used by the operation.</param>
        private void ReadPower(GPULiveSensorSnapshot snapshot)
        {
            double? packagePower = null;

            // Sample each power handle and calculate watts from successive energy readings.
            foreach (var powerHandle in _powerHandles)
            {
                if (!_api.TryGetPowerEnergyCounter(powerHandle, out var current))
                {
                    continue;
                }

                if (_lastPowerCounters.TryGetValue(powerHandle, out var previous))
                {
                    var watts = CalculateCounterRatio(previous.Energy, previous.Timestamp, current.Energy, current.Timestamp);

                    if (watts.HasValue
                     && GPUValueDecoder.IsPowerValid(watts.Value))
                    {
                        // Keep the largest valid power reading.
                        packagePower = MathEx.Max(packagePower, watts);
                    }
                }

                _lastPowerCounters[powerHandle] = current;
            }

            snapshot.PackagePower ??= packagePower;
        }

        /// <summary>
        /// Reads PSU from the underlying device or platform.
        /// </summary>
        /// <param name="snapshot">The snapshot used by the operation.</param>
        private void ReadPsu(GPULiveSensorSnapshot snapshot)
        {
            double? temperature = null;
            double  current     = 0;
            bool    hasCurrent  = false;

            // Aggregate reported temperature, current and status fields from each power supply.
            foreach (var psuHandle in _psuHandles)
            {
                _api.TryGetPsuProperties(psuHandle, out _);

                if (!_api.TryGetPsuState(psuHandle, out var state))
                {
                    continue;
                }

                if (GPUValueDecoder.IsTemperatureValid(state.Temperature))
                {
                    temperature = MathEx.Max(temperature, state.Temperature);
                }

                if (state.Current >= 0)
                {
                    double amperes = state.Current / 1000.0;

                    if (GPUValueDecoder.IsCurrentValid(amperes))
                    {
                        current    += amperes;
                        hasCurrent = true;
                    }
                }

                if (state.FanFailed != 0)
                {
                    snapshot.PowerSupplyFanFault = 1;
                }

                if (state.VoltageStatus != IntelSystemManagementPowerSupplyVoltageStatus.Unknown
                 && state.VoltageStatus != IntelSystemManagementPowerSupplyVoltageStatus.Normal)
                {
                    snapshot.PowerSupplyVoltageStatus = (double)state.VoltageStatus;
                }
            }

            snapshot.PowerSupplyTemperature = temperature;

            if (hasCurrent)
            {
                snapshot.PowerSupplyCurrent = current;
            }
        }

        /// <summary>
        /// Reads temperatures from the underlying device or platform.
        /// </summary>
        /// <param name="snapshot">The snapshot used by the operation.</param>
        private void ReadTemperatures(GPULiveSensorSnapshot snapshot)
        {
            // Add each available temperature to its matching sensor domain.
            foreach (var temperature in _temperatureHandles)
            {
                if (_api.TryGetTemperatureState(temperature.Handle, out var value))
                {
                    ApplyTemperature(snapshot, temperature.Type, value);
                }
            }
        }

        #endregion
    }
}
