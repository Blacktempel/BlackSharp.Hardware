// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Msi.Nct6687D
{
    /// <summary>
    /// Provides the sensor mapping for the MSI MPG Z890 EDGE TI WIFI mainboard.
    /// </summary>
    public sealed class MsiMpgZ890EdgeTiWifi : MsiNct6687DExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MsiMpgZ890EdgeTiWifi"/> class.
        /// </summary>
        public MsiMpgZ890EdgeTiWifi()
            : base(BoardCode, MsiNct6687DMappings.CreateMpgZ890EdgeTiWifiMappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed board code value used by this component.
        /// </summary>
        const string BoardCode      = "MS-7E19";
        const string BoardNameValue = "MPG Z890 EDGE TI WIFI";

        #endregion

        #region Properties

        /// <inheritdoc/>
        protected override string BoardName => BoardNameValue;

        #endregion

    }
}
