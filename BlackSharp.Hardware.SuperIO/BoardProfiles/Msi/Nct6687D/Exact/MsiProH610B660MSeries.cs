// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Msi.Nct6687D.Exact
{
    /// <summary>
    /// Provides the sensor mapping for the MSI PRO H610M / PRO B660M / B660M BOMBER mainboard.
    /// </summary>
    public sealed class MsiProH610B660MSeries : MsiNct6687DExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MsiProH610B660MSeries"/> class.
        /// </summary>
        public MsiProH610B660MSeries()
            : base(BoardCode, MsiNct6687DMappings.CreateProH610AndB660MMappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed board code value used by this component.
        /// </summary>
        const string BoardCode      = "MS-7D46";
        const string BoardNameValue = "PRO H610M / PRO B660M / B660M BOMBER";

        #endregion

        #region Properties

        /// <inheritdoc/>
        protected override string BoardName => BoardNameValue;

        #endregion
    }
}
