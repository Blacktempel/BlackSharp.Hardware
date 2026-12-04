// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Msi.Nct6687D.Exact
{
    /// <summary>
    /// Provides the sensor mapping for the MSI MEG Z490 ACE / MEG Z490 UNIFY mainboard.
    /// </summary>
    public sealed class MsiMegZ490AceUnify : MsiNct6687DExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MsiMegZ490AceUnify"/> class.
        /// </summary>
        public MsiMegZ490AceUnify()
            : base(BoardCode, MsiNct6687DMappings.CreateMegZ490AceUnifyMappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed board code value used by this component.
        /// </summary>
        const string BoardCode      = "MS-7C71";
        const string BoardNameValue = "MEG Z490 ACE / MEG Z490 UNIFY";

        #endregion

        #region Properties

        /// <inheritdoc/>
        protected override string BoardName => BoardNameValue;

        #endregion
    }
}
