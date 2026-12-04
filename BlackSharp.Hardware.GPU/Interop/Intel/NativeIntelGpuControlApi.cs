// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.GPU.Interop.Intel.Enums;
using BlackSharp.Hardware.GPU.Interop.Intel.Structures;
using System.Diagnostics.CodeAnalysis;

namespace BlackSharp.Hardware.GPU.Interop.Intel
{
    /// <summary>
    /// Forwards Intel Control API operations to the optional native driver library.
    /// </summary>
    [ExcludeFromCodeCoverage]
    internal sealed class NativeIntelGpuControlApi : IIntelGpuControlApi
    {
        /// <inheritdoc/>
        public IntelControlDeviceHandle[] GetDeviceHandles() => IntelGpuControlNativeMethods.GetDeviceHandles();

        /// <inheritdoc/>
        public bool TryGetDeviceProperties(IntelControlDeviceHandle handle, out IntelControlDeviceAdapterProperties properties, out ulong? luid)
        {
            return IntelGpuControlNativeMethods.TryGetDeviceProperties(handle, out properties, out luid);
        }

        /// <inheritdoc/>
        public bool TryGetFanHandles(IntelControlDeviceHandle handle, out IntelControlFanHandle[] fanHandles) => IntelGpuControlNativeMethods.TryGetFanHandles(handle, out fanHandles);

        /// <inheritdoc/>
        public bool TryGetFanState(IntelControlFanHandle handle, IntelControlFanSpeedUnits units, out int speed) => IntelGpuControlNativeMethods.TryGetFanState(handle, units, out speed);

        /// <inheritdoc/>
        public bool TryGetFrequencyHandles(IntelControlDeviceHandle handle, out IntelControlFrequencyHandle[] frequencyHandles) => IntelGpuControlNativeMethods.TryGetFrequencyHandles(handle, out frequencyHandles);

        /// <inheritdoc/>
        public bool TryGetFrequencyProperties(IntelControlFrequencyHandle handle, out IntelControlFrequencyProperties properties) => IntelGpuControlNativeMethods.TryGetFrequencyProperties(handle, out properties);

        /// <inheritdoc/>
        public bool TryGetFrequencyState(IntelControlFrequencyHandle handle, out IntelControlFrequencyState state) => IntelGpuControlNativeMethods.TryGetFrequencyState(handle, out state);

        /// <inheritdoc/>
        public bool TryGetTelemetry(IntelControlDeviceHandle handle, out IntelControlPowerTelemetry telemetry) => IntelGpuControlNativeMethods.TryGetTelemetry(handle, out telemetry);
    }
}
