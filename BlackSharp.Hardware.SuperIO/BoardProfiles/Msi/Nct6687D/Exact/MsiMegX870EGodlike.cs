// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Msi.Nct6687D.Exact
{
    /// <summary>
    /// Provides the sensor mapping for the MSI MEG X870E GODLIKE mainboard.
    /// </summary>
    public sealed class MsiMegX870EGodlike : MsiNct6687DExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MsiMegX870EGodlike"/> class.
        /// </summary>
        public MsiMegX870EGodlike()
            : base(BoardCode, MsiNct6687DMappings.CreateMegX870EGodlikeMappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed board code value used by this component.
        /// </summary>
        const string BoardCode      = "MS-7E48";
        const string BoardNameValue = "MEG X870E GODLIKE";

        #endregion

        #region Properties

        /// <inheritdoc/>
        protected override string BoardName => BoardNameValue;

        #endregion
    }
}
