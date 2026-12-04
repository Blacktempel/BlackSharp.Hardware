// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Msi.Nct6795D.Exact
{
    /// <summary>
    /// Provides the sensor mapping for the MSI Z270 KRAIT GAMING mainboard.
    /// </summary>
    public sealed class MsiZ270KraitGaming : MsiNct6795DExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MsiZ270KraitGaming"/> class.
        /// </summary>
        public MsiZ270KraitGaming()
            : base(BoardNameValue, MsiNct6795DMappings.CreateIntel200MainstreamMappings())
        {
        }

        #endregion

        #region Fields

        const string BoardNameValue = "Z270 KRAIT GAMING";

        #endregion

        #region Properties

        /// <inheritdoc/>
        protected override string BoardName => BoardNameValue;

        #endregion
    }
}
