// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Msi.Nct6687D.Exact
{
    /// <summary>
    /// Provides the sensor mapping for the MSI X299 GAMING PRO CARBON mainboard.
    /// </summary>
    public sealed class MsiX299GamingProCarbon : MsiNct6687DExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MsiX299GamingProCarbon"/> class.
        /// </summary>
        public MsiX299GamingProCarbon()
            : base(BoardCode, MsiNct6687DMappings.CreateIntelHedtMappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed board code value used by this component.
        /// </summary>
        const string BoardCode      = "MS-7A95";
        const string BoardNameValue = "X299 GAMING PRO CARBON";

        #endregion

        #region Properties

        /// <inheritdoc/>
        protected override string BoardName => BoardNameValue;

        #endregion
    }
}
