// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Msi.Nct6795D.Exact
{
    /// <summary>
    /// Provides the sensor mapping for the MSI B250 PC MATE mainboard.
    /// </summary>
    public sealed class MsiB250PcMate : MsiNct6795DExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MsiB250PcMate"/> class.
        /// </summary>
        public MsiB250PcMate()
            : base(BoardNameValue, MsiNct6795DMappings.CreateIntel200MainstreamMappings())
        {
        }

        #endregion

        #region Fields

        const string BoardNameValue = "B250 PC MATE";

        #endregion

        #region Properties

        /// <inheritdoc/>
        protected override string BoardName => BoardNameValue;

        #endregion
    }
}
