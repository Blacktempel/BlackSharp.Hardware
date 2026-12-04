// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Msi.Nct6795D.Exact
{
    /// <summary>
    /// Provides the sensor mapping for the MSI Z270 XPOWER GAMING TITANIUM mainboard.
    /// </summary>
    public sealed class MsiZ270XPowerGamingTitanium : MsiNct6795DExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MsiZ270XPowerGamingTitanium"/> class.
        /// </summary>
        public MsiZ270XPowerGamingTitanium()
            : base(BoardNameValue, BoardCode, MsiNct6795DMappings.CreateZ270GamingM7AndXPowerMappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed board code value used by this component.
        /// </summary>
        const string BoardCode      = "MS-7A58";
        const string BoardNameValue = "Z270 XPOWER GAMING TITANIUM";

        #endregion

        #region Properties

        /// <inheritdoc/>
        protected override string BoardName => BoardNameValue;

        #endregion
    }
}
