// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Driver.Devices;

namespace BlackSharp.Hardware.Memory.Access
{
    /// <summary>
    /// Adapts an already-open <see cref="DriverDevice"/> to the capabilities required by memory.
    /// </summary>
    /// <remarks>The adapter borrows the device and never closes or disposes it.</remarks>
    public sealed class DriverMemoryHardwareAccess : IMemoryHardwareAccess
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="DriverMemoryHardwareAccess"/> class.
        /// </summary>
        /// <param name="device">The caller-owned driver device used by the adapter.</param>
        /// <exception cref="ArgumentNullException"><paramref name="device"/> is <see langword="null"/>.</exception>
        public DriverMemoryHardwareAccess(DriverDevice device)
        {
            if (device == null)
            {
                throw new ArgumentNullException(nameof(device));
            }

            SMBus             = new DriverMemorySMBusTransport  (device);
            _controllerAccess = new DriverMemoryControllerAccess(device);
        }

        #endregion

        #region Fields

        private readonly IMemoryControllerAccess _controllerAccess;

        #endregion

        #region Properties

        /// <inheritdoc/>
        public IMemorySMBusTransport SMBus { get; }

        #endregion

        #region Public

        /// <inheritdoc/>
        public bool TryGetMemoryControllerAccess(out IMemoryControllerAccess access)
        {
            access = _controllerAccess;
            return true;
        }

        #endregion
    }
}
