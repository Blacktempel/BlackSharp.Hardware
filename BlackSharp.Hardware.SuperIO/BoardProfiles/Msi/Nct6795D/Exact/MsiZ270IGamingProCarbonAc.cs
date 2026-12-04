// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Msi.Nct6795D.Exact
{
    /// <summary>
    /// Provides the sensor mapping for the MSI Z270I GAMING PRO CARBON AC mainboard.
    /// </summary>
    public sealed class MsiZ270IGamingProCarbonAc : MsiNct6795DExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MsiZ270IGamingProCarbonAc"/> class.
        /// </summary>
        public MsiZ270IGamingProCarbonAc()
            : base(BoardNameValue, BoardCode, MsiNct6795DMappings.CreateB250MProVhAndZ270IGamingMappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed board code value used by this component.
        /// </summary>
        const string BoardCode      = "MS-7A66";
        const string BoardNameValue = "Z270I GAMING PRO CARBON AC";

        #endregion

        #region Properties

        /// <inheritdoc/>
        protected override string BoardName => BoardNameValue;

        #endregion
    }
}
