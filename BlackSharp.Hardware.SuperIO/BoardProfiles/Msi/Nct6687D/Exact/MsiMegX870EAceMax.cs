// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Msi.Nct6687D.Exact
{
    /// <summary>
    /// Provides the sensor mapping for the MSI MEG X870E ACE MAX mainboard.
    /// </summary>
    public sealed class MsiMegX870EAceMax : MsiNct6687DExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MsiMegX870EAceMax"/> class.
        /// </summary>
        public MsiMegX870EAceMax()
            : base(BoardCode, MsiNct6687DMappings.CreateMegX870EAceAndUnifyMappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed board code value used by this component.
        /// </summary>
        const string BoardCode      = "MS-7E85";
        const string BoardNameValue = "MEG X870E ACE MAX";

        #endregion

        #region Properties

        /// <inheritdoc/>
        protected override string BoardName => BoardNameValue;

        #endregion
    }
}
