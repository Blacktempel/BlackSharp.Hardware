// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.GPU.Interop.Nvidia.Enums;
using BlackSharp.Hardware.GPU.Interop.Nvidia.Structures;
using BlackSharp.Hardware.GPU.Sensors.Nvidia;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;
using System.Text;
using static BlackSharp.Hardware.GPU.Interop.Nvidia.Delegates.NvidiaManagementLibraryDelegates;

namespace BlackSharp.Hardware.GPU.Interop.Nvidia
{
    /// <summary>
    /// Provides the NVIDIA management library native methods implementation used by the hardware monitoring system.
    /// </summary>
    [ExcludeFromCodeCoverage]
    internal static class NvidiaManagementLibraryNativeMethods
    {
        #region Fields

        /// <summary>
        /// Synchronizes access to state shared by concurrent operations.
        /// </summary>
        private static readonly object SyncRoot = new();

        /// <summary>
        /// Carries the available value exchanged with the native API.
        /// </summary>
        private static bool                        _available;

        /// <summary>
        /// Carries the initialized value exchanged with the native API.
        /// </summary>
        private static bool                        _initialized;

        /// <summary>
        /// Stores whether NVML initialization completed and therefore requires a matching shutdown.
        /// </summary>
        private static bool                        _nativeInitialized;

        /// <summary>
        /// Stores whether rediscovery must rebuild the process-wide NVML session.
        /// </summary>
        private static bool                        _resetRequired;

        /// <summary>
        /// Identifies the current process-wide session generation.
        /// </summary>
        private static int                         _generation;

        /// <summary>
        /// Carries the library handle value exchanged with the native API.
        /// </summary>
        private static IntPtr                      _libraryHandle;

        /// <summary>
        /// Carries the initialize value exchanged with the native API.
        /// </summary>
        private static NvidiaManagementLibraryInitializeDelegate          _initialize;

        /// <summary>
        /// Carries the shutdown value exchanged with the native API.
        /// </summary>
        private static NvidiaManagementLibraryShutdownDelegate            _shutdown;

        /// <summary>
        /// Carries the get device by index value exchanged with the native API.
        /// </summary>
        private static NvidiaManagementLibraryGetDeviceByIndexDelegate    _getDeviceByIndex;

        /// <summary>
        /// Carries the get device by PCI bus ID value exchanged with the native API.
        /// </summary>
        private static NvidiaManagementLibraryGetDeviceByPciBusIDDelegate _getDeviceByPciBusID;

        /// <summary>
        /// Carries the get device name value exchanged with the native API.
        /// </summary>
        private static NvidiaManagementLibraryGetDeviceNameDelegate       _getDeviceName;

        /// <summary>
        /// Carries the get temperature value exchanged with the native API.
        /// </summary>
        private static NvidiaManagementLibraryGetTemperatureDelegate      _getTemperature;

        /// <summary>
        /// Reads NVML field values.
        /// </summary>
        private static NvidiaManagementLibraryGetFieldValuesDelegate      _getFieldValues;

        /// <summary>
        /// Carries the get clock info value exchanged with the native API.
        /// </summary>
        private static NvidiaManagementLibraryGetClockInfoDelegate        _getClockInfo;

        /// <summary>
        /// Carries the get utilization value exchanged with the native API.
        /// </summary>
        private static NvidiaManagementLibraryGetUtilizationDelegate      _getUtilization;

        /// <summary>
        /// Stores the NVML encoder utilization entry point.
        /// </summary>
        private static NvidiaManagementLibraryGetVideoUtilizationDelegate _getEncoderUtilization;

        /// <summary>
        /// Stores the NVML decoder utilization entry point.
        /// </summary>
        private static NvidiaManagementLibraryGetVideoUtilizationDelegate _getDecoderUtilization;

        /// <summary>
        /// Carries the get memory info value exchanged with the native API.
        /// </summary>
        private static NvidiaManagementLibraryGetMemoryInfoDelegate       _getMemoryInfo;

        /// <summary>
        /// Reads fan duty.
        /// </summary>
        private static NvidiaManagementLibraryGetFanSpeedDelegate         _getFanSpeed;

        /// <summary>
        /// Carries the get fan speed V 2 value exchanged with the native API.
        /// </summary>
        private static NvidiaManagementLibraryGetFanSpeedV2Delegate       _getFanSpeedV2;

        /// <summary>
        /// Reads a fan's RPM value when supported by the installed NVML version.
        /// </summary>
        private static NvidiaManagementLibraryGetFanSpeedRPMDelegate      _getFanSpeedRPM;

        /// <summary>
        /// Carries the get num fans value exchanged with the native API.
        /// </summary>
        private static NvidiaManagementLibraryGetNumFansDelegate          _getNumFans;

        /// <summary>
        /// Carries the get fan control policy value exchanged with the native API.
        /// </summary>
        private static NvidiaManagementLibraryGetFanControlPolicyDelegate _getFanControlPolicy;

        /// <summary>
        /// Stores the known set fan speed entries used by this component.
        /// </summary>
        private static NvidiaManagementLibrarySetFanSpeedDelegate         _setFanSpeed;

        /// <summary>
        /// Defines the default set fan speed used when no explicit value is supplied.
        /// </summary>
        private static NvidiaManagementLibrarySetDefaultFanSpeedDelegate  _setDefaultFanSpeed;

        /// <summary>
        /// Carries the get power usage value exchanged with the native API.
        /// </summary>
        private static NvidiaManagementLibraryGetPowerUsageDelegate       _getPowerUsage;

        /// <summary>
        /// Reads the enforced GPU power limit.
        /// </summary>
        private static NvidiaManagementLibraryGetPowerLimitDelegate       _getEnforcedPowerLimit;

        /// <summary>
        /// Reads the configured GPU power-management limit.
        /// </summary>
        private static NvidiaManagementLibraryGetPowerLimitDelegate       _getPowerLimit;

        /// <summary>
        /// Reads the default GPU power-management limit.
        /// </summary>
        private static NvidiaManagementLibraryGetPowerLimitDelegate       _getDefaultPowerLimit;

        /// <summary>
        /// Reads the range of configurable GPU power-management limits.
        /// </summary>
        private static NvidiaManagementLibraryGetPowerLimitConstraintsDelegate _getPowerLimitRange;

        /// <summary>
        /// Carries the get PCIe throughput value exchanged with the native API.
        /// </summary>
        private static NvidiaManagementLibraryGetPcieThroughputDelegate   _getPcieThroughput;

        #endregion

        #region Properties

        /// <summary>
        /// Gets a value indicating whether this instance supports fan control writes.
        /// </summary>
        public static bool SupportsFanControlWrites
        {
            get
            {
                lock (SyncRoot)
                {
                    return _available
                        && _setFanSpeed != null
                        && _setDefaultFanSpeed != null;
                }
            }
        }

        /// <summary>
        /// Gets the current process-wide NVML session generation.
        /// </summary>
        internal static int Generation
        {
            get
            {
                lock (SyncRoot)
                {
                    return _generation;
                }
            }
        }

        /// <summary>
        /// Enters the process-wide NVML session lock for a complete handle-bound reader operation.
        /// </summary>
        internal static void EnterSession()
        {
            Monitor.Enter(SyncRoot);
        }

        /// <summary>
        /// Exits the process-wide NVML session lock.
        /// </summary>
        internal static void ExitSession()
        {
            Monitor.Exit(SyncRoot);
        }

        #endregion

        #region Public

        /// <summary>
        /// Ensures initialized.
        /// </summary>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        public static bool EnsureInitialized()
        {
            // Load and initialize NVML once per process because the native library owns global state.
            lock (SyncRoot)
            {
                if (_initialized)
                {
                    return _available;
                }

                _initialized = true;

                try
                {
                    if (!NvidiaManagementLibraryLoader.TryLoad(out _libraryHandle))
                    {
                        return false;
                    }

                    _initialize            = TryGetDelegate<NvidiaManagementLibraryInitializeDelegate              >("nvmlInit_v2"                                 ) ?? TryGetDelegate<NvidiaManagementLibraryInitializeDelegate         >("nvmlInit"                     );
                    _shutdown              = TryGetDelegate<NvidiaManagementLibraryShutdownDelegate                >("nvmlShutdown"                                );
                    _getDeviceByIndex      = TryGetDelegate<NvidiaManagementLibraryGetDeviceByIndexDelegate        >("nvmlDeviceGetHandleByIndex_v2"               ) ?? TryGetDelegate<NvidiaManagementLibraryGetDeviceByIndexDelegate   >("nvmlDeviceGetHandleByIndex"   );
                    _getDeviceByPciBusID   = TryGetDelegate<NvidiaManagementLibraryGetDeviceByPciBusIDDelegate     >("nvmlDeviceGetHandleByPciBusId_v2"            ) ?? TryGetDelegate<NvidiaManagementLibraryGetDeviceByPciBusIDDelegate>("nvmlDeviceGetHandleByPciBusId");
                    _getDeviceName         = TryGetDelegate<NvidiaManagementLibraryGetDeviceNameDelegate           >("nvmlDeviceGetName"                           );
                    _getTemperature        = TryGetDelegate<NvidiaManagementLibraryGetTemperatureDelegate          >("nvmlDeviceGetTemperature"                    );
                    _getFieldValues        = TryGetDelegate<NvidiaManagementLibraryGetFieldValuesDelegate          >("nvmlDeviceGetFieldValues"                    );
                    _getClockInfo          = TryGetDelegate<NvidiaManagementLibraryGetClockInfoDelegate            >("nvmlDeviceGetClockInfo"                      );
                    _getUtilization        = TryGetDelegate<NvidiaManagementLibraryGetUtilizationDelegate          >("nvmlDeviceGetUtilizationRates"               );
                    _getEncoderUtilization = TryGetDelegate<NvidiaManagementLibraryGetVideoUtilizationDelegate     >("nvmlDeviceGetEncoderUtilization"             );
                    _getDecoderUtilization = TryGetDelegate<NvidiaManagementLibraryGetVideoUtilizationDelegate     >("nvmlDeviceGetDecoderUtilization"             );
                    _getMemoryInfo         = TryGetDelegate<NvidiaManagementLibraryGetMemoryInfoDelegate           >("nvmlDeviceGetMemoryInfo"                     );
                    _getFanSpeed           = TryGetDelegate<NvidiaManagementLibraryGetFanSpeedDelegate             >("nvmlDeviceGetFanSpeed"                       );
                    _getFanSpeedV2         = TryGetDelegate<NvidiaManagementLibraryGetFanSpeedV2Delegate           >("nvmlDeviceGetFanSpeed_v2"                    );
                    _getFanSpeedRPM        = TryGetDelegate<NvidiaManagementLibraryGetFanSpeedRPMDelegate          >("nvmlDeviceGetFanSpeedRPM"                    );
                    _getNumFans            = TryGetDelegate<NvidiaManagementLibraryGetNumFansDelegate              >("nvmlDeviceGetNumFans"                        );
                    _getFanControlPolicy   = TryGetDelegate<NvidiaManagementLibraryGetFanControlPolicyDelegate     >("nvmlDeviceGetFanControlPolicy_v2"            );
                    _setFanSpeed           = TryGetDelegate<NvidiaManagementLibrarySetFanSpeedDelegate             >("nvmlDeviceSetFanSpeed_v2"                    );
                    _setDefaultFanSpeed    = TryGetDelegate<NvidiaManagementLibrarySetDefaultFanSpeedDelegate      >("nvmlDeviceSetDefaultFanSpeed_v2"             );
                    _getPowerUsage         = TryGetDelegate<NvidiaManagementLibraryGetPowerUsageDelegate           >("nvmlDeviceGetPowerUsage"                     );
                    _getEnforcedPowerLimit = TryGetDelegate<NvidiaManagementLibraryGetPowerLimitDelegate           >("nvmlDeviceGetEnforcedPowerLimit"             );
                    _getPowerLimit         = TryGetDelegate<NvidiaManagementLibraryGetPowerLimitDelegate           >("nvmlDeviceGetPowerManagementLimit"           );
                    _getDefaultPowerLimit  = TryGetDelegate<NvidiaManagementLibraryGetPowerLimitDelegate           >("nvmlDeviceGetPowerManagementDefaultLimit"    );
                    _getPowerLimitRange    = TryGetDelegate<NvidiaManagementLibraryGetPowerLimitConstraintsDelegate>("nvmlDeviceGetPowerManagementLimitConstraints");
                    _getPcieThroughput     = TryGetDelegate<NvidiaManagementLibraryGetPcieThroughputDelegate       >("nvmlDeviceGetPcieThroughput"                 );

                    if (_initialize != null && _getDeviceByIndex != null)
                    {
                        var status = _initialize();

                        _nativeInitialized = status == NvidiaManagementLibraryResult.Success;
                        _available         = _nativeInitialized;
                    }
                }
                catch
                {
                    _available = false;
                }

                if (!_available)
                {
                    // Cache failure until rediscovery, but never retain a partially loaded NVML module or delegates.
                    ReleaseSessionResources();

                    _initialized   = true;
                    _resetRequired = true;
                }

                return _available;
            }
        }

        /// <summary>
        /// Resets a failed NVML session at the monitor's serialized rediscovery boundary.
        /// </summary>
        /// <returns><see langword="true"/> when a session generation was reset; otherwise, <see langword="false"/>.</returns>
        internal static bool ResetFailedSession()
        {
            lock (SyncRoot)
            {
                if (!_resetRequired)
                {
                    return false;
                }

                ReleaseSessionResources();

                _initialized   = false;
                _resetRequired = false;

                ++_generation;

                return true;
            }
        }

        /// <summary>
        /// Attempts to get clock info.
        /// </summary>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="type">The type used by the operation.</param>
        /// <param name="megahertz">When this method returns, contains the megahertz result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        public static bool TryGetClockInfo(
            NvidiaManagementLibraryDeviceHandle handle,
            NvidiaManagementLibraryClockType type,
            out uint megahertz)
        {
            megahertz = 0;

            try
            {
                lock (SyncRoot)
                {
                    return EnsureInitialized()
                        && _getClockInfo != null
                        && IsSuccess(_getClockInfo(handle, type, out megahertz));
                }
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// Attempts to get device by index.
        /// </summary>
        /// <param name="index">The zero-based index of the target entry.</param>
        /// <param name="handle">When this method returns, contains the handle result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        public static bool TryGetDeviceByIndex(int index, out NvidiaManagementLibraryDeviceHandle handle)
        {
            handle = default;

            try
            {
                lock (SyncRoot)
                {
                    return EnsureInitialized()
                        && _getDeviceByIndex != null
                        && IsSuccess(_getDeviceByIndex(index, out handle));
                }
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// Attempts to get device by PCI bus ID.
        /// </summary>
        /// <param name="pciBusID">The PCI bus identifier.</param>
        /// <param name="handle">When this method returns, contains the handle result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        public static bool TryGetDeviceByPciBusID(string pciBusID, out NvidiaManagementLibraryDeviceHandle handle)
        {
            handle = default;

            try
            {
                lock (SyncRoot)
                {
                    return EnsureInitialized()
                        && _getDeviceByPciBusID != null
                        && IsSuccess(_getDeviceByPciBusID(pciBusID, out handle));
                }
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// Attempts to read fan duty.
        /// </summary>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="percent">Receives the duty percentage.</param>
        /// <returns><see langword="true"/> when the operation succeeds.</returns>
        public static bool TryGetFanSpeed(NvidiaManagementLibraryDeviceHandle handle, out uint percent)
        {
            percent = 0;

            try
            {
                lock (SyncRoot)
                {
                    return EnsureInitialized()
                        && _getFanSpeed != null
                        && IsSuccess(_getFanSpeed(handle, out percent));
                }
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// Attempts to get fan speed.
        /// </summary>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="fanIndex">The fan index used by the operation.</param>
        /// <param name="percent">When this method returns, contains the percent result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        public static bool TryGetFanSpeed(NvidiaManagementLibraryDeviceHandle handle, uint fanIndex, out uint percent)
        {
            percent = 0;

            try
            {
                lock (SyncRoot)
                {
                    return EnsureInitialized()
                        && _getFanSpeedV2 != null
                        && IsSuccess(_getFanSpeedV2(handle, fanIndex, out percent));
                }
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// Attempts to read the driver-reported fan speed in RPM from a supporting NVML driver.
        /// </summary>
        /// <param name="handle">The native GPU handle.</param>
        /// <param name="fanIndex">The zero-based fan index.</param>
        /// <param name="rpm">The intended operating speed in RPM.</param>
        /// <returns><see langword="true"/> when an RPM value is available.</returns>
        public static bool TryGetFanSpeedRPM(NvidiaManagementLibraryDeviceHandle handle, uint fanIndex, out uint rpm)
        {
            rpm = 0;

            try
            {
                lock (SyncRoot)
                {
                    if (!EnsureInitialized() || _getFanSpeedRPM == null)
                    {
                        return false;
                    }

                    var fanSpeed = new NvidiaManagementLibraryFanSpeedInfo
                    {
                        Version = NvidiaManagementLibraryFanSpeedInfo.Version1,
                        Fan     = fanIndex,
                    };

                    if (!IsSuccess(_getFanSpeedRPM(handle, ref fanSpeed)))
                    {
                        return false;
                    }

                    rpm = fanSpeed.Speed;

                    return true;
                }
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// Attempts to get fan control policy.
        /// </summary>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="fanIndex">The fan index used by the operation.</param>
        /// <param name="policy">When this method returns, contains the policy result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        public static bool TryGetFanControlPolicy(
            NvidiaManagementLibraryDeviceHandle handle,
            uint fanIndex,
            out NvidiaManagementLibraryFanControlPolicy policy)
        {
            policy = NvidiaManagementLibraryFanControlPolicy.Automatic;

            try
            {
                lock (SyncRoot)
                {
                    return EnsureInitialized()
                        && _getFanControlPolicy != null
                        && IsSuccess(_getFanControlPolicy(handle, fanIndex, out policy));
                }
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// Attempts to get num fans.
        /// </summary>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="count">When this method returns, contains the count result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        public static bool TryGetNumFans(NvidiaManagementLibraryDeviceHandle handle, out uint count)
        {
            count = 0;

            try
            {
                lock (SyncRoot)
                {
                    return EnsureInitialized()
                        && _getNumFans != null
                        && IsSuccess(_getNumFans(handle, out count));
                }
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// Attempts to set default fan speed.
        /// </summary>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="fanIndex">The fan index used by the operation.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        public static bool TrySetDefaultFanSpeed(NvidiaManagementLibraryDeviceHandle handle, uint fanIndex)
        {
            try
            {
                lock (SyncRoot)
                {
                    return EnsureInitialized()
                        && _setDefaultFanSpeed != null
                        && IsSuccess(_setDefaultFanSpeed(handle, fanIndex));
                }
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// Attempts to set fan speed.
        /// </summary>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="fanIndex">The fan index used by the operation.</param>
        /// <param name="percent">The percent used by the operation.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        public static bool TrySetFanSpeed(NvidiaManagementLibraryDeviceHandle handle, uint fanIndex, uint percent)
        {
            try
            {
                lock (SyncRoot)
                {
                    return EnsureInitialized()
                        && _setFanSpeed != null
                        && IsSuccess(_setFanSpeed(handle, fanIndex, percent));
                }
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// Attempts to get memory info.
        /// </summary>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="memoryInfo">When this method returns, contains the memory info result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        public static bool TryGetMemoryInfo(
            NvidiaManagementLibraryDeviceHandle handle,
            out NvidiaManagementLibraryMemoryInfo memoryInfo)
        {
            memoryInfo = default;

            try
            {
                lock (SyncRoot)
                {
                    return EnsureInitialized()
                        && _getMemoryInfo != null
                        && IsSuccess(_getMemoryInfo(handle, out memoryInfo));
                }
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// Attempts to get name.
        /// </summary>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="name">When this method returns, contains the name result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        public static bool TryGetName(NvidiaManagementLibraryDeviceHandle handle, out string name)
        {
            name = string.Empty;

            try
            {
                lock (SyncRoot)
                {
                    // Resolve NVML lazily and treat an absent name export as unsupported on this driver version.
                    if (!EnsureInitialized()
                     || _getDeviceName == null)
                    {
                        return false;
                    }

                    var builder = new StringBuilder(96);

                    if (!IsSuccess(_getDeviceName(handle, builder, (uint)builder.Capacity)))
                    {
                        return false;
                    }

                    name = builder.ToString();

                    return !string.IsNullOrWhiteSpace(name);
                }
            }
            catch
            {
                // Native failures during adapter removal must not escape the optional telemetry path.
                return false;
            }
        }

        /// <summary>
        /// Attempts to get PCIe throughput.
        /// </summary>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="counter">The counter used by the operation.</param>
        /// <param name="kibibytesPerSecond">When this method returns, contains the kibibytes per second result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        public static bool TryGetPcieThroughput(
            NvidiaManagementLibraryDeviceHandle handle,
            NvidiaManagementLibraryPcieCounter counter,
            out uint kibibytesPerSecond)
        {
            kibibytesPerSecond = 0;

            try
            {
                lock (SyncRoot)
                {
                    return EnsureInitialized()
                        && _getPcieThroughput != null
                        && IsSuccess(_getPcieThroughput(handle, counter, out kibibytesPerSecond));
                }
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// Attempts to get power usage.
        /// </summary>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="milliwatts">When this method returns, contains the milliwatts result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        public static bool TryGetPowerUsage(NvidiaManagementLibraryDeviceHandle handle, out uint milliwatts)
        {
            milliwatts = 0;

            try
            {
                lock (SyncRoot)
                {
                    return EnsureInitialized()
                        && _getPowerUsage != null
                        && IsSuccess(_getPowerUsage(handle, out milliwatts));
                }
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// Attempts to read the enforced or configured GPU power limit.
        /// </summary>
        /// <param name="handle">The native device handle.</param>
        /// <param name="milliwatts">When this method returns, contains the limit in milliwatts.</param>
        /// <returns><see langword="true"/> when the limit is available.</returns>
        public static bool TryGetPowerLimit(NvidiaManagementLibraryDeviceHandle handle, out uint milliwatts)
        {
            milliwatts = 0;

            try
            {
                lock (SyncRoot)
                {
                    if (!EnsureInitialized())
                    {
                        return false;
                    }

                    if (_getEnforcedPowerLimit != null
                     && IsSuccess(_getEnforcedPowerLimit(handle, out milliwatts))
                     && milliwatts > 0
                     && milliwatts < uint.MaxValue)
                    {
                        return true;
                    }

                    return _getPowerLimit != null
                        && IsSuccess(_getPowerLimit(handle, out milliwatts))
                        && milliwatts > 0
                        && milliwatts < uint.MaxValue;
                }
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// Attempts to read the device's default power limit.
        /// </summary>
        /// <param name="handle">The native device handle.</param>
        /// <param name="milliwatts">Receives the default limit in milliwatts.</param>
        /// <returns><see langword="true"/> when the default limit is available.</returns>
        public static bool TryGetDefaultPowerLimit(NvidiaManagementLibraryDeviceHandle handle, out uint milliwatts)
        {
            milliwatts = 0;

            try
            {
                lock (SyncRoot)
                {
                    return EnsureInitialized()
                        && _getDefaultPowerLimit != null
                        && IsSuccess(_getDefaultPowerLimit(handle, out milliwatts))
                        && milliwatts > 0
                        && milliwatts < uint.MaxValue;
                }
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// Attempts to read the upper bound of the configurable power-limit range.
        /// </summary>
        /// <param name="handle">The native device handle.</param>
        /// <param name="milliwatts">Receives the maximum in milliwatts.</param>
        /// <returns><see langword="true"/> when the configurable range is available.</returns>
        public static bool TryGetMaximumPowerLimit(NvidiaManagementLibraryDeviceHandle handle, out uint milliwatts)
        {
            milliwatts = 0;

            try
            {
                lock (SyncRoot)
                {
                    return EnsureInitialized()
                        && _getPowerLimitRange != null
                        && IsSuccess(_getPowerLimitRange(handle, out var minimum, out milliwatts))
                        && milliwatts > 0
                        && milliwatts < uint.MaxValue
                        && milliwatts >= minimum;
                }
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// Attempts to get temperature.
        /// </summary>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="temperature">When this method returns, contains the temperature result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        public static bool TryGetTemperature(NvidiaManagementLibraryDeviceHandle handle, out uint temperature)
        {
            temperature = 0;

            try
            {
                lock (SyncRoot)
                {
                    return EnsureInitialized()
                        && _getTemperature != null
                        && IsSuccess(_getTemperature(handle, NvidiaManagementLibraryTemperatureSensor.Gpu, out temperature));
                }
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// Attempts to read the dedicated NVML device-memory temperature field.
        /// </summary>
        /// <param name="handle">The native device handle.</param>
        /// <param name="temperature">Receives the memory temperature in degrees Celsius.</param>
        /// <returns><see langword="true"/> when the driver supplies a valid temperature.</returns>
        public static bool TryGetMemoryTemperature(NvidiaManagementLibraryDeviceHandle handle, out uint temperature)
        {
            const uint MemoryTemperatureFieldID = 82;
            const uint UnsignedIntegerValueType = 1;

            temperature = 0;

            try
            {
                lock (SyncRoot)
                {
                    if (!EnsureInitialized() || _getFieldValues == null)
                    {
                        return false;
                    }

                    var field = new NvidiaManagementLibraryFieldValue { FieldID = MemoryTemperatureFieldID };

                    if (!IsSuccess(_getFieldValues(handle, 1, ref field))
                     || !IsSuccess(field.Result)
                     || field.ValueType != UnsignedIntegerValueType)
                    {
                        return false;
                    }

                    temperature = unchecked((uint)field.Value);

                    return true;
                }
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// Attempts to get utilization.
        /// </summary>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="utilization">When this method returns, contains the utilization result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        public static bool TryGetUtilization(
            NvidiaManagementLibraryDeviceHandle handle,
            out NvidiaManagementLibraryUtilization utilization)
        {
            utilization = default;

            try
            {
                lock (SyncRoot)
                {
                    return EnsureInitialized()
                        && _getUtilization != null
                        && IsSuccess(_getUtilization(handle, out utilization));
                }
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// Reads the utilization of the selected video engine.
        /// </summary>
        /// <param name="handle">The NVML device handle.</param>
        /// <param name="encoder">Selects the encoder when <see langword="true"/> and the decoder otherwise.</param>
        /// <param name="percent">Receives the utilization percentage on success.</param>
        /// <returns><see langword="true"/> when NVML supplies a percentage from 0 to 100.</returns>
        public static bool TryGetVideoUtilization(NvidiaManagementLibraryDeviceHandle handle, bool encoder, out uint percent)
        {
            percent = 0;

            try
            {
                lock (SyncRoot)
                {
                    if (!EnsureInitialized())
                    {
                        return false;
                    }

                    var query = encoder ? _getEncoderUtilization : _getDecoderUtilization;

                    return query != null
                        && IsSuccess(query(handle, out percent, out _))
                        && percent <= 100;
                }
            }
            catch
            {
                return false;
            }
        }

        #endregion

        #region Private

        /// <summary>
        /// Determines whether an NVML operation succeeded and records session-loss results for rediscovery.
        /// </summary>
        /// <param name="status">The native result.</param>
        /// <returns><see langword="true"/> when the operation succeeded; otherwise, <see langword="false"/>.</returns>
        private static bool IsSuccess(NvidiaManagementLibraryResult status)
        {
            if (status == NvidiaManagementLibraryResult.Uninitialized
             || status == NvidiaManagementLibraryResult.DriverNotLoaded
             || status == NvidiaManagementLibraryResult.GpuIsLost)
            {
                _resetRequired = true;
            }

            return status == NvidiaManagementLibraryResult.Success;
        }

        /// <summary>
        /// Releases all native resources and delegate roots owned by the current NVML session.
        /// </summary>
        private static void ReleaseSessionResources()
        {
            if (_nativeInitialized && _shutdown != null)
            {
                try
                {
                    _shutdown();
                }
                catch
                {
                }
            }

            _nativeInitialized = false;
            _available         = false;

            _initialize            = null;
            _shutdown              = null;
            _getDeviceByIndex      = null;
            _getDeviceByPciBusID   = null;
            _getDeviceName         = null;
            _getTemperature        = null;
            _getFieldValues        = null;
            _getClockInfo          = null;
            _getUtilization        = null;
            _getEncoderUtilization = null;
            _getDecoderUtilization = null;
            _getMemoryInfo         = null;
            _getFanSpeed           = null;
            _getFanSpeedV2         = null;
            _getFanSpeedRPM        = null;
            _getNumFans            = null;
            _getFanControlPolicy   = null;
            _setFanSpeed           = null;
            _setDefaultFanSpeed    = null;
            _getPowerUsage         = null;
            _getEnforcedPowerLimit = null;
            _getPowerLimit         = null;
            _getDefaultPowerLimit  = null;
            _getPowerLimitRange    = null;
            _getPcieThroughput     = null;

            var libraryHandle = _libraryHandle;

            _libraryHandle = IntPtr.Zero;

            NvidiaManagementLibraryLoader.TryUnload(libraryHandle);
        }

        /// <summary>
        /// Attempts to get delegate.
        /// </summary>
        /// <typeparam name="T">The T type.</typeparam>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <returns>The value produced by try get delegate.</returns>
        private static T TryGetDelegate<T>(string name)
            where T : Delegate
        {
            if (_libraryHandle == IntPtr.Zero)
            {
                return null;
            }

            try
            {
                var functionPointer = NvidiaManagementLibraryLoader.GetExport(_libraryHandle, name);

                return functionPointer == IntPtr.Zero
                    ? null
                    : Marshal.GetDelegateForFunctionPointer(functionPointer, typeof(T)) as T;
            }
            catch
            {
                return null;
            }
        }

        #endregion

    }
}
