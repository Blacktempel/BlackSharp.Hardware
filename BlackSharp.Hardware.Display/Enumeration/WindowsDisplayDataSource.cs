// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Interop.Windows.Structures;
using BlackSharp.Hardware.Display.Models;
using System.Diagnostics.CodeAnalysis;

namespace BlackSharp.Hardware.Display.Enumeration
{
    /// <summary>
    /// Routes Windows display discovery to the operating system APIs and registry.
    /// </summary>
    [ExcludeFromCodeCoverage]
    internal sealed class WindowsDisplayDataSource : IWindowsDisplayDataSource
    {
        #region Public

        /// <inheritdoc/>
        public bool TryQueryDisplayConfiguration(uint flags, out DisplayConfigPathInfo[] paths, out DisplayConfigModeInfo[] modes)
        {
            return WindowsDisplayDeviceEnumerator.TryQueryDisplayConfiguration(flags, out paths, out modes);
        }

        /// <inheritdoc/>
        public DisplayConfigTargetDeviceName GetTargetName(DisplayConfigPathTargetInfo target)
        {
            return WindowsDisplayDeviceEnumerator.GetTargetName(target);
        }

        /// <inheritdoc/>
        public string GetSourceName(DisplayConfigPathSourceInfo source)
        {
            return WindowsDisplayDeviceEnumerator.GetSourceName(source);
        }

        /// <inheritdoc/>
        public IReadOnlyList<DisplayMode> GetOperatingSystemModes(string sourceName)
        {
            return WindowsDisplayDeviceEnumerator.GetOperatingSystemModes(sourceName);
        }

        /// <inheritdoc/>
        public bool TryReadMonitorDevice(string expectedDevicePath, out byte[] edid, out string manufacturer)
        {
            return WindowsDisplayDeviceEnumerator.TryReadMonitorDevice(expectedDevicePath, out edid, out manufacturer);
        }

        /// <inheritdoc/>
        public bool TryReadSingleStoredMonitorDevice(out byte[] edid, out string manufacturer)
        {
            return WindowsDisplayDeviceEnumerator.TryReadSingleStoredMonitorDevice(out edid, out manufacturer);
        }

        /// <inheritdoc/>
        public IntPtr FindMonitor(string sourceName, out bool isPrimary)
        {
            return WindowsDisplayDeviceEnumerator.FindMonitor(sourceName, out isPrimary);
        }

        /// <inheritdoc/>
        public void PopulatePhysicalMonitorInformation(DisplayDeviceInfo display, IntPtr monitor, bool includePhysicalMonitorValues, bool includeVCPValues)
        {
            WindowsDisplayDeviceEnumerator.PopulatePhysicalMonitorInformation(display, monitor, includePhysicalMonitorValues, includeVCPValues);
        }

        #endregion
    }
}
