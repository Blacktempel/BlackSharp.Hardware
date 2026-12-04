// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Msi.Nct6795D.Exact
{
    /// <summary>
    /// Provides the sensor mapping for the MSI X99A XPOWER GAMING TITANIUM mainboard.
    /// </summary>
    public sealed class MsiX99AXPowerGamingTitanium : MsiNct6795DExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MsiX99AXPowerGamingTitanium"/> class.
        /// </summary>
        public MsiX99AXPowerGamingTitanium()
            : base(BoardNameValue, BoardCode, MsiNct6795DMappings.CreateB150H170AndX99Mappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed board code value used by this component.
        /// </summary>
        const string BoardCode      = "MS-7A21";
        const string BoardNameValue = "X99A XPOWER GAMING TITANIUM";

        #endregion

        #region Properties

        /// <inheritdoc/>
        protected override string BoardName => BoardNameValue;

        #endregion
    }
}
