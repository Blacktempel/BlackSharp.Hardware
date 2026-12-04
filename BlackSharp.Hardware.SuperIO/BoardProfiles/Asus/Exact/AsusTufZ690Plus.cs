// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Asus.Exact
{
    /// <summary>
    /// Defines the Super I/O sensor profile for the ASUS TUF GAMING Z690-PLUS mainboard.
    /// </summary>
    public sealed class AsusTufZ690Plus : AsusNuvotonExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="AsusTufZ690Plus"/> class.
        /// </summary>
        public AsusTufZ690Plus()
            : base(DisplayName, ProductName)
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed display name value used by this component.
        /// </summary>
        const string DisplayName = @"TUF GAMING Z690-PLUS";

        /// <summary>
        /// Defines the mainboard product name matched by this sensor profile.
        /// </summary>
        const string ProductName = @"TUF GAMING Z690-PLUS";

        #endregion
    }
}
