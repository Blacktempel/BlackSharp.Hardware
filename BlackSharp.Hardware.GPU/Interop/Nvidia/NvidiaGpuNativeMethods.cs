// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.GPU.Interop.Nvidia.Enums;
using BlackSharp.Hardware.GPU.Interop.Nvidia.Structures;
using BlackSharp.Hardware.GPU.Models.Nvidia;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;
using System.Text;
using static BlackSharp.Hardware.GPU.Interop.Nvidia.Delegates.NvidiaGpuDelegates;
using PlatformOperatingSystem = BlackSharp.Core.Platform.OperatingSystem;

namespace BlackSharp.Hardware.GPU.Interop.Nvidia
{
    /// <summary>
    /// Provides the NVIDIA GPU native methods implementation used by the hardware monitoring system.
    /// </summary>
    [ExcludeFromCodeCoverage]
    internal static class NvidiaGpuNativeMethods
    {
        #region Fields

        /// <summary>
        /// Carries the max clock domains value exchanged with the native API.
        /// </summary>
        public const int MaxClockDomains               = 0x120;

        /// <summary>
        /// Carries the max fan coolers value exchanged with the native API.
        /// </summary>
        public const int MaxFanCoolers                 = 32;

        /// <summary>
        /// Carries the max GPU clock domains value exchanged with the native API.
        /// </summary>
        public const int MaxGpuClockDomains            = 32;

        /// <summary>
        /// Carries the max GPU usages value exchanged with the native API.
        /// </summary>
        public const int MaxGpuUsages                  = 8;

        /// <summary>
        /// Carries the max physical gpus value exchanged with the native API.
        /// </summary>
        public const int MaxPhysicalGpus               = 64;

        /// <summary>
        /// Carries the max power topologies value exchanged with the native API.
        /// </summary>
        public const int MaxPowerTopologies            = 4;

        /// <summary>
        /// Carries the max thermal sensors value exchanged with the native API.
        /// </summary>
        public const int MaxThermalSensors             = 3;

        /// <summary>
        /// Carries the short string max value exchanged with the native API.
        /// </summary>
        public const int ShortStringMax                = 64;

        /// <summary>
        /// Defines the expected size of thermal sensor reserved count.
        /// </summary>
        public const int ThermalSensorReservedCount    = 8;

        /// <summary>
        /// Defines the expected size of thermal sensor temperature count.
        /// </summary>
        public const int ThermalSensorTemperatureCount = 32;

        /// <summary>
        /// Carries the deprecated I2C speed value exchanged with the native API.
        /// </summary>
        private const uint DeprecatedI2CSpeed = 0xFFFF;

        /// <summary>
        /// Synchronizes access to state shared by concurrent operations.
        /// </summary>
        private static readonly object SyncRoot      = new();

        /// <summary>
        /// Synchronizes access to state shared by concurrent operations.
        /// </summary>
        private static readonly object s_i2CSyncRoot = new();

        /// <summary>
        /// Carries the available value exchanged with the native API.
        /// </summary>
        private static bool                            _available;

        /// <summary>
        /// Carries the initialized value exchanged with the native API.
        /// </summary>
        private static bool                            _initialized;

        /// <summary>
        /// Stores whether NVAPI initialization completed and therefore requires a matching unload.
        /// </summary>
        private static bool                            _nativeInitialized;

        /// <summary>
        /// Stores whether rediscovery must rebuild the process-wide NVAPI session.
        /// </summary>
        private static bool                            _resetRequired;

        /// <summary>
        /// Identifies the current process-wide NVAPI session generation.
        /// </summary>
        private static int                             _generation;

        /// <summary>
        /// Carries the explicitly loaded NVAPI module handle.
        /// </summary>
        private static IntPtr                          _libraryHandle;

        /// <summary>
        /// Carries the NVAPI query-interface export used to resolve versioned entry points.
        /// </summary>
        private static NvidiaGpuQueryInterfaceDelegate          _queryInterface;

        /// <summary>
        /// Carries the initialize value exchanged with the native API.
        /// </summary>
        private static NvidiaGpuInitializeDelegate              _initialize;

        /// <summary>
        /// Carries the unload value exchanged with the native API.
        /// </summary>
        private static NvidiaGpuUnloadDelegate                  _unload;

        /// <summary>
        /// Carries the enum physical gpus value exchanged with the native API.
        /// </summary>
        private static NvidiaGpuEnumPhysicalGpusDelegate        _enumPhysicalGpus;

        /// <summary>
        /// Carries the get full name value exchanged with the native API.
        /// </summary>
        private static NvidiaGpuGetFullNameDelegate             _getFullName;

        /// <summary>
        /// Carries the get architecture info value exchanged with the native API.
        /// </summary>
        private static NvidiaGpuGetArchitectureInfoDelegate     _getArchitectureInfo;

        /// <summary>
        /// Carries the get PCI identifiers value exchanged with the native API.
        /// </summary>
        private static NvidiaGpuGetPciIdentifiersDelegate       _getPciIdentifiers;

        /// <summary>
        /// Carries the get bus ID value exchanged with the native API.
        /// </summary>
        private static NvidiaGpuGetBusIDDelegate                _getBusID;

        /// <summary>
        /// Stores the known get thermal settings entries used by this component.
        /// </summary>
        private static NvidiaGpuGetThermalSettingsDelegate      _getThermalSettings;

        /// <summary>
        /// Carries the get thermal sensors value exchanged with the native API.
        /// </summary>
        private static NvidiaGpuGetThermalSensorsDelegate       _getThermalSensors;

        /// <summary>
        /// Carries the get all clock frequencies value exchanged with the native API.
        /// </summary>
        private static NvidiaGpuGetAllClockFrequenciesDelegate  _getAllClockFrequencies;

        /// <summary>
        /// Carries the measure clock counter value exchanged with the native API.
        /// </summary>
        private static NvidiaGpuMeasureClockCounterDelegate     _measureClockCounter;

        /// <summary>
        /// Carries the get tach reading value exchanged with the native API.
        /// </summary>
        private static NvidiaGpuGetTachReadingDelegate          _getTachReading;

        /// <summary>
        /// Carries the get fan coolers status value exchanged with the native API.
        /// </summary>
        private static NvidiaGpuGetFanCoolersStatusDelegate     _getFanCoolersStatus;

        /// <summary>
        /// Stores the known get cooler settings entries used by this component.
        /// </summary>
        private static NvidiaGpuGetCoolerSettingsDelegate       _getCoolerSettings;

        /// <summary>
        /// Carries the get dynamic pstates info ex value exchanged with the native API.
        /// </summary>
        private static NvidiaGpuGetDynamicPstatesInfoExDelegate _getDynamicPstatesInfoEx;

        /// <summary>
        /// Carries the get usages value exchanged with the native API.
        /// </summary>
        private static NvidiaGpuGetUsagesDelegate               _getUsages;

        /// <summary>
        /// Carries the get power topology value exchanged with the native API.
        /// </summary>
        private static NvidiaGpuGetPowerTopologyDelegate        _getPowerTopology;

        /// <summary>
        /// Reads the available GPU power-policy domains.
        /// </summary>
        private static NvidiaGpuGetPowerPolicyInfoDelegate      _getPowerPolicyInfo;

        /// <summary>
        /// Reads measurements for selected GPU power-policy domains.
        /// </summary>
        private static NvidiaGpuGetPowerPolicyMeasurementsDelegate _getPowerPolicyMeasurements;

        /// <summary>
        /// Reads the GPU power-monitor channel definitions.
        /// </summary>
        private static NvidiaGpuGetTelemetryDelegate _getPowerMonitorInfo;

        /// <summary>
        /// Reads measurements from the supported GPU power-monitor channels.
        /// </summary>
        private static NvidiaGpuGetTelemetryDelegate _getPowerMonitorStatus;

        /// <summary>
        /// Reads the GPU's active thermal policies.
        /// </summary>
        private static NvidiaGpuGetTelemetryDelegate _getThermalPolicyStatus;

        /// <summary>
        /// Carries the get memory info ex value exchanged with the native API.
        /// </summary>
        private static NvidiaGpuGetMemoryInfoExDelegate         _getMemoryInfoEx;

        /// <summary>
        /// Carries the get volt rails status value exchanged with the native API.
        /// </summary>
        private static NvidiaGpuGetVoltRailsStatusDelegate      _getVoltRailsStatus;

        /// <summary>
        /// Stores the known set cooler levels entries used by this component.
        /// </summary>
        private static NvidiaGpuSetCoolerLevelsDelegate         _setCoolerLevels;

        /// <summary>
        /// Carries the get fan coolers control value exchanged with the native API.
        /// </summary>
        private static NvidiaGpuGetFanCoolersControlDelegate    _getFanCoolersControl;

        /// <summary>
        /// Stores the known set fan coolers control entries used by this component.
        /// </summary>
        private static NvidiaGpuSetFanCoolersControlDelegate    _setFanCoolersControl;

        /// <summary>
        /// Carries the I2C read value exchanged with the native API.
        /// </summary>
        private static NvidiaGpuI2CReadDelegate                 _i2CRead;

        /// <summary>
        /// Carries the I2C read ex value exchanged with the native API.
        /// </summary>
        private static NvidiaGpuI2CReadExDelegate               _i2CReadEx;

        #endregion

        #region Properties

        /// <summary>
        /// Gets whether both power-policy queries are available in the loaded driver API.
        /// </summary>
        internal static bool HasPowerPolicyQueries
        {
            get
            {
                lock (SyncRoot)
                {
                    return _getPowerPolicyInfo != null && _getPowerPolicyMeasurements != null;
                }
            }
        }

        /// <summary>
        /// Gets the current process-wide NVAPI session generation.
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
            // Resolve the NVAPI query interface once; initialization failure is cached to avoid repeated DLL loading on refresh.
            lock (SyncRoot)
            {
                if (_initialized)
                {
                    return _available;
                }

                _initialized = true;

                if (!PlatformOperatingSystem.IsWindows())
                {
                    return false;
                }

                try
                {
                    if (NvidiaGpuLibraryLoader.TryLoad(out _libraryHandle))
                    {
                        var queryInterfacePointer = NvidiaGpuLibraryLoader.GetExport(_libraryHandle, "nvapi_QueryInterface");

                        if (queryInterfacePointer != IntPtr.Zero)
                        {
                            _queryInterface = Marshal.GetDelegateForFunctionPointer<NvidiaGpuQueryInterfaceDelegate>(queryInterfacePointer);
                            _initialize     = GetDelegate<NvidiaGpuInitializeDelegate>(0x0150E828);
                            _unload         = GetDelegate<NvidiaGpuUnloadDelegate    >(0xD22BDD7E);

                            if (_initialize != null && _initialize() == NvidiaStatus.Ok)
                            {
                                _nativeInitialized = true;

                                _enumPhysicalGpus           = GetDelegate<NvidiaGpuEnumPhysicalGpusDelegate          >(0xE5AC921F);
                                _getFullName                = GetDelegate<NvidiaGpuGetFullNameDelegate               >(0xCEEE8E9F);
                                _getArchitectureInfo        = GetDelegate<NvidiaGpuGetArchitectureInfoDelegate       >(0xD8265D24);
                                _getPciIdentifiers          = GetDelegate<NvidiaGpuGetPciIdentifiersDelegate         >(0x2DDFB66E);
                                _getBusID                   = GetDelegate<NvidiaGpuGetBusIDDelegate                  >(0x1BE0B8E5);
                                _getThermalSettings         = GetDelegate<NvidiaGpuGetThermalSettingsDelegate        >(0xE3640A56);
                                _getThermalSensors          = GetDelegate<NvidiaGpuGetThermalSensorsDelegate         >(0x65FE3AAD);
                                _getAllClockFrequencies     = GetDelegate<NvidiaGpuGetAllClockFrequenciesDelegate    >(0xDCB616C3);
                                _measureClockCounter        = GetDelegate<NvidiaGpuMeasureClockCounterDelegate       >(0xFB8F61EC);
                                _getTachReading             = GetDelegate<NvidiaGpuGetTachReadingDelegate            >(0x5F608315);
                                _getFanCoolersStatus        = GetDelegate<NvidiaGpuGetFanCoolersStatusDelegate       >(0x35AED5E8);
                                _getCoolerSettings          = GetDelegate<NvidiaGpuGetCoolerSettingsDelegate         >(0xDA141340);
                                _getDynamicPstatesInfoEx    = GetDelegate<NvidiaGpuGetDynamicPstatesInfoExDelegate   >(0x60DED2ED);
                                _getUsages                  = GetDelegate<NvidiaGpuGetUsagesDelegate                 >(0x189A1FDF);
                                _getPowerTopology           = GetDelegate<NvidiaGpuGetPowerTopologyDelegate          >(0x0EDCF624E);
                                _getPowerPolicyInfo         = GetDelegate<NvidiaGpuGetPowerPolicyInfoDelegate        >(0x67F31384);
                                _getPowerPolicyMeasurements = GetDelegate<NvidiaGpuGetPowerPolicyMeasurementsDelegate>(0x31B7A4CD);
                                _getPowerMonitorInfo        = GetDelegate<NvidiaGpuGetTelemetryDelegate              >(0xC12EB19E);
                                _getPowerMonitorStatus      = GetDelegate<NvidiaGpuGetTelemetryDelegate              >(0xF40238EF);
                                _getThermalPolicyStatus     = GetDelegate<NvidiaGpuGetTelemetryDelegate              >(0xE9C425A1);
                                _getMemoryInfoEx            = GetDelegate<NvidiaGpuGetMemoryInfoExDelegate           >(0xC0599498);
                                _getVoltRailsStatus         = GetDelegate<NvidiaGpuGetVoltRailsStatusDelegate        >(0x465F9BCF);
                                _setCoolerLevels            = GetDelegate<NvidiaGpuSetCoolerLevelsDelegate           >(0x891FA0AE);
                                _getFanCoolersControl       = GetDelegate<NvidiaGpuGetFanCoolersControlDelegate      >(0x814B209F);
                                _setFanCoolersControl       = GetDelegate<NvidiaGpuSetFanCoolersControlDelegate      >(0xA58971A5);
                                _i2CRead                    = GetDelegate<NvidiaGpuI2CReadDelegate                   >(0x2FDE12C5);
                                _i2CReadEx                  = GetDelegate<NvidiaGpuI2CReadExDelegate                 >(0x4D7B0709);

                                _available = _enumPhysicalGpus != null;
                            }
                        }
                    }
                }
                catch
                {
                    _available = false;
                }

                if (!_available)
                {
                    // Cache failure until rediscovery, but do not pin a partial/failed NVAPI DLL mapping.
                    TryReleaseSessionResources(true);
                    _initialized   = true;
                    _resetRequired = true;
                }

                return _available;
            }
        }

        /// <summary>
        /// Enters the process-wide NVAPI session lock for a complete handle-bound reader operation.
        /// </summary>
        internal static void EnterSession()
        {
            Monitor.Enter(SyncRoot);
        }

        /// <summary>
        /// Exits the process-wide NVAPI session lock.
        /// </summary>
        internal static void ExitSession()
        {
            Monitor.Exit(SyncRoot);
        }

        /// <summary>
        /// Resets a failed NVAPI session at the monitor's serialized rediscovery boundary.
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

                if (!TryReleaseSessionResources(true))
                {
                    return false;
                }

                _available         = false;
                _initialized       = false;
                _nativeInitialized = false;
                _resetRequired     = false;
                _generation++;

                return true;
            }
        }

        /// <summary>
        /// Processes enum physical gpus for the NVIDIA GPU native methods component.
        /// </summary>
        /// <param name="handles">When this method returns, contains the handles result.</param>
        /// <param name="gpuCount">When this method returns, contains the GPU count result.</param>
        /// <returns>The value produced by enum physical gpus.</returns>
        public static NvidiaStatus EnumPhysicalGpus(out NvidiaPhysicalGpuHandle[] handles, out int gpuCount)
        {
            handles  = new NvidiaPhysicalGpuHandle[MaxPhysicalGpus];
            gpuCount = 0;

            lock (SyncRoot)
            {
                return _enumPhysicalGpus != null
                     ? _enumPhysicalGpus(handles, out gpuCount)
                     : NvidiaStatus.FunctionNotFound;
            }
        }

        /// <summary>
        /// Retrieves all clock frequencies.
        /// </summary>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="version">The version used by the operation.</param>
        /// <param name="clockFrequencies">When this method returns, contains the clock frequencies result.</param>
        /// <returns>The requested all clock frequencies.</returns>
        public static NvidiaStatus GetAllClockFrequencies(
            NvidiaPhysicalGpuHandle handle,
            int version,
            out NvidiaGpuClockFrequencies clockFrequencies)
        {
            clockFrequencies = new NvidiaGpuClockFrequencies
            {
                Version = (uint)MakeVersion<NvidiaGpuClockFrequencies>(version),
                Clocks  = new NvidiaGpuClockFrequenciesDomain[MaxGpuClockDomains],
            };

            lock (SyncRoot)
            {
                return _getAllClockFrequencies != null
                     ? _getAllClockFrequencies(handle, ref clockFrequencies)
                     : NvidiaStatus.FunctionNotFound;
            }
        }

        /// <summary>
        /// Retrieves bus ID.
        /// </summary>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="busID">When this method returns, contains the bus ID result.</param>
        /// <returns>The requested bus ID.</returns>
        public static NvidiaStatus GetBusID(NvidiaPhysicalGpuHandle handle, out uint busID)
        {
            busID = 0;

            lock (SyncRoot)
            {
                return _getBusID != null
                     ? _getBusID(handle, out busID)
                     : NvidiaStatus.FunctionNotFound;
            }
        }

        /// <summary>
        /// Measures clock counter.
        /// </summary>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="measurement">The measurement used by the operation.</param>
        /// <returns>The measured clock counter value.</returns>
        public static NvidiaStatus MeasureClockCounter(
            NvidiaPhysicalGpuHandle handle,
            ref NvidiaClockCounterMeasurement measurement)
        {
            lock (SyncRoot)
            {
                return _measureClockCounter != null
                     ? _measureClockCounter(handle, ref measurement)
                     : NvidiaStatus.FunctionNotFound;
            }
        }

        /// <summary>
        /// Retrieves architecture info.
        /// </summary>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="architectureInfo">When this method returns, contains the architecture info result.</param>
        /// <returns>The requested architecture info.</returns>
        public static NvidiaStatus GetArchitectureInfo(
            NvidiaPhysicalGpuHandle handle,
            out NvidiaGpuArchitectureInfo architectureInfo)
        {
            architectureInfo = new NvidiaGpuArchitectureInfo
            {
                Version = (uint)MakeVersion<NvidiaGpuArchitectureInfo>(2),
            };

            lock (SyncRoot)
            {
                return _getArchitectureInfo != null
                     ? _getArchitectureInfo(handle, ref architectureInfo)
                     : NvidiaStatus.FunctionNotFound;
            }
        }

        /// <summary>
        /// Retrieves cooler settings.
        /// </summary>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="coolerSettings">When this method returns, contains the cooler settings result.</param>
        /// <returns>The requested cooler settings.</returns>
        public static NvidiaStatus GetCoolerSettings(
            NvidiaPhysicalGpuHandle handle,
            out NvidiaCoolerSettings coolerSettings)
        {
            coolerSettings = new NvidiaCoolerSettings
            {
                Version = (uint)MakeVersion<NvidiaCoolerSettings>(2),
                Cooler  = new NvidiaCooler[20],
            };

            lock (SyncRoot)
            {
                return _getCoolerSettings != null
                     ? _getCoolerSettings(handle, NvidiaCoolerTarget.All, ref coolerSettings)
                     : NvidiaStatus.FunctionNotFound;
            }
        }

        /// <summary>
        /// Retrieves dynamic pstates info ex.
        /// </summary>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="pStates">When this method returns, contains the p states result.</param>
        /// <returns>The requested dynamic pstates info ex.</returns>
        public static NvidiaStatus GetDynamicPstatesInfoEx(
            NvidiaPhysicalGpuHandle handle,
            out NvidiaDynamicPStatesInfo pStates)
        {
            pStates = new NvidiaDynamicPStatesInfo
            {
                Version      = (uint)MakeVersion<NvidiaDynamicPStatesInfo>(1),
                Utilizations = new NvidiaDynamicPState[MaxGpuUsages],
            };

            lock (SyncRoot)
            {
                return _getDynamicPstatesInfoEx != null
                     ? _getDynamicPstatesInfoEx(handle, ref pStates)
                     : NvidiaStatus.FunctionNotFound;
            }
        }

        /// <summary>
        /// Retrieves fan coolers status.
        /// </summary>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="fanCoolersStatus">When this method returns, contains the fan coolers status result.</param>
        /// <returns>The requested fan coolers status.</returns>
        public static NvidiaStatus GetFanCoolersStatus(
            NvidiaPhysicalGpuHandle handle,
            out NvidiaFanCoolersStatus fanCoolersStatus)
        {
            fanCoolersStatus = new NvidiaFanCoolersStatus
            {
                Version = (uint)MakeVersion<NvidiaFanCoolersStatus>(1),
                Items   = new NvidiaFanCoolersStatusItem[MaxFanCoolers],
            };

            lock (SyncRoot)
            {
                return _getFanCoolersStatus != null
                     ? _getFanCoolersStatus(handle, ref fanCoolersStatus)
                     : NvidiaStatus.FunctionNotFound;
            }
        }

        /// <summary>
        /// Retrieves fan coolers control.
        /// </summary>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="fanCoolerControl">When this method returns, contains the fan cooler control result.</param>
        /// <returns>The requested fan coolers control.</returns>
        public static NvidiaStatus GetFanCoolersControl(
            NvidiaPhysicalGpuHandle handle,
            out NvidiaFanCoolerControl fanCoolerControl)
        {
            fanCoolerControl = CreateFanCoolerControl();

            lock (SyncRoot)
            {
                return _getFanCoolersControl != null
                     ? _getFanCoolersControl(handle, ref fanCoolerControl)
                     : NvidiaStatus.FunctionNotFound;
            }
        }

        /// <summary>
        /// Retrieves full name.
        /// </summary>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="name">When this method returns, contains the name result.</param>
        /// <returns>The requested full name.</returns>
        public static NvidiaStatus GetFullName(NvidiaPhysicalGpuHandle handle, out string name)
        {
            var builder = new StringBuilder(ShortStringMax);

            NvidiaStatus status;

            lock (SyncRoot)
            {
                status = _getFullName != null
                    ? _getFullName(handle, builder)
                    : NvidiaStatus.FunctionNotFound;
            }

            name = builder.ToString();

            return status;
        }

        /// <summary>
        /// Retrieves memory info ex.
        /// </summary>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="memoryInfo">When this method returns, contains the memory info result.</param>
        /// <returns>The requested memory info ex.</returns>
        public static NvidiaStatus GetMemoryInfoEx(NvidiaPhysicalGpuHandle handle, out NvidiaMemoryInfoEx memoryInfo)
        {
            memoryInfo = new NvidiaMemoryInfoEx
            {
                Version = (uint)MakeVersion<NvidiaMemoryInfoEx>(1),
            };

            lock (SyncRoot)
            {
                return _getMemoryInfoEx != null
                     ? _getMemoryInfoEx(handle, ref memoryInfo)
                     : NvidiaStatus.FunctionNotFound;
            }
        }

        /// <summary>
        /// Retrieves PCI identifiers.
        /// </summary>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="deviceID">When this method returns, contains the device ID result.</param>
        /// <param name="subsystemID">When this method returns, contains the subsystem ID result.</param>
        /// <param name="revisionID">When this method returns, contains the revision ID result.</param>
        /// <param name="externalDeviceID">When this method returns, contains the external device ID result.</param>
        /// <returns>The requested PCI identifiers.</returns>
        public static NvidiaStatus GetPciIdentifiers(
            NvidiaPhysicalGpuHandle handle,
            out uint deviceID,
            out uint subsystemID,
            out uint revisionID,
            out uint externalDeviceID)
        {
            deviceID         = 0;
            subsystemID      = 0;
            revisionID       = 0;
            externalDeviceID = 0;

            lock (SyncRoot)
            {
                return _getPciIdentifiers != null
                     ? _getPciIdentifiers(handle, out deviceID, out subsystemID, out revisionID, out externalDeviceID)
                     : NvidiaStatus.FunctionNotFound;
            }
        }

        /// <summary>
        /// Retrieves power topology.
        /// </summary>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="powerTopology">When this method returns, contains the power topology result.</param>
        /// <returns>The requested power topology.</returns>
        public static NvidiaStatus GetPowerTopology(NvidiaPhysicalGpuHandle handle, out NvidiaPowerTopology powerTopology)
        {
            powerTopology = new NvidiaPowerTopology
            {
                Version = MakeVersion<NvidiaPowerTopology>(1),
                Entries = new NvidiaPowerTopologyEntry[MaxPowerTopologies],
            };

            lock (SyncRoot)
            {
                return _getPowerTopology != null
                     ? _getPowerTopology(handle, ref powerTopology)
                     : NvidiaStatus.FunctionNotFound;
            }
        }

        /// <summary>
        /// Retrieves the available power-policy domains.
        /// </summary>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="info">The input and output policy-information buffer.</param>
        /// <returns>The native query status.</returns>
        public static NvidiaStatus GetPowerPolicyInfo(NvidiaPhysicalGpuHandle handle, byte[] info)
        {
            lock (SyncRoot)
            {
                return _getPowerPolicyInfo != null
                     ? _getPowerPolicyInfo(handle, info)
                     : NvidiaStatus.FunctionNotFound;
            }
        }

        /// <summary>
        /// Retrieves measurements for selected power-policy domains.
        /// </summary>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="measurements">The input and output measurement buffer.</param>
        /// <returns>The native query status.</returns>
        public static NvidiaStatus GetPowerPolicyMeasurements(NvidiaPhysicalGpuHandle handle, byte[] measurements)
        {
            lock (SyncRoot)
            {
                return _getPowerPolicyMeasurements != null
                     ? _getPowerPolicyMeasurements(handle, measurements)
                     : NvidiaStatus.FunctionNotFound;
            }
        }

        /// <summary>
        /// Retrieves the GPU power-monitor channel definitions.
        /// </summary>
        /// <param name="handle">The native GPU handle.</param>
        /// <param name="packet">The versioned power-monitor information buffer.</param>
        /// <returns>The native query status.</returns>
        public static NvidiaStatus GetPowerMonitorInfo(NvidiaPhysicalGpuHandle handle, byte[] packet)
        {
            lock (SyncRoot)
            {
                return _getPowerMonitorInfo?.Invoke(handle, packet) ?? NvidiaStatus.FunctionNotFound;
            }
        }

        /// <summary>
        /// Retrieves measurements for the requested GPU power-monitor channels.
        /// </summary>
        /// <param name="handle">The native GPU handle.</param>
        /// <param name="packet">The versioned power-monitor measurement buffer.</param>
        /// <returns>The native query status.</returns>
        public static NvidiaStatus GetPowerMonitorStatus(NvidiaPhysicalGpuHandle handle, byte[] packet)
        {
            lock (SyncRoot)
            {
                return _getPowerMonitorStatus?.Invoke(handle, packet) ?? NvidiaStatus.FunctionNotFound;
            }
        }

        /// <summary>
        /// Retrieves the GPU's active thermal policies.
        /// </summary>
        /// <param name="handle">The native GPU handle.</param>
        /// <param name="packet">The versioned thermal policy buffer.</param>
        /// <returns>The native query status.</returns>
        public static NvidiaStatus GetThermalPolicyStatus(NvidiaPhysicalGpuHandle handle, byte[] packet)
        {
            lock (SyncRoot)
            {
                return _getThermalPolicyStatus?.Invoke(handle, packet) ?? NvidiaStatus.FunctionNotFound;
            }
        }

        /// <summary>
        /// Retrieves tach reading.
        /// </summary>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="rpm">When this method returns, contains the RPM result.</param>
        /// <returns>The requested tach reading.</returns>
        public static NvidiaStatus GetTachReading(NvidiaPhysicalGpuHandle handle, out int rpm)
        {
            rpm = 0;

            lock (SyncRoot)
            {
                return _getTachReading != null
                     ? _getTachReading(handle, out rpm)
                     : NvidiaStatus.FunctionNotFound;
            }
        }

        /// <summary>
        /// Retrieves thermal sensors.
        /// </summary>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="mask">The mask used by the operation.</param>
        /// <param name="thermalSensors">When this method returns, contains the thermal sensors result.</param>
        /// <returns>The requested thermal sensors.</returns>
        public static NvidiaStatus GetThermalSensors(
            NvidiaPhysicalGpuHandle handle,
            uint mask,
            out NvidiaThermalSensors thermalSensors)
        {
            thermalSensors = new NvidiaThermalSensors
            {
                Version      = (uint)MakeVersion<NvidiaThermalSensors>(2),
                Mask         = mask,
                Reserved     = new int[ThermalSensorReservedCount],
                Temperatures = new int[ThermalSensorTemperatureCount],
            };

            lock (SyncRoot)
            {
                return _getThermalSensors != null
                     ? _getThermalSensors(handle, ref thermalSensors)
                     : NvidiaStatus.FunctionNotFound;
            }
        }

        /// <summary>
        /// Retrieves thermal settings.
        /// </summary>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="thermalSettings">When this method returns, contains the thermal settings result.</param>
        /// <returns>The requested thermal settings.</returns>
        public static NvidiaStatus GetThermalSettings(
            NvidiaPhysicalGpuHandle handle,
            out NvidiaThermalSettings thermalSettings)
        {
            thermalSettings = new NvidiaThermalSettings
            {
                Version = (uint)MakeVersion<NvidiaThermalSettings>(2),
                Sensor  = new NvidiaThermalSensor[MaxThermalSensors],
            };

            lock (SyncRoot)
            {
                return _getThermalSettings != null
                     ? _getThermalSettings(handle, (int)NvidiaThermalTarget.All, ref thermalSettings)
                     : NvidiaStatus.FunctionNotFound;
            }
        }

        /// <summary>
        /// Retrieves usages.
        /// </summary>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="usages">When this method returns, contains the usages result.</param>
        /// <returns>The requested usages.</returns>
        public static NvidiaStatus GetUsages(NvidiaPhysicalGpuHandle handle, out NvidiaUsages usages)
        {
            usages = new NvidiaUsages
            {
                Version = (uint)MakeVersion<NvidiaUsages>(1),
                Entries = new NvidiaUsagesEntry[MaxGpuUsages],
            };

            lock (SyncRoot)
            {
                return _getUsages != null
                     ? _getUsages(handle, ref usages)
                     : NvidiaStatus.FunctionNotFound;
            }
        }

        /// <summary>
        /// Retrieves volt rails status.
        /// </summary>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="status">When this method returns, contains the status result.</param>
        /// <returns>The requested volt rails status.</returns>
        public static NvidiaStatus GetVoltRailsStatus(NvidiaPhysicalGpuHandle handle, out NvidiaVoltRailsStatus status)
        {
            status = new NvidiaVoltRailsStatus
            {
                Version = (uint)MakeVersion<NvidiaVoltRailsStatus>(1),
            };

            lock (SyncRoot)
            {
                return _getVoltRailsStatus != null
                     ? _getVoltRailsStatus(handle, ref status)
                     : NvidiaStatus.FunctionNotFound;
            }
        }

        /// <summary>
        /// Determines whether cooler level write.
        /// </summary>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        public static bool HasCoolerLevelWrite()
        {
            lock (SyncRoot)
            {
                return EnsureInitialized()
                    && _setCoolerLevels != null;
            }
        }

        /// <summary>
        /// Determines whether fan cooler control write.
        /// </summary>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        public static bool HasFanCoolerControlWrite()
        {
            lock (SyncRoot)
            {
                return EnsureInitialized()
                    && _getFanCoolersControl != null
                    && _setFanCoolersControl != null;
            }
        }

        /// <summary>
        /// Determines whether ok.
        /// </summary>
        /// <param name="status">The status used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        public static bool IsOk(NvidiaStatus status)
        {
            if (status == NvidiaStatus.LibraryNotFound
             || status == NvidiaStatus.ApiNotInitialized
             || status == NvidiaStatus.NvidiaDeviceNotFound
             || status == NvidiaStatus.InvalidHandle
             || status == NvidiaStatus.HandleInvalidated
             || status == NvidiaStatus.DriverNotRunning
             || status == NvidiaStatus.DriverReloadRequired
             || status == NvidiaStatus.DriverReloadInProgress
             || status == NvidiaStatus.FailedToLoadFromDriverStore)
            {
                lock (SyncRoot)
                {
                    _resetRequired = true;
                }
            }

            return status == NvidiaStatus.Ok;
        }

        /// <summary>
        /// Reads I2C byte from the underlying device or platform.
        /// </summary>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="route">The route used by the operation.</param>
        /// <param name="deviceAddress">The device address involved in the operation.</param>
        /// <param name="registerAddress">The register address used by the operation.</param>
        /// <param name="value">When this method returns, contains the value result.</param>
        /// <returns>The I2C byte value read from the underlying device or platform.</returns>
        public static NvidiaStatus ReadI2CByte(
            NvidiaPhysicalGpuHandle handle,
            byte route,
            byte deviceAddress,
            byte registerAddress,
            out byte value)
        {
            lock (SyncRoot)
            {
                return ReadI2CByteCore(handle, route, deviceAddress, registerAddress, out value);
            }
        }

        /// <summary>
        /// Reads an I2C byte while the caller holds the process-wide NVAPI session lock.
        /// </summary>
        private static NvidiaStatus ReadI2CByteCore(
            NvidiaPhysicalGpuHandle handle,
            byte route,
            byte deviceAddress,
            byte registerAddress,
            out byte value)
        {
            value = 0;

            if (route > 4
             || _i2CReadEx == null && _i2CRead == null)
            {
                return NvidiaStatus.FunctionNotFound;
            }

            var      registerBuffer = new[] { registerAddress };

            var      dataBuffer     = new byte[1];
            GCHandle registerHandle = default;
            GCHandle dataHandle     = default;

            // NVAPI expects pointers that remain stable for the complete native call, so both managed buffers must stay
            // pinned until the selected I2C entry point returns.
            try
            {
                registerHandle = GCHandle.Alloc(registerBuffer, GCHandleType.Pinned);
                dataHandle     = GCHandle.Alloc(dataBuffer    , GCHandleType.Pinned);

                var info = CreateI2CInfo(
                    route,
                    deviceAddress,
                    registerHandle.AddrOfPinnedObject(),
                    dataHandle.AddrOfPinnedObject());

                // Serialize transactions because NVAPI routes all of these calls through the same physical GPU bus.
                // Interleaved requests can otherwise change the selected port while another read is still in progress.
                lock (s_i2CSyncRoot)
                {
                    if (_i2CReadEx != null)
                    {
                        uint bytesRead = 0;
                        var  status    = _i2CReadEx(handle, ref info, ref bytesRead);

                        if (IsOk(status))
                        {
                            value = dataBuffer[0];

                            return status;
                        }
                    }

                    // Older driver branches expose only the original entry point. Use it as a compatibility fallback
                    // when the extended call is absent or rejects the request.
                    if (_i2CRead != null)
                    {
                        var status = _i2CRead(handle, ref info);

                        if (IsOk(status))
                        {
                            value = dataBuffer[0];
                        }

                        return status;
                    }
                }

                return NvidiaStatus.FunctionNotFound;
            }
            finally
            {
                if (dataHandle.IsAllocated)
                {
                    dataHandle.Free();
                }

                if (registerHandle.IsAllocated)
                {
                    registerHandle.Free();
                }
            }
        }

        /// <summary>
        /// Updates cooler level.
        /// </summary>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="coolerIndex">The cooler index used by the operation.</param>
        /// <param name="level">The level used by the operation.</param>
        /// <param name="policy">The policy used by the operation.</param>
        /// <returns>The value produced by set cooler level.</returns>
        public static NvidiaStatus SetCoolerLevel(
            NvidiaPhysicalGpuHandle handle,
            uint coolerIndex,
            int level,
            NvidiaCoolerPolicy policy)
        {
            // NVAPI accepts an array-shaped structure even for one cooler. Only the first entry is consumed here.
            var coolerLevels = new NvidiaCoolerLevels
            {
                Version = (uint)MakeVersion<NvidiaCoolerLevels>(1),
                Levels  = new NvidiaCoolerLevel[20],
            };

            coolerLevels.Levels[0] = new NvidiaCoolerLevel
            {
                Level  = level,
                Policy = policy,
            };

            lock (SyncRoot)
            {
                return _setCoolerLevels != null
                     ? _setCoolerLevels(handle, coolerIndex, ref coolerLevels)
                     : NvidiaStatus.FunctionNotFound;
            }
        }

        /// <summary>
        /// Updates fan coolers control.
        /// </summary>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="fanCoolerControl">The fan cooler control used by the operation.</param>
        /// <returns>The value produced by set fan coolers control.</returns>
        public static NvidiaStatus SetFanCoolersControl(
            NvidiaPhysicalGpuHandle handle,
            ref NvidiaFanCoolerControl fanCoolerControl)
        {
            // Callers may provide a structure obtained from a different NVAPI version. Restore all fixed arrays before
            // native marshalling so a missing reserved buffer cannot corrupt the call layout.
            EnsureFanCoolerControlArrays(ref fanCoolerControl);

            lock (SyncRoot)
            {
                return _setFanCoolersControl != null
                     ? _setFanCoolersControl(handle, ref fanCoolerControl)
                     : NvidiaStatus.FunctionNotFound;
            }
        }

        #endregion

        #region Internal

        /// <summary>
        /// Creates I2C info.
        /// </summary>
        /// <param name="route">The route used by the operation.</param>
        /// <param name="deviceAddress">The device address involved in the operation.</param>
        /// <param name="registerAddress">The register address used by the operation.</param>
        /// <param name="data">The raw data to process.</param>
        /// <returns>A new I2C info instance.</returns>
        internal static NvidiaGpuI2CInfo CreateI2CInfo(byte route, byte deviceAddress, IntPtr registerAddress, IntPtr data)
        {
            bool usePortID = route == 4;
            int  version   = usePortID ? 3 : 1;

            // Version 1 ends before the later speed and port fields. Route 4 needs the complete version 3 layout because
            // it addresses an explicit port instead of one of the display-mask DDC routes.
            int size = usePortID
                ? Marshal.SizeOf<NvidiaGpuI2CInfo>()
                : Marshal.OffsetOf<NvidiaGpuI2CInfo>(nameof(NvidiaGpuI2CInfo.SpeedKHz)).ToInt32();

            return new NvidiaGpuI2CInfo
            {
                Version             = (uint)(size | version << 16),
                DisplayMask         = route <= 2 ? 1u << route : 0,
                IsDdcPort           = route <= 2 ? (byte)1 : (byte)0,
                DeviceAddress       = (byte)(deviceAddress << 1),
                RegisterAddress     = registerAddress,
                RegisterAddressSize = 1,
                Data                = data,
                Size                = 1,
                Speed               = usePortID ? DeprecatedI2CSpeed : 40,
                PortID              = usePortID ? (byte)1 : (byte)0,
                IsPortIDSet         = usePortID ? 1u : 0,
            };
        }

        #endregion

        #region Private

        /// <summary>
        /// Clears every delegate rooted in the current NVAPI session.
        /// </summary>
        private static void ClearDelegates()
        {
            _queryInterface             = null;
            _initialize                 = null;
            _unload                     = null;
            _enumPhysicalGpus           = null;
            _getFullName                = null;
            _getArchitectureInfo        = null;
            _getPciIdentifiers          = null;
            _getBusID                   = null;
            _getThermalSettings         = null;
            _getThermalSensors          = null;
            _getAllClockFrequencies     = null;
            _measureClockCounter        = null;
            _getTachReading             = null;
            _getFanCoolersStatus        = null;
            _getCoolerSettings          = null;
            _getDynamicPstatesInfoEx    = null;
            _getUsages                  = null;
            _getPowerTopology           = null;
            _getPowerPolicyInfo         = null;
            _getPowerPolicyMeasurements = null;
            _getPowerMonitorInfo        = null;
            _getPowerMonitorStatus      = null;
            _getThermalPolicyStatus     = null;
            _getMemoryInfoEx            = null;
            _getVoltRailsStatus         = null;
            _setCoolerLevels            = null;
            _getFanCoolersControl       = null;
            _setFanCoolersControl       = null;
            _i2CRead                    = null;
            _i2CReadEx                  = null;
        }

        /// <summary>
        /// Attempts to release the current NVAPI session and its explicitly loaded module.
        /// </summary>
        /// <param name="invokeUnload">Whether to balance a successful NVAPI initialization.</param>
        /// <returns><see langword="true"/> when the session can be released; otherwise, <see langword="false"/>.</returns>
        private static bool TryReleaseSessionResources(bool invokeUnload)
        {
            if (invokeUnload && _nativeInitialized)
            {
                if (_unload == null)
                {
                    return false;
                }

                try
                {
                    if (_unload() == NvidiaStatus.ApiInUse)
                    {
                        // An in-flight external NVAPI consumer is outside this library's lock. Keep the current
                        // generation intact and retry at the next serialized rediscovery instead of unbalancing
                        // NVAPI's process-wide initialize/unload lifecycle.
                        return false;
                    }
                }
                catch
                {
                }
            }

            _nativeInitialized = false;
            _available         = false;

            ClearDelegates();

            var libraryHandle = _libraryHandle;

            _libraryHandle = IntPtr.Zero;

            NvidiaGpuLibraryLoader.TryUnload(libraryHandle);

            return true;
        }

        /// <summary>
        /// Creates fan cooler control.
        /// </summary>
        /// <returns>A new fan cooler control instance.</returns>
        private static NvidiaFanCoolerControl CreateFanCoolerControl()
        {
            var control = new NvidiaFanCoolerControl
            {
                Version  = (uint)MakeVersion<NvidiaFanCoolerControl>(1),
                Reserved = new uint[8],
                Items    = new NvidiaFanCoolerControlItem[MaxFanCoolers],
            };

            EnsureFanCoolerControlArrays(ref control);

            return control;
        }

        /// <summary>
        /// Ensures fan cooler control arrays.
        /// </summary>
        /// <param name="control">The control used by the operation.</param>
        private static void EnsureFanCoolerControlArrays(ref NvidiaFanCoolerControl control)
        {
            control.Reserved ??= new uint[8];
            control.Items    ??= new NvidiaFanCoolerControlItem[MaxFanCoolers];

            for (int i = 0; i < control.Items.Length; i++)
            {
                control.Items[i].Reserved ??= new uint[8];
            }
        }

        /// <summary>
        /// Retrieves delegate.
        /// </summary>
        /// <typeparam name="T">The T type.</typeparam>
        /// <param name="id">The stable identifier associated with the target object.</param>
        /// <returns>The requested delegate.</returns>
        private static T GetDelegate<T>(uint id)
            where T : class
        {
            var pointer = _queryInterface != null
                ? _queryInterface(id)
                : IntPtr.Zero;

            return pointer != IntPtr.Zero
                 ? Marshal.GetDelegateForFunctionPointer<T>(pointer)
                 : null;
        }

        /// <summary>
        /// Processes make version for the NVIDIA GPU native methods component.
        /// </summary>
        /// <typeparam name="T">The T type.</typeparam>
        /// <param name="version">The version used by the operation.</param>
        /// <returns>The value produced by make version.</returns>
        private static int MakeVersion<T>(int version)
        {
            return Marshal.SizeOf<T>() | (version << 16);
        }

        #endregion
    }
}
