// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Driver.Interop.Enums;
using BlackSharp.Hardware.EmbeddedController.Provider;
using BlackSharp.Hardware.SuperIO.Access;
using BlackSharp.Hardware.SuperIO.FanControl.Provider;

namespace BlackSharp.Hardware.EmbeddedController.FanControl.Provider
{
    /// <summary>
    /// Provides ASUS embedded controller fan control services to the hardware monitoring pipeline.
    /// </summary>
    public sealed class AsusEmbeddedControllerFanControlProvider : WinbondFanControlProvider
    {
        #region Public

        /// <inheritdoc/>
        public override bool Supports(MainboardChipDevice chip)
        {
            return AsusEmbeddedControllerUtilities.Supports(chip);
        }

        #endregion

        #region Protected

        /// <inheritdoc/>
        protected override bool SupportsLegacyFanControlReadback(MainboardChipModel chip)
        {
            return AsusEmbeddedControllerUtilities.SupportsLegacyChip(chip);
        }

        #endregion
    }
}
