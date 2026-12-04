// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Msi.Nct6687D.Exact
{
    /// <summary>
    /// Defines the Super I/O sensor profile for the MSI MAG Z690 TORPEDO mainboard.
    /// </summary>
    public sealed class MsiMagZ690Torpedo : MsiNct6687DProductBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MsiMagZ690Torpedo"/> class.
        /// </summary>
        public MsiMagZ690Torpedo()
            : base(ProductName, MsiNct6687DMappings.CreateIntel600SeriesDdr5Mappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the mainboard product name matched by this sensor profile.
        /// </summary>
        const string ProductName    = "MAG Z690 TORPEDO";
        const string BoardNameValue = "MAG Z690 TORPEDO";

        #endregion

        #region Properties

        /// <inheritdoc/>
        protected override string BoardName => BoardNameValue;

        #endregion
    }
}
