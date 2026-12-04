// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.GPU.FanControl
{
    /// <summary>
    /// Defines the contract for GPU fan control source operations.
    /// </summary>
    internal interface IGPUFanControlSource
    {
        #region Public

        /// <summary>
        /// Retrieves fan controls.
        /// </summary>
        /// <param name="hardwareID">The hardware identifier.</param>
        /// <param name="getFanSensorID">The get fan sensor identifier.</param>
        /// <param name="enableWrites">The enable writes used by the operation.</param>
        /// <returns>The requested fan controls entries.</returns>
        IReadOnlyList<GPUFanControlChannel> GetFanControls(
            string hardwareID,
            Func<int, string> getFanSensorID,
            bool enableWrites);

        /// <summary>
        /// Attempts to set manual fan duty percent.
        /// </summary>
        /// <param name="control">The control used by the operation.</param>
        /// <param name="dutyPercent">The duty percent used by the operation.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        bool TrySetManualFanDutyPercent(GPUFanControlChannel control, int dutyPercent);

        /// <summary>
        /// Attempts to set automatic fan control.
        /// </summary>
        /// <param name="control">The control used by the operation.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        bool TrySetAutomaticFanControl(GPUFanControlChannel control);

        #endregion
    }
}
