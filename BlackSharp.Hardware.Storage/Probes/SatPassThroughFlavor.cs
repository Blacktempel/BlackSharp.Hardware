// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.Storage.Probes
{
    /// <summary>
    /// Defines the supported sat pass through flavor values.
    /// </summary>
    public enum SatPassThroughFlavor
    {
        /// <summary>
        /// Identifies the generic sat sat pass through flavor option.
        /// </summary>
        GenericSat,

        /// <summary>
        /// Identifies the asm 1352 R sat pass through flavor option.
        /// </summary>
        Asm1352R,

        /// <summary>
        /// Identifies the Realtek 9220 DP sat pass through flavor option.
        /// </summary>
        Realtek9220DP,

        /// <summary>
        /// Identifies the sunplus sat pass through flavor option.
        /// </summary>
        Sunplus,

        /// <summary>
        /// Identifies the I/O data sat pass through flavor option.
        /// </summary>
        IoData,

        /// <summary>
        /// Identifies the logitech sat pass through flavor option.
        /// </summary>
        Logitech,

        /// <summary>
        /// Identifies the prolific sat pass through flavor option.
        /// </summary>
        Prolific,

        /// <summary>
        /// Identifies the JMicron sat pass through flavor option.
        /// </summary>
        JMicron,

        /// <summary>
        /// Identifies the cypress sat pass through flavor option.
        /// </summary>
        Cypress,
    }
}
