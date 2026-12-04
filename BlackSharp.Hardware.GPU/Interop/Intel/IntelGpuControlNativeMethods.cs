// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.GPU.Interop.Intel.Enums;
using BlackSharp.Hardware.GPU.Interop.Intel.Structures;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.GPU.Interop.Intel
{
    /// <summary>
    /// Provides the Intel GPU control native methods implementation used by the hardware monitoring system.
    /// </summary>
    [ExcludeFromCodeCoverage]
    internal static class IntelGpuControlNativeMethods
    {
        #region Fields

        /// <summary>
        /// Defines the expected size of fan count.
        /// </summary>
        public const int FanCount            = 5;

        /// <summary>
        /// Carries the max devices value exchanged with the native API.
        /// </summary>
        public const int MaxDevices          = 64;

        /// <summary>
        /// Defines the expected size of max device name length.
        /// </summary>
        public const int MaxDeviceNameLength = 100;

        /// <summary>
        /// Defines the expected size of max reserved size.
        /// </summary>
        public const int MaxReservedSize     = 112;

        /// <summary>
        /// Defines the expected size of PSU count.
        /// </summary>
        public const int PsuCount            = 5;

        /// <summary>
        /// Carries the library name value exchanged with the native API.
        /// </summary>
        const string LibraryName = "ControlLib.dll";

        /// <summary>
        /// Carries the implementation version value exchanged with the native API.
        /// </summary>
        const uint ImplementationVersion = (1u << 16) | 1u;

        /// <summary>
        /// Synchronizes access to state shared by concurrent operations.
        /// </summary>
        private static readonly object SyncRoot = new();

        /// <summary>
        /// Carries the available value exchanged with the native API.
        /// </summary>
        private static bool                  _available;

        /// <summary>
        /// Carries the handle value exchanged with the native API.
        /// </summary>
        private static IntelControlApiHandle _handle;

        /// <summary>
        /// Carries the initialized value exchanged with the native API.
        /// </summary>
        private static bool                  _initialized;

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
            // Load and bind the optional Intel control API once, caching failure as well as success to avoid repeated native loader work.
            lock (SyncRoot)
            {
                if (_initialized)
                {
                    return _available;
                }

                _initialized = true;

                try
                {
                    var arguments = new IntelControlInitArguments
                    {
                        Size           = (uint)Marshal.SizeOf<IntelControlInitArguments>(),
                        AppVersion     = ImplementationVersion,
                        Flags          = (uint)IntelControlInitFlag.UseLevelZero,
                        ApplicationUID = new IntelControlApplicationID
                        {
                            Data4 = new byte[8],
                        },
                    };

                    IntelControlApiHandle handle = default;
                    var result = ctlInit(ref arguments, ref handle);

                    if (!IsOk(result)
                     || handle.IsNull)
                    {
                        return false;
                    }

                    _handle    = handle;
                    _available = true;

                    return true;
                }
                catch
                {
                    _available = false;

                    return false;
                }
            }
        }

        /// <summary>
        /// Retrieves device handles.
        /// </summary>
        /// <returns>The requested device handles entries.</returns>
        public static IntelControlDeviceHandle[] GetDeviceHandles()
        {
            if (!EnsureInitialized())
            {
                return Array.Empty<IntelControlDeviceHandle>();
            }

            try
            {
                uint count = 0;

                // Intel Control uses the standard two-call enumeration pattern: query count, cap it
                // to a defensive maximum, then request the handle array.
                if (!IsOk(ctlEnumerateDevices(_handle, ref count, null))
                 || count == 0)
                {
                    return Array.Empty<IntelControlDeviceHandle>();
                }

                count = Math.Min(count, MaxDevices);

                var handles = new IntelControlDeviceHandle[count];

                if (!IsOk(ctlEnumerateDevices(_handle, ref count, handles)))
                {
                    return Array.Empty<IntelControlDeviceHandle>();
                }

                return handles.Take((int)Math.Min(count, (uint)handles.Length)).ToArray();
            }
            catch
            {
                return Array.Empty<IntelControlDeviceHandle>();
            }
        }

        /// <summary>
        /// Determines whether ok.
        /// </summary>
        /// <param name="result">The result produced by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        public static bool IsOk(IntelControlResult result)
        {
            return result == IntelControlResult.Success
                || result == IntelControlResult.SuccessStillOpenByAnotherCaller;
        }

        /// <summary>
        /// Reads the adapter properties and copies the LUID from the native output buffer.
        /// </summary>
        /// <param name="handle">The native adapter handle.</param>
        /// <param name="properties">Receives the adapter properties.</param>
        /// <param name="luid">Receives the adapter LUID, or <see langword="null"/> when none is returned.</param>
        /// <returns><see langword="true"/> when the native query succeeds for a graphics adapter.</returns>
        /// <exception cref="OutOfMemoryException">Allocation of the LUID buffer failed.</exception>
        public static bool TryGetDeviceProperties(
            IntelControlDeviceHandle handle,
            out IntelControlDeviceAdapterProperties properties,
            out ulong? luid)
        {
            luid = null;
            properties = new IntelControlDeviceAdapterProperties
            {
                Size     = (uint)Marshal.SizeOf<IntelControlDeviceAdapterProperties>(),
                Version  = 2,
                Reserved = new byte[MaxReservedSize],
            };

            var buffer = Marshal.AllocHGlobal(sizeof(ulong));

            try
            {
                // Zero the LUID buffer.
                Marshal.WriteInt64(buffer, 0);

                // Supply the buffer address and byte count to the property query.
                properties.DeviceID     = buffer;
                properties.DeviceIDSize = sizeof(ulong);

                if (!IsOk(ctlGetDeviceProperties(handle, ref properties))
                 || properties.DeviceType != IntelControlDeviceType.Graphics)
                {
                    return false;
                }

                // Read both 32-bit LUID words as one unsigned value.
                ulong value = unchecked((ulong)Marshal.ReadInt64(buffer));

                if (value != 0)
                {
                    luid = value;
                }

                return true;
            }
            catch
            {
                return false;
            }
            finally
            {
                // Clear the temporary buffer reference in the returned properties.
                properties.DeviceID     = IntPtr.Zero;
                properties.DeviceIDSize = 0;

                Marshal.FreeHGlobal(buffer);
            }
        }

        /// <summary>
        /// Attempts to get fan handles.
        /// </summary>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="fanHandles">When this method returns, contains the fan handles result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        public static bool TryGetFanHandles(IntelControlDeviceHandle handle, out IntelControlFanHandle[] fanHandles)
        {
            fanHandles = Array.Empty<IntelControlFanHandle>();

            try
            {
                // Intel Control exposes fan handles through a count-then-fill enumeration; cap the
                // driver-provided count to the packet capacity used by this backend.
                uint count = 0;

                if (!IsOk(ctlEnumFans(handle, ref count, null))
                 || count == 0)
                {
                    return false;
                }

                count = Math.Min(count, FanCount);

                var handles = new IntelControlFanHandle[count];

                if (!IsOk(ctlEnumFans(handle, ref count, handles)))
                {
                    return false;
                }

                fanHandles = handles.Take((int)Math.Min(count, (uint)handles.Length)).ToArray();

                return fanHandles.Length > 0;
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// Attempts to get fan properties.
        /// </summary>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="properties">When this method returns, contains the properties result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        public static bool TryGetFanProperties(IntelControlFanHandle handle, out IntelControlFanProperties properties)
        {
            properties = new IntelControlFanProperties
            {
                Size = (uint)Marshal.SizeOf<IntelControlFanProperties>(),
            };

            try
            {
                return IsOk(ctlFanGetProperties(handle, ref properties));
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
        public static bool TryGetFanState(IntelControlFanHandle handle, IntelControlFanSpeedUnits units, out int speed)
        {
            speed = -1;

            try
            {
                return IsOk(ctlFanGetState(handle, units, ref speed));
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// Attempts to get frequency handles.
        /// </summary>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="frequencyHandles">When this method returns, contains the frequency handles result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        public static bool TryGetFrequencyHandles(
            IntelControlDeviceHandle handle,
            out IntelControlFrequencyHandle[] frequencyHandles)
        {
            frequencyHandles = Array.Empty<IntelControlFrequencyHandle>();

            try
            {
                // Frequency domains use Intel Control's count-then-fill contract and are capped to
                // the number of domains understood by this backend.
                uint count = 0;

                if (!IsOk(ctlEnumFrequencyDomains(handle, ref count, null))
                 || count == 0)
                {
                    return false;
                }

                var handles = new IntelControlFrequencyHandle[count];

                if (!IsOk(ctlEnumFrequencyDomains(handle, ref count, handles)))
                {
                    return false;
                }

                frequencyHandles = handles.Take((int)Math.Min(count, (uint)handles.Length)).ToArray();

                return frequencyHandles.Length > 0;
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
        public static bool TryGetFrequencyProperties(
            IntelControlFrequencyHandle handle,
            out IntelControlFrequencyProperties properties)
        {
            properties = new IntelControlFrequencyProperties
            {
                Size = (uint)Marshal.SizeOf<IntelControlFrequencyProperties>(),
            };

            try
            {
                return IsOk(ctlFrequencyGetProperties(handle, ref properties));
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// Attempts to get frequency state.
        /// </summary>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="state">When this method returns, contains the state result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        public static bool TryGetFrequencyState(IntelControlFrequencyHandle handle, out IntelControlFrequencyState state)
        {
            state = new IntelControlFrequencyState
            {
                Size = (uint)Marshal.SizeOf<IntelControlFrequencyState>(),
            };

            try
            {
                return IsOk(ctlFrequencyGetState(handle, ref state));
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// Attempts to get telemetry.
        /// </summary>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="telemetry">When this method returns, contains the telemetry result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        public static bool TryGetTelemetry(IntelControlDeviceHandle handle, out IntelControlPowerTelemetry telemetry)
        {
            telemetry = new IntelControlPowerTelemetry
            {
                Size     = (uint)Marshal.SizeOf<IntelControlPowerTelemetry>(),
                Version  = 1,
                Psu      = new IntelControlPsuInfo[PsuCount],
                FanSpeed = new IntelControlTelemetryItem[FanCount],
            };

            try
            {
                return IsOk(ctlPowerTelemetryGet(handle, ref telemetry));
            }
            catch
            {
                return false;
            }
        }

        #endregion

        #region Private

        /// <summary>
        /// Invokes the native <c>ctlEnumerateDevices</c> function.
        /// </summary>
        /// <param name="apiHandle">The API handle used by the operation.</param>
        /// <param name="count">The number of entries to process.</param>
        /// <param name="devices">The devices involved in the operation.</param>
        /// <returns>The value produced by ctl enumerate devices.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
        private static extern IntelControlResult ctlEnumerateDevices(
            IntelControlApiHandle apiHandle,
            ref uint count,
            [Out] IntelControlDeviceHandle[] devices);

        /// <summary>
        /// Invokes the native <c>ctlEnumFans</c> function.
        /// </summary>
        /// <param name="deviceHandle">The device handle involved in the operation.</param>
        /// <param name="count">The number of entries to process.</param>
        /// <param name="fans">The fans used by the operation.</param>
        /// <returns>The value produced by ctl enum fans.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
        private static extern IntelControlResult ctlEnumFans(
            IntelControlDeviceHandle deviceHandle,
            ref uint count,
            [Out] IntelControlFanHandle[] fans);

        /// <summary>
        /// Invokes the native <c>ctlEnumFrequencyDomains</c> function.
        /// </summary>
        /// <param name="deviceHandle">The device handle involved in the operation.</param>
        /// <param name="count">The number of entries to process.</param>
        /// <param name="frequencies">The frequencies used by the operation.</param>
        /// <returns>The value produced by ctl enum frequency domains.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
        private static extern IntelControlResult ctlEnumFrequencyDomains(
            IntelControlDeviceHandle deviceHandle,
            ref uint count,
            [Out] IntelControlFrequencyHandle[] frequencies);

        /// <summary>
        /// Invokes the native <c>ctlFanGetProperties</c> function.
        /// </summary>
        /// <param name="fanHandle">The fan handle used by the operation.</param>
        /// <param name="properties">The properties used by the operation.</param>
        /// <returns>The value produced by ctl fan get properties.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
        private static extern IntelControlResult ctlFanGetProperties(
            IntelControlFanHandle fanHandle,
            ref IntelControlFanProperties properties);

        /// <summary>
        /// Invokes the native <c>ctlFanGetState</c> function.
        /// </summary>
        /// <param name="fanHandle">The fan handle used by the operation.</param>
        /// <param name="units">The units used by the operation.</param>
        /// <param name="speed">The speed used by the operation.</param>
        /// <returns>The value produced by ctl fan get state.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
        private static extern IntelControlResult ctlFanGetState(
            IntelControlFanHandle fanHandle,
            IntelControlFanSpeedUnits units,
            ref int speed);

        /// <summary>
        /// Invokes the native <c>ctlFrequencyGetProperties</c> function.
        /// </summary>
        /// <param name="frequencyHandle">The frequency handle used by the operation.</param>
        /// <param name="properties">The properties used by the operation.</param>
        /// <returns>The value produced by ctl frequency get properties.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
        private static extern IntelControlResult ctlFrequencyGetProperties(
            IntelControlFrequencyHandle frequencyHandle,
            ref IntelControlFrequencyProperties properties);

        /// <summary>
        /// Invokes the native <c>ctlFrequencyGetState</c> function.
        /// </summary>
        /// <param name="frequencyHandle">The frequency handle used by the operation.</param>
        /// <param name="state">The state used by the operation.</param>
        /// <returns>The value produced by ctl frequency get state.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
        private static extern IntelControlResult ctlFrequencyGetState(
            IntelControlFrequencyHandle frequencyHandle,
            ref IntelControlFrequencyState state);

        /// <summary>
        /// Invokes the native <c>ctlGetDeviceProperties</c> function.
        /// </summary>
        /// <param name="deviceHandle">The device handle involved in the operation.</param>
        /// <param name="properties">The properties used by the operation.</param>
        /// <returns>The value produced by ctl get device properties.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
        private static extern IntelControlResult ctlGetDeviceProperties(
            IntelControlDeviceHandle deviceHandle,
            ref IntelControlDeviceAdapterProperties properties);

        /// <summary>
        /// Invokes the native <c>ctlInit</c> function.
        /// </summary>
        /// <param name="arguments">The arguments used by the operation.</param>
        /// <param name="apiHandle">The API handle used by the operation.</param>
        /// <returns>The value produced by ctl init.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
        private static extern IntelControlResult ctlInit(
            ref IntelControlInitArguments arguments,
            ref IntelControlApiHandle apiHandle);

        /// <summary>
        /// Invokes the native <c>ctlPowerTelemetryGet</c> function.
        /// </summary>
        /// <param name="deviceHandle">The device handle involved in the operation.</param>
        /// <param name="telemetry">The telemetry used by the operation.</param>
        /// <returns>The value produced by ctl power telemetry get.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
        private static extern IntelControlResult ctlPowerTelemetryGet(
            IntelControlDeviceHandle deviceHandle,
            ref IntelControlPowerTelemetry telemetry);

        #endregion
    }
}
