// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Msi.Nct6795D.Exact
{
    /// <summary>
    /// Provides the sensor mapping for the MSI Z170A GAMING PRO mainboard.
    /// </summary>
    public sealed class MsiZ170AGamingPro : MsiNct6795DExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MsiZ170AGamingPro"/> class.
        /// </summary>
        public MsiZ170AGamingPro()
            : base(BoardNameValue, MsiNct6795DMappings.CreateZ170Mappings())
        {
        }

        #endregion

        #region Fields

        const string BoardNameValue = "Z170A GAMING PRO";

        #endregion

        #region Properties

        /// <inheritdoc/>
        protected override string BoardName => BoardNameValue;

        #endregion
    }
}
