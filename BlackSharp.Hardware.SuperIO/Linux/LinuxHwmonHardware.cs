// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions;
using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Abstractions.Interfaces;
using BlackSharp.Hardware.Abstractions.Models;
using BlackSharp.Hardware.Abstractions.Monitoring;

namespace BlackSharp.Hardware.SuperIO.Linux
{
    /// <summary>
    /// Provides the Linux hwmon hardware implementation used by the hardware monitoring system.
    /// </summary>
    internal sealed class LinuxHwmonHardware :
        IHardware,
        IHardwareRefreshStatus,
        IFanControlController,
        IFanControlRefreshableHardware
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="LinuxHwmonHardware"/> class.
        /// </summary>
        /// <param name="hwmonPath">The hwmon path used by the operation.</param>
        /// <param name="deviceName">The device name involved in the operation.</param>
        /// <param name="deviceLabel">The device label involved in the operation.</param>
        /// <param name="sensorLifecycleOptions">The sensor lifecycle options used by the operation.</param>
        /// <param name="enableFanControlWrites">The enable fan control writes used by the operation.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="hwmonPath"/> is <see langword="null"/>.
        /// </exception>
        public LinuxHwmonHardware(
            string hwmonPath,
            string deviceName,
            string deviceLabel,
            SensorLifecycleOptions sensorLifecycleOptions,
            bool enableFanControlWrites)
        {
            _hwmonPath = hwmonPath ?? throw new ArgumentNullException(nameof(hwmonPath));
            _sensors   = new SensorLifecycleCollection(sensorLifecycleOptions);

            Model        = deviceName ?? string.Empty;
            Name         = string.IsNullOrWhiteSpace(deviceLabel) ? Model : deviceLabel;
            Manufacturer = LinuxHwmonDeviceClassifier.GetManufacturer(Model);
            HardwareType = LinuxHwmonDeviceClassifier.GetHardwareType(Model);

            ID           = HardwareIDUtilities.CreatePathID(
                "LinuxHwmon",
                HardwareIDUtilities.SanitizeSegment(Model, "Device"),
                GetIdentityPath(_hwmonPath));

            _fanControls = LinuxHwmonFanControl.Discover(ID, _hwmonPath, enableFanControlWrites);

            Refresh();
            RefreshFanControls();
        }

        #endregion

        #region Fields

        /// <summary>
        /// Stores the hwmon path state associated with this instance.
        /// </summary>
        private readonly string                    _hwmonPath;

        /// <summary>
        /// Stores the sensors state associated with this instance.
        /// </summary>
        private readonly SensorLifecycleCollection _sensors;
        private readonly IReadOnlyList<LinuxHwmonFanControl> _fanControls;
        private readonly FanControlStateRestorer _fanControlStateRestorer = new();

        #endregion

        #region Properties

        /// <inheritdoc/>
        public IReadOnlyList<IControl> Controls => _fanControls;

        /// <inheritdoc/>
        public HardwareType HardwareType { get; }

        /// <inheritdoc/>
        public string ID { get; }

        /// <inheritdoc/>
        public IReadOnlyList<IHardwareInformation> Information => Array.Empty<IHardwareInformation>();

        /// <inheritdoc/>
        public bool LastRefreshSucceeded { get; private set; }

        /// <summary>
        /// Gets or sets the last refresh utc.
        /// </summary>
        public DateTime? LastRefreshUtc { get; private set; }

        /// <inheritdoc/>
        public string Manufacturer { get; }

        /// <inheritdoc/>
        public string Model { get; }

        /// <inheritdoc/>
        public string Name { get; }

        /// <inheritdoc/>
        public IReadOnlyList<ISensor> Sensors => _sensors.Sensors;

        /// <inheritdoc/>
        public string SerialNumber => string.Empty;

        /// <inheritdoc/>
        public IReadOnlyList<IHardware> SubHardware => Array.Empty<IHardware>();

        #endregion

        #region Public

        /// <inheritdoc/>
        public void Dispose()
        {
            _fanControlStateRestorer.TryRestore(this, Controls);
        }

        /// <inheritdoc/>
        public void Refresh()
        {
            try
            {
                if (!Directory.Exists(_hwmonPath))
                {
                    LastRefreshSucceeded = false;
                    _sensors.MarkAllMissing();

                    return;
                }

                var readings = LinuxHwmonSensorReader.ReadSensors(ID, _hwmonPath);

                LastRefreshSucceeded = readings.Any(sensor => SensorValue.IsValid(sensor.Value));

                _sensors.Synchronize(readings);
            }
            catch
            {
                LastRefreshSucceeded = false;
                _sensors.MarkAllMissing();
            }
            finally
            {
                LastRefreshUtc = DateTime.UtcNow;
            }
        }

        /// <inheritdoc/>
        public void RefreshFanControls()
        {
            foreach (var control in _fanControls)
            {
                control.Refresh();
            }
        }

        /// <inheritdoc/>
        public bool TrySetAutomaticFanControl(IFanControl control)
        {
            return control is LinuxHwmonFanControl hwmonControl
                && _fanControls.Contains(hwmonControl)
                && _fanControlStateRestorer.TryCapture(hwmonControl)
                && hwmonControl.TrySetAutomatic();
        }

        /// <inheritdoc/>
        public bool TrySetFanControlMode(IFanControl control, FanControlMode mode)
        {
            switch (mode)
            {
                case FanControlMode.Automatic:
                    return TrySetAutomaticFanControl(control);
                case FanControlMode.ManualDuty:
                    return control is LinuxHwmonFanControl hwmonControl
                        && hwmonControl.CurrentDutyPercent.HasValue
                        && TrySetManualFanDutyPercent(
                            control,
                            (int)Math.Round(hwmonControl.CurrentDutyPercent.Value, MidpointRounding.AwayFromZero));
                default:
                    return false;
            }
        }

        /// <inheritdoc/>
        public bool TrySetManualFanDutyPercent(IFanControl control, int dutyPercent)
        {
            return control is LinuxHwmonFanControl hwmonControl
                && _fanControls.Contains(hwmonControl)
                && _fanControlStateRestorer.TryCapture(hwmonControl)
                && hwmonControl.TrySetManualDutyPercent(dutyPercent);
        }

        #endregion

        #region Private

        /// <summary>
        /// Retrieves identity path.
        /// </summary>
        /// <param name="hwmonPath">The hwmon path used by the operation.</param>
        /// <returns>The requested identity path.</returns>
        private static string GetIdentityPath(string hwmonPath)
        {
#if NET6_0_OR_GREATER
            try
            {
                var device = new DirectoryInfo(Path.Combine(hwmonPath, "device"));

                if (device.Exists)
                {
                    var resolvedDevice = device.ResolveLinkTarget(returnFinalTarget: true);

                    if (resolvedDevice != null)
                    {
                        return resolvedDevice.FullName;
                    }
                }

                var hwmon = new DirectoryInfo(hwmonPath);
                var resolvedHwmon = hwmon.ResolveLinkTarget(returnFinalTarget: true);

                if (resolvedHwmon != null)
                {
                    return resolvedHwmon.FullName;
                }
            }
            catch
            {
            }
#endif

            try
            {
                return Path.GetFullPath(hwmonPath);
            }
            catch
            {
                return hwmonPath;
            }
        }

        #endregion
    }
}
