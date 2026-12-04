// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.GPU.Interop.Intel.Enums;
using BlackSharp.Hardware.GPU.Interop.Intel.Structures;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;

using static BlackSharp.Hardware.GPU.Interop.Intel.Delegates.IntelGpuSystemManagementDelegates;

namespace BlackSharp.Hardware.GPU.Interop.Intel
{
    /// <summary>
    /// Provides the Intel GPU system management native methods implementation used by the hardware monitoring system.
    /// </summary>
    [ExcludeFromCodeCoverage]
    internal static class IntelGpuSystemManagementNativeMethods
    {
        #region Fields

        /// <summary>
        /// Carries the max components value exchanged with the native API.
        /// </summary>
        public const int MaxComponents = 64;

        /// <summary>
        /// Carries the max devices value exchanged with the native API.
        /// </summary>
        public const int MaxDevices    = 64;

        /// <summary>
        /// Carries the max drivers value exchanged with the native API.
        /// </summary>
        public const int MaxDrivers    = 16;

        /// <summary>
        /// Carries the library name value exchanged with the native API.
        /// </summary>
        const string LibraryName = "ze_loader.dll";

        /// <summary>
        /// Synchronizes access to state shared by concurrent operations.
        /// </summary>
        private static readonly object SyncRoot = new();

        /// <summary>
        /// Carries the available value exchanged with the native API.
        /// </summary>
        private static bool _available;

        /// <summary>
        /// Carries the initialized value exchanged with the native API.
        /// </summary>
        private static bool _initialized;

        #endregion

        #region Public

        /// <summary>
        /// Initializes Level Zero Sysman once and caches the result.
        /// </summary>
        /// <returns>
        /// <see langword="true"/> when Sysman initialization succeeds.
        /// </returns>
        public static bool EnsureInitialized()
        {
            lock (SyncRoot)
            {
                if (_initialized)
                {
                    return _available;
                }

                _initialized = true;

                try
                {
                    _available = IsOk(zesInit(0));

                    return _available;
                }
                catch
                {
                    _available = false;

                    return false;
                }
            }
        }

        /// <summary>
        /// Enumerates device handles from the initialized Sysman drivers.
        /// </summary>
        /// <returns>The collected Sysman device handles, or an empty array when none are available.</returns>
        public static IntPtr[] GetDeviceHandles()
        {
            if (!EnsureInitialized())
            {
                return Array.Empty<IntPtr>();
            }

            try
            {
                uint driverCount = 0;

                // Query the number of available Sysman drivers.
                if (!IsOk(zesDriverGet(ref driverCount, null))
                 || driverCount == 0)
                {
                    return Array.Empty<IntPtr>();
                }

                driverCount = Math.Min(driverCount, MaxDrivers);

                var drivers = new IntPtr[driverCount];

                if (!IsOk(zesDriverGet(ref driverCount, drivers)))
                {
                    return Array.Empty<IntPtr>();
                }

                var devices = new List<IntPtr>();

                // Collect the device handles returned by each Sysman driver.
                for (int i = 0; i < driverCount && i < drivers.Length; ++i)
                {
                    uint deviceCount = 0;

                    // Query this driver's device count.
                    if (!IsOk(zesDeviceGet(drivers[i], ref deviceCount, null))
                     || deviceCount == 0)
                    {
                        continue;
                    }

                    deviceCount = Math.Min(deviceCount, MaxDevices);

                    var driverDevices = new IntPtr[deviceCount];

                    if (!IsOk(zesDeviceGet(drivers[i], ref deviceCount, driverDevices)))
                    {
                        continue;
                    }

                    devices.AddRange(driverDevices.Take((int)Math.Min(deviceCount, (uint)driverDevices.Length)));
                }

                return devices.ToArray();
            }
            catch
            {
                // Native loader and ABI failures make the optional backend unavailable to callers.
                return Array.Empty<IntPtr>();
            }
        }

        /// <summary>
        /// Determines whether ok.
        /// </summary>
        /// <param name="result">The result produced by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        public static bool IsOk(IntelSystemManagementResult result)
        {
            return result == IntelSystemManagementResult.Success;
        }

        /// <summary>
        /// Attempts to get device state.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="state">When this method returns, contains the state result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        public static bool TryGetDeviceState(IntPtr device, out IntelSystemManagementDeviceState state)
        {
            state = new IntelSystemManagementDeviceState
            {
                Stype = IntelSystemManagementStructureType.DeviceState,
            };

            try
            {
                return IsOk(zesDeviceGetState(device, ref state));
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// Attempts to get engine activity.
        /// </summary>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="stats">When this method returns, contains the stats result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        public static bool TryGetEngineActivity(IntPtr handle, out IntelSystemManagementEngineStats stats)
        {
            stats = default;

            try
            {
                return IsOk(zesEngineGetActivity(handle, ref stats));
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// Attempts to get engine handles.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="engineHandles">When this method returns, contains the engine handles result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        public static bool TryGetEngineHandles(IntPtr device, out IntelSystemManagementEngineHandleInfo[] engineHandles)
        {
            return TryGetTypedComponentHandles<
                IntelSystemManagementEngineProperties,
                IntelSystemManagementEngineHandleInfo>(
                device,
                zesDeviceEnumEngineGroups,
                TryGetEngineProperties,
                (handle, properties) =>
                    new IntelSystemManagementEngineHandleInfo(handle, properties.Type),
                out engineHandles);
        }

        /// <summary>
        /// Attempts to get fan handles.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="fanHandles">When this method returns, contains the fan handles result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        public static bool TryGetFanHandles(IntPtr device, out IntPtr[] fanHandles)
        {
            fanHandles = GetComponentHandles(device, zesDeviceEnumFans);

            return fanHandles.Length > 0;
        }

        /// <summary>
        /// Attempts to get firmware handles.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="firmwareHandles">When this method returns, contains the firmware handles result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        public static bool TryGetFirmwareHandles(IntPtr device, out IntPtr[] firmwareHandles)
        {
            firmwareHandles = GetComponentHandles(device, zesDeviceEnumFirmwares);

            return firmwareHandles.Length > 0;
        }

        /// <summary>
        /// Attempts to get firmware properties.
        /// </summary>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="properties">When this method returns, contains the properties result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        public static bool TryGetFirmwareProperties(IntPtr handle, out IntelSystemManagementFirmwareProperties properties)
        {
            properties = new IntelSystemManagementFirmwareProperties
            {
                Stype = IntelSystemManagementStructureType.FirmwareProperties,
            };

            try
            {
                return IsOk(zesFirmwareGetProperties(handle, ref properties));
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// Attempts to get fan state.
        /// </summary>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="units">The units used by the operation.</param>
        /// <param name="speed">When this method returns, contains the speed result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        public static bool TryGetFanState(IntPtr handle, IntelSystemManagementFanSpeedUnits units, out int speed)
        {
            speed = -1;

            try
            {
                return IsOk(zesFanGetState(handle, units, ref speed));
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// Attempts to get frequency handles.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="frequencyHandles">When this method returns, contains the frequency handles result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        public static bool TryGetFrequencyHandles(
            IntPtr device,
            out IntelSystemManagementFrequencyHandleInfo[] frequencyHandles)
        {
            return TryGetTypedComponentHandles<
                IntelSystemManagementFrequencyProperties,
                IntelSystemManagementFrequencyHandleInfo>(
                device,
                zesDeviceEnumFrequencyDomains,
                TryGetFrequencyProperties,
                (handle, properties) =>
                    new IntelSystemManagementFrequencyHandleInfo(handle, properties.Type),
                out frequencyHandles);
        }

        /// <summary>
        /// Attempts to get frequency state.
        /// </summary>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="state">When this method returns, contains the state result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        public static bool TryGetFrequencyState(IntPtr handle, out IntelSystemManagementFrequencyState state)
        {
            state = new IntelSystemManagementFrequencyState
            {
                Stype = IntelSystemManagementStructureType.FrequencyState,
            };

            try
            {
                return IsOk(zesFrequencyGetState(handle, ref state));
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// Attempts to get memory handles.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="memoryHandles">When this method returns, contains the memory handles result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        public static bool TryGetMemoryHandles(IntPtr device, out IntPtr[] memoryHandles)
        {
            memoryHandles = GetComponentHandles(device, zesDeviceEnumMemoryModules);

            return memoryHandles.Length > 0;
        }

        /// <summary>
        /// Attempts to get memory bandwidth.
        /// </summary>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="bandwidth">When this method returns, contains the bandwidth result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        public static bool TryGetMemoryBandwidth(IntPtr handle, out IntelSystemManagementMemoryBandwidth bandwidth)
        {
            bandwidth = default;

            try
            {
                return IsOk(zesMemoryGetBandwidth(handle, ref bandwidth));
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// Attempts to get memory state.
        /// </summary>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="state">When this method returns, contains the state result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        public static bool TryGetMemoryState(IntPtr handle, out IntelSystemManagementMemoryState state)
        {
            state = new IntelSystemManagementMemoryState
            {
                Stype = IntelSystemManagementStructureType.MemoryState,
            };

            try
            {
                return IsOk(zesMemoryGetState(handle, ref state));
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// Attempts to get PCI properties.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="properties">When this method returns, contains the properties result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        public static bool TryGetPciProperties(IntPtr device, out IntelSystemManagementPciProperties properties)
        {
            properties = new IntelSystemManagementPciProperties
            {
                Stype = IntelSystemManagementStructureType.PciProperties,
            };

            try
            {
                return IsOk(zesDevicePciGetProperties(device, ref properties));
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// Attempts to get PCI state.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="state">When this method returns, contains the state result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        public static bool TryGetPciState(IntPtr device, out IntelSystemManagementPciState state)
        {
            state = new IntelSystemManagementPciState
            {
                Stype = IntelSystemManagementStructureType.PciState,
            };

            try
            {
                return IsOk(zesDevicePciGetState(device, ref state));
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// Attempts to get power energy counter.
        /// </summary>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="counter">When this method returns, contains the counter result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        public static bool TryGetPowerEnergyCounter(IntPtr handle, out IntelSystemManagementPowerEnergyCounter counter)
        {
            counter = default;

            try
            {
                return IsOk(zesPowerGetEnergyCounter(handle, ref counter));
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// Attempts to get power handles.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="powerHandles">When this method returns, contains the power handles result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        public static bool TryGetPowerHandles(IntPtr device, out IntPtr[] powerHandles)
        {
            powerHandles = GetComponentHandles(device, zesDeviceEnumPowerDomains);

            return powerHandles.Length > 0;
        }

        /// <summary>
        /// Attempts to get PSU handles.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="psuHandles">When this method returns, contains the PSU handles result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        public static bool TryGetPsuHandles(IntPtr device, out IntPtr[] psuHandles)
        {
            psuHandles = GetComponentHandles(device, zesDeviceEnumPsus);

            return psuHandles.Length > 0;
        }

        /// <summary>
        /// Attempts to get PSU properties.
        /// </summary>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="properties">When this method returns, contains the properties result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        public static bool TryGetPsuProperties(IntPtr handle, out IntelSystemManagementPowerSupplyProperties properties)
        {
            properties = new IntelSystemManagementPowerSupplyProperties
            {
                Stype = IntelSystemManagementStructureType.PowerSupplyProperties,
            };

            try
            {
                return IsOk(zesPsuGetProperties(handle, ref properties));
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// Attempts to get PSU state.
        /// </summary>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="state">When this method returns, contains the state result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        public static bool TryGetPsuState(IntPtr handle, out IntelSystemManagementPowerSupplyState state)
        {
            state = new IntelSystemManagementPowerSupplyState
            {
                Stype = IntelSystemManagementStructureType.PowerSupplyState,
            };

            try
            {
                return IsOk(zesPsuGetState(handle, ref state));
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// Attempts to get temperature handles.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="temperatureHandles">When this method returns, contains the temperature handles result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        public static bool TryGetTemperatureHandles(
            IntPtr device,
            out IntelSystemManagementTemperatureHandleInfo[] temperatureHandles)
        {
            var handles = GetComponentHandles(device, zesDeviceEnumTemperatureSensors);
            var result  = new List<IntelSystemManagementTemperatureHandleInfo>();

            // Resolve the sensor type associated with every enumerated temperature handle.
            foreach (var handle in handles)
            {
                var type =
                    TryGetTemperatureProperties(handle, out var properties)
                        ? properties.Type
                        : IntelSystemManagementTemperatureSensorType.Unknown;

                result.Add(new IntelSystemManagementTemperatureHandleInfo(handle, type));
            }

            temperatureHandles = result.ToArray();

            return temperatureHandles.Length > 0;
        }

        /// <summary>
        /// Attempts to get temperature state.
        /// </summary>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="temperature">When this method returns, contains the temperature result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        public static bool TryGetTemperatureState(IntPtr handle, out double temperature)
        {
            temperature = double.NaN;

            try
            {
                return IsOk(zesTemperatureGetState(handle, ref temperature));
            }
            catch
            {
                return false;
            }
        }

        #endregion

        #region Private

        /// <summary>
        /// Retrieves component handles.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="enumerate">The enumerate used by the operation.</param>
        /// <returns>The requested component handles entries.</returns>
        private static IntPtr[] GetComponentHandles(IntPtr device, IntelSystemManagementComponentEnumerator enumerate)
        {
            try
            {
                // Intel's enumeration API uses a count query followed by a caller-sized handle array.
                uint count = 0;

                if (!IsOk(enumerate(device, ref count, null))
                 || count == 0)
                {
                    return Array.Empty<IntPtr>();
                }

                // Limit the component handle array to the supported capacity.
                count = Math.Min(count, MaxComponents);

                var handles = new IntPtr[count];

                if (!IsOk(enumerate(device, ref count, handles)))
                {
                    return Array.Empty<IntPtr>();
                }

                return handles.Take((int)Math.Min(count, (uint)handles.Length)).ToArray();
            }
            catch
            {
                return Array.Empty<IntPtr>();
            }
        }

        /// <summary>
        /// Attempts to get typed component handles.
        /// </summary>
        /// <typeparam name="TProperties">The properties type.</typeparam>
        /// <typeparam name="THandleInfo">The handle info type.</typeparam>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="enumerate">The enumerate used by the operation.</param>
        /// <param name="tryGetProperties">The try get properties used by the operation.</param>
        /// <param name="createHandleInfo">The create handle info used by the operation.</param>
        /// <param name="handleInfos">When this method returns, contains the handle infos result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryGetTypedComponentHandles<TProperties, THandleInfo>(
            IntPtr device,
            IntelSystemManagementComponentEnumerator enumerate,
            TryGetIntelSystemManagementProperties<TProperties> tryGetProperties,
            Func<IntPtr, TProperties, THandleInfo> createHandleInfo,
            out THandleInfo[] handleInfos)
        {
            var handles = GetComponentHandles(device, enumerate);
            var result  = new List<THandleInfo>();

            // Create a typed entry for every handle with readable properties.
            foreach (var handle in handles)
            {
                if (tryGetProperties(handle, out var properties))
                {
                    result.Add(createHandleInfo(handle, properties));
                }
            }

            handleInfos = result.ToArray();

            return handleInfos.Length > 0;
        }

        /// <summary>
        /// Attempts to get engine properties.
        /// </summary>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="properties">When this method returns, contains the properties result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryGetEngineProperties(IntPtr handle, out IntelSystemManagementEngineProperties properties)
        {
            properties = new IntelSystemManagementEngineProperties
            {
                Stype = IntelSystemManagementStructureType.EngineProperties,
            };

            try
            {
                return IsOk(zesEngineGetProperties(handle, ref properties));
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// Attempts to get frequency properties.
        /// </summary>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="properties">When this method returns, contains the properties result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryGetFrequencyProperties(IntPtr handle, out IntelSystemManagementFrequencyProperties properties)
        {
            properties = new IntelSystemManagementFrequencyProperties
            {
                Stype = IntelSystemManagementStructureType.FrequencyProperties,
            };

            try
            {
                return IsOk(zesFrequencyGetProperties(handle, ref properties));
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// Attempts to get temperature properties.
        /// </summary>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="properties">When this method returns, contains the properties result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryGetTemperatureProperties(IntPtr handle, out IntelSystemManagementTemperatureProperties properties)
        {
            properties = new IntelSystemManagementTemperatureProperties
            {
                Stype = IntelSystemManagementStructureType.TemperatureProperties,
            };

            try
            {
                return IsOk(zesTemperatureGetProperties(handle, ref properties));
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// Enumerates devices owned by a Sysman driver.
        /// </summary>
        /// <param name="driver">The Sysman driver handle.</param>
        /// <param name="count">The array capacity on input and the returned device count on output.</param>
        /// <param name="devices">The output array, or <see langword="null"/> to query the count.</param>
        /// <returns>The native enumeration status.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
        private static extern IntelSystemManagementResult zesDeviceGet(IntPtr driver, ref uint count, [Out] IntPtr[] devices);

        /// <summary>
        /// Enumerates the initialized Sysman drivers.
        /// </summary>
        /// <param name="count">The array capacity on input and the returned driver count on output.</param>
        /// <param name="drivers">The output array, or <see langword="null"/> to query the count.</param>
        /// <returns>The native enumeration status.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
        private static extern IntelSystemManagementResult zesDriverGet(ref uint count, [Out] IntPtr[] drivers);

        /// <summary>
        /// Initializes the Level Zero Sysman runtime.
        /// </summary>
        /// <param name="flags">The initialization flags. Pass zero for the default mode.</param>
        /// <returns>The native initialization status.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
        private static extern IntelSystemManagementResult zesInit(uint flags);

        /// <summary>
        /// Invokes the native <c>zesDeviceEnumEngineGroups</c> function.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="count">The number of entries to process.</param>
        /// <param name="engines">The engines used by the operation.</param>
        /// <returns>The value produced by zes device enum engine groups.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
        private static extern IntelSystemManagementResult zesDeviceEnumEngineGroups(
            IntPtr device,
            ref uint count,
            [Out] IntPtr[] engines);

        /// <summary>
        /// Invokes the native <c>zesDeviceEnumFans</c> function.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="count">The number of entries to process.</param>
        /// <param name="fans">The fans used by the operation.</param>
        /// <returns>The value produced by zes device enum fans.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
        private static extern IntelSystemManagementResult zesDeviceEnumFans(IntPtr device, ref uint count, [Out] IntPtr[] fans);

        /// <summary>
        /// Invokes the native <c>zesDeviceEnumFirmwares</c> function.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="count">The number of entries to process.</param>
        /// <param name="firmwares">The firmwares used by the operation.</param>
        /// <returns>The value produced by zes device enum firmwares.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
        private static extern IntelSystemManagementResult zesDeviceEnumFirmwares(
            IntPtr device,
            ref uint count,
            [Out] IntPtr[] firmwares);

        /// <summary>
        /// Invokes the native <c>zesDeviceEnumFrequencyDomains</c> function.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="count">The number of entries to process.</param>
        /// <param name="frequencies">The frequencies used by the operation.</param>
        /// <returns>The value produced by zes device enum frequency domains.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
        private static extern IntelSystemManagementResult zesDeviceEnumFrequencyDomains(
            IntPtr device,
            ref uint count,
            [Out] IntPtr[] frequencies);

        /// <summary>
        /// Invokes the native <c>zesDeviceEnumMemoryModules</c> function.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="count">The number of entries to process.</param>
        /// <param name="memories">The memories used by the operation.</param>
        /// <returns>The value produced by zes device enum memory modules.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
        private static extern IntelSystemManagementResult zesDeviceEnumMemoryModules(
            IntPtr device,
            ref uint count,
            [Out] IntPtr[] memories);

        /// <summary>
        /// Invokes the native <c>zesDeviceEnumPowerDomains</c> function.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="count">The number of entries to process.</param>
        /// <param name="powers">The powers used by the operation.</param>
        /// <returns>The value produced by zes device enum power domains.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
        private static extern IntelSystemManagementResult zesDeviceEnumPowerDomains(
            IntPtr device,
            ref uint count,
            [Out] IntPtr[] powers);

        /// <summary>
        /// Invokes the native <c>zesDeviceEnumPsus</c> function.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="count">The number of entries to process.</param>
        /// <param name="psus">The psus used by the operation.</param>
        /// <returns>The value produced by zes device enum psus.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
        private static extern IntelSystemManagementResult zesDeviceEnumPsus(IntPtr device, ref uint count, [Out] IntPtr[] psus);

        /// <summary>
        /// Invokes the native <c>zesDeviceEnumTemperatureSensors</c> function.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="count">The number of entries to process.</param>
        /// <param name="temperatures">The temperatures used by the operation.</param>
        /// <returns>The value produced by zes device enum temperature sensors.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
        private static extern IntelSystemManagementResult zesDeviceEnumTemperatureSensors(
            IntPtr device,
            ref uint count,
            [Out] IntPtr[] temperatures);

        /// <summary>
        /// Invokes the native <c>zesDeviceGetState</c> function.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="state">The state used by the operation.</param>
        /// <returns>The value produced by zes device get state.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
        private static extern IntelSystemManagementResult zesDeviceGetState(
            IntPtr device,
            ref IntelSystemManagementDeviceState state);

        /// <summary>
        /// Invokes the native <c>zesDevicePciGetProperties</c> function.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="properties">The properties used by the operation.</param>
        /// <returns>The value produced by zes device PCI get properties.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
        private static extern IntelSystemManagementResult zesDevicePciGetProperties(
            IntPtr device,
            ref IntelSystemManagementPciProperties properties);

        /// <summary>
        /// Invokes the native <c>zesDevicePciGetState</c> function.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="state">The state used by the operation.</param>
        /// <returns>The value produced by zes device PCI get state.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
        private static extern IntelSystemManagementResult zesDevicePciGetState(
            IntPtr device,
            ref IntelSystemManagementPciState state);

        /// <summary>
        /// Invokes the native <c>zesEngineGetActivity</c> function.
        /// </summary>
        /// <param name="engine">The engine used by the operation.</param>
        /// <param name="stats">The stats used by the operation.</param>
        /// <returns>The value produced by zes engine get activity.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
        private static extern IntelSystemManagementResult zesEngineGetActivity(
            IntPtr engine,
            ref IntelSystemManagementEngineStats stats);

        /// <summary>
        /// Invokes the native <c>zesEngineGetProperties</c> function.
        /// </summary>
        /// <param name="engine">The engine used by the operation.</param>
        /// <param name="properties">The properties used by the operation.</param>
        /// <returns>The value produced by zes engine get properties.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
        private static extern IntelSystemManagementResult zesEngineGetProperties(
            IntPtr engine,
            ref IntelSystemManagementEngineProperties properties);

        /// <summary>
        /// Invokes the native <c>zesFanGetState</c> function.
        /// </summary>
        /// <param name="fan">The fan used by the operation.</param>
        /// <param name="units">The units used by the operation.</param>
        /// <param name="speed">The speed used by the operation.</param>
        /// <returns>The value produced by zes fan get state.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
        private static extern IntelSystemManagementResult zesFanGetState(
            IntPtr fan,
            IntelSystemManagementFanSpeedUnits units,
            ref int speed);

        /// <summary>
        /// Invokes the native <c>zesFirmwareGetProperties</c> function.
        /// </summary>
        /// <param name="firmware">The firmware used by the operation.</param>
        /// <param name="properties">The properties used by the operation.</param>
        /// <returns>The value produced by zes firmware get properties.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
        private static extern IntelSystemManagementResult zesFirmwareGetProperties(
            IntPtr firmware,
            ref IntelSystemManagementFirmwareProperties properties);

        /// <summary>
        /// Invokes the native <c>zesFrequencyGetProperties</c> function.
        /// </summary>
        /// <param name="frequency">The frequency used by the operation.</param>
        /// <param name="properties">The properties used by the operation.</param>
        /// <returns>The value produced by zes frequency get properties.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
        private static extern IntelSystemManagementResult zesFrequencyGetProperties(
            IntPtr frequency,
            ref IntelSystemManagementFrequencyProperties properties);

        /// <summary>
        /// Invokes the native <c>zesFrequencyGetState</c> function.
        /// </summary>
        /// <param name="frequency">The frequency used by the operation.</param>
        /// <param name="state">The state used by the operation.</param>
        /// <returns>The value produced by zes frequency get state.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
        private static extern IntelSystemManagementResult zesFrequencyGetState(
            IntPtr frequency,
            ref IntelSystemManagementFrequencyState state);

        /// <summary>
        /// Invokes the native <c>zesMemoryGetBandwidth</c> function.
        /// </summary>
        /// <param name="memory">The memory used by the operation.</param>
        /// <param name="bandwidth">The bandwidth used by the operation.</param>
        /// <returns>The value produced by zes memory get bandwidth.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
        private static extern IntelSystemManagementResult zesMemoryGetBandwidth(
            IntPtr memory,
            ref IntelSystemManagementMemoryBandwidth bandwidth);

        /// <summary>
        /// Invokes the native <c>zesMemoryGetState</c> function.
        /// </summary>
        /// <param name="memory">The memory used by the operation.</param>
        /// <param name="state">The state used by the operation.</param>
        /// <returns>The value produced by zes memory get state.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
        private static extern IntelSystemManagementResult zesMemoryGetState(
            IntPtr memory,
            ref IntelSystemManagementMemoryState state);

        /// <summary>
        /// Invokes the native <c>zesPowerGetEnergyCounter</c> function.
        /// </summary>
        /// <param name="power">The power used by the operation.</param>
        /// <param name="counter">The counter used by the operation.</param>
        /// <returns>The value produced by zes power get energy counter.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
        private static extern IntelSystemManagementResult zesPowerGetEnergyCounter(
            IntPtr power,
            ref IntelSystemManagementPowerEnergyCounter counter);

        /// <summary>
        /// Invokes the native <c>zesPsuGetProperties</c> function.
        /// </summary>
        /// <param name="psu">The PSU used by the operation.</param>
        /// <param name="properties">The properties used by the operation.</param>
        /// <returns>The value produced by zes PSU get properties.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
        private static extern IntelSystemManagementResult zesPsuGetProperties(
            IntPtr psu,
            ref IntelSystemManagementPowerSupplyProperties properties);

        /// <summary>
        /// Invokes the native <c>zesPsuGetState</c> function.
        /// </summary>
        /// <param name="psu">The PSU used by the operation.</param>
        /// <param name="state">The state used by the operation.</param>
        /// <returns>The value produced by zes PSU get state.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
        private static extern IntelSystemManagementResult zesPsuGetState(
            IntPtr psu,
            ref IntelSystemManagementPowerSupplyState state);

        /// <summary>
        /// Invokes the native <c>zesTemperatureGetProperties</c> function.
        /// </summary>
        /// <param name="temperature">The temperature used by the operation.</param>
        /// <param name="properties">The properties used by the operation.</param>
        /// <returns>The value produced by zes temperature get properties.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
        private static extern IntelSystemManagementResult zesTemperatureGetProperties(
            IntPtr temperature,
            ref IntelSystemManagementTemperatureProperties properties);

        /// <summary>
        /// Invokes the native <c>zesTemperatureGetState</c> function.
        /// </summary>
        /// <param name="temperature">The temperature used by the operation.</param>
        /// <param name="value">The value to use for zes temperature get state.</param>
        /// <returns>The value produced by zes temperature get state.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
        private static extern IntelSystemManagementResult zesTemperatureGetState(IntPtr temperature, ref double value);

        #endregion
    }
}
