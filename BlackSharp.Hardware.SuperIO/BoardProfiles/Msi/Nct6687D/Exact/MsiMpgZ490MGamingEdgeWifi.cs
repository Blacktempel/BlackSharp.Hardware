// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Msi.Nct6687D.Exact
{
    /// <summary>
    /// Provides the sensor mapping for the MSI MPG Z490M GAMING EDGE WIFI mainboard.
    /// </summary>
    public sealed class MsiMpgZ490MGamingEdgeWifi : MsiNct6687DExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MsiMpgZ490MGamingEdgeWifi"/> class.
        /// </summary>
        public MsiMpgZ490MGamingEdgeWifi()
            : base(BoardCode, MsiNct6687DMappings.CreateIntel400SeriesMappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed board code value used by this component.
        /// </summary>
        const string BoardCode      = "MS-7C76";
        const string BoardNameValue = "MPG Z490M GAMING EDGE WIFI";

        #endregion

        #region Properties

        /// <inheritdoc/>
        protected override string BoardName => BoardNameValue;

        #endregion
    }
}
