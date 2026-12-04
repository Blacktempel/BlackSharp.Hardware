// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Msi.Nct6795D.Exact
{
    /// <summary>
    /// Provides the sensor mapping for the MSI B250M PRO-VH mainboard.
    /// </summary>
    public sealed class MsiB250MProVh : MsiNct6795DExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MsiB250MProVh"/> class.
        /// </summary>
        public MsiB250MProVh()
            : base(BoardNameValue, BoardCode, MsiNct6795DMappings.CreateB250MProVhAndZ270IGamingMappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed board code value used by this component.
        /// </summary>
        const string BoardCode      = "MS-7A74";
        const string BoardNameValue = "B250M PRO-VH";

        #endregion

        #region Properties

        /// <inheritdoc/>
        protected override string BoardName => BoardNameValue;

        #endregion
    }
}
