// SPDX-License-Identifier: MPL-2.0

using System.Diagnostics;

namespace BlackSharp.Hardware.Abstractions
{
    /// <summary>
    /// Provides the hardware performance measurement collector implementation used by the hardware monitoring system.
    /// </summary>
    /// <remarks>
    /// Measurements accumulate until <see cref="Clear"/> is called. Long-lived callers should clear them
    /// between measurement windows or otherwise bound how often they add measurements.
    /// </remarks>
    public sealed class HardwarePerformanceMeasurementCollector
    {
        #region Fields

        /// <summary>
        /// Stores the known measurements entries used by this component.
        /// </summary>
        private readonly List<HardwarePerformanceMeasurement> _measurements = new();

        /// <summary>
        /// Synchronizes access to state shared by concurrent operations.
        /// </summary>
        private readonly object                               _syncRoot     = new();

        #endregion

        #region Public

        /// <summary>
        /// Processes clear for the hardware performance measurement collector component.
        /// </summary>
        public void Clear()
        {
            lock (_syncRoot)
            {
                _measurements.Clear();
            }
        }

        /// <summary>
        /// Processes add for the hardware performance measurement collector component.
        /// </summary>
        /// <param name="measurement">The measurement used by the operation.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="measurement"/> is <see langword="null"/>.
        /// </exception>
        public void Add(HardwarePerformanceMeasurement measurement)
        {
            if (measurement == null)
            {
                throw new ArgumentNullException(nameof(measurement));
            }

            lock (_syncRoot)
            {
                _measurements.Add(measurement);
            }
        }

        /// <summary>
        /// Adds range.
        /// </summary>
        /// <param name="measurements">The measurements used by the operation.</param>
        public void AddRange(IEnumerable<HardwarePerformanceMeasurement> measurements)
        {
            if (measurements == null)
            {
                return;
            }

            foreach (var measurement in measurements)
            {
                if (measurement != null)
                {
                    Add(measurement);
                }
            }
        }

        /// <summary>
        /// Processes snapshot for the hardware performance measurement collector component.
        /// </summary>
        /// <returns>The snapshot entries.</returns>
        public IReadOnlyList<HardwarePerformanceMeasurement> Snapshot()
        {
            lock (_syncRoot)
            {
                return _measurements.ToArray();
            }
        }

        /// <summary>
        /// Processes measure for the hardware performance measurement collector component.
        /// </summary>
        /// <typeparam name="T">The T type.</typeparam>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <param name="action">The operation to execute.</param>
        /// <returns>The value produced by measure.</returns>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="action"/> is <see langword="null"/>.
        /// </exception>
        public T Measure<T>(string name, Func<T> action)
        {
            if (action == null)
            {
                throw new ArgumentNullException(nameof(action));
            }

            var stopwatch = Stopwatch.StartNew();

            try
            {
                return action();
            }
            finally
            {
                stopwatch.Stop();

                Add(new HardwarePerformanceMeasurement(name, stopwatch.Elapsed));
            }
        }

        /// <summary>
        /// Processes measure for the hardware performance measurement collector component.
        /// </summary>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <param name="action">The operation to execute.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="action"/> is <see langword="null"/>.
        /// </exception>
        public void Measure(string name, Action action)
        {
            if (action == null)
            {
                throw new ArgumentNullException(nameof(action));
            }

            var stopwatch = Stopwatch.StartNew();

            try
            {
                action();
            }
            finally
            {
                stopwatch.Stop();

                Add(new HardwarePerformanceMeasurement(name, stopwatch.Elapsed));
            }
        }

        #endregion
    }
}
