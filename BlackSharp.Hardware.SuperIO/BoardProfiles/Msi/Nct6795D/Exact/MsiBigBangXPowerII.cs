// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Msi.Nct6795D.Exact
{
    /// <summary>
    /// Provides the sensor mapping for the MSI Big Bang-XPower II mainboard.
    /// </summary>
    public sealed class MsiBigBangXPowerII : MsiNct6795DExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MsiBigBangXPowerII"/> class.
        /// </summary>
        public MsiBigBangXPowerII()
            : base(BoardNameValue, BoardCode, MsiNct6795DMappings.CreateIntelHedtMappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed board code value used by this component.
        /// </summary>
        const string BoardCode      = "MS-7737";
        const string BoardNameValue = "Big Bang-XPower II";

        #endregion

        #region Properties

        /// <inheritdoc/>
        protected override string BoardName => BoardNameValue;

        #endregion
    }
}
