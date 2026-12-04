// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Supermicro
{
    /// <summary>
    /// Defines the Super I/O sensor profile for the Supermicro X7DB3 mainboard.
    /// </summary>
    public sealed class SupermicroX7Db3 : SupermicroWinbondExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="SupermicroX7Db3"/> class.
        /// </summary>
        public SupermicroX7Db3()
            : base(ProductName)
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the mainboard product name matched by this sensor profile.
        /// </summary>
        const string ProductName = "X7DB3";

        #endregion
    }
}
