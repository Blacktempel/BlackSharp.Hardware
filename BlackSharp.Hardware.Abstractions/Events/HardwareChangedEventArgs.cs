// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions.Interfaces;

namespace BlackSharp.Hardware.Abstractions.Events
{
    /// <summary>
    /// Provides data for hardware changed notifications.
    /// </summary>
    /// <typeparam name="THardware">The hardware type.</typeparam>
    public sealed class HardwareChangedEventArgs<THardware> : EventArgs
        where THardware : class, IHardware
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="HardwareChangedEventArgs{THardware}"/> class.
        /// </summary>
        /// <param name="hardware">The hardware used by the operation.</param>
        /// <param name="changeType">The change type used by the operation.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="hardware"/> is <see langword="null"/>.
        /// </exception>
        public HardwareChangedEventArgs(THardware hardware, HardwareChangeType changeType)
        {
            Hardware = hardware ?? throw new ArgumentNullException(nameof(hardware));

            ChangeType = changeType;
        }

        #endregion

        #region Properties

        /// <summary>
        /// Gets the change type.
        /// </summary>
        public HardwareChangeType ChangeType { get; }

        /// <summary>
        /// Gets the hardware.
        /// </summary>
        public THardware Hardware { get; }

        #endregion
    }
}
