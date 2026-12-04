// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.GPU.Interop.Intel.Enums;
using BlackSharp.Hardware.GPU.Interop.Intel.Structures;

namespace BlackSharp.Hardware.GPU.Interop.Intel
{
    /// <summary>
    /// Describes the Intel Control API operations required by the sensor reader.
    /// </summary>
    internal interface IIntelGpuControlApi
    {
        /// <summary>
        /// Gets the GPU device handles exposed by the native API.
        /// </summary>
        IntelControlDeviceHandle[] GetDeviceHandles();

        /// <summary>
        /// Reads graphics adapter properties and the optional Windows LUID.
        /// </summary>
        /// <param name="handle">The native adapter handle.</param>
        /// <param name="properties">Receives the adapter properties.</param>
        /// <param name="luid">Receives the adapter LUID, or <see langword="null"/> when none is returned.</param>
        /// <returns><see langword="true"/> when the query succeeds for a graphics adapter.</returns>
        bool TryGetDeviceProperties(IntelControlDeviceHandle handle, out IntelControlDeviceAdapterProperties properties, out ulong? luid);

        /// <summary>
        /// Attempts to execute the TryGetFanHandles native GPU operation.
        /// </summary>
        bool TryGetFanHandles(IntelControlDeviceHandle handle, out IntelControlFanHandle[] fanHandles);

        /// <summary>
        /// Attempts to execute the TryGetFanState native GPU operation.
        /// </summary>
        bool TryGetFanState(IntelControlFanHandle handle, IntelControlFanSpeedUnits units, out int speed);

        /// <summary>
        /// Attempts to execute the TryGetFrequencyHandles native GPU operation.
        /// </summary>
        bool TryGetFrequencyHandles(IntelControlDeviceHandle handle, out IntelControlFrequencyHandle[] frequencyHandles);

        /// <summary>
        /// Attempts to execute the TryGetFrequencyProperties native GPU operation.
        /// </summary>
        bool TryGetFrequencyProperties(IntelControlFrequencyHandle handle, out IntelControlFrequencyProperties properties);

        /// <summary>
        /// Attempts to execute the TryGetFrequencyState native GPU operation.
        /// </summary>
        bool TryGetFrequencyState(IntelControlFrequencyHandle handle, out IntelControlFrequencyState state);

        /// <summary>
        /// Attempts to execute the TryGetTelemetry native GPU operation.
        /// </summary>
        bool TryGetTelemetry(IntelControlDeviceHandle handle, out IntelControlPowerTelemetry telemetry);
    }

}
