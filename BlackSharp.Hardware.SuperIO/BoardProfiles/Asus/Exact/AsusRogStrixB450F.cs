// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Asus.Exact
{
    /// <summary>
    /// Defines the Super I/O sensor profile for the ASUS STRIX B450-F mainboard.
    /// </summary>
    public sealed class AsusRogStrixB450F : AsusIteExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="AsusRogStrixB450F"/> class.
        /// </summary>
        public AsusRogStrixB450F()
            : base(DisplayName, ProductName, IteIT8665E, AsusIteMappings.CreateStrixX370IAndB350B450Mappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed display name value used by this component.
        /// </summary>
        const string DisplayName = "ROG STRIX B450-F";

        /// <summary>
        /// Defines the mainboard product name matched by this sensor profile.
        /// </summary>
        const string ProductName = "STRIX B450-F";

        #endregion
    }
}
