// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Msi.Nct6687D.Exact
{
    /// <summary>
    /// Provides the sensor mapping for the MSI MAG Z690 TOMAHAWK WIFI / MAG Z690 TORPEDO mainboard.
    /// </summary>
    public sealed class MsiMagZ690TomahawkWifi : MsiNct6687DExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MsiMagZ690TomahawkWifi"/> class.
        /// </summary>
        public MsiMagZ690TomahawkWifi()
            : base(BoardCode, MsiNct6687DMappings.CreateIntel600SeriesDdr5Mappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed board code value used by this component.
        /// </summary>
        const string BoardCode      = "MS-7D32";
        const string BoardNameValue = "MAG Z690 TOMAHAWK WIFI / MAG Z690 TORPEDO";

        #endregion

        #region Properties

        /// <inheritdoc/>
        protected override string BoardName => BoardNameValue;

        #endregion
    }
}
