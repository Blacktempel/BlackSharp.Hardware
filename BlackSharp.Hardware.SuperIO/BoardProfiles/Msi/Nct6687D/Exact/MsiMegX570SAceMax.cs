// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Msi.Nct6687D.Exact
{
    /// <summary>
    /// Provides the sensor mapping for the MSI MEG X570S ACE MAX mainboard.
    /// </summary>
    public sealed class MsiMegX570SAceMax : MsiNct6687DExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MsiMegX570SAceMax"/> class.
        /// </summary>
        public MsiMegX570SAceMax()
            : base(BoardCode, MsiNct6687DMappings.CreateMegX570SAceMaxMappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed board code value used by this component.
        /// </summary>
        const string BoardCode      = "MS-7D50";
        const string BoardNameValue = "MEG X570S ACE MAX";

        #endregion

        #region Properties

        /// <inheritdoc/>
        protected override string BoardName => BoardNameValue;

        #endregion
    }
}
