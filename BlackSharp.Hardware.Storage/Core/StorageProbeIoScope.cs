// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Storage.Devices;

namespace BlackSharp.Hardware.Storage.Core
{
    /// <summary>
    /// Records the first severe I/O error for a synchronous disk probe.
    /// </summary>
    internal sealed class StorageProbeIoScope : IDisposable
    {
        #region Constructor

        /// <summary>
        /// Activates a scope for the specified disk and I/O instance.
        /// </summary>
        /// <param name="device">The disk being probed.</param>
        /// <param name="ioControl">The I/O instance used by the probe.</param>
        private StorageProbeIoScope(StorageDevice device, IStorageIoControl ioControl)
        {
            _device    = device;
            _ioControl = ioControl;
            _previous  = t_current;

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
        /// Indicates that this probe encountered a severe I/O error.
        /// </summary>
        private bool _stopped;

        #endregion

        #region Public

        /// <summary>
        /// Restores the enclosing probe scope.
        /// </summary>
        public void Dispose()
        {
            t_current = _previous;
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
        /// Stops the active probe if the specified I/O instance reports a severe Windows error.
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

            current._stopped = true;

            ProbeTraceRecorder.Add(current._device, $"Probe I/O stopped: request=0x{ioControlCode:X8}, error={error}.");
        }

        #endregion
    }
}
