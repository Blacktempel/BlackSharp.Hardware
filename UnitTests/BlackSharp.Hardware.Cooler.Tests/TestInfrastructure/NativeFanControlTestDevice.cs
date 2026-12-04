// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Cooler.Devices;
using BlackSharp.Hardware.Cooler.Models;
using BlackSharp.Hardware.Localization;

namespace BlackSharp.Hardware.Cooler.Tests.TestInfrastructure
{
    /// <summary>
    /// Simulates a cooler whose native fan mode cannot be represented by the common control modes.
    /// </summary>
    internal sealed class NativeFanControlTestDevice : CoolerDeviceBase, ICoolerDeviceFanControlState
    {
        #region Constructor

        /// <summary>
        /// Initializes a writable fan control with an unknown common control mode.
        /// </summary>
        internal NativeFanControlTestDevice()
            : base("native-state-test", "Native state test", "Test", "Test", string.Empty, CoolerProtocol.MSICoreLiquid)
        {
            Control = AddFanControl(
                "Fan1",
                new LocalizedSensorName(SensorNameKey.RadiatorFan),
                "sensor",
                ControlType.Fan,
                true,
                true,
                true,
                0,
                "Test control");
        }

        #endregion

        #region Properties

        /// <summary>
        /// Gets the simulated fan control.
        /// </summary>
        internal CoolerFanControlChannel Control { get; }

        /// <summary>
        /// Gets or sets whether the native configuration can be captured.
        /// </summary>
        internal bool CaptureAllowed { get; set; } = true;

        /// <summary>
        /// Gets the number of capture attempts.
        /// </summary>
        internal int CaptureCount { get; private set; }

        /// <summary>
        /// Gets the number of manual writes.
        /// </summary>
        internal int ManualWriteCount { get; private set; }

        /// <summary>
        /// Gets the number of restoration attempts.
        /// </summary>
        internal int RestoreCount { get; private set; }

        #endregion

        #region Public

        /// <inheritdoc/>
        public override bool Refresh()
        {
            return true;
        }

        /// <inheritdoc/>
        public override bool TrySetManualFanDutyPercent(CoolerFanControlChannel control, int dutyPercent)
        {
            if (!ReferenceEquals(control, Control))
            {
                return false;
            }

            ++ManualWriteCount;

            return true;
        }

        #endregion

        #region Private

        /// <inheritdoc/>
        bool ICoolerDeviceFanControlState.TryCaptureFanControlState(CoolerFanControlChannel control)
        {
            ++CaptureCount;

            return ReferenceEquals(control, Control) && CaptureAllowed;
        }

        /// <inheritdoc/>
        bool ICoolerDeviceFanControlState.TryRestoreFanControlState()
        {
            ++RestoreCount;

            return true;
        }

        #endregion
    }
}
