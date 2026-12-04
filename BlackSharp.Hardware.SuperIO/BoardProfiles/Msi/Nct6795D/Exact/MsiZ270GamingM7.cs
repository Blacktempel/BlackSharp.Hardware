// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Msi.Nct6795D.Exact
{
    /// <summary>
    /// Provides the sensor mapping for the MSI Z270 GAMING M7 mainboard.
    /// </summary>
    public sealed class MsiZ270GamingM7 : MsiNct6795DExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MsiZ270GamingM7"/> class.
        /// </summary>
        public MsiZ270GamingM7()
            : base(BoardNameValue, BoardCode, MsiNct6795DMappings.CreateZ270GamingM7AndXPowerMappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed board code value used by this component.
        /// </summary>
        const string BoardCode      = "MS-7A57";
        const string BoardNameValue = "Z270 GAMING M7";

        #endregion

        #region Properties

        /// <inheritdoc/>
        protected override string BoardName => BoardNameValue;

        #endregion
    }
}
