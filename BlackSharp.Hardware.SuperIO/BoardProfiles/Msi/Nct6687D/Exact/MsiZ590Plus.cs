// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Msi.Nct6687D.Exact
{
    /// <summary>
    /// Provides the sensor mapping for the MSI Z590 PLUS mainboard.
    /// </summary>
    public sealed class MsiZ590Plus : MsiNct6687DExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MsiZ590Plus"/> class.
        /// </summary>
        public MsiZ590Plus()
            : base(BoardCode, MsiNct6687DMappings.CreateIntel500SeriesMappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed board code value used by this component.
        /// </summary>
        const string BoardCode      = "MS-7D11";
        const string BoardNameValue = "Z590 PLUS";

        #endregion

        #region Properties

        /// <inheritdoc/>
        protected override string BoardName => BoardNameValue;

        #endregion
    }
}
