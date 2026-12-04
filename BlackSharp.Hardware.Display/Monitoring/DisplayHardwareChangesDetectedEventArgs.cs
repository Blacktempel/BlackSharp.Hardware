// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions.Events;
using BlackSharp.Hardware.Display.Models;

namespace BlackSharp.Hardware.Display.Monitoring
{
    /// <summary>
    /// Provides data for display hardware changes detected notifications.
    /// </summary>
    internal sealed class DisplayHardwareChangesDetectedEventArgs : EventArgs
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="DisplayHardwareChangesDetectedEventArgs"/> class.
        /// </summary>
        /// <param name="changes">The changes used by the operation.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="changes"/> is <see langword="null"/>.
        /// </exception>
        public DisplayHardwareChangesDetectedEventArgs(IReadOnlyList<HardwareChangedEventArgs<DisplayHardware>> changes)
        {
            Changes = changes ?? throw new ArgumentNullException(nameof(changes));
        }

        #endregion

        #region Properties

        /// <summary>
        /// Gets the changes associated with this instance.
        /// </summary>
        public IReadOnlyList<HardwareChangedEventArgs<DisplayHardware>> Changes { get; }

        #endregion
    }
}
