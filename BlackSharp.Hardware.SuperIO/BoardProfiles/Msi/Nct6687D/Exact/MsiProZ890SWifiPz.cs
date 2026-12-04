// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Msi.Nct6687D.Exact
{
    /// <summary>
    /// Provides the sensor mapping for the MSI PRO Z890-S WIFI PZ mainboard.
    /// </summary>
    public sealed class MsiProZ890SWifiPz : MsiNct6687DExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MsiProZ890SWifiPz"/> class.
        /// </summary>
        public MsiProZ890SWifiPz()
            : base(BoardCode, MsiNct6687DMappings.CreateProZ890SMappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed board code value used by this component.
        /// </summary>
        const string BoardCode      = "MS-7E58";
        const string BoardNameValue = "PRO Z890-S WIFI PZ";

        #endregion

        #region Properties

        /// <inheritdoc/>
        protected override string BoardName => BoardNameValue;

        #endregion
    }
}
