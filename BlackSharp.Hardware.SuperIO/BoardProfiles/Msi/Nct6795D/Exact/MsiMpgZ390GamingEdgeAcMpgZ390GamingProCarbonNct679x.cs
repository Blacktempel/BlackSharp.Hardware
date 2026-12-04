// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Msi.Nct6795D.Exact
{
    /// <summary>
    /// Provides the MSI mpg Z390 gaming edge ac mpg Z390 gaming pro carbon NCT67 implementation used by the hardware
    /// monitoring system.
    /// </summary>
    public sealed class MsiMpgZ390GamingEdgeAcMpgZ390GamingProCarbonNct679x : MsiNct6795DExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MsiMpgZ390GamingEdgeAcMpgZ390GamingProCarbonNct679x"/> class.
        /// </summary>
        public MsiMpgZ390GamingEdgeAcMpgZ390GamingProCarbonNct679x()
            : base(BoardNameValue, BoardCode, MsiNct6795DMappings.CreateIntel300CpuSocketAndCoreMappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed board code value used by this component.
        /// </summary>
        const string BoardCode      = "MS-7B17";
        const string BoardNameValue = "MPG Z390 GAMING EDGE AC / MPG Z390 GAMING PRO CARBON";

        #endregion

        #region Properties

        /// <inheritdoc/>
        protected override string BoardName => BoardNameValue;

        #endregion
    }
}
