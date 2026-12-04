// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Msi.Nct6687D.Exact
{
    /// <summary>
    /// Provides the sensor mapping for the MSI MPG B650 CARBON WIFI mainboard.
    /// </summary>
    public sealed class MsiMpgB650CarbonWifi : MsiNct6687DExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MsiMpgB650CarbonWifi"/> class.
        /// </summary>
        public MsiMpgB650CarbonWifi()
            : base(BoardCode, MsiNct6687DMappings.CreateAmdAm5Mappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed board code value used by this component.
        /// </summary>
        const string BoardCode      = "MS-7D74";
        const string BoardNameValue = "MPG B650 CARBON WIFI";

        #endregion

        #region Properties

        /// <inheritdoc/>
        protected override string BoardName => BoardNameValue;

        #endregion
    }
}
