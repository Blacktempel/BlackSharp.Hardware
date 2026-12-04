// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Msi.Nct6687D.Exact
{
    /// <summary>
    /// Provides the sensor mapping for the MSI A320M-A PRO MAX mainboard.
    /// </summary>
    public sealed class MsiA320MAProMax : MsiNct6687DExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MsiA320MAProMax"/> class.
        /// </summary>
        public MsiA320MAProMax()
            : base(BoardCode, MsiNct6687DMappings.CreateA320MAProMaxMappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed board code value used by this component.
        /// </summary>
        const string BoardCode      = "MS-7C52";
        const string BoardNameValue = "A320M-A PRO MAX";

        #endregion

        #region Properties

        /// <inheritdoc/>
        protected override string BoardName => BoardNameValue;

        #endregion
    }
}
