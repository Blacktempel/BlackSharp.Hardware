// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SuperIO.Access;
using BlackSharp.Hardware.SuperIO.Identity;

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Msi.Nct6687D.Exact
{
    /// <summary>
    /// Defines the Super I/O sensor profile for the MSI PRO Z690-A mainboard.
    /// </summary>
    public sealed class MsiProZ690A : MsiNct6687DProductBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MsiProZ690A"/> class.
        /// </summary>
        public MsiProZ690A()
            : base(ProductName, MsiNct6687DMappings.CreateIntel600SeriesDdr5Mappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the mainboard product name matched by this sensor profile.
        /// </summary>
        const string ProductName    = "PRO Z690-A";
        const string BoardNameValue = "PRO Z690-A";

        #endregion

        #region Properties

        /// <inheritdoc/>
        protected override string BoardName => BoardNameValue;

        #endregion

        #region Public

        /// <inheritdoc/>
        public override bool Supports(MainboardIdentity mainboard, MainboardChipDevice chip)
        {
            return base.Supports(mainboard, chip)
                && !ProductContains(mainboard, "PRO Z690-A DDR4")
                && !ProductContains(mainboard, "PRO Z690-A WIFI DDR4");
        }

        #endregion
    }
}
