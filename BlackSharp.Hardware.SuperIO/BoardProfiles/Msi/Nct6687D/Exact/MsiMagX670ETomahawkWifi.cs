// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Msi.Nct6687D.Exact
{
    /// <summary>
    /// Provides the sensor mapping for the MSI MAG X670E TOMAHAWK WIFI mainboard.
    /// </summary>
    public sealed class MsiMagX670ETomahawkWifi : MsiNct6687DExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MsiMagX670ETomahawkWifi"/> class.
        /// </summary>
        public MsiMagX670ETomahawkWifi()
            : base(BoardCode, MsiNct6687DMappings.CreateProAndTomahawkX670Mappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed board code value used by this component.
        /// </summary>
        const string BoardCode      = "MS-7E12";
        const string BoardNameValue = "MAG X670E TOMAHAWK WIFI";

        #endregion

        #region Properties

        /// <inheritdoc/>
        protected override string BoardName => BoardNameValue;

        #endregion
    }
}
