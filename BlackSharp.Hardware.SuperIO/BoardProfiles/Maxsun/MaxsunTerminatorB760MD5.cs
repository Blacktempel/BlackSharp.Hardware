// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Maxsun
{
    /// <summary>
    /// Defines the Super I/O sensor profile for the Maxsun Terminator B760M D5 mainboard.
    /// </summary>
    public sealed class MaxsunTerminatorB760MD5 : MaxsunNuvotonExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MaxsunTerminatorB760MD5"/> class.
        /// </summary>
        public MaxsunTerminatorB760MD5()
            : base(ProductName)
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the mainboard product name matched by this sensor profile.
        /// </summary>
        const string ProductName = "Terminator B760M D5";

        #endregion
    }
}
