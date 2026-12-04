// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Msi.Nct6687D.Exact
{
    /// <summary>
    /// Provides the sensor mapping for the MSI B360 GAMING PRO CARBON mainboard.
    /// </summary>
    public sealed class MsiB360GamingProCarbon : MsiNct6687DExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MsiB360GamingProCarbon"/> class.
        /// </summary>
        public MsiB360GamingProCarbon()
            : base(BoardCode, MsiNct6687DMappings.CreateIntel300SeriesMappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed board code value used by this component.
        /// </summary>
        const string BoardCode      = "MS-7B16";
        const string BoardNameValue = "B360 GAMING PRO CARBON";

        #endregion

        #region Properties

        /// <inheritdoc/>
        protected override string BoardName => BoardNameValue;

        #endregion
    }
}
