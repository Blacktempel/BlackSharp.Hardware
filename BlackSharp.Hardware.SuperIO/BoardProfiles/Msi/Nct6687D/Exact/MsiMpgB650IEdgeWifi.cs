// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Msi.Nct6687D.Exact
{
    /// <summary>
    /// Provides the sensor mapping for the MSI MPG B650I EDGE WIFI mainboard.
    /// </summary>
    public sealed class MsiMpgB650IEdgeWifi : MsiNct6687DExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MsiMpgB650IEdgeWifi"/> class.
        /// </summary>
        public MsiMpgB650IEdgeWifi()
            : base(BoardCode, MsiNct6687DMappings.CreateAmdAm5Mappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed board code value used by this component.
        /// </summary>
        const string BoardCode      = "MS-7D73";
        const string BoardNameValue = "MPG B650I EDGE WIFI";

        #endregion

        #region Properties

        /// <inheritdoc/>
        protected override string BoardName => BoardNameValue;

        #endregion
    }
}
