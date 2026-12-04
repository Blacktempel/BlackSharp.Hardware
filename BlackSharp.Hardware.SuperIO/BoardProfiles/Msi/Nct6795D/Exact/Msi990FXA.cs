// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Msi.Nct6795D.Exact
{
    /// <summary>
    /// Provides the sensor mapping for the MSI 990FXA mainboard.
    /// </summary>
    public sealed class Msi990FXA : MsiNct6795DExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="Msi990FXA"/> class.
        /// </summary>
        public Msi990FXA()
            : base(BoardNameValue, MsiNct6795DMappings.CreateAmdHedtMappings())
        {
        }

        #endregion

        #region Fields

        const string BoardNameValue = "990FXA";

        #endregion

        #region Properties

        /// <inheritdoc/>
        protected override string BoardName => BoardNameValue;

        #endregion
    }
}
