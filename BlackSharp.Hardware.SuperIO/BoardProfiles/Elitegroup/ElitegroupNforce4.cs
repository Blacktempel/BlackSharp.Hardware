// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Elitegroup
{
    /// <summary>
    /// Defines the Super I/O sensor profile for the Elitegroup nForce4 mainboard.
    /// </summary>
    public sealed class ElitegroupNforce4 : ElitegroupIteExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="ElitegroupNforce4"/> class.
        /// </summary>
        public ElitegroupNforce4()
            : base(ProductName)
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the mainboard product name matched by this sensor profile.
        /// </summary>
        const string ProductName = "nForce4";

        #endregion
    }
}
