// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Asus.Exact
{
    /// <summary>
    /// Defines the Super I/O sensor profile for the ASUS E35M1-I mainboard.
    /// </summary>
    public sealed class AsusE35M1I : AsusIteExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="AsusE35M1I"/> class.
        /// </summary>
        public AsusE35M1I()
            : base(DisplayName, ProductName, AsusIteMappings.CreateE35M1AndP8H61P8H67Mappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed display name value used by this component.
        /// </summary>
        const string DisplayName = "E35M1-I";

        /// <summary>
        /// Defines the mainboard product name matched by this sensor profile.
        /// </summary>
        const string ProductName = "E35M1-I";

        #endregion
    }
}
