// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Msi.Nct6687D.Exact
{
    /// <summary>
    /// Provides the sensor mapping for the MSI MPG B760M EDGE TI WIFI mainboard.
    /// </summary>
    public sealed class MsiMpgB760MEdgeTiWifi : MsiNct6687DExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MsiMpgB760MEdgeTiWifi"/> class.
        /// </summary>
        public MsiMpgB760MEdgeTiWifi()
            : base(BoardCode, MsiNct6687DMappings.CreateIntel700MainstreamMappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed board code value used by this component.
        /// </summary>
        const string BoardCode      = "MS-7E11";
        const string BoardNameValue = "MPG B760M EDGE TI WIFI";

        #endregion

        #region Properties

        /// <inheritdoc/>
        protected override string BoardName => BoardNameValue;

        #endregion
    }
}
