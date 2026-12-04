// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Driver.Interop.Enums;

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Asus.Exact
{
    /// <summary>
    /// Defines the Super I/O sensor profile for the ASUS M5A99 mainboard.
    /// </summary>
    public sealed class AsusM5a99 : AsusIteExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="AsusM5a99"/> class.
        /// </summary>
        public AsusM5a99()
            : base(DisplayName, ProductName, MainboardChipModel.IteIT8721F, AsusIteMappings.CreateM5A99Mappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed display name value used by this component.
        /// </summary>
        const string DisplayName = "M5A99";

        /// <summary>
        /// Defines the mainboard product name matched by this sensor profile.
        /// </summary>
        const string ProductName = "M5A99";

        #endregion
    }
}
