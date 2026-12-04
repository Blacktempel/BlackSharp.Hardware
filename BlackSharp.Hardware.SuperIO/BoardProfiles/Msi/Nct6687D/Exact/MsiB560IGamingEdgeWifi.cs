// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Msi.Nct6687D.Exact
{
    /// <summary>
    /// Provides the sensor mapping for the MSI B560I GAMING EDGE WIFI mainboard.
    /// </summary>
    public sealed class MsiB560IGamingEdgeWifi : MsiNct6687DExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MsiB560IGamingEdgeWifi"/> class.
        /// </summary>
        public MsiB560IGamingEdgeWifi()
            : base(BoardCode, MsiNct6687DMappings.CreateB550TomahawkAndRelatedBoardsMappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed board code value used by this component.
        /// </summary>
        const string BoardCode      = "MS-7D13";
        const string BoardNameValue = "B560I GAMING EDGE WIFI";

        #endregion

        #region Properties

        /// <inheritdoc/>
        protected override string BoardName => BoardNameValue;

        #endregion
    }
}
