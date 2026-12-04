// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Epox
{
    /// <summary>
    /// Defines the Super I/O sensor profile for the Epox 9NPA3 SLI mainboard.
    /// </summary>
    public sealed class Epox9Npa3Sli : EpoxWinbondExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="Epox9Npa3Sli"/> class.
        /// </summary>
        public Epox9Npa3Sli()
            : base(ProductName)
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the mainboard product name matched by this sensor profile.
        /// </summary>
        const string ProductName = "9NPA3 SLI";

        #endregion
    }
}
