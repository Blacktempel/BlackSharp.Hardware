// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Msi.Nct6687D.Exact
{
    /// <summary>
    /// Provides the sensor mapping for the MSI X299 XPOWER GAMING AC mainboard.
    /// </summary>
    public sealed class MsiX299XPowerGamingAc : MsiNct6687DExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MsiX299XPowerGamingAc"/> class.
        /// </summary>
        public MsiX299XPowerGamingAc()
            : base(BoardCode, MsiNct6687DMappings.CreateIntelHedtMappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed board code value used by this component.
        /// </summary>
        const string BoardCode      = "MS-7A91";
        const string BoardNameValue = "X299 XPOWER GAMING AC";

        #endregion

        #region Properties

        /// <inheritdoc/>
        protected override string BoardName => BoardNameValue;

        #endregion
    }
}
