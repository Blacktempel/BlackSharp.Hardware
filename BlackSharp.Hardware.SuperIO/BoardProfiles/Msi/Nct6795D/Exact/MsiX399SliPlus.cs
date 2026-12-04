// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Msi.Nct6795D.Exact
{
    /// <summary>
    /// Provides the sensor mapping for the MSI X399 SLI PLUS mainboard.
    /// </summary>
    public sealed class MsiX399SliPlus : MsiNct6795DExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MsiX399SliPlus"/> class.
        /// </summary>
        public MsiX399SliPlus()
            : base(BoardNameValue, MsiNct6795DMappings.CreateX399Mappings())
        {
        }

        #endregion

        #region Fields

        const string BoardNameValue = "X399 SLI PLUS";

        #endregion

        #region Properties

        /// <inheritdoc/>
        protected override string BoardName => BoardNameValue;

        #endregion
    }
}
