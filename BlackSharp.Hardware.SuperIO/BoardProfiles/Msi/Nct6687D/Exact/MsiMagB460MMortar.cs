// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SuperIO.BoardProfiles.Msi.Nct6795D;

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Msi.Nct6687D.Exact
{
    /// <summary>
    /// Provides the sensor mapping for the MSI MAG B460M MORTAR mainboard.
    /// </summary>
    public sealed class MsiMagB460MMortar : MsiMultiNuvotonExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MsiMagB460MMortar"/> class.
        /// </summary>
        public MsiMagB460MMortar()
            : base(
                BoardNameValue,
                BoardCode,
                MsiNct6687DMappings.CreateIntel400SeriesMappings(),
                MsiNct6795DMappings.CreateMagB460MMortarMappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed board code value used by this component.
        /// </summary>
        const string BoardCode      = "MS-7C60";

        /// <summary>
        /// Defines the fixed board name value value used by this component.
        /// </summary>
        const string BoardNameValue = "MAG B460M MORTAR";

        #endregion

    }
}
