// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Msi.Nct6687D.Exact
{
    /// <summary>
    /// Provides the sensor mapping for the MSI MAG B760 TOMAHAWK WIFI mainboard.
    /// </summary>
    public sealed class MsiMagB760TomahawkWifi : MsiNct6687DExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MsiMagB760TomahawkWifi"/> class.
        /// </summary>
        public MsiMagB760TomahawkWifi()
            : base(BoardCode, MsiNct6687DMappings.CreateIntel700MainstreamMappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed board code value used by this component.
        /// </summary>
        const string BoardCode      = "MS-7D96";
        const string BoardNameValue = "MAG B760 TOMAHAWK WIFI";

        #endregion

        #region Properties

        /// <inheritdoc/>
        protected override string BoardName => BoardNameValue;

        #endregion
    }
}
