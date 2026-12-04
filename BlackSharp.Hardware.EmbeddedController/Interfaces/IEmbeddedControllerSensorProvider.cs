// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.EmbeddedController.Reader;
using BlackSharp.Hardware.SuperIO.Access;
using BlackSharp.Hardware.SuperIO.Identity;
using BlackSharp.Hardware.SuperIO.Models;

namespace BlackSharp.Hardware.EmbeddedController.Interfaces
{
    /// <summary>
    /// Defines the contract for embedded controller sensor operations.
    /// </summary>
    public interface IEmbeddedControllerSensorProvider
    {
        #region Public

        /// <summary>
        /// Processes supports for the embedded controller sensor component.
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
        /// <param name="mainboard">The mainboard used by the operation.</param>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <param name="options">The options that control the operation.</param>
        /// <returns>The sensors entries read from the underlying device or platform.</returns>
        IReadOnlyList<MainboardSensorReading> ReadSensors(
            IMainboardChipAccess access,
            MainboardIdentity mainboard,
            MainboardChipDevice chip,
            EmbeddedControllerReaderOptions options);

        #endregion
    }
}
