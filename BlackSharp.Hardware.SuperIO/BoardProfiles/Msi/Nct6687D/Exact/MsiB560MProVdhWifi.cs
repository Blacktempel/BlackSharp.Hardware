// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Msi.Nct6687D.Exact
{
    /// <summary>
    /// Provides the sensor mapping for the MSI MAG B560M BAZOOKA / B560M PRO-VDH WIFI mainboard.
    /// </summary>
    public sealed class MsiB560MProVdhWifi : MsiNct6687DExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MsiB560MProVdhWifi"/> class.
        /// </summary>
        public MsiB560MProVdhWifi()
            : base(BoardCode, MsiNct6687DMappings.CreateIntel500SeriesMappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed board code value used by this component.
        /// </summary>
        const string BoardCode      = "MS-7D18";
        const string BoardNameValue = "MAG B560M BAZOOKA / B560M PRO-VDH WIFI";

        #endregion

        #region Properties

        /// <inheritdoc/>
        protected override string BoardName => BoardNameValue;

        #endregion
    }
}
