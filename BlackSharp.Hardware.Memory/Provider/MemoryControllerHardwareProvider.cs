// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Driver.Devices;
using BlackSharp.Hardware.Abstractions.Events;
using BlackSharp.Hardware.Abstractions.Interfaces;
using BlackSharp.Hardware.Abstractions.Models;
using BlackSharp.Hardware.Abstractions.Monitoring;
using BlackSharp.Hardware.Memory.Access;
using BlackSharp.Hardware.Memory.Hardware;
using BlackSharp.Hardware.Memory.Reading;

namespace BlackSharp.Hardware.Memory.Provider
{
    /// <summary>
    /// Provides memory controller hardware services to the hardware monitoring pipeline.
    /// </summary>
    public sealed class MemoryControllerHardwareProvider :
        IHardwareProvider,
        IHardwareChangeNotifier<MemoryControllerHardware>
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MemoryControllerHardwareProvider"/> class.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        public MemoryControllerHardwareProvider(DriverDevice device)
            : this(new DriverMemoryControllerAccess(device), null)
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="MemoryControllerHardwareProvider"/> class.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="sensorLifecycleOptions">The sensor lifecycle options used by the operation.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="device"/> is <see langword="null"/>.
        /// </exception>
        public MemoryControllerHardwareProvider(DriverDevice device, SensorLifecycleOptions sensorLifecycleOptions)
            : this(new DriverMemoryControllerAccess(device), sensorLifecycleOptions)
        {
        }

        /// <summary>
        /// Initializes a provider using a caller-owned memory-controller implementation.
        /// </summary>
        /// <param name="access">The caller-owned memory-controller access implementation.</param>
        /// <param name="sensorLifecycleOptions">The sensor lifecycle options used by the operation.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="access"/> is <see langword="null"/>.
        /// </exception>
        public MemoryControllerHardwareProvider(
            IMemoryControllerAccess access,
            SensorLifecycleOptions sensorLifecycleOptions = null)
        {
            _access = access ?? throw new ArgumentNullException(nameof(access));

            _sensorLifecycleOptions = sensorLifecycleOptions?.Clone() ?? new SensorLifecycleOptions();
        }

        /// <summary>
        /// Initializes a provider from an aggregate memory capability source.
        /// </summary>
        /// <param name="hardwareAccess">The aggregate memory capability source.</param>
        /// <param name="sensorLifecycleOptions">The sensor lifecycle options used by the operation.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="hardwareAccess"/> is <see langword="null"/>.
        /// </exception>
        public MemoryControllerHardwareProvider(
            IMemoryHardwareAccess hardwareAccess,
            SensorLifecycleOptions sensorLifecycleOptions = null)
        {
            if (hardwareAccess == null)
            {
                throw new ArgumentNullException(nameof(hardwareAccess));
            }

            hardwareAccess.TryGetMemoryControllerAccess(out var access);

            _access = access;
            _sensorLifecycleOptions = sensorLifecycleOptions?.Clone() ?? new SensorLifecycleOptions();
        }

        #endregion

        #region Fields

        /// <summary>
        /// Stores the device state associated with this instance.
        /// </summary>
        private readonly IMemoryControllerAccess                         _access;

        /// <summary>
        /// Stores the sensor lifecycle options state associated with this instance.
        /// </summary>
        private readonly SensorLifecycleOptions                          _sensorLifecycleOptions;

        /// <summary>
        /// Stores the hardware change tracker state associated with this instance.
        /// </summary>
        private readonly HardwareChangeTracker<MemoryControllerHardware> _hardwareChangeTracker = new();

        #endregion

        #region Properties

        /// <inheritdoc/>
        public IReadOnlyList<MemoryControllerHardware> Hardware => _hardwareChangeTracker.Hardware;

        #endregion

        #region Public

        /// <inheritdoc/>
        public IReadOnlyList<IHardware> DiscoverHardware()
        {
            return DiscoverMemoryControllerHardware().Cast<IHardware>().ToArray();
        }

        /// <summary>
        /// Discovers memory controller hardware.
        /// </summary>
        /// <returns>The discover memory controller hardware entries.</returns>
        public IReadOnlyList<MemoryControllerHardware> DiscoverMemoryControllerHardware()
        {
            if (_access == null)
            {
                var unavailableChanges = _hardwareChangeTracker.Update(Array.Empty<MemoryControllerHardware>());

                HardwareChangeTracker<MemoryControllerHardware>.RaiseChanges(this, HardwareChanged, unavailableChanges);

                return Array.Empty<MemoryControllerHardware>();
            }

            var hardware = new MemoryControllerHardware(new MemoryControllerReader(_access), _sensorLifecycleOptions);

            var result = hardware.Sensors.Count == 0
                ? Array.Empty<MemoryControllerHardware>()
                : new[] { hardware };

            var changes =
                _hardwareChangeTracker.Update(result);

            HardwareChangeTracker<MemoryControllerHardware>.RaiseChanges(this, HardwareChanged, changes);

            return result;
        }

        #endregion

        #region Events

        /// <inheritdoc/>
        public event EventHandler<HardwareChangedEventArgs<MemoryControllerHardware>> HardwareChanged;

        #endregion
    }
}
