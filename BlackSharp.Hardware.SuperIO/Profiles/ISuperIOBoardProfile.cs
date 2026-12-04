// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SuperIO.Access;
using BlackSharp.Hardware.SuperIO.Identity;
using BlackSharp.Hardware.SuperIO.Models;

namespace BlackSharp.Hardware.SuperIO.Profiles
{
    /// <summary>
    /// Defines the contract for super I/O board profile operations.
    /// </summary>
    public interface ISuperIOBoardProfile
    {
        #region Properties

        /// <summary>
        /// Gets the name.
        /// </summary>
        string Name { get; }

        #endregion

        #region Public

        /// <summary>
        /// Processes supports for the super I/O board profile component.
        /// </summary>
        /// <param name="mainboard">The mainboard used by the operation.</param>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        bool Supports(MainboardIdentity mainboard, MainboardChipDevice chip);

        /// <summary>
        /// Processes apply for the super I/O board profile component.
        /// </summary>
        /// <param name="mainboard">The mainboard used by the operation.</param>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <param name="readings">The readings used by the operation.</param>
        /// <param name="includeHiddenSensors">The include hidden sensors used by the operation.</param>
        /// <returns>The apply entries.</returns>
        IReadOnlyList<MainboardSensorReading> Apply(
            MainboardIdentity mainboard,
            MainboardChipDevice chip,
            IReadOnlyList<MainboardSensorReading> readings,
            bool includeHiddenSensors = false);

        #endregion
    }
}
