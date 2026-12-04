// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Msi.Nct6687D.Exact
{
    /// <summary>
    /// Provides the sensor mapping for the MSI MPG Z490 GAMING PLUS mainboard.
    /// </summary>
    public sealed class MsiMpgZ490GamingPlus : MsiNct6687DExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MsiMpgZ490GamingPlus"/> class.
        /// </summary>
        public MsiMpgZ490GamingPlus()
            : base(BoardCode, MsiNct6687DMappings.CreateIntel400SeriesMappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed board code value used by this component.
        /// </summary>
        const string BoardCode      = "MS-7C75";
        const string BoardNameValue = "MPG Z490 GAMING PLUS";

        #endregion

        #region Properties

        /// <inheritdoc/>
        protected override string BoardName => BoardNameValue;

        #endregion
    }
}
