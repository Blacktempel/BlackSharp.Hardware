// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Logging;
using BlackSharp.Hardware.Abstractions.Interfaces;

namespace BlackSharp.Hardware.Abstractions
{
    /// <summary>
    /// Provides a base implementation for hardware performance diagnostic provider.
    /// </summary>
    public abstract class HardwarePerformanceDiagnosticProviderBase :
        IHardwarePerformanceDiagnosticProvider
    {
        #region Fields

        /// <summary>
        /// Stores the performance measurements state associated with this instance.
        /// </summary>
        private readonly HardwarePerformanceMeasurementCollector _performanceMeasurements = new();

        #endregion

        #region Public

        /// <inheritdoc/>
        public IReadOnlyList<HardwarePerformanceMeasurement> GetPerformanceMeasurements()
        {
            return _performanceMeasurements.Snapshot();
        }

        #endregion

        #region Protected

        /// <summary>
        /// Clears performance measurements.
        /// </summary>
        protected void ClearPerformanceMeasurements()
        {
            _performanceMeasurements.Clear();
        }

        /// <summary>
        /// Adds performance measurement.
        /// </summary>
        /// <param name="measurement">The measurement used by the operation.</param>
        protected void AddPerformanceMeasurement(HardwarePerformanceMeasurement measurement)
        {
            _performanceMeasurements.Add(measurement);
        }

        /// <summary>
        /// Adds performance measurements.
        /// </summary>
        /// <param name="measurements">The measurements used by the operation.</param>
        protected void AddPerformanceMeasurements(IEnumerable<HardwarePerformanceMeasurement> measurements)
        {
            _performanceMeasurements.AddRange(measurements);
        }

        /// <summary>
        /// Measures performance.
        /// </summary>
        /// <typeparam name="T">The T type.</typeparam>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <param name="action">The operation to execute.</param>
        /// <returns>The measured performance value.</returns>
        protected T MeasurePerformance<T>(string name, Func<T> action)
        {
            return _performanceMeasurements.Measure(name, action);
        }

        /// <summary>
        /// Measures performance.
        /// </summary>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <param name="action">The operation to execute.</param>
        protected void MeasurePerformance(string name, Action action)
        {
            _performanceMeasurements.Measure(name, action);
        }

        /// <summary>
        /// Attempts to reuse existing hardware.
        /// </summary>
        /// <typeparam name="TDevice">The device type.</typeparam>
        /// <typeparam name="THardware">The hardware type.</typeparam>
        /// <param name="hardware">The hardware used by the operation.</param>
        /// <param name="hardwareIDs">The hardware IDs used by the operation.</param>
        /// <param name="existingByID">The existing by identifier.</param>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="logger">Optional diagnostics for reused devices.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        protected static bool TryReuseExistingHardware<TDevice, THardware>(
            ICollection<THardware> hardware,
            ISet<string> hardwareIDs,
            IReadOnlyDictionary<string, THardware> existingByID,
            TDevice device,
            ILogger logger = null)
            where TDevice : class, IHardwareDevice
            where THardware : class, IHardware
        {
            if (device == null
             || existingByID == null
             || !existingByID.TryGetValue(device.ID, out var existing)
             || Monitoring.HardwareRefreshStatusUtilities.ShouldReplace(existing))
            {
                return false;
            }

            device.Dispose();

            if (hardwareIDs.Add(existing.ID))
            {
                hardware.Add(existing);

                logger?.Log(LogLevel.Debug, typeof(THardware).Name,
                    $"Reused existing hardware ID '{existing.ID}' during device rediscovery.");
            }

            return true;
        }

        /// <summary>
        /// Initializes a unique device, creates its hardware model, and performs its first refresh.
        /// </summary>
        /// <typeparam name="TDevice">The transport device type.</typeparam>
        /// <typeparam name="THardware">The hardware model type.</typeparam>
        /// <param name="hardware">The destination hardware collection.</param>
        /// <param name="hardwareIDs">The set of identifiers already added.</param>
        /// <param name="device">The device to initialize.</param>
        /// <param name="measurementName">The measurement name prefix.</param>
        /// <param name="hardwareFactory">Creates the hardware model.</param>
        /// <param name="refresh">Refreshes the hardware model.</param>
        /// <param name="logger">Optional diagnostics for skipped or failed device initialization.</param>
        /// <returns><see langword="true"/> when the hardware model was added.</returns>
        protected bool TryAddHardwareDevice<TDevice, THardware>(
            ICollection<THardware> hardware,
            ISet<string> hardwareIDs,
            TDevice device,
            string measurementName,
            Func<TDevice, THardware> hardwareFactory,
            Action<THardware> refresh,
            ILogger logger = null)
            where TDevice : class, IHardwareDevice
        {
            if (hardware == null)
            {
                throw new ArgumentNullException(nameof(hardware));
            }

            if (hardwareIDs == null)
            {
                throw new ArgumentNullException(nameof(hardwareIDs));
            }

            if (hardwareFactory == null)
            {
                throw new ArgumentNullException(nameof(hardwareFactory));
            }

            if (refresh == null)
            {
                throw new ArgumentNullException(nameof(refresh));
            }

            if (device == null)
            {
                logger?.Log(LogLevel.Debug, measurementName, "The transport candidate did not match a supported device protocol.");
                return false;
            }

            try
            {
                // Claim the identifier before initialization so duplicate discovery paths cannot
                // publish the same device twice.
                if (!hardwareIDs.Add(device.ID))
                {
                    logger?.Log(LogLevel.Debug, measurementName,
                        $"Device ID '{device.ID}' was skipped because it was discovered more than once.");

                    device.Dispose();

                    return false;
                }

                if (!MeasurePerformance(measurementName + " Initialize", device.Initialize))
                {
                    logger?.Log(LogLevel.Debug, measurementName, $"Device ID '{device.ID}' did not initialize successfully.");

                    device.Dispose();

                    return false;
                }

                var result = hardwareFactory(device);

                // Initial refresh failures are diagnostic rather than fatal: the hardware object
                // can still be published and recover on a later update.
                MeasurePerformance(measurementName + " InitialRefresh", () => refresh(result));

                hardware.Add(result);

                if (result is IHardware initializedHardware)
                {
                    logger?.Log(LogLevel.Info, measurementName,
                        $"Device ID '{device.ID}' was initialized with {initializedHardware.Sensors.Count} sensor(s).");
                }

                return true;
            }
            catch (Exception ex)
            {
                // Ownership remains with this helper until the hardware model is added.
                logger?.Log(LogLevel.Warn, measurementName, "Device initialization or initial refresh failed.", ex);

                device.Dispose();

                return false;
            }
        }

        #endregion
    }
}
