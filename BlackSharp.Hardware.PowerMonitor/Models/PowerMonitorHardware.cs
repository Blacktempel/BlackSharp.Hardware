// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Abstractions.Interfaces;
using BlackSharp.Hardware.Abstractions.Monitoring;
using BlackSharp.Hardware.PowerMonitor.Devices;
using BlackSharp.Hardware.PowerMonitor.Enums;

namespace BlackSharp.Hardware.PowerMonitor.Models
{
    /// <summary>
    /// Provides the power monitor hardware implementation used by the hardware monitoring system.
    /// </summary>
    public sealed class PowerMonitorHardware :
        IHardware,
        IHardwareRefreshStatus,
        IFanControlController
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="PowerMonitorHardware"/> class.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="device"/> is <see langword="null"/>.
        /// </exception>
        internal PowerMonitorHardware(IPowerMonitorDevice device)
        {
            _device = device ?? throw new ArgumentNullException(nameof(device));
        }

        #endregion

        #region Fields

        /// <summary>
        /// Stores the device state associated with this instance.
        /// </summary>
        private readonly IPowerMonitorDevice _device;

        /// <summary>
        /// Stores the fan control state restorer associated with this instance.
        /// </summary>
        private readonly FanControlStateRestorer _fanControlStateRestorer = new();

        #endregion

        #region Properties

        /// <inheritdoc/>
        public string ID => _device.ID;

        /// <inheritdoc/>
        public string Name => _device.Name;

        /// <inheritdoc/>
        public HardwareType HardwareType => HardwareType.PowerMonitor;

        /// <inheritdoc/>
        public string Manufacturer => _device.Manufacturer;

        /// <inheritdoc/>
        public string Model => _device.Model;

        /// <inheritdoc/>
        public string SerialNumber => _device.SerialNumber;

        /// <summary>
        /// Gets the hardware version.
        /// </summary>
        public string HardwareVersion => _device.HardwareVersion;

        /// <summary>
        /// Gets the firmware version.
        /// </summary>
        public string FirmwareVersion => _device.FirmwareVersion;

        /// <summary>
        /// Gets the protocol.
        /// </summary>
        public PowerMonitorProtocol Protocol => _device.Protocol;

        /// <inheritdoc/>
        public IReadOnlyList<IHardwareInformation> Information => Array.Empty<IHardwareInformation>();

        /// <inheritdoc/>
        public IReadOnlyList<ISensor> Sensors => _device.Sensors;

        /// <summary>
        /// Gets the fan controls associated with this instance.
        /// </summary>
        public IReadOnlyList<PowerMonitorFanControlChannel> FanControls => _device.FanControls;

        /// <inheritdoc/>
        public IReadOnlyList<IControl> Controls => _device.FanControls;

        /// <inheritdoc/>
        public IReadOnlyList<IHardware> SubHardware => Array.Empty<IHardware>();

        /// <inheritdoc/>
        public bool LastRefreshSucceeded { get; private set; }

        /// <summary>
        /// Gets or sets the last refresh utc.
        /// </summary>
        public DateTime? LastRefreshUtc { get; private set; }

        #endregion

        #region Public

        /// <inheritdoc/>
        public void Dispose()
        {
            _fanControlStateRestorer.TryRestore(this, Controls);

            _device.Dispose();
        }

        /// <inheritdoc/>
        public void Refresh()
        {
            LastRefreshSucceeded = _device.Refresh();
            LastRefreshUtc       = DateTime.UtcNow;
        }

        /// <summary>
        /// Attempts to set manual fan duty percent.
        /// </summary>
        /// <param name="control">The control used by the operation.</param>
        /// <param name="dutyPercent">The duty percent used by the operation.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        public bool TrySetManualFanDutyPercent(PowerMonitorFanControlChannel control, int dutyPercent)
        {
            return control != null
                && FanControls.Contains(control)
                && _fanControlStateRestorer.TryCapture(control)
                && _device.TrySetManualFanDutyPercent(control, dutyPercent);
        }

        /// <summary>
        /// Attempts to set fan control mode.
        /// </summary>
        /// <param name="control">The control used by the operation.</param>
        /// <param name="mode">The mode used by the operation.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        public bool TrySetFanControlMode(PowerMonitorFanControlChannel control, FanControlMode mode)
        {
            return control != null
                && FanControls.Contains(control)
                && _fanControlStateRestorer.TryCapture(control)
                && _device.TrySetFanControlMode(control, mode);
        }

        /// <summary>
        /// Attempts to set automatic fan control.
        /// </summary>
        /// <param name="control">The control used by the operation.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        public bool TrySetAutomaticFanControl(PowerMonitorFanControlChannel control)
        {
            return control != null
                && FanControls.Contains(control)
                && _fanControlStateRestorer.TryCapture(control)
                && _device.TrySetAutomaticFanControl(control);
        }

        #endregion

        #region Private

        /// <inheritdoc/>
        bool IFanControlController.TrySetManualFanDutyPercent(IFanControl control, int dutyPercent)
        {
            return control is PowerMonitorFanControlChannel fanControl
                && TrySetManualFanDutyPercent(fanControl, dutyPercent);
        }

        /// <inheritdoc/>
        bool IFanControlController.TrySetFanControlMode(IFanControl control, FanControlMode mode)
        {
            return control is PowerMonitorFanControlChannel fanControl
                && TrySetFanControlMode(fanControl, mode);
        }

        /// <inheritdoc/>
        bool IFanControlController.TrySetAutomaticFanControl(IFanControl control)
        {
            return control is PowerMonitorFanControlChannel fanControl
                && TrySetAutomaticFanControl(fanControl);
        }

        #endregion
    }
}
