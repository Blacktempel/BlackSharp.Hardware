// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Msi.Nct6687D.Exact
{
    /// <summary>
    /// Provides the sensor mapping for the MSI PRO B840M-P EVO WIFI6E PZ mainboard.
    /// </summary>
    public sealed class MsiProB840MPEvoWifi6EPz : MsiNct6687DExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MsiProB840MPEvoWifi6EPz"/> class.
        /// </summary>
        public MsiProB840MPEvoWifi6EPz()
            : base(BoardCode, MsiNct6687DMappings.CreateGenericMappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed board code value used by this component.
        /// </summary>
        const string BoardCode      = "MS-7E90";
        const string BoardNameValue = "PRO B840M-P EVO WIFI6E PZ";

        #endregion

        #region Properties

        /// <inheritdoc/>
        protected override string BoardName => BoardNameValue;

        #endregion
    }
}
