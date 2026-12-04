// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SuperIO.Access;
using BlackSharp.Hardware.SuperIO.Identity;

namespace BlackSharp.Hardware.EmbeddedController.Profiles
{
    /// <summary>
    /// Defines the contract for embedded controller profile operations.
    /// </summary>
    interface IEmbeddedControllerProfile
    {
        #region Properties

        /// <summary>
        /// Gets the allow explicit selection.
        /// </summary>
        bool AllowExplicitSelection { get; }

        #endregion

        #region Public

        /// <summary>
        /// Processes matches profile ID for the embedded controller profile component.
        /// </summary>
        /// <param name="profileID">The profile identifier.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        bool MatchesProfileID(uint profileID);

        /// <summary>
        /// Processes supports for the embedded controller profile component.
        /// </summary>
        /// <param name="mainboard">The mainboard used by the operation.</param>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        bool Supports(MainboardIdentity mainboard, MainboardChipDevice chip);

        #endregion
    }
}
