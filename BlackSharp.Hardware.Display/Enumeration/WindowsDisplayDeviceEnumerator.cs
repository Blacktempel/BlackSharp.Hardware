// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Interop.Windows.Structures;
using BlackSharp.Hardware.Abstractions;
using BlackSharp.Hardware.Display.Enums;
using BlackSharp.Hardware.Display.Interop.Windows;
using BlackSharp.Hardware.Display.Interop.Windows.Delegates;
using BlackSharp.Hardware.Display.Interop.Windows.Enums;
using BlackSharp.Hardware.Display.Interop.Windows.Structures;
using BlackSharp.Hardware.Display.Models;
using BlackSharp.Hardware.Display.Monitoring;
using BlackSharp.Hardware.Display.Parsing;
using BlackSharp.Hardware.Display.Provider;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Runtime.InteropServices;
using AdvApi32         = BlackSharp.Core.Interop.Windows.Native.AdvApi32;
using SetupApi         = BlackSharp.Core.Interop.Windows.Native.SetupApi;
using Win32ErrorCodes  = BlackSharp.Core.Interop.Windows.Win32ErrorCodes;
using WindowsKernel32  = BlackSharp.Core.Interop.Windows.Native.Kernel32;

namespace BlackSharp.Hardware.Display.Enumeration
{
    /// <summary>
    /// Discovers Windows display device entries exposed by the system.
    /// </summary>
    internal sealed class WindowsDisplayDeviceEnumerator :
        IDisplayDeviceEnumerator,
        IDisplayTopologyEnumerator
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="WindowsDisplayDeviceEnumerator"/> class.
        /// </summary>
        /// <param name="options">The options that control the operation.</param>
        public WindowsDisplayDeviceEnumerator(DisplayHardwareProviderOptions options)
            : this(options, new WindowsDisplayDataSource())
        {
        }

        /// <summary>
        /// Initializes a Windows display enumerator with a selectable platform data source.
        /// </summary>
        internal WindowsDisplayDeviceEnumerator(DisplayHardwareProviderOptions options, IWindowsDisplayDataSource dataSource)
        {
            _options = options?.Clone() ?? new DisplayHardwareProviderOptions();
            _dataSource = dataSource ?? throw new ArgumentNullException(nameof(dataSource));
        }

        #endregion

        #region Fields

        /// <summary>
        /// Stores the options state associated with this instance.
        /// </summary>
        private readonly DisplayHardwareProviderOptions _options;

        /// <summary>
        /// Stores the native Windows display data source used by this instance.
        /// </summary>
        private readonly IWindowsDisplayDataSource _dataSource;

        /// <summary>
        /// Retains optional VCP values so normal display refreshes do not repeatedly access the monitor bus.
        /// </summary>
        private readonly DisplayVCPQueryCache _vcpQueryCache = new();

        #endregion

        #region Public

        /// <inheritdoc/>
        public IReadOnlyList<DisplayDeviceInfo> GetDisplays()
        {
            uint queryFlags = _options.IncludeDisconnectedDisplays
                ? WindowsDisplayNativeMethods.QueryAllPaths
                : WindowsDisplayNativeMethods.QueryOnlyActivePaths;

            if (!_dataSource.TryQueryDisplayConfiguration(queryFlags, out var paths, out var modes))
            {
                return Array.Empty<DisplayDeviceInfo>();
            }

            var  result                  = new List<DisplayDeviceInfo>();
            bool allowStoredEdidFallback = paths.Length == 1;

            // Resolve each eligible display path into a complete display model up to the configured limit.
            foreach (var path in paths)
            {
                if (result.Count >= Math.Max(0, _options.MaximumDisplays))
                {
                    break;
                }

                if (!_options.IncludeDisconnectedDisplays
                 && (!path.TargetInfo.TargetAvailable
                  || (path.Flags & WindowsDisplayNativeMethods.PathActive) == 0))
                {
                    continue;
                }

                try
                {
                    var display = CreateDisplay(path, modes, allowStoredEdidFallback);

                    if (!result.Any(current => StringComparer.OrdinalIgnoreCase.Equals(current.ID, display.ID)))
                    {
                        result.Add(display);
                    }
                }
                catch
                {
                    // Display topology may change between QueryDisplayConfig and detail queries.
                }
            }

            return result;
        }

        /// <inheritdoc/>
        public IReadOnlyList<string> GetDisplayTopologyKeys()
        {
            // Build lookup keys from the active display topology so later registry and EDID records can be joined to the correct target.
            uint queryFlags = _options.IncludeDisconnectedDisplays
                ? WindowsDisplayNativeMethods.QueryAllPaths
                : WindowsDisplayNativeMethods.QueryOnlyActivePaths;

            if (!_dataSource.TryQueryDisplayConfiguration(queryFlags, out var paths, out _))
            {
                return Array.Empty<string>();
            }

            var result = new List<string>();

            // Derive stable identities from the active or explicitly included Windows display paths.
            foreach (var path in paths)
            {
                if (result.Count >= Math.Max(0, _options.MaximumDisplays))
                {
                    break;
                }

                if (!_options.IncludeDisconnectedDisplays
                 && (!path.TargetInfo.TargetAvailable
                  || (path.Flags & WindowsDisplayNativeMethods.PathActive) == 0))
                {
                    continue;
                }

                var targetName = _dataSource.GetTargetName(path.TargetInfo);
                var key = CreateID(path.TargetInfo, targetName.MonitorDevicePath ?? string.Empty);

                if (!result.Contains(key, StringComparer.OrdinalIgnoreCase))
                {
                    result.Add(key);
                }
            }

            return result;
        }

        #endregion

        #region Internal

        /// <summary>
        /// Processes find monitor for the Windows display device component.
        /// </summary>
        /// <param name="sourceName">The source name used by the operation.</param>
        /// <param name="isPrimary">When this method returns, contains the is primary result.</param>
        /// <returns>The value produced by find monitor.</returns>
        [ExcludeFromCodeCoverage]
        internal static IntPtr FindMonitor(string sourceName, out bool isPrimary)
        {
            var  result  = IntPtr.Zero;
            bool primary = false;

            MonitorEnumProcedure callback =
                (monitor, _, __, ___) =>
                {
                    var info = new MonitorInfoEx
                    {
                        Size = Marshal.SizeOf(typeof(MonitorInfoEx)),
                    };

                    if (WindowsDisplayNativeMethods.GetMonitorInfo(monitor, ref info)
                     && StringComparer.OrdinalIgnoreCase.Equals(info.DeviceName, sourceName))
                    {
                        result  = monitor;
                        primary = (info.Flags & WindowsDisplayNativeMethods.MonitorInfoPrimary) != 0;

                        return false;
                    }

                    return true;
                };

            WindowsDisplayNativeMethods.EnumDisplayMonitors(IntPtr.Zero, IntPtr.Zero, callback, IntPtr.Zero);

            GC.KeepAlive(callback);

            isPrimary = primary;

            return result;
        }

        /// <summary>
        /// Retrieves operating system modes.
        /// </summary>
        /// <param name="sourceName">The source name used by the operation.</param>
        /// <returns>The requested operating system modes entries.</returns>
        [ExcludeFromCodeCoverage]
        internal static IReadOnlyList<DisplayMode> GetOperatingSystemModes(string sourceName)
        {
            if (string.IsNullOrWhiteSpace(sourceName))
            {
                return Array.Empty<DisplayMode>();
            }

            var result = new List<DisplayMode>();

            // EnumDisplaySettings uses a monotonically increasing index and signals the end by returning false. The
            // generous bound protects against a malfunctioning implementation without limiting realistic mode lists.
            for (uint index = 0; index < 4096; ++index)
            {
                var mode = CreateDevMode();

                if (!WindowsDisplayNativeMethods.EnumDisplaySettings(sourceName, index, ref mode))
                {
                    break;
                }

                var converted = ConvertMode(mode, DisplayModeSource.OperatingSystem);

                // Windows can enumerate duplicate timings that differ only in fields not exposed by DisplayMode.
                if (converted != null && !result.Any(current => ModesEqual(current, converted)))
                {
                    result.Add(converted);
                }
            }

            return result
                .OrderBy(mode => mode.Width)
                .ThenBy (mode => mode.Height)
                .ThenBy (mode => mode.RefreshRateHz ?? 0)
                .ToArray();
        }

        /// <summary>
        /// Retrieves source name.
        /// </summary>
        /// <param name="source">The source object or buffer from which data is copied.</param>
        /// <returns>The requested source name.</returns>
        [ExcludeFromCodeCoverage]
        internal static string GetSourceName(DisplayConfigPathSourceInfo source)
        {
            var sourceName = GetSourceDeviceName(source);

            return WindowsDisplayNativeMethods.DisplayConfigGetSourceDeviceInfo(ref sourceName) == 0
                 ? sourceName.ViewGdiDeviceName ?? string.Empty
                 : string.Empty;
        }

        /// <summary>
        /// Retrieves target name.
        /// </summary>
        /// <param name="target">The logical processor targeted by the operation.</param>
        /// <returns>The requested target name.</returns>
        [ExcludeFromCodeCoverage]
        internal static DisplayConfigTargetDeviceName GetTargetName(DisplayConfigPathTargetInfo target)
        {
            var targetName = new DisplayConfigTargetDeviceName();

            targetName.Header.Type      = DisplayConfigDeviceInfoType.GetTargetName;
            targetName.Header.Size      = (uint)Marshal.SizeOf(typeof(DisplayConfigTargetDeviceName));
            targetName.Header.AdapterID = target.AdapterID;
            targetName.Header.ID        = target.ID;

            if (WindowsDisplayNativeMethods.DisplayConfigGetTargetDeviceInfo(ref targetName) != 0)
            {
                return new DisplayConfigTargetDeviceName();
            }

            return targetName;
        }

        /// <summary>
        /// Processes populate physical monitor information for the Windows display device component.
        /// </summary>
        /// <param name="display">The display used by the operation.</param>
        /// <param name="monitor">The monitor used by the operation.</param>
        /// <param name="includePhysicalMonitorValues">Whether to query panel technology and timing.</param>
        /// <param name="includeVCPValues">Whether to query VCP values.</param>
        [ExcludeFromCodeCoverage]
        internal static void PopulatePhysicalMonitorInformation(DisplayDeviceInfo display, IntPtr monitor, bool includePhysicalMonitorValues, bool includeVCPValues)
        {
            if (!WindowsDisplayNativeMethods.GetNumberOfPhysicalMonitorsFromHMONITOR(monitor, out var count)
             || count == 0
             || count > 64)
            {
                return;
            }

            // HMONITOR can represent multiple physical panels; their native handles must all be destroyed after querying descriptions.
            var physicalMonitors = new PhysicalMonitor[count];

            if (!WindowsDisplayNativeMethods.GetPhysicalMonitorsFromHMONITOR(monitor, count, physicalMonitors))
            {
                return;
            }

            try
            {
                // Merge DDC/CI technology and timing data from every physical monitor attached to the target.
                foreach (var physicalMonitor in physicalMonitors)
                {
                    if (includePhysicalMonitorValues
                     && display.PanelTechnology == DisplayPanelTechnology.Unknown
                     && WindowsDisplayNativeMethods.GetMonitorTechnologyType(physicalMonitor.Handle, out var technology))
                    {
                        display.PanelTechnology       = MapPanelTechnology(technology);
                        display.PanelTechnologySource = "DDC/CI Monitor Configuration API";
                    }

                    if (includePhysicalMonitorValues
                     && WindowsDisplayNativeMethods.GetTimingReport(physicalMonitor.Handle, out var report))
                    {
                        if (report.HorizontalFrequencyHz > 0)
                        {
                            display.CurrentHorizontalFrequencyHz ??= report.HorizontalFrequencyHz;
                        }

                        if (report.VerticalFrequencyHz > 0)
                        {
                            display.CurrentVerticalFrequencyHz ??= report.VerticalFrequencyHz;
                        }
                    }

                    if (includeVCPValues && !display.IsInternal)
                    {
                        // VCP reads are opt-in and performed only during discovery, never on every sensor refresh.
                        if (!display.VCPBrightness.HasValue
                         && WindowsDisplayNativeMethods.TryGetVCPFeature(physicalMonitor.Handle, 0x10, out var brightness, out var maximum))
                        {
                            display.VCPBrightness        = brightness;
                            display.VCPBrightnessMaximum = maximum;
                        }

                        if (!display.VCPPowerMode.HasValue
                         && WindowsDisplayNativeMethods.TryGetVCPFeature(physicalMonitor.Handle, 0xD6, out var powerMode, out _))
                        {
                            display.VCPPowerMode = powerMode;
                        }
                    }
                }
            }
            finally
            {
                WindowsDisplayNativeMethods.DestroyPhysicalMonitors(count, physicalMonitors);
            }
        }

        /// <summary>
        /// Attempts to query display configuration.
        /// </summary>
        /// <param name="flags">The flags used by the operation.</param>
        /// <param name="paths">When this method returns, contains the paths result.</param>
        /// <param name="modes">When this method returns, contains the modes result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        [ExcludeFromCodeCoverage]
        internal static bool TryQueryDisplayConfiguration(
            uint flags,
            out DisplayConfigPathInfo[] paths,
            out DisplayConfigModeInfo[] modes)
        {
            // Retry when the display topology changes between buffer sizing and query, as required by the Windows display API.
            paths = Array.Empty<DisplayConfigPathInfo>();
            modes = Array.Empty<DisplayConfigModeInfo>();

            // Retry the complete display-config query when topology changes invalidate the sized buffers.
            for (int attempt = 0; attempt < 3; ++attempt)
            {
                var error = WindowsDisplayNativeMethods.GetDisplayConfigBufferSizes(flags, out var pathCount, out var modeCount);

                if (error != Win32ErrorCodes.Success)
                {
                    return false;
                }

                var pathBuffer = new DisplayConfigPathInfo[pathCount];
                var modeBuffer = new DisplayConfigModeInfo[modeCount];

                error = WindowsDisplayNativeMethods.QueryDisplayConfig(
                    flags,
                    ref pathCount,
                    pathBuffer,
                    ref modeCount,
                    modeBuffer,
                    IntPtr.Zero);

                if (error == Win32ErrorCodes.InsufficientBuffer)
                {
                    continue;
                }

                if (error != Win32ErrorCodes.Success)
                {
                    return false;
                }

                paths = pathBuffer.Take((int)pathCount).ToArray();
                modes = modeBuffer.Take((int)modeCount).ToArray();

                return true;
            }

            return false;
        }

        /// <summary>
        /// Attempts to read monitor device.
        /// </summary>
        /// <param name="expectedDevicePath">The expected device path involved in the operation.</param>
        /// <param name="edid">When this method returns, contains the EDID result.</param>
        /// <param name="manufacturer">When this method returns, contains the manufacturer result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        [ExcludeFromCodeCoverage]
        internal static bool TryReadMonitorDevice(string expectedDevicePath, out byte[] edid, out string manufacturer)
        {
            edid         = Array.Empty<byte>();
            manufacturer = string.Empty;

            if (string.IsNullOrWhiteSpace(expectedDevicePath))
            {
                return false;
            }

            // Enumerate monitor interfaces until the normalized device path matches the display-configuration endpoint.
            var monitorGuid = WindowsDisplayNativeMethods.MonitorDeviceInterfaceGuid;
            var deviceInfoSet = SetupApi.SetupDiGetClassDevs(
                ref monitorGuid,
                null,
                IntPtr.Zero,
                SetupApi.DigcfPresent |
                    SetupApi.DigcfDeviceInterface);

            if (deviceInfoSet == IntPtr.Zero
             || deviceInfoSet == WindowsKernel32.InvalidHandle)
            {
                return false;
            }

            try
            {
                // Enumerate monitor interfaces until SetupAPI signals that no further devices remain.
                for (uint index = 0; ; ++index)
                {
                    var interfaceData = new DeviceInterfaceData
                    {
                        Size = Marshal.SizeOf(typeof(DeviceInterfaceData)),
                    };

                    if (!SetupApi.SetupDiEnumDeviceInterfaces(
                            deviceInfoSet,
                            IntPtr.Zero,
                            ref monitorGuid,
                            index,
                            ref interfaceData))
                    {
                        if (Marshal.GetLastWin32Error() == Win32ErrorCodes.NoMoreItems)
                        {
                            break;
                        }

                        continue;
                    }

                    if (TryReadMonitorInterface(
                            deviceInfoSet,
                            ref interfaceData,
                            expectedDevicePath,
                            out edid,
                            out manufacturer))
                    {
                        return edid.Length >= 128;
                    }
                }
            }
            finally
            {
                SetupApi.SetupDiDestroyDeviceInfoList(deviceInfoSet);
            }

            return false;
        }

        /// <summary>
        /// Attempts to read single stored monitor device.
        /// </summary>
        /// <param name="edid">When this method returns, contains the EDID result.</param>
        /// <param name="manufacturer">When this method returns, contains the manufacturer result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        [ExcludeFromCodeCoverage]
        internal static bool TryReadSingleStoredMonitorDevice(out byte[] edid, out string manufacturer)
        {
            edid         = Array.Empty<byte>();
            manufacturer = string.Empty;

            // This is a last-resort registry fallback and succeeds only when exactly one usable stored monitor can be identified.
            var error = AdvApi32.RegOpenKeyEx(
                AdvApi32.HkeyLocalMachine,
                @"SYSTEM\CurrentControlSet\Enum\DISPLAY",
                0,
                AdvApi32.KeyRead,
                out var displayKey);

            if (error != Win32ErrorCodes.Success
             || displayKey == IntPtr.Zero
             || displayKey == WindowsKernel32.InvalidHandle)
            {
                return false;
            }

            try
            {
                var candidates = new Dictionary<string, byte[]>(StringComparer.OrdinalIgnoreCase);

                // Search every monitor hardware key for stored EDID candidates belonging to the requested display.
                foreach (var monitorHardwareID in ReadRegistrySubKeyNames(displayKey))
                {
                    if (AdvApi32.RegOpenKeyEx(displayKey, monitorHardwareID, 0, AdvApi32.KeyRead, out var monitorKey) != Win32ErrorCodes.Success)
                    {
                        continue;
                    }

                    try
                    {
                        // Inspect each monitor instance and retain valid EDID data from its device-parameter key.
                        foreach (var instanceID in ReadRegistrySubKeyNames(monitorKey))
                        {
                            if (AdvApi32.RegOpenKeyEx(
                                    monitorKey,
                                    instanceID + @"\Device Parameters",
                                    0,
                                    AdvApi32.KeyRead,
                                    out var parametersKey) !=
                                Win32ErrorCodes.Success)
                            {
                                continue;
                            }

                            try
                            {
                                var candidate = ReadEDIDValue(parametersKey);

                                if (!EdidParser.TryParse(candidate, out var candidateData)
                                 || !candidateData.HasValidHeader)
                                {
                                    continue;
                                }

                                var identity = CreateEdidIdentity(candidateData);

                                if (!candidates.TryGetValue(identity, out var existing)
                                 || IsBetterEdidCandidate(candidate, candidateData, existing))
                                {
                                    candidates[identity] = candidate;
                                }
                            }
                            finally
                            {
                                AdvApi32.RegCloseKey(parametersKey);
                            }
                        }
                    }
                    finally
                    {
                        AdvApi32.RegCloseKey(monitorKey);
                    }
                }

                if (candidates.Count != 1)
                {
                    return false;
                }

                edid = candidates.Values.Single();

                if (EdidParser.TryParse(edid, out var selectedData))
                {
                    manufacturer = selectedData.ManufacturerName;
                }

                return true;
            }
            finally
            {
                AdvApi32.RegCloseKey(displayKey);
            }
        }

        /// <summary>
        /// Creates ID.
        /// </summary>
        /// <param name="target">The logical processor targeted by the operation.</param>
        /// <param name="devicePath">The platform-specific path identifying the device.</param>
        /// <returns>A new ID instance.</returns>
        internal static string CreateID(DisplayConfigPathTargetInfo target, string devicePath)
        {
            if (!string.IsNullOrWhiteSpace(devicePath))
            {
                return devicePath;
            }

            return HardwareIDUtilities.CombineSegments(
                "DisplayConfig",
                target.AdapterID.HighPart.ToString("X8", CultureInfo.InvariantCulture)
              + target.AdapterID.LowPart .ToString("X8", CultureInfo.InvariantCulture),
                target.ID                .ToString(CultureInfo.InvariantCulture));
        }

        /// <summary>
        /// Processes decode manufacturer ID for the Windows display device component.
        /// </summary>
        /// <param name="encodedID">The encoded identifier.</param>
        /// <returns>The value produced by decode manufacturer ID.</returns>
        internal static string DecodeManufacturerID(ushort encodedID)
        {
            if (encodedID == 0)
            {
                return string.Empty;
            }

            var direct = DisplayManufacturerResolver.DecodePNPID(encodedID);

            if (!string.IsNullOrWhiteSpace(direct))
            {
                return direct;
            }

            var swapped = (ushort)(encodedID >> 8 | encodedID << 8);

            return DisplayManufacturerResolver.DecodePNPID(swapped);
        }

        /// <summary>
        /// Determines whether internal connection.
        /// </summary>
        /// <param name="outputTechnology">The output technology used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        internal static bool IsInternalConnection(uint outputTechnology)
        {
            return (outputTechnology & 0x80000000) != 0
                || outputTechnology == 6
                || outputTechnology == 11
                || outputTechnology == 13;
        }

        /// <summary>
        /// Determines whether generic monitor device path.
        /// </summary>
        /// <param name="devicePath">The platform-specific path identifying the device.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        internal static bool IsGenericMonitorDevicePath(string devicePath)
        {
            return string.IsNullOrWhiteSpace(devicePath)
                || devicePath.IndexOf("#Default_Monitor#", StringComparison.OrdinalIgnoreCase) >= 0
                || devicePath.IndexOf("#Generic_Monitor#", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        /// <summary>
        /// Maps connection type.
        /// </summary>
        /// <param name="outputTechnology">The output technology used by the operation.</param>
        /// <returns>The value produced by map connection type.</returns>
        internal static DisplayConnectionType MapConnectionType(uint outputTechnology)
        {
            // DISPLAYCONFIG encodes an internal-output marker in the high bit; remove it before mapping the base
            // technology but retain the original value for the unknown internal fallback.
            uint technology = outputTechnology & 0x7FFFFFFF;

            switch (technology)
            {
                case 0:  return DisplayConnectionType.VGA;
                case 1:  return DisplayConnectionType.SVideo;
                case 2:  return DisplayConnectionType.CompositeVideo;
                case 3:  return DisplayConnectionType.ComponentVideo;
                case 4:  return DisplayConnectionType.DVI;
                case 5:  return DisplayConnectionType.HDMI;
                case 6:  return DisplayConnectionType.LVDS;
                case 10: return DisplayConnectionType.DisplayPort;
                case 11: return DisplayConnectionType.EmbeddedDisplayPort;
                case 15: return DisplayConnectionType.Wireless;
                case 16: return DisplayConnectionType.USB;
                case 17: return DisplayConnectionType.Virtual;
                case 18: return DisplayConnectionType.USB;
                default: return (outputTechnology & 0x80000000) != 0
                    ? DisplayConnectionType.Internal
                    : DisplayConnectionType.Unknown;
            }
        }

        /// <summary>
        /// Maps panel technology.
        /// </summary>
        /// <param name="technology">The technology used by the operation.</param>
        /// <returns>The value produced by map panel technology.</returns>
        internal static DisplayPanelTechnology MapPanelTechnology(MonitorDisplayTechnologyType technology)
        {
            // Collapse Windows' detailed WMI technology values into the public panel categories used
            // consistently by every platform enumerator.
            switch (technology)
            {
                case MonitorDisplayTechnologyType.ShadowMaskCathodeRayTube:
                case MonitorDisplayTechnologyType.ApertureGrilleCathodeRayTube:
                    return DisplayPanelTechnology.CathodeRayTube;
                case MonitorDisplayTechnologyType.ThinFilmTransistor:
                    return DisplayPanelTechnology.ThinFilmTransistor;
                case MonitorDisplayTechnologyType.LiquidCrystalOnSilicon:
                    return DisplayPanelTechnology.LiquidCrystalOnSilicon;
                case MonitorDisplayTechnologyType.Plasma:
                    return DisplayPanelTechnology.Plasma;
                case MonitorDisplayTechnologyType.OrganicLightEmittingDiode:
                    return DisplayPanelTechnology.OrganicLightEmittingDiode;
                case MonitorDisplayTechnologyType.Microelectromechanical:
                    return DisplayPanelTechnology.MicroElectromechanical;
                case MonitorDisplayTechnologyType.FieldEmission:
                    return DisplayPanelTechnology.FieldEmission;
                default:
                    return DisplayPanelTechnology.Unknown;
            }
        }

        /// <summary>
        /// Determines whether better EDID candidate.
        /// </summary>
        /// <param name="candidate">The candidate used by the operation.</param>
        /// <param name="candidateData">The candidate data used by the operation.</param>
        /// <param name="existing">The existing used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        internal static bool IsBetterEdidCandidate(byte[] candidate, EdidData candidateData, byte[] existing)
        {
            if (!EdidParser.TryParse(existing, out var existingData))
            {
                return true;
            }

            return candidateData.IsComplete != existingData.IsComplete
                 ? candidateData.IsComplete
                 : candidate.Length > existing.Length;
        }

        /// <summary>
        /// Creates dev mode.
        /// </summary>
        /// <returns>A new dev mode instance.</returns>
        internal static DevMode CreateDevMode()
        {
            return new DevMode
            {
                Size = (ushort)Marshal.SizeOf(typeof(DevMode)),
            };
        }

        /// <summary>
        /// Converts mode.
        /// </summary>
        /// <param name="mode">The mode used by the operation.</param>
        /// <param name="source">The source object or buffer from which data is copied.</param>
        /// <returns>The converted mode value.</returns>
        internal static DisplayMode ConvertMode(DevMode mode, DisplayModeSource source)
        {
            if (mode.PixelsWidth == 0
             || mode.PixelsWidth > int.MaxValue
             || mode.PixelsHeight == 0
             || mode.PixelsHeight > int.MaxValue)
            {
                return null;
            }

            return new DisplayMode(
                (int)mode.PixelsWidth,
                (int)mode.PixelsHeight,
                mode.DisplayFrequency > 1 ? (double?)mode.DisplayFrequency : null,
                (mode.DisplayFlags & 0x00000002) != 0,
                null,
                source);
        }

        /// <summary>
        /// Converts rational.
        /// </summary>
        /// <param name="value">The value to use for convert rational.</param>
        /// <returns>The converted rational value.</returns>
        internal static double? ConvertRational(DisplayConfigRational value)
        {
            return value.Denominator == 0 ? (double?)null : value.Numerator / (double)value.Denominator;
        }

        /// <summary>
        /// Processes modes equal for the Windows display device component.
        /// </summary>
        /// <param name="left">The left operand.</param>
        /// <param name="right">The right operand.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        internal static bool ModesEqual(DisplayMode left, DisplayMode right)
        {
            return left.Width == right.Width
                && left.Height == right.Height
                && left.IsInterlaced == right.IsInterlaced
                && (left.RefreshRateHz.HasValue && right.RefreshRateHz.HasValue
                    ? Math.Abs(left.RefreshRateHz.Value - right.RefreshRateHz.Value) < 0.01
                    : left.RefreshRateHz.HasValue == right.RefreshRateHz.HasValue);
        }

        #endregion

        #region Private

        /// <summary>
        /// Creates display.
        /// </summary>
        /// <param name="path">The platform path identifying the target resource.</param>
        /// <param name="modes">The modes used by the operation.</param>
        /// <param name="allowStoredEdidFallback">The allow stored EDID fallback used by the operation.</param>
        /// <returns>A new display instance.</returns>
        private DisplayDeviceInfo CreateDisplay(
            DisplayConfigPathInfo path,
            DisplayConfigModeInfo[] modes,
            bool allowStoredEdidFallback)
        {
            // DisplayConfig provides topology and current mode, while registry/monitor APIs supply
            // EDID and optional physical-monitor capabilities. Merge them into one stable record.
            var targetName        = _dataSource.GetTargetName(path.TargetInfo);
            var sourceName        = _dataSource.GetSourceName(path.SourceInfo);
            var monitorDevicePath = targetName.MonitorDevicePath ?? string.Empty;
            var manufacturerID    = DecodeManufacturerID(targetName.EdidManufactureID);

            var display = new DisplayDeviceInfo
            {
                ID                   = CreateID(path.TargetInfo, monitorDevicePath),
                Name                 = targetName.MonitorFriendlyDeviceName ?? string.Empty,
                ManufacturerID       = manufacturerID,
                ManufacturerName     = DisplayManufacturerResolver.Resolve(manufacturerID),
                ProductCode          = targetName.EdidProductCodeID == 0 ? (ushort?)null : targetName.EdidProductCodeID,
                DevicePath           = monitorDevicePath,
                ConnectorName        = sourceName,
                ConnectionType       = MapConnectionType(path.TargetInfo.OutputTechnology),
                IsInternal           = IsInternalConnection(path.TargetInfo.OutputTechnology),
                IsActive             = path.TargetInfo.TargetAvailable && (path.Flags & WindowsDisplayNativeMethods.PathActive) != 0,
                OperatingSystemModes = _dataSource.GetOperatingSystemModes(sourceName),
            };

            PopulateCurrentMode(display, path, modes);

            var hasMonitorDevice = _dataSource.TryReadMonitorDevice(monitorDevicePath, out var edidBytes, out var deviceManufacturer);

            if (!hasMonitorDevice
             && allowStoredEdidFallback
             && IsGenericMonitorDevicePath(monitorDevicePath))
            {
                // A generic path can lose its active registry association. Use a stored EDID only
                // when enumeration found exactly one unambiguous monitor candidate.
                if (_dataSource.TryReadSingleStoredMonitorDevice(out var storedEdid, out var storedManufacturer))
                {
                    edidBytes          = storedEdid;
                    deviceManufacturer = storedManufacturer;
                    hasMonitorDevice   = true;
                }
            }

            if (hasMonitorDevice && EdidParser.TryParse(edidBytes, out var edid))
            {
                display.ApplyEDID(edid);
            }

            if (string.IsNullOrWhiteSpace(display.ManufacturerName))
            {
                display.ManufacturerName = deviceManufacturer;
            }

            var monitor = _dataSource.FindMonitor(sourceName, out var isPrimary);

            display.IsPrimary = isPrimary;

            if (!display.IsActive || display.IsInternal)
            {
                _vcpQueryCache.Remove(display.ID);
            }

            var queryVCP = _options.EnableVCPQueries && display.IsActive && !display.IsInternal
                        && !_vcpQueryCache.TryApply(display);

            if ((_options.EnablePhysicalMonitorQueries || queryVCP) && monitor != IntPtr.Zero)
            {
                _dataSource.PopulatePhysicalMonitorInformation(display, monitor, _options.EnablePhysicalMonitorQueries, queryVCP);

                if (queryVCP)
                {
                    _vcpQueryCache.Store(display);
                }
            }

            if (string.IsNullOrWhiteSpace(display.Name))
            {
                display.Name = !string.IsNullOrWhiteSpace(display.ManufacturerID) && display.ProductCode.HasValue
                    ? display.ManufacturerID + " " +
                        display.ProductCode.Value.ToString("X4", CultureInfo.InvariantCulture)
                    : "Display";
            }

            return display;
        }

        /// <summary>
        /// Retrieves current mode from settings.
        /// </summary>
        /// <param name="sourceName">The source name used by the operation.</param>
        /// <returns>The requested current mode from settings.</returns>
        [ExcludeFromCodeCoverage]
        private static DisplayMode GetCurrentModeFromSettings(string sourceName)
        {
            if (string.IsNullOrWhiteSpace(sourceName))
            {
                return null;
            }

            var mode = CreateDevMode();

            return WindowsDisplayNativeMethods.EnumDisplaySettings(
                    sourceName,
                    WindowsDisplayNativeMethods.EnumCurrentSettings,
                    ref mode)
                 ? ConvertMode(mode, DisplayModeSource.CurrentConfiguration)
                 : null;
        }

        /// <summary>
        /// Retrieves source device name.
        /// </summary>
        /// <param name="source">The source object or buffer from which data is copied.</param>
        /// <returns>The requested source device name.</returns>
        private static DisplayConfigSourceDeviceName GetSourceDeviceName(DisplayConfigPathSourceInfo source)
        {
            var sourceName = new DisplayConfigSourceDeviceName();

            sourceName.Header.Type      = DisplayConfigDeviceInfoType.GetSourceName;
            sourceName.Header.Size      = (uint)Marshal.SizeOf(typeof(DisplayConfigSourceDeviceName));
            sourceName.Header.AdapterID = source.AdapterID;
            sourceName.Header.ID        = source.ID;

            return sourceName;
        }

        /// <summary>
        /// Processes populate current mode for the Windows display device component.
        /// </summary>
        /// <param name="display">The display used by the operation.</param>
        /// <param name="path">The platform path identifying the target resource.</param>
        /// <param name="modes">The modes used by the operation.</param>
        private static void PopulateCurrentMode(
            DisplayDeviceInfo display,
            DisplayConfigPathInfo path,
            DisplayConfigModeInfo[] modes)
        {
            var targetModeIndex = path.TargetInfo.ModeInfoIndex;

            // The active DisplayConfig target mode contains authoritative signal timing, including pixel and horizontal
            // frequencies that are unavailable from the older display-settings API.
            if (targetModeIndex != WindowsDisplayNativeMethods.InvalidModeIndex && targetModeIndex < modes.Length)
            {
                var signal              = modes[targetModeIndex].TargetMode.TargetVideoSignalInfo;
                var verticalFrequency   = ConvertRational(signal.VerticalSyncFrequency);
                var horizontalFrequency = ConvertRational(signal.HorizontalSyncFrequency);
                var pixelClock          = signal.PixelRate > 0 && signal.PixelRate <= long.MaxValue
                    ? (long?)signal.PixelRate
                    : null;

                if (signal.ActiveSize.Width > 0
                 && signal.ActiveSize.Width <= int.MaxValue
                 && signal.ActiveSize.Height > 0
                 && signal.ActiveSize.Height <= int.MaxValue)
                {
                    display.CurrentMode = new DisplayMode(
                        (int)signal.ActiveSize.Width,
                        (int)signal.ActiveSize.Height,
                        verticalFrequency,
                        signal.ScanLineOrdering >= 2 && signal.ScanLineOrdering <= 4,
                        pixelClock,
                        DisplayModeSource.CurrentConfiguration);
                }

                display.CurrentHorizontalFrequencyHz = horizontalFrequency;
                display.CurrentVerticalFrequencyHz   = verticalFrequency;
            }

            // Inactive or virtual paths may not have a target-mode entry. Fall back to the legacy settings API so the
            // caller still receives the current desktop resolution where possible.
            display.CurrentMode                ??= GetCurrentModeFromSettings(display.ConnectorName);
            display.CurrentVerticalFrequencyHz ??= display.CurrentMode?.RefreshRateHz;
        }

        /// <summary>
        /// Attempts to read monitor interface.
        /// </summary>
        /// <param name="deviceInfoSet">The device info set involved in the operation.</param>
        /// <param name="interfaceData">The interface data used by the operation.</param>
        /// <param name="expectedDevicePath">The expected device path involved in the operation.</param>
        /// <param name="edid">When this method returns, contains the EDID result.</param>
        /// <param name="manufacturer">When this method returns, contains the manufacturer result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        [ExcludeFromCodeCoverage]
        private static bool TryReadMonitorInterface(
            IntPtr deviceInfoSet,
            ref DeviceInterfaceData interfaceData,
            string expectedDevicePath,
            out byte[] edid,
            out string manufacturer)
        {
            edid         = Array.Empty<byte>();
            manufacturer = string.Empty;

            var deviceInfo = new DeviceInfoData
            {
                Size = Marshal.SizeOf(typeof(DeviceInfoData)),
            };

            // The detail query also yields the devnode used to locate the EDID and manufacturer registry values.
            SetupApi.SetupDiGetDeviceInterfaceDetail(
                deviceInfoSet,
                ref interfaceData,
                IntPtr.Zero,
                0,
                out var requiredSize,
                ref deviceInfo);

            if (requiredSize == 0
             || Marshal.GetLastWin32Error() != Win32ErrorCodes.InsufficientBuffer)
            {
                return false;
            }

            var detailBuffer = Marshal.AllocHGlobal((int)requiredSize);

            try
            {
                Marshal.WriteInt32(detailBuffer, IntPtr.Size == 8 ? 8 : 6);

                deviceInfo.Size = Marshal.SizeOf(typeof(DeviceInfoData));

                if (!SetupApi.SetupDiGetDeviceInterfaceDetail(
                        deviceInfoSet,
                        ref interfaceData,
                        detailBuffer,
                        requiredSize,
                        out _,
                        ref deviceInfo))
                {
                    return false;
                }

                var actualDevicePath = Marshal.PtrToStringUni(IntPtr.Add(detailBuffer, 4)) ?? string.Empty;

                if (!StringComparer.OrdinalIgnoreCase.Equals(actualDevicePath, expectedDevicePath))
                {
                    return false;
                }

                manufacturer = ReadDeviceManufacturer(deviceInfoSet, ref deviceInfo);
                edid         = ReadEDID(deviceInfoSet, ref deviceInfo);

                if (edid.Length < 128)
                {
                    var deviceInstanceID = ReadDeviceInstanceID(deviceInfoSet, ref deviceInfo);

                    edid = ReadEDIDFromRegistry(deviceInstanceID);
                }

                return true;
            }
            finally
            {
                Marshal.FreeHGlobal(detailBuffer);
            }
        }

        /// <summary>
        /// Creates EDID identity.
        /// </summary>
        /// <param name="edid">The EDID used by the operation.</param>
        /// <returns>A new EDID identity instance.</returns>
        private static string CreateEdidIdentity(EdidData edid)
        {
            return edid.ManufacturerID + "|" +
                edid.ProductCode.ToString("X4", CultureInfo.InvariantCulture) + "|" +
                edid.SerialNumber + "|" +
                edid.DisplayName;
        }

        /// <summary>
        /// Reads registry sub key names from the underlying device or platform.
        /// </summary>
        /// <param name="key">The key used by the operation.</param>
        /// <returns>The registry sub key names entries read from the underlying device or platform.</returns>
        [ExcludeFromCodeCoverage]
        private static IReadOnlyList<string> ReadRegistrySubKeyNames(IntPtr key)
        {
            var result = new List<string>();

            // Registry enumeration is index-based and ends explicitly with ERROR_NO_MORE_ITEMS.
            for (uint index = 0; ; ++index)
            {
                var name       = new System.Text.StringBuilder(512);
                var nameLength = (uint)name.Capacity;
                var error      = AdvApi32.RegEnumKeyEx(
                    key,
                    index,
                    name,
                    ref nameLength,
                    IntPtr.Zero,
                    IntPtr.Zero,
                    IntPtr.Zero,
                    IntPtr.Zero);

                if (error == Win32ErrorCodes.NoMoreItems)
                {
                    break;
                }

                if (error == Win32ErrorCodes.Success)
                {
                    result.Add(name.ToString());
                    continue;
                }

                // Any other error makes the remaining enumeration unreliable, so keep only names already read.
                break;
            }

            return result;
        }

        /// <summary>
        /// Reads device manufacturer from the underlying device or platform.
        /// </summary>
        /// <param name="deviceInfoSet">The device info set involved in the operation.</param>
        /// <param name="deviceInfo">The device info involved in the operation.</param>
        /// <returns>The device manufacturer value read from the underlying device or platform.</returns>
        [ExcludeFromCodeCoverage]
        private static string ReadDeviceManufacturer(IntPtr deviceInfoSet, ref DeviceInfoData deviceInfo)
        {
            SetupApi.SetupDiGetDeviceRegistryProperty(
                deviceInfoSet,
                ref deviceInfo,
                SetupApi.SpdrpManufacturer,
                out _,
                null,
                0,
                out var requiredSize);

            if (requiredSize < 2)
            {
                return string.Empty;
            }

            var buffer = new byte[requiredSize];

            return SetupApi.SetupDiGetDeviceRegistryProperty(
                    deviceInfoSet,
                    ref deviceInfo,
                    SetupApi.SpdrpManufacturer,
                    out _,
                    buffer,
                    requiredSize,
                    out _)
                 ? System.Text.Encoding.Unicode.GetString(buffer).TrimEnd('\0').Trim()
                 : string.Empty;
        }

        /// <summary>
        /// Reads device instance ID from the underlying device or platform.
        /// </summary>
        /// <param name="deviceInfoSet">The device info set involved in the operation.</param>
        /// <param name="deviceInfo">The device info involved in the operation.</param>
        /// <returns>The device instance ID value read from the underlying device or platform.</returns>
        [ExcludeFromCodeCoverage]
        private static string ReadDeviceInstanceID(IntPtr deviceInfoSet, ref DeviceInfoData deviceInfo)
        {
            var buffer = new System.Text.StringBuilder(512);

            return SetupApi.SetupDiGetDeviceInstanceId(deviceInfoSet, ref deviceInfo, buffer, (uint)buffer.Capacity, out _)
                 ? buffer.ToString()
                 : string.Empty;
        }

        /// <summary>
        /// Reads EDID from the underlying device or platform.
        /// </summary>
        /// <param name="deviceInfoSet">The device info set involved in the operation.</param>
        /// <param name="deviceInfo">The device info involved in the operation.</param>
        /// <returns>The EDID entries read from the underlying device or platform.</returns>
        [ExcludeFromCodeCoverage]
        private static byte[] ReadEDID(IntPtr deviceInfoSet, ref DeviceInfoData deviceInfo)
        {
            var key = SetupApi.SetupDiOpenDevRegKey(
                deviceInfoSet,
                ref deviceInfo,
                SetupApi.DicsFlagGlobal,
                0,
                SetupApi.DiregDevice,
                AdvApi32.KeyRead);

            if (key == IntPtr.Zero || key == WindowsKernel32.InvalidHandle)
            {
                return Array.Empty<byte>();
            }

            try
            {
                return ReadEDIDValue(key);
            }
            finally
            {
                AdvApi32.RegCloseKey(key);
            }
        }

        /// <summary>
        /// Reads EDID from registry from the underlying device or platform.
        /// </summary>
        /// <param name="deviceInstanceID">The device instance identifier.</param>
        /// <returns>The EDID from registry entries read from the underlying device or platform.</returns>
        [ExcludeFromCodeCoverage]
        private static byte[] ReadEDIDFromRegistry(string deviceInstanceID)
        {
            if (string.IsNullOrWhiteSpace(deviceInstanceID))
            {
                return Array.Empty<byte>();
            }

            var keyPath = @"SYSTEM\CurrentControlSet\Enum\" + deviceInstanceID + @"\Device Parameters";
            var error = AdvApi32.RegOpenKeyEx(AdvApi32.HkeyLocalMachine, keyPath, 0, AdvApi32.KeyRead, out var key);

            if (error != Win32ErrorCodes.Success
             || key == IntPtr.Zero
             || key == WindowsKernel32.InvalidHandle)
            {
                return Array.Empty<byte>();
            }

            try
            {
                return ReadEDIDValue(key);
            }
            finally
            {
                AdvApi32.RegCloseKey(key);
            }
        }

        /// <summary>
        /// Reads EDID value from the underlying device or platform.
        /// </summary>
        /// <param name="key">The key used by the operation.</param>
        /// <returns>The EDID value entries read from the underlying device or platform.</returns>
        [ExcludeFromCodeCoverage]
        private static byte[] ReadEDIDValue(IntPtr key)
        {
            uint size = 0;
            var error = AdvApi32.RegQueryValueEx(key, "EDID", IntPtr.Zero, out var type, null, ref size);

            if (error != Win32ErrorCodes.Success
             || type != AdvApi32.RegBinary
             || size < 128
             || size > 65536)
            {
                return Array.Empty<byte>();
            }

            var data = new byte[size];

            error = AdvApi32.RegQueryValueEx(key, "EDID", IntPtr.Zero, out type, data, ref size);

            return error == Win32ErrorCodes.Success
                && type == AdvApi32.RegBinary
                 ? data.Take((int)size).ToArray()
                 : Array.Empty<byte>();
        }

        #endregion

    }
}
