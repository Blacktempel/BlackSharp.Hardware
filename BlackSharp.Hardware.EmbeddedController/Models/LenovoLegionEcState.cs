// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.EmbeddedController.Models
{
    /// <summary>
    /// Contains decoded Legion EC measurements and active fan targets.
    /// </summary>
    public sealed class LenovoLegionEcState
    {
        #region Constructor

        /// <summary>
        /// Stores the supplied measurements, target percentages and pending-restoration mask.
        /// </summary>
        /// <param name="fan1Rpm">The CPU fan speed in revolutions per minute, or null when unavailable.</param>
        /// <param name="fan2Rpm">The GPU fan speed in revolutions per minute, or null when unavailable.</param>
        /// <param name="cpuTemperature">The CPU temperature in Celsius, or null when unavailable.</param>
        /// <param name="gpuTemperature">The GPU temperature in Celsius, or null when unavailable.</param>
        /// <param name="systemTemperature">The system temperature in Celsius, or null when unavailable.</param>
        /// <param name="manualMask">The active manual-control bits for CPU and GPU respectively.</param>
        /// <param name="fan1TargetPercent">The CPU target percentage of its original maximum RPM, or null when unknown.</param>
        /// <param name="fan2TargetPercent">The GPU target percentage of its original maximum RPM, or null when unknown.</param>
        /// <param name="restorationPendingMask">The fan write attempts retained by the querying logical caller.</param>
        public LenovoLegionEcState(
            uint? fan1Rpm,
            uint? fan2Rpm,
            byte? cpuTemperature,
            byte? gpuTemperature,
            byte? systemTemperature,
            uint manualMask,
            byte? fan1TargetPercent,
            byte? fan2TargetPercent,
            uint restorationPendingMask = 0)
        {
            Fan1Rpm                = fan1Rpm;
            Fan2Rpm                = fan2Rpm;
            CpuTemperature         = cpuTemperature;
            GpuTemperature         = gpuTemperature;
            SystemTemperature      = systemTemperature;
            ManualMask             = manualMask;
            Fan1TargetPercent      = fan1TargetPercent;
            Fan2TargetPercent      = fan2TargetPercent;
            RestorationPendingMask = restorationPendingMask;
        }

        #endregion

        #region Properties

        /// <summary>
        /// Gets the CPU fan speed in revolutions per minute, or null when unavailable.
        /// </summary>
        public uint? Fan1Rpm { get; }

        /// <summary>
        /// Gets the GPU fan speed in revolutions per minute, or null when unavailable.
        /// </summary>
        public uint? Fan2Rpm { get; }

        /// <summary>
        /// Gets the CPU temperature in Celsius, or null when unavailable.
        /// </summary>
        public byte? CpuTemperature { get; }

        /// <summary>
        /// Gets the GPU temperature in Celsius, or null when unavailable.
        /// </summary>
        public byte? GpuTemperature { get; }

        /// <summary>
        /// Gets the system temperature in Celsius, or null when unavailable.
        /// </summary>
        public byte? SystemTemperature { get; }

        /// <summary>
        /// Gets the active manual-control bits for CPU and GPU respectively.
        /// </summary>
        public uint ManualMask { get; }

        /// <summary>
        /// Gets the CPU target percentage of its original maximum RPM, or null when unknown.
        /// </summary>
        public byte? Fan1TargetPercent { get; }

        /// <summary>
        /// Gets the GPU target percentage of its original maximum RPM, or null when unknown.
        /// </summary>
        public byte? Fan2TargetPercent { get; }

        /// <summary>
        /// Gets the querying logical caller's fan write attempts that may require restoration.
        /// </summary>
        public uint RestorationPendingMask { get; }

        #endregion
    }
}
