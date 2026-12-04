// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.PowerMonitor.Protocols.ThermalGrizzly.Enums
{
    /// <summary>
    /// Defines measurement averaging intervals used by WireView devices.
    /// </summary>
    internal enum WireViewAveragingInterval : byte
    {
        /// <summary>
        /// Selects a 22-millisecond averaging interval.
        /// </summary>
        Milliseconds22   = 0,

        /// <summary>
        /// Selects a 44-millisecond averaging interval.
        /// </summary>
        Milliseconds44   = 1,

        /// <summary>
        /// Selects an 89-millisecond averaging interval.
        /// </summary>
        Milliseconds89   = 2,

        /// <summary>
        /// Selects a 177-millisecond averaging interval.
        /// </summary>
        Milliseconds177  = 3,

        /// <summary>
        /// Selects a 354-millisecond averaging interval.
        /// </summary>
        Milliseconds354  = 4,

        /// <summary>
        /// Selects a 709-millisecond averaging interval.
        /// </summary>
        Milliseconds709  = 5,

        /// <summary>
        /// Selects a 1,417-millisecond averaging interval.
        /// </summary>
        Milliseconds1417 = 6,

        /// <summary>
        /// Selects a 2,834-millisecond averaging interval.
        /// </summary>
        Milliseconds2834 = 7,

        /// <summary>
        /// Selects a 5,668-millisecond averaging interval.
        /// </summary>
        Milliseconds5668 = 8,
    }
}
