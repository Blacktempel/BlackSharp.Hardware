// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Msi.Nct6795D.Exact
{
    /// <summary>
    /// Provides the sensor mapping for the MSI Z170A XPOWER GAMING TITANIUM EDITION mainboard.
    /// </summary>
    public sealed class MsiZ170AXPowerGamingTitaniumEdition : MsiNct6795DExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MsiZ170AXPowerGamingTitaniumEdition"/> class.
        /// </summary>
        public MsiZ170AXPowerGamingTitaniumEdition()
            : base(BoardNameValue, BoardCode, MsiNct6795DMappings.CreateZ170Mappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed board code value used by this component.
        /// </summary>
        const string BoardCode      = "MS-7968";
        const string BoardNameValue = "Z170A XPOWER GAMING TITANIUM EDITION";

        #endregion

        #region Properties

        /// <inheritdoc/>
        protected override string BoardName => BoardNameValue;

        #endregion
    }
}
