// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SuperIO.Access;
using BlackSharp.Hardware.SuperIO.Identity;
using BlackSharp.Hardware.SuperIO.Models;
using BlackSharp.Hardware.SuperIO.Reader;

namespace BlackSharp.Hardware.SuperIO.Provider
{
    /// <summary>
    /// Defines the contract for super I/O reader options aware sensor operations.
    /// </summary>
    public interface ISuperIOReaderOptionsAwareSensorProvider : ISuperIOBoardAwareSensorProvider
    {
        #region Public

        /// <summary>
        /// Reads sensors from the underlying device or platform.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="mainboard">The mainboard used by the operation.</param>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <param name="options">The options that control the operation.</param>
        /// <returns>The sensors entries read from the underlying device or platform.</returns>
        IReadOnlyList<MainboardSensorReading> ReadSensors(
            IMainboardChipAccess access,
            MainboardIdentity mainboard,
            MainboardChipDevice chip,
            SuperIOReaderOptions options);

        #endregion
    }
}
