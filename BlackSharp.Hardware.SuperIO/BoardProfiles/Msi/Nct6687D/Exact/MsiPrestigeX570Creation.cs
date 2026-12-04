// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SuperIO.BoardProfiles.Msi.Nct6795D;

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Msi.Nct6687D.Exact
{
    /// <summary>
    /// Provides the sensor mapping for the MSI PRESTIGE X570 CREATION mainboard.
    /// </summary>
    public sealed class MsiPrestigeX570Creation : MsiMultiNuvotonExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MsiPrestigeX570Creation"/> class.
        /// </summary>
        public MsiPrestigeX570Creation()
            : base(
                BoardNameValue,
                BoardCode,
                MsiNct6687DMappings.CreateAmdAm4Mappings(),
                MsiNct6795DMappings.CreatePrestigeX570CreationMappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed board code value used by this component.
        /// </summary>
        const string BoardCode      = "MS-7C36";

        /// <summary>
        /// Defines the fixed board name value value used by this component.
        /// </summary>
        const string BoardNameValue = "PRESTIGE X570 CREATION";

        #endregion

    }
}
