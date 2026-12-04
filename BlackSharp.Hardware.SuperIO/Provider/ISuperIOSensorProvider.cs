// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SuperIO.Access;
using BlackSharp.Hardware.SuperIO.Models;

namespace BlackSharp.Hardware.SuperIO.Provider
{
    /// <summary>
    /// Defines the contract for super I/O sensor operations.
    /// </summary>
    public interface ISuperIOSensorProvider
    {
        #region Public

        /// <summary>
        /// Processes supports for the super I/O sensor component.
        /// </summary>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        bool Supports(MainboardChipDevice chip);

        /// <summary>
        /// Reads sensors from the underlying device or platform.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <returns>The sensors entries read from the underlying device or platform.</returns>
        IReadOnlyList<MainboardSensorReading> ReadSensors(IMainboardChipAccess access, MainboardChipDevice chip);

        #endregion
    }
}
