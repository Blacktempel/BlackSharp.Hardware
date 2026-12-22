// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Storage.Devices;

namespace BlackSharp.Hardware.Storage.Core
{
    /// <summary>
    /// Tracks severe I/O errors for a synchronous disk probe.
    /// </summary>
    internal sealed class StorageProbeIoScope : IDisposable
    {
        #region Constructor

        /// <summary>
        /// Activates a scope for the specified disk and I/O instance.
        /// </summary>
        /// <param name="device">The disk being probed.</param>
        /// <param name="ioControl">The I/O instance used by the probe.</param>
        /// <param name="deferredError">The error code to defer, or null for normal failure handling.</param>
        private StorageProbeIoScope(StorageDevice device, IStorageIoControl ioControl, int? deferredError = null)
        {
            _device        = device;
            _ioControl     = ioControl;
            _previous      = t_current;
            _deferredError = deferredError;

            t_current = this;
        }

        #endregion

        #region Fields

        /// <summary>
        /// Holds the probe scope active on the current thread.
        /// </summary>
        [ThreadStatic]
        private static StorageProbeIoScope t_current;

        /// <summary>
        /// Holds the disk associated with this probe.
        /// </summary>
        private readonly StorageDevice _device;

        /// <summary>
        /// Holds the I/O instance associated with this probe.
        /// </summary>
        private readonly IStorageIoControl _ioControl;

        /// <summary>
        /// Holds the enclosing scope.
        /// </summary>
        private readonly StorageProbeIoScope _previous;

        /// <summary>
        /// Holds the native error code deferred by this scope.
        /// </summary>
        private readonly int? _deferredError;

        /// <summary>
        /// Holds the request code of the first unresolved deferred failure.
        /// </summary>
        private uint? _deferredIoControlCode;

        /// <summary>
        /// Indicates that this probe encountered a severe I/O error.
        /// </summary>
        private bool _stopped;

        #endregion

        #region Public

        /// <summary>
        /// Restores the enclosing probe scope. An unresolved deferred failure stops that probe.
        /// </summary>
        public void Dispose()
        {
            t_current = _previous;

            if (!_deferredError.HasValue)
            {
                return;
            }

            if (!_stopped && _deferredIoControlCode.HasValue)
            {
                Stop(_deferredError.Value, _deferredIoControlCode.Value);
            }

            if (_stopped)
            {
                _previous._stopped = true;
            }
        }

        #endregion

        #region Internal

        /// <summary>
        /// Starts a probe scope unless the current scope already covers the disk and I/O instance.
        /// </summary>
        /// <param name="device">The disk being probed.</param>
        /// <param name="ioControl">The I/O instance used by the probe.</param>
        /// <returns>The new scope, or <see langword="null"/> if no new scope is needed.</returns>
        internal static StorageProbeIoScope Begin(StorageDevice device, IStorageIoControl ioControl)
        {
            var current = t_current;

            if (device == null || ioControl == null
             || (current != null && ReferenceEquals(current._device, device) && ReferenceEquals(current._ioControl, ioControl)))
            {
                return null;
            }

            return new StorageProbeIoScope(device, ioControl);
        }

        /// <summary>
        /// Checks whether the active scope has stopped I/O on the specified instance.
        /// </summary>
        /// <param name="ioControl">The I/O instance used by the probe.</param>
        /// <returns>Whether the active probe has encountered a severe error on this instance.</returns>
        internal static bool ShouldStop(IStorageIoControl ioControl)
        {
            var current = t_current;

            return current != null && current._stopped && ReferenceEquals(current._ioControl, ioControl);
        }

        /// <summary>
        /// Defers one error code in the current probe until the returned scope is disposed.
        /// </summary>
        /// <param name="ioControl">The I/O instance used by the probe.</param>
        /// <param name="error">The native error code to defer.</param>
        /// <returns>The deferral scope, or null if there is no matching active probe that can continue.</returns>
        internal static StorageProbeIoScope DeferError(IStorageIoControl ioControl, int error)
        {
            var current = t_current;

            return current != null && !current._stopped && ReferenceEquals(current._ioControl, ioControl)
                 ? new StorageProbeIoScope(current._device, ioControl, error)
                 : null;
        }

        /// <summary>
        /// Clears a deferred failure after a successful fallback.
        /// </summary>
        internal void ResolveDeferredError()
        {
            _deferredIoControlCode = null;
        }

        /// <summary>
        /// Stops the active probe after a severe Windows error.
        /// </summary>
        /// <param name="ioControl">The I/O instance that reported the error.</param>
        /// <param name="error">The native error code.</param>
        /// <param name="ioControlCode">The request code, or zero for an open failure.</param>
        internal static void RecordFailure(IStorageIoControl ioControl, int error, uint ioControlCode)
        {
            var current = t_current;

            if (current == null || current._stopped
             || !ReferenceEquals(current._ioControl, ioControl)
             || !WindowsStorageIoControl.IsSevereDeviceIoError(error))
            {
                return;
            }

            if (current._deferredError == error)
            {
                current._deferredIoControlCode ??= ioControlCode;

                return;
            }

            current.Stop(error, ioControlCode);
        }

        #endregion

        #region Private

        /// <summary>
        /// Stops I/O in this scope and records the error.
        /// </summary>
        /// <param name="error">The native error code.</param>
        /// <param name="ioControlCode">The request code, or zero for an open failure.</param>
        private void Stop(int error, uint ioControlCode)
        {
            _stopped = true;

            ProbeTraceRecorder.Add(_device, $"Probe I/O stopped: request=0x{ioControlCode:X8}, error={error}.");
        }

        #endregion
    }
}
