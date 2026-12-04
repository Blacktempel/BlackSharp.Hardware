// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Asus.Exact
{
    /// <summary>
    /// Defines the Super I/O sensor profile for the ASUS ProArt B660-CREATOR D4 mainboard.
    /// </summary>
    public sealed class AsusProArtB660CreatorD4 : AsusNuvotonExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="AsusProArtB660CreatorD4"/> class.
        /// </summary>
        public AsusProArtB660CreatorD4()
            : base(DisplayName, ProductName)
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed display name value used by this component.
        /// </summary>
        const string DisplayName = @"ProArt B660-CREATOR D4";

        /// <summary>
        /// Defines the mainboard product name matched by this sensor profile.
        /// </summary>
        const string ProductName = @"ProArt B660-CREATOR D4";

        #endregion
    }
}
