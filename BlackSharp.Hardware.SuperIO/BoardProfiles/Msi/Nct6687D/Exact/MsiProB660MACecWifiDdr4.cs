// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Msi.Nct6687D.Exact
{
    /// <summary>
    /// Provides the sensor mapping for the MSI PRO B660M-A CEC WIFI DDR4 mainboard.
    /// </summary>
    public sealed class MsiProB660MACecWifiDdr4 : MsiNct6687DExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MsiProB660MACecWifiDdr4"/> class.
        /// </summary>
        public MsiProB660MACecWifiDdr4()
            : base(BoardCode, MsiNct6687DMappings.CreateProB660MAMappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed board code value used by this component.
        /// </summary>
        const string BoardCode      = "MS-7D37";
        const string BoardNameValue = "PRO B660M-A CEC WIFI DDR4";

        #endregion

        #region Properties

        /// <inheritdoc/>
        protected override string BoardName => BoardNameValue;

        #endregion
    }
}
