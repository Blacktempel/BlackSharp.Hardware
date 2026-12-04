// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Msi.Nct6687D.Exact
{
    /// <summary>
    /// Provides the sensor mapping for the MSI MPG Z690 CARBON WIFI / MPG Z690 FORCE WIFI mainboard.
    /// </summary>
    public sealed class MsiMpgZ690CarbonWifi : MsiNct6687DExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MsiMpgZ690CarbonWifi"/> class.
        /// </summary>
        public MsiMpgZ690CarbonWifi()
            : base(BoardCode, MsiNct6687DMappings.CreateIntel600SeriesDdr5Mappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed board code value used by this component.
        /// </summary>
        const string BoardCode      = "MS-7D30";
        const string BoardNameValue = "MPG Z690 CARBON WIFI / MPG Z690 FORCE WIFI";

        #endregion

        #region Properties

        /// <inheritdoc/>
        protected override string BoardName => BoardNameValue;

        #endregion
    }
}
