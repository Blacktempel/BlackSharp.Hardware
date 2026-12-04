// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Msi.Nct6687D.Exact
{
    /// <summary>
    /// Defines the Super I/O sensor profile for the MSI MPG Z690 EDGE WIFI DDR4 mainboard.
    /// </summary>
    public sealed class MsiMpgZ690EdgeWifiDdr4 : MsiNct6687DProductBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MsiMpgZ690EdgeWifiDdr4"/> class.
        /// </summary>
        public MsiMpgZ690EdgeWifiDdr4()
            : base(ProductName, MsiNct6687DMappings.CreateIntel600SeriesDdr4Mappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the mainboard product name matched by this sensor profile.
        /// </summary>
        const string ProductName    = "MPG Z690 EDGE WIFI DDR4";
        const string BoardNameValue = "MPG Z690 EDGE WIFI DDR4";

        #endregion

        #region Properties

        /// <inheritdoc/>
        protected override string BoardName => BoardNameValue;

        #endregion
    }
}
