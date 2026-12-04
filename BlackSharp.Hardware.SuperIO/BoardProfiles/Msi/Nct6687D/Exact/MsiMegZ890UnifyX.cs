// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Msi.Nct6687D.Exact
{
    /// <summary>
    /// Provides the sensor mapping for the MSI MEG Z890 UNIFY-X mainboard.
    /// </summary>
    public sealed class MsiMegZ890UnifyX : MsiNct6687DExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MsiMegZ890UnifyX"/> class.
        /// </summary>
        public MsiMegZ890UnifyX()
            : base(BoardCode, MsiNct6687DMappings.CreateMegZ890Mappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed board code value used by this component.
        /// </summary>
        const string BoardCode      = "MS-7E20";
        const string BoardNameValue = "MEG Z890 UNIFY-X";

        #endregion

        #region Properties

        /// <inheritdoc/>
        protected override string BoardName => BoardNameValue;

        #endregion
    }
}
