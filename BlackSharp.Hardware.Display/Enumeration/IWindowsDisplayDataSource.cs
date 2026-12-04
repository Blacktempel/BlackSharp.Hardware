// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Interop.Windows.Structures;
using BlackSharp.Hardware.Display.Models;

namespace BlackSharp.Hardware.Display.Enumeration
{
    /// <summary>
    /// Abstracts the Windows topology, monitor, registry and physical-monitor queries used during display discovery.
    /// </summary>
    internal interface IWindowsDisplayDataSource
    {
        #region Public

        /// <summary>
        /// Attempts to execute the TryQueryDisplayConfiguration operation.
        /// </summary>
        bool TryQueryDisplayConfiguration(uint flags, out DisplayConfigPathInfo[] paths, out DisplayConfigModeInfo[] modes);

        /// <summary>
        /// Gets the value produced by the GetTargetName operation.
        /// </summary>
        DisplayConfigTargetDeviceName GetTargetName(DisplayConfigPathTargetInfo target);

        /// <summary>
        /// Gets the value produced by the GetSourceName operation.
        /// </summary>
        string GetSourceName(DisplayConfigPathSourceInfo source);

        /// <summary>
        /// Gets the value produced by the GetOperatingSystemModes operation.
        /// </summary>
        IReadOnlyList<DisplayMode> GetOperatingSystemModes(string sourceName);

        /// <summary>
        /// Attempts to execute the TryReadMonitorDevice operation.
        /// </summary>
        bool TryReadMonitorDevice(string expectedDevicePath, out byte[] edid, out string manufacturer);

        /// <summary>
        /// Attempts to execute the TryReadSingleStoredMonitorDevice operation.
        /// </summary>
        bool TryReadSingleStoredMonitorDevice(out byte[] edid, out string manufacturer);

        /// <summary>
        /// Executes the FindMonitor operation.
        /// </summary>
        IntPtr FindMonitor(string sourceName, out bool isPrimary);

        /// <summary>
        /// Executes the PopulatePhysicalMonitorInformation operation.
        /// </summary>
        void PopulatePhysicalMonitorInformation(DisplayDeviceInfo display, IntPtr monitor, bool includePhysicalMonitorValues, bool includeVCPValues);

        #endregion
    }
}
