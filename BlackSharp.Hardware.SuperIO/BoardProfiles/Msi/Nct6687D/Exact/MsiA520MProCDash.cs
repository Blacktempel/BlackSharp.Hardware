// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Msi.Nct6687D.Exact
{
    /// <summary>
    /// Provides the sensor mapping for the MSI A520M PRO-C DASH mainboard.
    /// </summary>
    public sealed class MsiA520MProCDash : MsiNct6687DExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MsiA520MProCDash"/> class.
        /// </summary>
        public MsiA520MProCDash()
            : base(BoardCode, MsiNct6687DMappings.CreateA520MMappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed board code value used by this component.
        /// </summary>
        const string BoardCode      = "MS-7C57";
        const string BoardNameValue = "A520M PRO-C DASH";

        #endregion

        #region Properties

        /// <inheritdoc/>
        protected override string BoardName => BoardNameValue;

        #endregion
    }
}
