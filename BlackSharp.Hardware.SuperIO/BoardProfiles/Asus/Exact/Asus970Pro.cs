// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Driver.Interop.Enums;

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Asus.Exact
{
    /// <summary>
    /// Defines the Super I/O sensor profile for the ASUS 970 PRO mainboard.
    /// </summary>
    public sealed class Asus970Pro : AsusIteExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="Asus970Pro"/> class.
        /// </summary>
        public Asus970Pro()
            : base(DisplayName, ProductName, MainboardChipModel.IteIT8721F, AsusIteMappings.CreateAmd970ProMappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed display name value used by this component.
        /// </summary>
        const string DisplayName = "970 PRO";

        /// <summary>
        /// Defines the mainboard product name matched by this sensor profile.
        /// </summary>
        const string ProductName = "970 PRO";

        #endregion
    }
}
