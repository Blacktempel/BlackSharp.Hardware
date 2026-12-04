// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SuperIO.BoardProfiles.Msi.Nct6795D;

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Msi.Nct6687D.Exact
{
    /// <summary>
    /// Provides the sensor mapping for the MSI MEG X570 GODLIKE mainboard.
    /// </summary>
    public sealed class MsiMegX570Godlike : MsiMultiNuvotonExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MsiMegX570Godlike"/> class.
        /// </summary>
        public MsiMegX570Godlike()
            : base(
                BoardNameValue,
                BoardCode,
                MsiNct6687DMappings.CreateAmdAm4Mappings(),
                MsiNct6795DMappings.CreateMegX570GodlikeMappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed board code value used by this component.
        /// </summary>
        const string BoardCode      = "MS-7C34";

        /// <summary>
        /// Defines the fixed board name value value used by this component.
        /// </summary>
        const string BoardNameValue = "MEG X570 GODLIKE";

        #endregion

    }
}
