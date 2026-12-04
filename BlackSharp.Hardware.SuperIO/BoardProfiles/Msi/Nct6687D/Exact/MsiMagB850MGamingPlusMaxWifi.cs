// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Msi.Nct6687D.Exact
{
    /// <summary>
    /// Provides the sensor mapping for the MSI MAG B850M GAMING PLUS MAX WIFI mainboard.
    /// </summary>
    public sealed class MsiMagB850MGamingPlusMaxWifi : MsiNct6687DExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MsiMagB850MGamingPlusMaxWifi"/> class.
        /// </summary>
        public MsiMagB850MGamingPlusMaxWifi()
            : base(BoardCode, MsiNct6687DMappings.CreateGenericMappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed board code value used by this component.
        /// </summary>
        const string BoardCode      = "MS-7F04";
        const string BoardNameValue = "MAG B850M GAMING PLUS MAX WIFI";

        #endregion

        #region Properties

        /// <inheritdoc/>
        protected override string BoardName => BoardNameValue;

        #endregion
    }
}
