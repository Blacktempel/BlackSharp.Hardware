// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SuperIO.BoardProfiles.Msi.Nct6795D;

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Msi.Nct6687D.Exact
{
    /// <summary>
    /// Provides the sensor mapping for the MSI MEG X570 ACE / MEG X570 UNIFY mainboard.
    /// </summary>
    public sealed class MsiMegX570AceMegX570Unify : MsiMultiNuvotonExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MsiMegX570AceMegX570Unify"/> class.
        /// </summary>
        public MsiMegX570AceMegX570Unify()
            : base(
                BoardNameValue,
                BoardCode,
                MsiNct6687DMappings.CreateB550TomahawkAndRelatedBoardsMappings(),
                MsiNct6795DMappings.CreateMegX570AceUnifyMappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed board code value used by this component.
        /// </summary>
        const string BoardCode      = "MS-7C35";

        /// <summary>
        /// Defines the fixed board name value value used by this component.
        /// </summary>
        const string BoardNameValue = "MEG X570 ACE / MEG X570 UNIFY";

        #endregion

    }
}
