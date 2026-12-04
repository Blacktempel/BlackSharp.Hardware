// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Msi.Nct6795D.Exact
{
    /// <summary>
    /// Provides the sensor mapping for the MSI B450 GAMING PRO CARBON AC mainboard.
    /// </summary>
    public sealed class MsiB450GamingProCarbonAc : MsiNct6795DExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MsiB450GamingProCarbonAc"/> class.
        /// </summary>
        public MsiB450GamingProCarbonAc()
            : base(BoardNameValue, BoardCode, MsiNct6795DMappings.CreateB450GamingProCarbonMappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed board code value used by this component.
        /// </summary>
        const string BoardCode      = "MS-7B85";
        const string BoardNameValue = "B450 GAMING PRO CARBON AC";

        #endregion

        #region Properties

        /// <inheritdoc/>
        protected override string BoardName => BoardNameValue;

        #endregion
    }
}
