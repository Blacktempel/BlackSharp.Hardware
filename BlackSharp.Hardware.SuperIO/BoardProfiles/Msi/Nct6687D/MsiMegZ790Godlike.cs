// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SuperIO.Identity;

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Msi.Nct6687D
{
    /// <summary>
    /// Maps the sensors of the MSI MEG Z790 GODLIKE and GODLIKE MAX.
    /// </summary>
    public sealed class MsiMegZ790Godlike : MsiNct6687DProductBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes the shared sensor mapping for both GODLIKE models.
        /// </summary>
        public MsiMegZ790Godlike()
            : base(GodlikeProductName, MsiNct6687DMappings.CreateMegZ790GodlikeMappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Stores the product name shared by both GODLIKE models.
        /// </summary>
        private const string GodlikeProductName = "MEG Z790 GODLIKE";

        /// <summary>
        /// Identifies the raw tachometer channel for SYS_FAN7.
        /// </summary>
        internal const string SystemFan7SensorID = "NCT6687D.FAN17";

        #endregion

        #region Properties

        /// <inheritdoc/>
        protected override string BoardName => "MEG Z790 GODLIKE / GODLIKE MAX";

        #endregion

        #region Internal

        /// <summary>
        /// Checks for the product name shared by both GODLIKE models.
        /// </summary>
        /// <param name="mainboard">The reported mainboard identity.</param>
        /// <returns>Whether the reported product name contains the shared name.</returns>
        internal static bool MatchesProduct(MainboardIdentity mainboard)
        {
            return mainboard != null && ProductContains(mainboard, GodlikeProductName);
        }

        #endregion
    }
}
