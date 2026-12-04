// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SuperIO.BoardProfiles.Msi.Nct6795D;

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Msi.Nct6687D.Exact
{
    /// <summary>
    /// Provides the sensor mapping for the MSI Z370 PC PRO mainboard.
    /// </summary>
    public sealed class MsiZ370PcPro : MsiMultiNuvotonExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MsiZ370PcPro"/> class.
        /// </summary>
        public MsiZ370PcPro()
            : base
            (
                BoardNameValue,
                BoardCode,
                MsiNct6687DMappings.CreateIntel300SeriesMappings(),
                MsiNct6795DMappings.CreateZ370PcProAndX99FanOrderMappings()
            )
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed board code value used by this component.
        /// </summary>
        const string BoardCode      = "MS-7B49";

        /// <summary>
        /// Defines the fixed board name value value used by this component.
        /// </summary>
        const string BoardNameValue = "Z370 PC PRO";

        #endregion

    }
}
