// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Msi.Nct6687D.Exact
{
    /// <summary>
    /// Provides the sensor mapping for the MSI B650 GAMING PLUS WIFI / PRO B650-S / PRO B650-S WIFI mainboard.
    /// </summary>
    public sealed class MsiB650GamingPlusWifi : MsiNct6687DExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MsiB650GamingPlusWifi"/> class.
        /// </summary>
        public MsiB650GamingPlusWifi()
            : base(BoardCode, MsiNct6687DMappings.CreateAmdAm5Mappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed board code value used by this component.
        /// </summary>
        const string BoardCode      = "MS-7E26";
        const string BoardNameValue = "B650 GAMING PLUS WIFI / PRO B650-S / PRO B650-S WIFI";

        #endregion

        #region Properties

        /// <inheritdoc/>
        protected override string BoardName => BoardNameValue;

        #endregion
    }
}
