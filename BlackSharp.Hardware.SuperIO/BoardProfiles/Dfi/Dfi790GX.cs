// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Dfi
{
    /// <summary>
    /// Defines the Super I/O sensor profile for the Dfi 790GX mainboard.
    /// </summary>
    public sealed class Dfi790GX : DfiWinbondExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="Dfi790GX"/> class.
        /// </summary>
        public Dfi790GX()
            : base(ProductName)
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the mainboard product name matched by this sensor profile.
        /// </summary>
        const string ProductName = "790GX";

        #endregion
    }
}
