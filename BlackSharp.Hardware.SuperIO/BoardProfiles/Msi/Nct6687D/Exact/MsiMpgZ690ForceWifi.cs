// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Msi.Nct6687D.Exact
{
    /// <summary>
    /// Defines the Super I/O sensor profile for the MSI MPG Z690 FORCE WIFI mainboard.
    /// </summary>
    public sealed class MsiMpgZ690ForceWifi : MsiNct6687DProductBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MsiMpgZ690ForceWifi"/> class.
        /// </summary>
        public MsiMpgZ690ForceWifi()
            : base(ProductName, MsiNct6687DMappings.CreateIntel600SeriesDdr5Mappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the mainboard product name matched by this sensor profile.
        /// </summary>
        const string ProductName    = "MPG Z690 FORCE WIFI";
        const string BoardNameValue = "MPG Z690 FORCE WIFI";

        #endregion

        #region Properties

        /// <inheritdoc/>
        protected override string BoardName => BoardNameValue;

        #endregion
    }
}
