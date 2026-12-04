// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Msi.Nct6687D.Exact
{
    /// <summary>
    /// Provides the sensor mapping for the MSI MPG X870E CARBON WIFI mainboard.
    /// </summary>
    public sealed class MsiMpgX870ECarbonWifi : MsiNct6687DExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MsiMpgX870ECarbonWifi"/> class.
        /// </summary>
        public MsiMpgX870ECarbonWifi()
            : base(BoardCode, MsiNct6687DMappings.CreateMpgX870ECarbonWifiMappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed board code value used by this component.
        /// </summary>
        const string BoardCode      = "MS-7E49";
        const string BoardNameValue = "MPG X870E CARBON WIFI";

        #endregion

        #region Properties

        /// <inheritdoc/>
        protected override string BoardName => BoardNameValue;

        #endregion
    }
}
