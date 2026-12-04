// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Msi.Nct6687D.Exact
{
    /// <summary>
    /// Provides the sensor mapping for the MSI MPG Z590 GAMING CARBON WIFI / MPG Z590 GAMING FORCE mainboard.
    /// </summary>
    public sealed class MsiMpgZ590GamingCarbonWifi : MsiNct6687DExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MsiMpgZ590GamingCarbonWifi"/> class.
        /// </summary>
        public MsiMpgZ590GamingCarbonWifi()
            : base(BoardCode, MsiNct6687DMappings.CreateIntel500SeriesMappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed board code value used by this component.
        /// </summary>
        const string BoardCode      = "MS-7D06";
        const string BoardNameValue = "MPG Z590 GAMING CARBON WIFI / MPG Z590 GAMING FORCE";

        #endregion

        #region Properties

        /// <inheritdoc/>
        protected override string BoardName => BoardNameValue;

        #endregion
    }
}
