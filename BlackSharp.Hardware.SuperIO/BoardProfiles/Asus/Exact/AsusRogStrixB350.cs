// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Asus.Exact
{
    /// <summary>
    /// Defines the Super I/O sensor profile for the ASUS STRIX B350 mainboard.
    /// </summary>
    public sealed class AsusRogStrixB350 : AsusIteExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="AsusRogStrixB350"/> class.
        /// </summary>
        public AsusRogStrixB350()
            : base(DisplayName, ProductName, IteIT8665E, AsusIteMappings.CreateStrixX370IAndB350B450Mappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed display name value used by this component.
        /// </summary>
        const string DisplayName = "STRIX B350";

        /// <summary>
        /// Defines the mainboard product name matched by this sensor profile.
        /// </summary>
        const string ProductName = "STRIX B350";

        #endregion
    }
}
