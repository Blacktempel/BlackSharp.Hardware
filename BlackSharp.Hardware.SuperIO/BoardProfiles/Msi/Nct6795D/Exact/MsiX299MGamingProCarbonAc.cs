// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Msi.Nct6795D.Exact
{
    /// <summary>
    /// Provides the sensor mapping for the MSI X299M GAMING PRO CARBON AC mainboard.
    /// </summary>
    public sealed class MsiX299MGamingProCarbonAc : MsiNct6795DExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MsiX299MGamingProCarbonAc"/> class.
        /// </summary>
        public MsiX299MGamingProCarbonAc()
            : base(BoardNameValue, BoardCode, MsiNct6795DMappings.CreateX299MGamingProCarbonMappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed board code value used by this component.
        /// </summary>
        const string BoardCode      = "MS-7B06";
        const string BoardNameValue = "X299M GAMING PRO CARBON AC";

        #endregion

        #region Properties

        /// <inheritdoc/>
        protected override string BoardName => BoardNameValue;

        #endregion
    }
}
