// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Msi.Nct6687D.Exact
{
    /// <summary>
    /// Provides the sensor mapping for the MSI MEG Z690 GODLIKE mainboard.
    /// </summary>
    public sealed class MsiMegZ690Godlike : MsiNct6687DExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MsiMegZ690Godlike"/> class.
        /// </summary>
        public MsiMegZ690Godlike()
            : base(BoardCode, MsiNct6687DMappings.CreateMegZ690GodlikeMappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed board code value used by this component.
        /// </summary>
        const string BoardCode      = "MS-7D26";
        const string BoardNameValue = "MEG Z690 GODLIKE";

        #endregion

        #region Properties

        /// <inheritdoc/>
        protected override string BoardName => BoardNameValue;

        #endregion
    }
}
