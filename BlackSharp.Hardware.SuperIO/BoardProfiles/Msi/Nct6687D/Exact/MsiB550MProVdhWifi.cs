// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Msi.Nct6687D.Exact
{
    /// <summary>
    /// Provides the sensor mapping for the MSI B550M PRO-VDH WIFI mainboard.
    /// </summary>
    public sealed class MsiB550MProVdhWifi : MsiNct6687DExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MsiB550MProVdhWifi"/> class.
        /// </summary>
        public MsiB550MProVdhWifi()
            : base(BoardCode, MsiNct6687DMappings.CreateMegZ590AceAndB550MProVdhWifiMappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed board code value used by this component.
        /// </summary>
        const string BoardCode      = "MS-7D38";
        const string BoardNameValue = "B550M PRO-VDH WIFI";

        #endregion

        #region Properties

        /// <inheritdoc/>
        protected override string BoardName => BoardNameValue;

        #endregion
    }
}
