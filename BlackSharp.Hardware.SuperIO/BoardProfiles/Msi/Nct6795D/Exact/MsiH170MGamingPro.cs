// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Msi.Nct6795D.Exact
{
    /// <summary>
    /// Provides the sensor mapping for the MSI H170M GAMING PRO mainboard.
    /// </summary>
    public sealed class MsiH170MGamingPro : MsiNct6795DExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MsiH170MGamingPro"/> class.
        /// </summary>
        public MsiH170MGamingPro()
            : base(BoardNameValue, MsiNct6795DMappings.CreateB150H170AndX99Mappings())
        {
        }

        #endregion

        #region Fields

        const string BoardNameValue = "H170M GAMING PRO";

        #endregion

        #region Properties

        /// <inheritdoc/>
        protected override string BoardName => BoardNameValue;

        #endregion
    }
}
