// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Abstractions.Interfaces;
using BlackSharp.Hardware.Abstractions.Models;
using BlackSharp.Hardware.Abstractions.Units;
using BlackSharp.Hardware.AuxiliaryControllers.MSI.Nuc126.Devices;
using BlackSharp.Hardware.AuxiliaryControllers.MSI.Nuc126.Profiles;
using BlackSharp.Hardware.AuxiliaryControllers.MSI.Nuc126.Protocol;
using BlackSharp.Hardware.Localization;

namespace BlackSharp.Hardware.AuxiliaryControllers.MSI.Nuc126.Monitoring
{
    /// <summary>
    /// Provides the nuc 126 hardware implementation used by the hardware monitoring system.
    /// </summary>
    public sealed class Nuc126Hardware : IHardware, IHardwareRefreshStatus, IDisposable
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="Nuc126Hardware"/> class.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        public Nuc126Hardware(INuc126SensorDevice device)
            : this(device, null)
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="Nuc126Hardware"/> class.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="sensorLifecycleOptions">The sensor lifecycle options used by the operation.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="device"/> is <see langword="null"/>.
        /// </exception>
        /// <exception cref="ArgumentException">
        /// Thrown when <paramref name="device"/> does not provide a board profile.
        /// </exception>
        public Nuc126Hardware(INuc126SensorDevice device, SensorLifecycleOptions sensorLifecycleOptions)
        {
            _device = device ?? throw new ArgumentNullException(nameof(device));
            _profile = device.Profile ?? throw new ArgumentException("The NUC126 sensor device must provide a board profile.", nameof(device));

            _sensors = new SensorLifecycleCollection(sensorLifecycleOptions);
        }

        #endregion

        #region Fields

        /// <summary>
        /// Stores the shared water flow definition state used across component instances.
        /// </summary>
        private static readonly Nuc126SensorDefinition s_waterFlowDefinition = new(Nuc126SensorSource.WaterFlow, 0, new LocalizedSensorName(SensorNameKey.WaterFlow), SensorType.Flow, HardwareUnits.LitersPerMinute);

        /// <summary>
        /// Stores the device state associated with this instance.
        /// </summary>
        private readonly INuc126SensorDevice       _device;

        /// <summary>
        /// Stores the profile state associated with this instance.
        /// </summary>
        private readonly Nuc126BoardProfile        _profile;

        /// <summary>
        /// Stores the sensors state associated with this instance.
        /// </summary>
        private readonly SensorLifecycleCollection _sensors;

        /// <summary>
        /// Stores sensor candidates and is reused between refreshes.
        /// </summary>
        private readonly List<ISensor>             _sensorCandidates = new();

        /// <summary>
        /// Stores the finite profile sensor set by stable identifier.
        /// </summary>
        private readonly Dictionary<string, Nuc126Sensor> _sensorCache = new(StringComparer.OrdinalIgnoreCase);

        #endregion

        #region Properties

        /// <inheritdoc/>
        public string ID => _device.ID;

        /// <inheritdoc/>
        public string Name => "MSI NUC126 " + SensorNameTranslation.GetText(SensorNameKey.AuxiliaryController);

        /// <inheritdoc/>
        public HardwareType HardwareType => HardwareType.AuxiliaryController;

        /// <inheritdoc/>
        public string Manufacturer => "MSI";

        /// <inheritdoc/>
        public string Model => "NUC126";

        /// <inheritdoc/>
        public string SerialNumber => string.Empty;

        /// <inheritdoc/>
        public IReadOnlyList<IHardwareInformation> Information => Array.Empty<IHardwareInformation>();

        /// <inheritdoc/>
        public IReadOnlyList<ISensor> Sensors => _sensors.Sensors;

        /// <inheritdoc/>
        public IReadOnlyList<IControl> Controls => Array.Empty<IControl>();

        /// <inheritdoc/>
        public IReadOnlyList<IHardware> SubHardware => Array.Empty<IHardware>();

        /// <inheritdoc/>
        public bool LastRefreshSucceeded { get; private set; }

        #endregion

        #region Public

        /// <inheritdoc/>
        public void Dispose()
        {
            _device.Dispose();
        }

        /// <inheritdoc/>
        public void Refresh()
        {
            LastRefreshSucceeded = _device.TryReadSensors(out var snapshot);

            if (!LastRefreshSucceeded || snapshot == null)
            {
                LastRefreshSucceeded = false;

                _sensors.MarkAllMissing();

                return;
            }

            SynchronizeSensors(snapshot);
        }

        #endregion

        #region Private

        /// <summary>
        /// Processes synchronize sensors for the nuc 126 hardware component.
        /// </summary>
        /// <param name="snapshot">The snapshot used by the operation.</param>
        private void SynchronizeSensors(Nuc126SensorSnapshot snapshot)
        {
            _sensorCandidates.Clear();

            foreach (var definition in _profile.SensorDefinitions)
            {
                AddSensorCandidate(definition, snapshot.GetValue(definition), _sensorCandidates);
            }

            AddSensorCandidate(s_waterFlowDefinition, snapshot.WaterFlow, _sensorCandidates);

            _sensors.Synchronize(_sensorCandidates);
        }

        /// <summary>
        /// Adds sensor candidate.
        /// </summary>
        /// <param name="definition">The definition used by the operation.</param>
        /// <param name="value">The value to use for add sensor candidate.</param>
        /// <param name="sensors">The sensors used by the operation.</param>
        private void AddSensorCandidate(
            Nuc126SensorDefinition definition,
            double? value,
            ICollection<ISensor> sensors)
        {
            if (!_sensorCache.TryGetValue(definition.ID, out var sensor))
            {
                sensor = new Nuc126Sensor(definition);

                _sensorCache.Add(definition.ID, sensor);
            }

            sensor.Value = value;

            sensors.Add(sensor);
        }

        #endregion
    }
}
