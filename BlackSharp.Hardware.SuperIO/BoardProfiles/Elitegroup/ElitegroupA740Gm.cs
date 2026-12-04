// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Elitegroup
{
    /// <summary>
    /// Defines the Super I/O sensor profile for the Elitegroup A740GM mainboard.
    /// </summary>
    public sealed class ElitegroupA740Gm : ElitegroupIteExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="ElitegroupA740Gm"/> class.
        /// </summary>
        public ElitegroupA740Gm()
            : base(ProductName)
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the mainboard product name matched by this sensor profile.
        /// </summary>
        const string ProductName = "A740GM";

        #endregion
    }
}
