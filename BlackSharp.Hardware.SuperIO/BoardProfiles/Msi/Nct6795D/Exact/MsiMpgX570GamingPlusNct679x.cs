// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Msi.Nct6795D.Exact
{
    /// <summary>
    /// Provides the sensor mapping for the MSI MPG X570 GAMING PLUS mainboard.
    /// </summary>
    public sealed class MsiMpgX570GamingPlusNct679x : MsiNct6795DExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MsiMpgX570GamingPlusNct679x"/> class.
        /// </summary>
        public MsiMpgX570GamingPlusNct679x()
            : base(BoardNameValue, BoardCode, MsiNct6795DMappings.CreateMpgX570GamingPlusMappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed board code value used by this component.
        /// </summary>
        const string BoardCode      = "MS-7C37";
        const string BoardNameValue = "MPG X570 GAMING PLUS";

        #endregion

        #region Properties

        /// <inheritdoc/>
        protected override string BoardName => BoardNameValue;

        #endregion
    }
}
