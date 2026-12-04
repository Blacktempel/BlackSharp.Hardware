// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.GPU.FanControl;
using BlackSharp.Hardware.GPU.Models;

namespace BlackSharp.Hardware.GPU.Sensors
{
    /// <summary>
    /// Reads composite GPU sensor data from the underlying device or platform.
    /// </summary>
    internal sealed class CompositeGPUSensorReader :
        IGPUSensorReader,
        IGPUFanControlSource,
        IGPUVendorApiRecovery,
        IDisposable
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="CompositeGPUSensorReader"/> class.
        /// </summary>
        /// <param name="readers">The readers used by the operation.</param>
        public CompositeGPUSensorReader(params IGPUSensorReader[] readers)
        {
            _readers = readers?
                .Where(reader => reader != null)
                .Select(reader => new ReaderState(reader))
                .ToArray() ?? Array.Empty<ReaderState>();
        }

        #endregion

        #region Fields

        /// <summary>
        /// Stores the known readers entries used by this component.
        /// </summary>
        private readonly ReaderState[] _readers;

        /// <summary>
        /// Stores the disposed state associated with this instance.
        /// </summary>
        private bool                   _disposed;

        #endregion

        #region Public

        /// <inheritdoc/>
        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;

            foreach (var state in _readers)
            {
                if (state.Reader is IDisposable disposable)
                {
                    disposable.Dispose();
                }
            }
        }

        /// <inheritdoc/>
        public GPULiveSensorSnapshot Read(int physicalAdapterIndex)
        {
            var snapshot = new GPULiveSensorSnapshot();

            if (_disposed)
            {
                return snapshot;
            }

            // Query each eligible provider independently and fill gaps in the composite snapshot by preference order.
            foreach (var state in _readers)
            {
                // Repeatedly failing optional providers are sampled less often so one unavailable native API does not
                // dominate the monitoring loop.
                if (!state.ShouldReadSensors())
                {
                    continue;
                }

                GPULiveSensorSnapshot current;

                // Providers are independent and ordered by preference. One native failure must not suppress data from
                // the remaining providers.
                try
                {
                    current = state.Reader.Read(physicalAdapterIndex);
                }
                catch
                {
                    state.RecordSensorFailure();

                    continue;
                }

                if (current == null)
                {
                    state.RecordSensorFailure();

                    continue;
                }

                if (!current.HasAnyValue)
                {
                    snapshot.FillMissingFrom(current);

                    if (!current.HotSpotTemperatureSampleSkipped && !current.MemoryTemperatureSampleSkipped)
                    {
                        state.RecordSensorFailure();
                    }

                    continue;
                }

                state.RecordSensorSuccess();

                // Earlier readers retain precedence; later readers fill only sensor families that are still missing.
                snapshot.FillMissingFrom(current);
            }

            return snapshot;
        }

        /// <inheritdoc/>
        public IReadOnlyList<GPUFanControlChannel> GetFanControls(
            string hardwareID,
            Func<int, string> getFanSensorID,
            bool enableWrites)
        {
            if (_disposed)
            {
                return Array.Empty<GPUFanControlChannel>();
            }

            var controls = new Dictionary<string, GPUFanControlChannel>(StringComparer.Ordinal);

            // Collect fan controls from every eligible provider while isolating unsupported or failing sources.
            foreach (var state in _readers)
            {
                if (state.Reader is not IGPUFanControlSource fanControlSource
                 || !state.ShouldReadFanControls())
                {
                    continue;
                }

                // Fan discovery has separate backoff state because a provider may support telemetry but no fan control.
                try
                {
                    var discoveredControls =
                        fanControlSource.GetFanControls(hardwareID, getFanSensorID, enableWrites) ?? Array.Empty<GPUFanControlChannel>();

                    if (discoveredControls.Count == 0)
                    {
                        state.RecordFanControlFailure();

                        continue;
                    }

                    state.RecordFanControlSuccess();

                    // Merge the provider's channels by stable ID and retain a writable representation when available.
                    foreach (var control in discoveredControls)
                    {
                        if (control == null)
                        {
                            continue;
                        }

                        if (!controls.TryGetValue(control.ID, out var existing)
                         || (!existing.CanWrite && control.CanWrite))
                        {
                            // Prefer a writable representation when multiple providers describe the same physical fan.
                            controls[control.ID] = control;
                        }
                    }
                }
                catch
                {
                    state.RecordFanControlFailure();
                }
            }

            return controls.Values.ToArray();
        }

        /// <inheritdoc/>
        public void PrepareForRediscovery()
        {
            if (_disposed)
            {
                return;
            }

            foreach (var state in _readers)
            {
                if (state.Reader is IGPUVendorApiRecovery recovery)
                {
                    recovery.PrepareForRediscovery();
                }

                // A reset or retry must be sampled immediately instead of waiting for an old failure backoff.
                state.ResetBackoff();
            }
        }

        /// <inheritdoc/>
        public bool TrySetAutomaticFanControl(GPUFanControlChannel control)
        {
            if (_disposed)
            {
                return false;
            }

            foreach (var state in _readers)
            {
                if (state.Reader is IGPUFanControlSource fanControlSource
                 && fanControlSource.TrySetAutomaticFanControl(control))
                {
                    return true;
                }
            }

            return false;
        }

        /// <inheritdoc/>
        public bool TrySetManualFanDutyPercent(GPUFanControlChannel control, int dutyPercent)
        {
            if (_disposed)
            {
                return false;
            }

            foreach (var state in _readers)
            {
                if (state.Reader is IGPUFanControlSource fanControlSource
                 && fanControlSource.TrySetManualFanDutyPercent(control, dutyPercent))
                {
                    return true;
                }
            }

            return false;
        }

        #endregion

        #region Nested Types

        /// <summary>
        /// Provides the reader state implementation used by the hardware monitoring system.
        /// </summary>
        sealed class ReaderState
        {
            #region Constructor

            /// <summary>
            /// Initializes a new instance of the <see cref="ReaderState"/> class.
            /// </summary>
            /// <param name="reader">The reader used by the operation.</param>
            public ReaderState(IGPUSensorReader reader)
            {
                Reader = reader;
            }

            #endregion

            #region Fields

            /// <summary>
            /// Defines the expected size of fan control failure count.
            /// </summary>
            private int _fanControlFailureCount;

            /// <summary>
            /// Defines the expected size of fan control skip count.
            /// </summary>
            private int _fanControlSkipCount;

            /// <summary>
            /// Defines the expected size of sensor failure count.
            /// </summary>
            private int _sensorFailureCount;

            /// <summary>
            /// Defines the expected size of sensor skip count.
            /// </summary>
            private int _sensorSkipCount;

            #endregion

            #region Properties

            /// <summary>
            /// Gets the reader.
            /// </summary>
            public IGPUSensorReader Reader { get; }

            #endregion

            #region Public

            /// <summary>
            /// Processes record fan control failure for the reader state component.
            /// </summary>
            public void RecordFanControlFailure()
            {
                // Exponential backoff is capped so optional providers are retried periodically without being polled on
                // every refresh after a persistent failure.
                _fanControlSkipCount = GetBackoffCycleCount(++_fanControlFailureCount);
            }

            /// <summary>
            /// Processes record fan control success for the reader state component.
            /// </summary>
            public void RecordFanControlSuccess()
            {
                _fanControlFailureCount = 0;
                _fanControlSkipCount    = 0;
            }

            /// <summary>
            /// Processes record sensor failure for the reader state component.
            /// </summary>
            public void RecordSensorFailure()
            {
                // Keep sensor and fan-control retries independent; their native entry points often fail separately.
                _sensorSkipCount = GetBackoffCycleCount(++_sensorFailureCount);
            }

            /// <summary>
            /// Processes record sensor success for the reader state component.
            /// </summary>
            public void RecordSensorSuccess()
            {
                _sensorFailureCount = 0;
                _sensorSkipCount    = 0;
            }

            /// <summary>
            /// Resets retry backoff after vendor API rediscovery.
            /// </summary>
            public void ResetBackoff()
            {
                _fanControlFailureCount = 0;
                _fanControlSkipCount    = 0;
                _sensorFailureCount     = 0;
                _sensorSkipCount        = 0;
            }

            /// <summary>
            /// Processes should read fan controls for the reader state component.
            /// </summary>
            /// <returns>
            /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
            /// </returns>
            public bool ShouldReadFanControls()
            {
                if (_fanControlSkipCount <= 0)
                {
                    return true;
                }

                --_fanControlSkipCount;

                return false;
            }

            /// <summary>
            /// Processes should read sensors for the reader state component.
            /// </summary>
            /// <returns>
            /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
            /// </returns>
            public bool ShouldReadSensors()
            {
                if (_sensorSkipCount <= 0)
                {
                    return true;
                }

                --_sensorSkipCount;

                return false;
            }

            #endregion

            #region Private

            /// <summary>
            /// Retrieves backoff cycle count.
            /// </summary>
            /// <param name="failureCount">The failure count used by the operation.</param>
            /// <returns>The requested backoff cycle count.</returns>
            private static int GetBackoffCycleCount(int failureCount)
            {
                return Math.Min(16, 1 << Math.Min(failureCount - 1, 4));
            }

            #endregion
        }

        #endregion
    }
}
