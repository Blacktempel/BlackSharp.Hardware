// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Asus.Exact
{
    /// <summary>
    /// Defines the Super I/O sensor profile for the ASUS Z97-K mainboard.
    /// </summary>
    public sealed class AsusZ97K : AsusNuvotonExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="AsusZ97K"/> class.
        /// </summary>
        public AsusZ97K()
            : base(DisplayName, ProductName)
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed display name value used by this component.
        /// </summary>
        const string DisplayName = @"Z97-K";

        /// <summary>
        /// Defines the mainboard product name matched by this sensor profile.
        /// </summary>
        const string ProductName = @"Z97-K";

        #endregion
    }
}
