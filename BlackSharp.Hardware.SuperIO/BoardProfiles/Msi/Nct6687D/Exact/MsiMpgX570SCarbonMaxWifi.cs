// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Msi.Nct6687D.Exact
{
    /// <summary>
    /// Provides the sensor mapping for the MSI MPG X570S CARBON MAX WIFI mainboard.
    /// </summary>
    public sealed class MsiMpgX570SCarbonMaxWifi : MsiNct6687DExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MsiMpgX570SCarbonMaxWifi"/> class.
        /// </summary>
        public MsiMpgX570SCarbonMaxWifi()
            : base(BoardCode, MsiNct6687DMappings.CreateMpgX570SCarbonMaxWifiMappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed board code value used by this component.
        /// </summary>
        const string BoardCode      = "MS-7D52";
        const string BoardNameValue = "MPG X570S CARBON MAX WIFI";

        #endregion

        #region Properties

        /// <inheritdoc/>
        protected override string BoardName => BoardNameValue;

        #endregion
    }
}
