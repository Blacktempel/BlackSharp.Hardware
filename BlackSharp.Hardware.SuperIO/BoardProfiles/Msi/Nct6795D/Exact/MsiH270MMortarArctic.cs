// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Msi.Nct6795D.Exact
{
    /// <summary>
    /// Provides the sensor mapping for the MSI H270M MORTAR ARCTIC mainboard.
    /// </summary>
    public sealed class MsiH270MMortarArctic : MsiNct6795DExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MsiH270MMortarArctic"/> class.
        /// </summary>
        public MsiH270MMortarArctic()
            : base(BoardNameValue, MsiNct6795DMappings.CreateIntel200MainstreamMappings())
        {
        }

        #endregion

        #region Fields

        const string BoardNameValue = "H270M MORTAR ARCTIC";

        #endregion

        #region Properties

        /// <inheritdoc/>
        protected override string BoardName => BoardNameValue;

        #endregion
    }
}
