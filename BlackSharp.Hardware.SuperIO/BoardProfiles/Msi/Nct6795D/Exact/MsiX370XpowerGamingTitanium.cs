// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Msi.Nct6795D.Exact
{
    /// <summary>
    /// Provides the sensor mapping for the MSI X370 XPOWER GAMING TITANIUM mainboard.
    /// </summary>
    public sealed class MsiX370XpowerGamingTitanium : MsiNct6795DExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MsiX370XpowerGamingTitanium"/> class.
        /// </summary>
        public MsiX370XpowerGamingTitanium()
            : base(BoardNameValue, MsiNct6795DMappings.CreateAmdAm4Mappings())
        {
        }

        #endregion

        #region Fields

        const string BoardNameValue = "X370 XPOWER GAMING TITANIUM";

        #endregion

        #region Properties

        /// <inheritdoc/>
        protected override string BoardName => BoardNameValue;

        #endregion
    }
}
