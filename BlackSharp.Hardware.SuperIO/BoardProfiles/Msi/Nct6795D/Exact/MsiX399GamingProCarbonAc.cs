// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Msi.Nct6795D.Exact
{
    /// <summary>
    /// Provides the sensor mapping for the MSI X399 GAMING PRO CARBON AC mainboard.
    /// </summary>
    public sealed class MsiX399GamingProCarbonAc : MsiNct6795DExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MsiX399GamingProCarbonAc"/> class.
        /// </summary>
        public MsiX399GamingProCarbonAc()
            : base(BoardNameValue, MsiNct6795DMappings.CreateX399Mappings())
        {
        }

        #endregion

        #region Fields

        const string BoardNameValue = "X399 GAMING PRO CARBON AC";

        #endregion

        #region Properties

        /// <inheritdoc/>
        protected override string BoardName => BoardNameValue;

        #endregion
    }
}
