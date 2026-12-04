// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Msi.Nct6687D
{
    /// <summary>
    /// Provides the sensor mapping for the MSI MPG Z790 CARBON WIFI mainboard.
    /// </summary>
    public sealed class MsiMpgZ790CarbonWifi : MsiNct6687DExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MsiMpgZ790CarbonWifi"/> class.
        /// </summary>
        public MsiMpgZ790CarbonWifi()
            : base(BoardCode, MsiNct6687DMappings.CreateMpgZ790CarbonWifiMappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed board code value used by this component.
        /// </summary>
        const string BoardCode      = "MS-7D89";
        const string BoardNameValue = "MPG Z790 CARBON WIFI";

        #endregion

        #region Properties

        /// <inheritdoc/>
        protected override string BoardName => BoardNameValue;

        #endregion

    }
}
