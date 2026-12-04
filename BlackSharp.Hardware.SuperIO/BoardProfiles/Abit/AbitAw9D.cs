// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Abit
{
    /// <summary>
    /// Defines the Super I/O sensor profile for the Abit AW9D mainboard.
    /// </summary>
    public sealed class AbitAw9D : AbitWinbondExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="AbitAw9D"/> class.
        /// </summary>
        public AbitAw9D()
            : base(ProductName)
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the mainboard product name matched by this sensor profile.
        /// </summary>
        const string ProductName = "AW9D";

        #endregion
    }
}
