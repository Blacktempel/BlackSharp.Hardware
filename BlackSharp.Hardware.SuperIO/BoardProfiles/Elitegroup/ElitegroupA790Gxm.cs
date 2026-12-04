// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Elitegroup
{
    /// <summary>
    /// Defines the Super I/O sensor profile for the Elitegroup A790GXM mainboard.
    /// </summary>
    public sealed class ElitegroupA790Gxm : ElitegroupIteExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="ElitegroupA790Gxm"/> class.
        /// </summary>
        public ElitegroupA790Gxm()
            : base(ProductName)
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the mainboard product name matched by this sensor profile.
        /// </summary>
        const string ProductName = "A790GXM";

        #endregion
    }
}
