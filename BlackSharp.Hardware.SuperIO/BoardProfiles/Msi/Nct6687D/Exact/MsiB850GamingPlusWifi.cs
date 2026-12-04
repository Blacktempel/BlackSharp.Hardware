// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Msi.Nct6687D.Exact
{
    /// <summary>
    /// Provides the sensor mapping for the MSI B850 GAMING PLUS WIFI mainboard.
    /// </summary>
    public sealed class MsiB850GamingPlusWifi : MsiNct6687DExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MsiB850GamingPlusWifi"/> class.
        /// </summary>
        public MsiB850GamingPlusWifi()
            : base(BoardCode, MsiNct6687DMappings.CreateAm5MainstreamMappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed board code value used by this component.
        /// </summary>
        const string BoardCode      = "MS-7E74";
        const string BoardNameValue = "B850 GAMING PLUS WIFI";

        #endregion

        #region Properties

        /// <inheritdoc/>
        protected override string BoardName => BoardNameValue;

        #endregion
    }
}
