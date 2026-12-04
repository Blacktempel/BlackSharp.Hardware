// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Msi.Nct6687D.Exact
{
    /// <summary>
    /// Provides the sensor mapping for the MSI PRO B840-S EVO WIFI6E mainboard.
    /// </summary>
    public sealed class MsiProB840SEvoWifi6E : MsiNct6687DExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MsiProB840SEvoWifi6E"/> class.
        /// </summary>
        public MsiProB840SEvoWifi6E()
            : base(BoardCode, MsiNct6687DMappings.CreateAmd800MainstreamMappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed board code value used by this component.
        /// </summary>
        const string BoardCode      = "MS-7E93";
        const string BoardNameValue = "PRO B840-S EVO WIFI6E";

        #endregion

        #region Properties

        /// <inheritdoc/>
        protected override string BoardName => BoardNameValue;

        #endregion
    }
}
