// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Msi.Nct6687D.Exact
{
    /// <summary>
    /// Provides the sensor mapping for the MSI Z590-A PRO 12VO mainboard.
    /// </summary>
    public sealed class MsiZ590APro12VO : MsiNct6687DExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MsiZ590APro12VO"/> class.
        /// </summary>
        public MsiZ590APro12VO()
            : base(BoardCode, MsiNct6687DMappings.CreateIntel500SeriesMappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed board code value used by this component.
        /// </summary>
        const string BoardCode      = "MS-7D10";
        const string BoardNameValue = "Z590-A PRO 12VO";

        #endregion

        #region Properties

        /// <inheritdoc/>
        protected override string BoardName => BoardNameValue;

        #endregion
    }
}
