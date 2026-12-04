// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Msi.Nct6687D.Exact
{
    /// <summary>
    /// Provides the sensor mapping for the MSI MEG Z590 GODLIKE mainboard.
    /// </summary>
    public sealed class MsiMegZ590Godlike : MsiNct6687DExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MsiMegZ590Godlike"/> class.
        /// </summary>
        public MsiMegZ590Godlike()
            : base(BoardCode, MsiNct6687DMappings.CreateMegZ590GodlikeMappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed board code value used by this component.
        /// </summary>
        const string BoardCode      = "MS-7D03";
        const string BoardNameValue = "MEG Z590 GODLIKE";

        #endregion

        #region Properties

        /// <inheritdoc/>
        protected override string BoardName => BoardNameValue;

        #endregion
    }
}
