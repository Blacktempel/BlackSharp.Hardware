// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Msi.Nct6687D.Exact
{
    /// <summary>
    /// Provides the sensor mapping for the MSI MEG Z590I UNIFY mainboard.
    /// </summary>
    public sealed class MsiMegZ590IUnify : MsiNct6687DExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MsiMegZ590IUnify"/> class.
        /// </summary>
        public MsiMegZ590IUnify()
            : base(BoardCode, MsiNct6687DMappings.CreateMegZ590IUnifyMappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed board code value used by this component.
        /// </summary>
        const string BoardCode      = "MS-7D05";
        const string BoardNameValue = "MEG Z590I UNIFY";

        #endregion

        #region Properties

        /// <inheritdoc/>
        protected override string BoardName => BoardNameValue;

        #endregion
    }
}
