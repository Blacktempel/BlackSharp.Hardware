// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Msi.Nct6687D.Exact
{
    /// <summary>
    /// Provides the sensor mapping for the MSI H510M-A PRO / H510M PRO / H510M BOMBER / B560M PRO-E mainboard.
    /// </summary>
    public sealed class MsiH510MPro : MsiNct6687DExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MsiH510MPro"/> class.
        /// </summary>
        public MsiH510MPro()
            : base(BoardCode, MsiNct6687DMappings.CreateIntel500SeriesMappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed board code value used by this component.
        /// </summary>
        const string BoardCode      = "MS-7D22";
        const string BoardNameValue = "H510M-A PRO / H510M PRO / H510M BOMBER / B560M PRO-E";

        #endregion

        #region Properties

        /// <inheritdoc/>
        protected override string BoardName => BoardNameValue;

        #endregion
    }
}
