// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Msi.Nct6795D.Exact
{
    /// <summary>
    /// Provides the sensor mapping for the MSI Z170A GAMING M5 mainboard.
    /// </summary>
    public sealed class MsiZ170AGamingM5 : MsiNct6795DExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MsiZ170AGamingM5"/> class.
        /// </summary>
        public MsiZ170AGamingM5()
            : base(BoardNameValue, MsiNct6795DMappings.CreateZ170Mappings())
        {
        }

        #endregion

        #region Fields

        const string BoardNameValue = "Z170A GAMING M5";

        #endregion

        #region Properties

        /// <inheritdoc/>
        protected override string BoardName => BoardNameValue;

        #endregion
    }
}
