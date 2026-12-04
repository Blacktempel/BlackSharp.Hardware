// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Msi.Nct6687D
{
    /// <summary>
    /// Provides the sensor mapping for the MSI MPG Z890I EDGE TI WIFI mainboard.
    /// </summary>
    public sealed class MsiMpgZ890IEdgeTiWifi : MsiNct6687DExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MsiMpgZ890IEdgeTiWifi"/> class.
        /// </summary>
        public MsiMpgZ890IEdgeTiWifi()
            : base(BoardCode, MsiNct6687DMappings.CreateMpgZ890IEdgeTiWifiMappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed board code value used by this component.
        /// </summary>
        const string BoardCode      = "MS-7E33";
        const string BoardNameValue = "MPG Z890I EDGE TI WIFI";

        #endregion

        #region Properties

        /// <inheritdoc/>
        protected override string BoardName => BoardNameValue;

        #endregion

    }
}
