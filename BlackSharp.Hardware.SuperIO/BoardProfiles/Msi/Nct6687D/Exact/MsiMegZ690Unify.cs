// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Msi.Nct6687D.Exact
{
    /// <summary>
    /// Provides the sensor mapping for the MSI MEG Z690 UNIFY / MEG Z690 UNIFY-X mainboard.
    /// </summary>
    public sealed class MsiMegZ690Unify : MsiNct6687DExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MsiMegZ690Unify"/> class.
        /// </summary>
        public MsiMegZ690Unify()
            : base(BoardCode, MsiNct6687DMappings.CreateMegZ690UnifyMappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed board code value used by this component.
        /// </summary>
        const string BoardCode      = "MS-7D28";
        const string BoardNameValue = "MEG Z690 UNIFY / MEG Z690 UNIFY-X";

        #endregion

        #region Properties

        /// <inheritdoc/>
        protected override string BoardName => BoardNameValue;

        #endregion
    }
}
