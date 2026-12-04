// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Asus.Exact
{
    /// <summary>
    /// Defines the Super I/O sensor profile for the ASUS P8H67-M LE mainboard.
    /// </summary>
    public sealed class AsusP8H67MLe : AsusIteExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="AsusP8H67MLe"/> class.
        /// </summary>
        public AsusP8H67MLe()
            : base(DisplayName, ProductName, AsusIteMappings.CreateE35M1AndP8H61P8H67Mappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed display name value used by this component.
        /// </summary>
        const string DisplayName = @"P8H67-M LE";

        /// <summary>
        /// Defines the mainboard product name matched by this sensor profile.
        /// </summary>
        const string ProductName = @"P8H67-M LE";

        #endregion
    }
}
