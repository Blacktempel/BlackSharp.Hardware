// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions.Events;
using BlackSharp.Hardware.Abstractions.Interfaces;
using BlackSharp.Hardware.Abstractions.Models;
using BlackSharp.Hardware.Abstractions.Monitoring;
using BlackSharp.Hardware.Memory.Hardware;
using BlackSharp.Hardware.Memory.Reading;

namespace BlackSharp.Hardware.Memory.Provider
{
    /// <summary>
    /// Provides system memory hardware services to the hardware monitoring pipeline.
    /// </summary>
    public sealed class SystemMemoryHardwareProvider :
        IHardwareProvider,
        IHardwareChangeNotifier<SystemMemoryHardware>
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="SystemMemoryHardwareProvider"/> class.
        /// </summary>
        public SystemMemoryHardwareProvider()
            : this(new SystemMemoryReader(), null)
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="SystemMemoryHardwareProvider"/> class.
        /// </summary>
        /// <param name="sensorLifecycleOptions">The sensor lifecycle options used by the operation.</param>
        public SystemMemoryHardwareProvider(SensorLifecycleOptions sensorLifecycleOptions)
            : this(new SystemMemoryReader(), sensorLifecycleOptions)
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="SystemMemoryHardwareProvider"/> class.
        /// </summary>
        /// <param name="reader">The system-memory reader used by the provider.</param>
        /// <param name="sensorLifecycleOptions">The sensor lifecycle options used by the operation.</param>
        internal SystemMemoryHardwareProvider(
            ISystemMemoryReader reader,
            SensorLifecycleOptions sensorLifecycleOptions)
        {
            _reader                 = reader ?? throw new ArgumentNullException(nameof(reader));
            _sensorLifecycleOptions = sensorLifecycleOptions?.Clone() ?? new SensorLifecycleOptions();
        }

        #endregion

        #region Fields

        /// <summary>
        /// Stores the system-memory reader associated with this instance.
        /// </summary>
        private readonly ISystemMemoryReader                         _reader;

        /// <summary>
        /// Stores the sensor lifecycle options state associated with this instance.
        /// </summary>
        private readonly SensorLifecycleOptions                      _sensorLifecycleOptions;

        /// <summary>
        /// Stores the hardware change tracker state associated with this instance.
        /// </summary>
        private readonly HardwareChangeTracker<SystemMemoryHardware> _hardwareChangeTracker = new();

        #endregion

        #region Properties

        /// <inheritdoc/>
        public IReadOnlyList<SystemMemoryHardware> Hardware => _hardwareChangeTracker.Hardware;

        #endregion

        #region Public

        /// <inheritdoc/>
        public IReadOnlyList<IHardware> DiscoverHardware()
        {
            return DiscoverSystemMemoryHardware().Cast<IHardware>().ToArray();
        }

        /// <summary>
        /// Discovers system memory hardware.
        /// </summary>
        /// <returns>The discover system memory hardware entries.</returns>
        public IReadOnlyList<SystemMemoryHardware> DiscoverSystemMemoryHardware()
        {
            var result = new[] { new SystemMemoryHardware(_reader, _sensorLifecycleOptions) };

            var changes = _hardwareChangeTracker.Update(result);

            HardwareChangeTracker<SystemMemoryHardware>.RaiseChanges(this, HardwareChanged, changes);

            return result;
        }

        #endregion

        #region Events

        /// <inheritdoc/>
        public event EventHandler<HardwareChangedEventArgs<SystemMemoryHardware>> HardwareChanged;

        #endregion
    }
}
