// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Msi.Nct6795D.Exact
{
    /// <summary>
    /// Provides the sensor mapping for the MSI H170A GAMING PRO mainboard.
    /// </summary>
    public sealed class MsiH170AGamingPro : MsiNct6795DExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MsiH170AGamingPro"/> class.
        /// </summary>
        public MsiH170AGamingPro()
            : base(BoardNameValue, MsiNct6795DMappings.CreateB150H170AndX99Mappings())
        {
        }

        #endregion

        #region Fields

        const string BoardNameValue = "H170A GAMING PRO";

        #endregion

        #region Properties

        /// <inheritdoc/>
        protected override string BoardName => BoardNameValue;

        #endregion
    }
}
