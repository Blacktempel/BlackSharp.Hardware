// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Asus.Exact
{
    /// <summary>
    /// Defines the Super I/O sensor profile for the ASUS STRIX B450-I mainboard.
    /// </summary>
    public sealed class AsusRogStrixB450I : AsusIteExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="AsusRogStrixB450I"/> class.
        /// </summary>
        public AsusRogStrixB450I()
            : base(DisplayName, ProductName, IteIT8665E, AsusIteMappings.CreateStrixB450IAndX470IMappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed display name value used by this component.
        /// </summary>
        const string DisplayName = "ROG STRIX B450-I";

        /// <summary>
        /// Defines the mainboard product name matched by this sensor profile.
        /// </summary>
        const string ProductName = "STRIX B450-I";

        #endregion
    }
}
