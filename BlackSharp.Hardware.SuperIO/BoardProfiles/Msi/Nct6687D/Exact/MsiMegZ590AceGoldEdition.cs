// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Msi.Nct6687D.Exact
{
    /// <summary>
    /// Provides the sensor mapping for the MSI MEG Z590 ACE GOLD EDITION mainboard.
    /// </summary>
    public sealed class MsiMegZ590AceGoldEdition : MsiNct6687DExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MsiMegZ590AceGoldEdition"/> class.
        /// </summary>
        public MsiMegZ590AceGoldEdition()
            : base(BoardCode, MsiNct6687DMappings.CreateMegZ590AceAndB550MProVdhWifiMappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed board code value used by this component.
        /// </summary>
        const string BoardCode      = "MS-7D04";
        const string BoardNameValue = "MEG Z590 ACE GOLD EDITION";

        #endregion

        #region Properties

        /// <inheritdoc/>
        protected override string BoardName => BoardNameValue;

        #endregion
    }
}
