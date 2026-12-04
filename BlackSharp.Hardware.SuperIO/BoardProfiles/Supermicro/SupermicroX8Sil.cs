// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Supermicro
{
    /// <summary>
    /// Defines the Super I/O sensor profile for the Supermicro X8SIL mainboard.
    /// </summary>
    public sealed class SupermicroX8Sil : SupermicroWinbondExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="SupermicroX8Sil"/> class.
        /// </summary>
        public SupermicroX8Sil()
            : base(ProductName)
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the mainboard product name matched by this sensor profile.
        /// </summary>
        const string ProductName = "X8SIL";

        #endregion
    }
}
