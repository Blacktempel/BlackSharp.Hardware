// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Msi.Nct6687D.Exact
{
    /// <summary>
    /// Provides the sensor mapping for the MSI X670E GAMING PLUS WIFI mainboard.
    /// </summary>
    public sealed class MsiX670EGamingPlusWifi : MsiNct6687DExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MsiX670EGamingPlusWifi"/> class.
        /// </summary>
        public MsiX670EGamingPlusWifi()
            : base(BoardCode, MsiNct6687DMappings.CreateProAndTomahawkX670Mappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed board code value used by this component.
        /// </summary>
        const string BoardCode      = "MS-7E16";
        const string BoardNameValue = "X670E GAMING PLUS WIFI";

        #endregion

        #region Properties

        /// <inheritdoc/>
        protected override string BoardName => BoardNameValue;

        #endregion
    }
}
