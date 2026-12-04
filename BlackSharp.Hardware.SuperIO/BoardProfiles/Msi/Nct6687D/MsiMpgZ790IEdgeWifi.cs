// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Msi.Nct6687D
{
    /// <summary>
    /// Provides the sensor mapping for the MSI MPG Z790I EDGE WIFI mainboard.
    /// </summary>
    public sealed class MsiMpgZ790IEdgeWifi : MsiNct6687DExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MsiMpgZ790IEdgeWifi"/> class.
        /// </summary>
        public MsiMpgZ790IEdgeWifi()
            : base(BoardCode, MsiNct6687DMappings.CreateMpgZ790IEdgeWifiMappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed board code value used by this component.
        /// </summary>
        const string BoardCode      = "MS-7E03";
        const string BoardNameValue = "MPG Z790I EDGE WIFI";

        #endregion

        #region Properties

        /// <inheritdoc/>
        protected override string BoardName => BoardNameValue;

        #endregion

    }
}
