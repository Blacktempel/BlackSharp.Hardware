// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Msi.Nct6687D.Exact
{
    /// <summary>
    /// Provides the sensor mapping for the MSI PRO B860M-C EX mainboard.
    /// </summary>
    public sealed class MsiProB860MCEx : MsiNct6687DExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MsiProB860MCEx"/> class.
        /// </summary>
        public MsiProB860MCEx()
            : base(BoardCode, MsiNct6687DMappings.CreateProB860MBAndH810MCExMappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed board code value used by this component.
        /// </summary>
        const string BoardCode      = "MS-7E35";
        const string BoardNameValue = "PRO B860M-C EX";

        #endregion

        #region Properties

        /// <inheritdoc/>
        protected override string BoardName => BoardNameValue;

        #endregion
    }
}
