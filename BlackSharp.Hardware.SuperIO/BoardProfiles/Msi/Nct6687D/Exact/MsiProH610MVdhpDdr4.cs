// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Msi.Nct6687D.Exact
{
    /// <summary>
    /// Provides the sensor mapping for the MSI PRO H610M-VDHP DDR4 mainboard.
    /// </summary>
    public sealed class MsiProH610MVdhpDdr4 : MsiNct6687DExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MsiProH610MVdhpDdr4"/> class.
        /// </summary>
        public MsiProH610MVdhpDdr4()
            : base(BoardCode, MsiNct6687DMappings.CreateProH610MMappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed board code value used by this component.
        /// </summary>
        const string BoardCode      = "MS-7E04";
        const string BoardNameValue = "PRO H610M-VDHP DDR4";

        #endregion

        #region Properties

        /// <inheritdoc/>
        protected override string BoardName => BoardNameValue;

        #endregion
    }
}
