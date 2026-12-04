// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Supermicro
{
    /// <summary>
    /// Defines the Super I/O sensor profile for the Supermicro C9Z390 mainboard.
    /// </summary>
    public sealed class SupermicroC9Z390 : SupermicroWinbondExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="SupermicroC9Z390"/> class.
        /// </summary>
        public SupermicroC9Z390()
            : base(ProductName)
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the mainboard product name matched by this sensor profile.
        /// </summary>
        const string ProductName = "C9Z390";

        #endregion
    }
}
