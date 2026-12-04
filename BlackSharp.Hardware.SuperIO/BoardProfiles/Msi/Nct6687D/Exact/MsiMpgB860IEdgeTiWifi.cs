// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Msi.Nct6687D.Exact
{
    /// <summary>
    /// Provides the sensor mapping for the MSI MPG B860I EDGE TI WIFI mainboard.
    /// </summary>
    public sealed class MsiMpgB860IEdgeTiWifi : MsiNct6687DExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MsiMpgB860IEdgeTiWifi"/> class.
        /// </summary>
        public MsiMpgB860IEdgeTiWifi()
            : base(BoardCode, MsiNct6687DMappings.CreateZ890AndB860MainstreamMappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed board code value used by this component.
        /// </summary>
        const string BoardCode      = "MS-7E43";
        const string BoardNameValue = "MPG B860I EDGE TI WIFI";

        #endregion

        #region Properties

        /// <inheritdoc/>
        protected override string BoardName => BoardNameValue;

        #endregion
    }
}
