// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions.Events;
using BlackSharp.Hardware.Display.Models;

namespace BlackSharp.Hardware.Display.Monitoring
{
    /// <summary>
    /// Provides the display hardware snapshot update implementation used by the hardware monitoring system.
    /// </summary>
    internal sealed class DisplayHardwareSnapshotUpdate
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="DisplayHardwareSnapshotUpdate"/> class.
        /// </summary>
        /// <param name="hardware">The hardware used by the operation.</param>
        /// <param name="changes">The changes used by the operation.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="hardware"/> is <see langword="null"/>.
        /// </exception>
        public DisplayHardwareSnapshotUpdate(
            IReadOnlyList<DisplayHardware> hardware,
            IReadOnlyList<HardwareChangedEventArgs<DisplayHardware>> changes)
        {
            Hardware = hardware ?? throw new ArgumentNullException(nameof(hardware));
            Changes  = changes  ?? throw new ArgumentNullException(nameof(changes ));
        }

        #endregion

        #region Properties

        /// <summary>
        /// Gets the changes associated with this instance.
        /// </summary>
        public IReadOnlyList<HardwareChangedEventArgs<DisplayHardware>> Changes { get; }

        /// <summary>
        /// Gets the hardware associated with this instance.
        /// </summary>
        public IReadOnlyList<DisplayHardware> Hardware { get; }

        #endregion
    }
}
