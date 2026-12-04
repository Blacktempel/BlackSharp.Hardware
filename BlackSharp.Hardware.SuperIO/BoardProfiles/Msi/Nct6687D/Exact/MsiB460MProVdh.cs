// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SuperIO.BoardProfiles.Msi.Nct6795D;

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Msi.Nct6687D.Exact
{
    /// <summary>
    /// Provides the sensor mapping for the MSI B460M PRO-VDH mainboard.
    /// </summary>
    public sealed class MsiB460MProVdh : MsiMultiNuvotonExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MsiB460MProVdh"/> class.
        /// </summary>
        public MsiB460MProVdh()
            : base(
                BoardNameValue,
                BoardCode,
                MsiNct6687DMappings.CreateIntel400SeriesMappings(),
                MsiNct6795DMappings.CreateB460MProVdhMappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed board code value used by this component.
        /// </summary>
        const string BoardCode      = "MS-7C59";

        /// <summary>
        /// Defines the fixed board name value value used by this component.
        /// </summary>
        const string BoardNameValue = "B460M PRO-VDH";

        #endregion

    }
}
