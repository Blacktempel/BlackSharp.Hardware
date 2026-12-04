// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Msi.Nct6687D.Exact
{
    /// <summary>
    /// Provides the sensor mapping for the MSI MPG Z890 CARBON WIFI mainboard.
    /// </summary>
    public sealed class MsiMpgZ890CarbonWifi : MsiNct6687DExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MsiMpgZ890CarbonWifi"/> class.
        /// </summary>
        public MsiMpgZ890CarbonWifi()
            : base(BoardCode, MsiNct6687DMappings.CreateZ890AndB860MainstreamMappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed board code value used by this component.
        /// </summary>
        const string BoardCode      = "MS-7E17";
        const string BoardNameValue = "MPG Z890 CARBON WIFI";

        #endregion

        #region Properties

        /// <inheritdoc/>
        protected override string BoardName => BoardNameValue;

        #endregion
    }
}
