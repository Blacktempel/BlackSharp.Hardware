// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Msi.Nct6687D.Exact
{
    /// <summary>
    /// Provides the sensor mapping for the MSI PRO H610M-C EX mainboard.
    /// </summary>
    public sealed class MsiProH610MCEx : MsiNct6687DExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MsiProH610MCEx"/> class.
        /// </summary>
        public MsiProH610MCEx()
            : base(BoardCode, MsiNct6687DMappings.CreateProH610MMappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed board code value used by this component.
        /// </summary>
        const string BoardCode      = "MS-7D56";
        const string BoardNameValue = "PRO H610M-C EX";

        #endregion

        #region Properties

        /// <inheritdoc/>
        protected override string BoardName => BoardNameValue;

        #endregion
    }
}
