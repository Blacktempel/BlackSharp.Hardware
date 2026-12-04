// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Msi.Nct6687D.Exact
{
    /// <summary>
    /// Provides the sensor mapping for the MSI MPG X570S EDGE MAX WIFI mainboard.
    /// </summary>
    public sealed class MsiMpgX570SEdgeMaxWifi : MsiNct6687DExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MsiMpgX570SEdgeMaxWifi"/> class.
        /// </summary>
        public MsiMpgX570SEdgeMaxWifi()
            : base(BoardCode, MsiNct6687DMappings.CreateMpgX570SEdgeMaxWifiMappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed board code value used by this component.
        /// </summary>
        const string BoardCode      = "MS-7D53";
        const string BoardNameValue = "MPG X570S EDGE MAX WIFI";

        #endregion

        #region Properties

        /// <inheritdoc/>
        protected override string BoardName => BoardNameValue;

        #endregion
    }
}
