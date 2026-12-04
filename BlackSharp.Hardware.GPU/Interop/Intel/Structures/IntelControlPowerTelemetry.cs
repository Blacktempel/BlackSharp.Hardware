// SPDX-License-Identifier: MPL-2.0

using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.GPU.Interop.Intel.Structures
{
    /// <summary>
    /// Represents Intel control power telemetry data exchanged with the underlying platform.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    internal struct IntelControlPowerTelemetry
    {
        #region Fields

        /// <summary>
        /// Defines the expected size of size.
        /// </summary>
        public uint                      Size;

        /// <summary>
        /// Carries the version value exchanged with the native API.
        /// </summary>
        public byte                      Version;

        /// <summary>
        /// Carries the time stamp value exchanged with the native API.
        /// </summary>
        public IntelControlTelemetryItem TimeStamp;

        /// <summary>
        /// Carries the GPU energy counter value exchanged with the native API.
        /// </summary>
        public IntelControlTelemetryItem GpuEnergyCounter;

        /// <summary>
        /// Carries the GPU voltage value exchanged with the native API.
        /// </summary>
        public IntelControlTelemetryItem GpuVoltage;

        /// <summary>
        /// Carries the GPU current clock frequency value exchanged with the native API.
        /// </summary>
        public IntelControlTelemetryItem GpuCurrentClockFrequency;

        /// <summary>
        /// Carries the GPU current temperature value exchanged with the native API.
        /// </summary>
        public IntelControlTelemetryItem GpuCurrentTemperature;

        /// <summary>
        /// Carries the global activity counter value exchanged with the native API.
        /// </summary>
        public IntelControlTelemetryItem GlobalActivityCounter;

        /// <summary>
        /// Carries the render compute activity counter value exchanged with the native API.
        /// </summary>
        public IntelControlTelemetryItem RenderComputeActivityCounter;

        /// <summary>
        /// Carries the media activity counter value exchanged with the native API.
        /// </summary>
        public IntelControlTelemetryItem MediaActivityCounter;

        /// <summary>
        /// Carries the GPU power limited value exchanged with the native API.
        /// </summary>
        [MarshalAs(UnmanagedType.Bool)]
        public bool GpuPowerLimited;

        /// <summary>
        /// Carries the GPU temperature limited value exchanged with the native API.
        /// </summary>
        [MarshalAs(UnmanagedType.Bool)]
        public bool GpuTemperatureLimited;

        /// <summary>
        /// Carries the GPU current limited value exchanged with the native API.
        /// </summary>
        [MarshalAs(UnmanagedType.Bool)]
        public bool GpuCurrentLimited;

        /// <summary>
        /// Carries the GPU voltage limited value exchanged with the native API.
        /// </summary>
        [MarshalAs(UnmanagedType.Bool)]
        public bool GpuVoltageLimited;

        /// <summary>
        /// Carries the GPU utilization limited value exchanged with the native API.
        /// </summary>
        [MarshalAs(UnmanagedType.Bool)]
        public bool                      GpuUtilizationLimited;

        /// <summary>
        /// Carries the VRAM energy counter value exchanged with the native API.
        /// </summary>
        public IntelControlTelemetryItem VramEnergyCounter;

        /// <summary>
        /// Carries the VRAM voltage value exchanged with the native API.
        /// </summary>
        public IntelControlTelemetryItem VramVoltage;

        /// <summary>
        /// Carries the VRAM current clock frequency value exchanged with the native API.
        /// </summary>
        public IntelControlTelemetryItem VramCurrentClockFrequency;

        /// <summary>
        /// Carries the VRAM current effective frequency value exchanged with the native API.
        /// </summary>
        public IntelControlTelemetryItem VramCurrentEffectiveFrequency;

        /// <summary>
        /// Carries the VRAM read bandwidth counter value exchanged with the native API.
        /// </summary>
        public IntelControlTelemetryItem VramReadBandwidthCounter;

        /// <summary>
        /// Carries the VRAM write bandwidth counter value exchanged with the native API.
        /// </summary>
        public IntelControlTelemetryItem VramWriteBandwidthCounter;

        /// <summary>
        /// Carries the VRAM current temperature value exchanged with the native API.
        /// </summary>
        public IntelControlTelemetryItem VramCurrentTemperature;

        /// <summary>
        /// Carries the VRAM power limited value exchanged with the native API.
        /// </summary>
        [MarshalAs(UnmanagedType.Bool)]
        public bool VramPowerLimited;

        /// <summary>
        /// Carries the VRAM temperature limited value exchanged with the native API.
        /// </summary>
        [MarshalAs(UnmanagedType.Bool)]
        public bool VramTemperatureLimited;

        /// <summary>
        /// Carries the VRAM current limited value exchanged with the native API.
        /// </summary>
        [MarshalAs(UnmanagedType.Bool)]
        public bool VramCurrentLimited;

        /// <summary>
        /// Carries the VRAM voltage limited value exchanged with the native API.
        /// </summary>
        [MarshalAs(UnmanagedType.Bool)]
        public bool VramVoltageLimited;

        /// <summary>
        /// Carries the VRAM utilization limited value exchanged with the native API.
        /// </summary>
        [MarshalAs(UnmanagedType.Bool)]
        public bool                      VramUtilizationLimited;

        /// <summary>
        /// Carries the total card energy counter value exchanged with the native API.
        /// </summary>
        public IntelControlTelemetryItem TotalCardEnergyCounter;

        /// <summary>
        /// Stores the known PSU entries used by this component.
        /// </summary>
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = IntelGpuControlNativeMethods.PsuCount)]
        public IntelControlPsuInfo[] Psu;

        /// <summary>
        /// Stores the known fan speed entries used by this component.
        /// </summary>
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = IntelGpuControlNativeMethods.FanCount)]
        public IntelControlTelemetryItem[] FanSpeed;

        /// <summary>
        /// Carries the GPU vr temperature value exchanged with the native API.
        /// </summary>
        public IntelControlTelemetryItem GpuVrTemperature;

        /// <summary>
        /// Carries the VRAM vr temperature value exchanged with the native API.
        /// </summary>
        public IntelControlTelemetryItem VramVrTemperature;

        /// <summary>
        /// Carries the sa vr temperature value exchanged with the native API.
        /// </summary>
        public IntelControlTelemetryItem SaVrTemperature;

        /// <summary>
        /// Synchronizes access to state shared by concurrent operations.
        /// </summary>
        public IntelControlTelemetryItem GpuEffectiveClock;

        /// <summary>
        /// Carries the GPU over voltage percent value exchanged with the native API.
        /// </summary>
        public IntelControlTelemetryItem GpuOverVoltagePercent;

        /// <summary>
        /// Carries the GPU power percent value exchanged with the native API.
        /// </summary>
        public IntelControlTelemetryItem GpuPowerPercent;

        /// <summary>
        /// Carries the GPU temperature percent value exchanged with the native API.
        /// </summary>
        public IntelControlTelemetryItem GpuTemperaturePercent;

        /// <summary>
        /// Carries the VRAM read bandwidth value exchanged with the native API.
        /// </summary>
        public IntelControlTelemetryItem VramReadBandwidth;

        /// <summary>
        /// Carries the VRAM write bandwidth value exchanged with the native API.
        /// </summary>
        public IntelControlTelemetryItem VramWriteBandwidth;

        #endregion
    }
}
