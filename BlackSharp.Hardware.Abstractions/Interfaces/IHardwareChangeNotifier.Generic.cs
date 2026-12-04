// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions.Events;

namespace BlackSharp.Hardware.Abstractions.Interfaces
{
    /// <summary>
    /// Defines the contract for hardware change notifier operations.
    /// </summary>
    /// <typeparam name="THardware">The hardware type.</typeparam>
    public interface IHardwareChangeNotifier<THardware>
        where THardware : class, IHardware
    {
        #region Properties

        /// <summary>
        /// Gets the hardware associated with this instance.
        /// </summary>
        IReadOnlyList<THardware> Hardware { get; }

        #endregion

        #region Events

        /// <summary>
        /// Occurs when hardware changed.
        /// </summary>
        event EventHandler<HardwareChangedEventArgs<THardware>> HardwareChanged;

        #endregion
    }
}
