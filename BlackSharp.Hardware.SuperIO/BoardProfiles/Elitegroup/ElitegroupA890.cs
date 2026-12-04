// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Elitegroup
{
    /// <summary>
    /// Defines the Super I/O sensor profile for the Elitegroup A890 mainboard.
    /// </summary>
    public sealed class ElitegroupA890 : ElitegroupIteExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="ElitegroupA890"/> class.
        /// </summary>
        public ElitegroupA890()
            : base(ProductName)
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the mainboard product name matched by this sensor profile.
        /// </summary>
        const string ProductName = "A890";

        #endregion
    }
}
