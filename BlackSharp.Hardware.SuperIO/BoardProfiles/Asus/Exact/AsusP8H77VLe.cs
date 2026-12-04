// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Asus.Exact
{
    /// <summary>
    /// Defines the Super I/O sensor profile for the ASUS P8H77-V LE mainboard.
    /// </summary>
    public sealed class AsusP8H77VLe : AsusIteExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="AsusP8H77VLe"/> class.
        /// </summary>
        public AsusP8H77VLe()
            : base(DisplayName, ProductName, AsusIteMappings.CreateP8H77Mappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed display name value used by this component.
        /// </summary>
        const string DisplayName = @"P8H77-V LE";

        /// <summary>
        /// Defines the mainboard product name matched by this sensor profile.
        /// </summary>
        const string ProductName = @"P8H77-V LE";

        #endregion
    }
}
