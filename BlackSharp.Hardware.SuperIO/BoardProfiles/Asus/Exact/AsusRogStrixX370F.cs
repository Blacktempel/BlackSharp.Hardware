// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Asus.Exact
{
    /// <summary>
    /// Defines the Super I/O sensor profile for the ASUS STRIX X370-F mainboard.
    /// </summary>
    public sealed class AsusRogStrixX370F : AsusIteExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="AsusRogStrixX370F"/> class.
        /// </summary>
        public AsusRogStrixX370F()
            : base(DisplayName, ProductName, IteIT8665E, AsusIteMappings.CreateStrixX370FMappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed display name value used by this component.
        /// </summary>
        const string DisplayName = "STRIX X370-F";

        /// <summary>
        /// Defines the mainboard product name matched by this sensor profile.
        /// </summary>
        const string ProductName = "STRIX X370-F";

        #endregion
    }
}
