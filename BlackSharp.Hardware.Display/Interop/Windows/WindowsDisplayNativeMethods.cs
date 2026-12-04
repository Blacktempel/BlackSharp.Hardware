// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Interop;
using BlackSharp.Core.Interop.Windows;
using BlackSharp.Core.Interop.Windows.Structures;
using BlackSharp.Hardware.Display.Interop.Windows.Delegates;
using BlackSharp.Hardware.Display.Interop.Windows.Enums;
using BlackSharp.Hardware.Display.Interop.Windows.Structures;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;
using WindowsDxva2  = BlackSharp.Core.Interop.Windows.Native.Dxva2;
using WindowsUser32 = BlackSharp.Core.Interop.Windows.Native.User32;

namespace BlackSharp.Hardware.Display.Interop.Windows
{
    /// <summary>
    /// Provides the Windows display native methods implementation used by the hardware monitoring system.
    /// </summary>
    [ExcludeFromCodeCoverage]
    internal static class WindowsDisplayNativeMethods
    {
        #region Fields

        /// <summary>
        /// Carries the query all paths value exchanged with the native API.
        /// </summary>
        public const uint QueryAllPaths                  = 0x00000001;

        /// <summary>
        /// Carries the query only active paths value exchanged with the native API.
        /// </summary>
        public const uint QueryOnlyActivePaths           = 0x00000002;

        /// <summary>
        /// Carries the path active value exchanged with the native API.
        /// </summary>
        public const uint PathActive                     = 0x00000001;

        /// <summary>
        /// Carries the invalid mode index value exchanged with the native API.
        /// </summary>
        public const uint InvalidModeIndex               = 0xFFFFFFFF;

        /// <summary>
        /// Carries the enum current settings value exchanged with the native API.
        /// </summary>
        public const uint EnumCurrentSettings            = 0xFFFFFFFF;

        /// <summary>
        /// Carries the display device attached to desktop value exchanged with the native API.
        /// </summary>
        public const uint DisplayDeviceAttachedToDesktop = 0x00000001;

        /// <summary>
        /// Carries the display device primary device value exchanged with the native API.
        /// </summary>
        public const uint DisplayDevicePrimaryDevice     = 0x00000004;

        /// <summary>
        /// Carries the display device interface name value exchanged with the native API.
        /// </summary>
        public const uint DisplayDeviceInterfaceName     = 0x00000001;

        /// <summary>
        /// Carries the monitor info primary value exchanged with the native API.
        /// </summary>
        public const uint MonitorInfoPrimary             = 0x00000001;

        /// <summary>
        /// Carries the monitor device interface guid value exchanged with the native API.
        /// </summary>
        public static readonly Guid MonitorDeviceInterfaceGuid =
            new("E6F07B5F-EE97-4A90-B076-33F57BF4EAA7");

        #endregion

        #region Public

        /// <summary>
        /// Retrieves display config buffer sizes.
        /// </summary>
        /// <param name="flags">The flags used by the operation.</param>
        /// <param name="pathCount">When this method returns, contains the path count result.</param>
        /// <param name="modeCount">When this method returns, contains the mode count result.</param>
        /// <returns>The requested display config buffer sizes.</returns>
        public static int GetDisplayConfigBufferSizes(uint flags, out uint pathCount, out uint modeCount)
        {
            return WindowsUser32.GetDisplayConfigBufferSizes(flags, out pathCount, out modeCount);
        }

        /// <summary>
        /// Processes query display config for the Windows display native methods component.
        /// </summary>
        /// <param name="flags">The flags used by the operation.</param>
        /// <param name="pathCount">The path count used by the operation.</param>
        /// <param name="paths">The paths used by the operation.</param>
        /// <param name="modeCount">The mode count used by the operation.</param>
        /// <param name="modes">The modes used by the operation.</param>
        /// <param name="currentTopologyID">The current topology ID used by the operation.</param>
        /// <returns>The value produced by query display config.</returns>
        public static int QueryDisplayConfig(
            uint flags,
            ref uint pathCount,
            DisplayConfigPathInfo[] paths,
            ref uint modeCount,
            DisplayConfigModeInfo[] modes,
            IntPtr currentTopologyID)
        {
            var actualPathCount = pathCount;
            var actualModeCount = modeCount;
            var result = MarshalUtilities.Invoke(
                paths,
                pathPointer => MarshalUtilities.Invoke(
                    modes,
                    modePointer => WindowsUser32.QueryDisplayConfig(
                        flags,
                        ref actualPathCount,
                        pathPointer,
                        ref actualModeCount,
                        modePointer,
                        currentTopologyID)));

            pathCount = actualPathCount;
            modeCount = actualModeCount;

            return result;
        }

        /// <summary>
        /// Processes display config get target device info for the Windows display native methods component.
        /// </summary>
        /// <param name="targetName">The target name used by the operation.</param>
        /// <returns>The value produced by display config get target device info.</returns>
        public static int DisplayConfigGetTargetDeviceInfo(ref DisplayConfigTargetDeviceName targetName)
        {
            return DisplayConfigurationUtilities.GetDeviceInfo(ref targetName);
        }

        /// <summary>
        /// Processes display config get source device info for the Windows display native methods component.
        /// </summary>
        /// <param name="sourceName">The source name used by the operation.</param>
        /// <returns>The value produced by display config get source device info.</returns>
        public static int DisplayConfigGetSourceDeviceInfo(ref DisplayConfigSourceDeviceName sourceName)
        {
            return DisplayConfigurationUtilities.GetDeviceInfo(ref sourceName);
        }

        /// <summary>
        /// Processes enum display settings for the Windows display native methods component.
        /// </summary>
        /// <param name="deviceName">The device name involved in the operation.</param>
        /// <param name="modeNumber">The mode number used by the operation.</param>
        /// <param name="deviceMode">The device mode involved in the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        public static bool EnumDisplaySettings(string deviceName, uint modeNumber, ref DevMode deviceMode)
        {
            return MarshalUtilities.Invoke(
                ref deviceMode,
                pointer => WindowsUser32.EnumDisplaySettings(deviceName, unchecked((int)modeNumber), pointer));
        }

        /// <summary>
        /// Processes enum display devices for the Windows display native methods component.
        /// </summary>
        /// <param name="deviceName">The device name involved in the operation.</param>
        /// <param name="deviceIndex">The device index involved in the operation.</param>
        /// <param name="displayDevice">The display device involved in the operation.</param>
        /// <param name="flags">The flags used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        public static bool EnumDisplayDevices(
            string deviceName,
            uint deviceIndex,
            ref DisplayDevice displayDevice,
            uint flags)
        {
            return MarshalUtilities.Invoke(
                ref displayDevice,
                pointer => WindowsUser32.EnumDisplayDevices(deviceName, deviceIndex, pointer, flags));
        }

        /// <summary>
        /// Processes enum display monitors for the Windows display native methods component.
        /// </summary>
        /// <param name="deviceContext">The device context involved in the operation.</param>
        /// <param name="clipRectangle">The clip rectangle used by the operation.</param>
        /// <param name="callback">The callback used by the operation.</param>
        /// <param name="data">The raw data to process.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        public static bool EnumDisplayMonitors(
            IntPtr deviceContext,
            IntPtr clipRectangle,
            MonitorEnumProcedure callback,
            IntPtr data)
        {
            var callbackPointer = Marshal.GetFunctionPointerForDelegate(callback);

            try
            {
                return WindowsUser32.EnumDisplayMonitors(deviceContext, clipRectangle, callbackPointer, data);
            }
            finally
            {
                GC.KeepAlive(callback);
            }
        }

        /// <summary>
        /// Retrieves monitor info.
        /// </summary>
        /// <param name="monitor">The monitor used by the operation.</param>
        /// <param name="monitorInfo">The monitor info used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        public static bool GetMonitorInfo(IntPtr monitor, ref MonitorInfoEx monitorInfo)
        {
            return MarshalUtilities.Invoke(ref monitorInfo, pointer => WindowsUser32.GetMonitorInfo(monitor, pointer));
        }

        /// <summary>
        /// Retrieves number of physical monitors from HMONITOR.
        /// </summary>
        /// <param name="monitor">The monitor used by the operation.</param>
        /// <param name="numberOfPhysicalMonitors">
        /// When this method returns, contains the number of physical monitors result.
        /// </param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        public static bool GetNumberOfPhysicalMonitorsFromHMONITOR(IntPtr monitor, out uint numberOfPhysicalMonitors)
        {
            return WindowsDxva2.GetNumberOfPhysicalMonitorsFromHMONITOR(monitor, out numberOfPhysicalMonitors);
        }

        /// <summary>
        /// Retrieves physical monitors from HMONITOR.
        /// </summary>
        /// <param name="monitor">The monitor used by the operation.</param>
        /// <param name="physicalMonitorArraySize">The physical monitor array size used by the operation.</param>
        /// <param name="physicalMonitorArray">The physical monitor array used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        public static bool GetPhysicalMonitorsFromHMONITOR(
            IntPtr monitor,
            uint physicalMonitorArraySize,
            PhysicalMonitor[] physicalMonitorArray)
        {
            return MarshalUtilities.Invoke(
                physicalMonitorArray,
                pointer => WindowsDxva2.GetPhysicalMonitorsFromHMONITOR(monitor, physicalMonitorArraySize, pointer));
        }

        /// <summary>
        /// Processes destroy physical monitors for the Windows display native methods component.
        /// </summary>
        /// <param name="physicalMonitorArraySize">The physical monitor array size used by the operation.</param>
        /// <param name="physicalMonitorArray">The physical monitor array used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        public static bool DestroyPhysicalMonitors(uint physicalMonitorArraySize, PhysicalMonitor[] physicalMonitorArray)
        {
            return MarshalUtilities.Invoke(
                physicalMonitorArray,
                pointer => WindowsDxva2.DestroyPhysicalMonitors(physicalMonitorArraySize, pointer));
        }

        /// <summary>
        /// Retrieves monitor technology type.
        /// </summary>
        /// <param name="physicalMonitor">The physical monitor used by the operation.</param>
        /// <param name="technologyType">When this method returns, contains the technology type result.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        public static bool GetMonitorTechnologyType(IntPtr physicalMonitor, out MonitorDisplayTechnologyType technologyType)
        {
            var result = WindowsDxva2.GetMonitorTechnologyType(physicalMonitor, out var nativeTechnologyType);
            technologyType = (MonitorDisplayTechnologyType)nativeTechnologyType;

            return result;
        }

        /// <summary>
        /// Retrieves timing report.
        /// </summary>
        /// <param name="physicalMonitor">The physical monitor used by the operation.</param>
        /// <param name="timingReport">When this method returns, contains the timing report result.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        public static bool GetTimingReport(IntPtr physicalMonitor, out MonitorTimingReport timingReport)
        {
            timingReport = default;

            return MarshalUtilities.Invoke(ref timingReport, pointer => WindowsDxva2.GetTimingReport(physicalMonitor, pointer));
        }

        /// <summary>
        /// Retrieves the current and maximum values of a physical monitor's VCP feature.
        /// </summary>
        /// <param name="physicalMonitor">The physical monitor handle.</param>
        /// <param name="vcpCode">The VCP feature code.</param>
        /// <param name="currentValue">Receives the current value.</param>
        /// <param name="maximumValue">Receives the maximum value for a continuous feature; undefined for a noncontinuous feature.</param>
        /// <returns><see langword="true"/> if the monitor returned the feature value.</returns>
        public static bool TryGetVCPFeature(IntPtr physicalMonitor, byte vcpCode, out uint currentValue, out uint maximumValue)
        {
            return WindowsDxva2.GetVCPFeatureAndVCPFeatureReply(physicalMonitor, vcpCode, IntPtr.Zero, out currentValue, out maximumValue);
        }

        #endregion
    }
}
