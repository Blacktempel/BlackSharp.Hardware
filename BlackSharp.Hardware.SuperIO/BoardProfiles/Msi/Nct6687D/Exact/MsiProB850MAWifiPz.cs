// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Msi.Nct6687D.Exact
{
    /// <summary>
    /// Provides the sensor mapping for the MSI PRO B850M-A WIFI PZ mainboard.
    /// </summary>
    public sealed class MsiProB850MAWifiPz : MsiNct6687DExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MsiProB850MAWifiPz"/> class.
        /// </summary>
        public MsiProB850MAWifiPz()
            : base(BoardCode, MsiNct6687DMappings.CreateAmd800MainstreamMappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed board code value used by this component.
        /// </summary>
        const string BoardCode      = "MS-7E78";
        const string BoardNameValue = "PRO B850M-A WIFI PZ";

        #endregion

        #region Properties

        /// <inheritdoc/>
        protected override string BoardName => BoardNameValue;

        #endregion
    }
}
