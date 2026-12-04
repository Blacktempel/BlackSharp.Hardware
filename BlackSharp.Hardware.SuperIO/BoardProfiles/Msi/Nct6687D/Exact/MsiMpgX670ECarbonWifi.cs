// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Msi.Nct6687D.Exact
{
    /// <summary>
    /// Provides the sensor mapping for the MSI MPG X670E CARBON WIFI mainboard.
    /// </summary>
    public sealed class MsiMpgX670ECarbonWifi : MsiNct6687DExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MsiMpgX670ECarbonWifi"/> class.
        /// </summary>
        public MsiMpgX670ECarbonWifi()
            : base(BoardCode, MsiNct6687DMappings.CreateMegAndCarbonX670EMappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed board code value used by this component.
        /// </summary>
        const string BoardCode      = "MS-7D69";
        const string BoardNameValue = "MPG X670E CARBON WIFI";

        #endregion

        #region Properties

        /// <inheritdoc/>
        protected override string BoardName => BoardNameValue;

        #endregion
    }
}
