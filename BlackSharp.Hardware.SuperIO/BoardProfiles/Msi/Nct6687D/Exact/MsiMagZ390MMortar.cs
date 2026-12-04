// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Msi.Nct6687D.Exact
{
    /// <summary>
    /// Provides the sensor mapping for the MSI MAG Z390M MORTAR mainboard.
    /// </summary>
    public sealed class MsiMagZ390MMortar : MsiNct6687DExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MsiMagZ390MMortar"/> class.
        /// </summary>
        public MsiMagZ390MMortar()
            : base(BoardCode, MsiNct6687DMappings.CreateIntel300SeriesMappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed board code value used by this component.
        /// </summary>
        const string BoardCode      = "MS-7C00";
        const string BoardNameValue = "MAG Z390M MORTAR";

        #endregion

        #region Properties

        /// <inheritdoc/>
        protected override string BoardName => BoardNameValue;

        #endregion
    }
}
