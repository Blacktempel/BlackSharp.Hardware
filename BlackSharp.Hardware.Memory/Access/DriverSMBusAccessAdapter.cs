// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Driver.Devices;
using BlackSharp.Driver.Models;

namespace BlackSharp.Hardware.Memory.Access
{
    /// <summary>
    /// Provides the default high-level memory SMBus access through <see cref="DriverDevice"/>.
    /// </summary>
    public sealed class DriverSMBusAccess : MemorySMBusAccess, IMemoryExperimentalSMBusAccess
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="DriverSMBusAccess"/> class.
        /// </summary>
        /// <param name="device">The caller-owned driver device used by the adapter.</param>
        /// <exception cref="ArgumentNullException"><paramref name="device"/> is <see langword="null"/>.</exception>
        public DriverSMBusAccess(DriverDevice device)
            : base(new DriverMemorySMBusTransport(device))
        {
            _device = device ?? throw new ArgumentNullException(nameof(device));
        }

        #endregion

        #region Fields

        /// <summary>
        /// Retains the driver used for explicit experimental controller activation.
        /// </summary>
        private readonly DriverDevice _device;

        #endregion

        #region Public

        /// <inheritdoc/>
        public bool TryActivateExperimentalControllers(out DriverIoctlFailure? failure)
        {
            return _device.TryActivateExperimentalSMBusControllers(out failure);
        }

        #endregion
    }
}
