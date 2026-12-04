// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Msi.Nct6795D.Exact
{
    /// <summary>
    /// Provides the MSIB450APRO B450 gaming plus B550 gaming gen 3 NCT67 implementation used by the hardware
    /// monitoring system.
    /// </summary>
    public sealed class MsiB450AProB450GamingPlusB550GamingGen3Nct679x : MsiNct6795DExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MsiB450AProB450GamingPlusB550GamingGen3Nct679x"/> class.
        /// </summary>
        public MsiB450AProB450GamingPlusB550GamingGen3Nct679x()
            : base(BoardNameValue, BoardCode, MsiNct6795DMappings.CreateB450StandardFanOrderMappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed board code value used by this component.
        /// </summary>
        const string BoardCode      = "MS-7B86";
        const string BoardNameValue = "B450-A PRO / B450 GAMING PLUS / B550 GAMING GEN3";

        #endregion

        #region Properties

        /// <inheritdoc/>
        protected override string BoardName => BoardNameValue;

        #endregion
    }
}
