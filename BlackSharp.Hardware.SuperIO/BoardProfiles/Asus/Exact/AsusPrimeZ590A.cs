// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Asus.Exact
{
    /// <summary>
    /// Defines the Super I/O sensor profile for the ASUS PRIME Z590-A mainboard.
    /// </summary>
    public sealed class AsusPrimeZ590A : AsusNuvotonExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="AsusPrimeZ590A"/> class.
        /// </summary>
        public AsusPrimeZ590A()
            : base(DisplayName, ProductName)
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed display name value used by this component.
        /// </summary>
        const string DisplayName = @"PRIME Z590-A";

        /// <summary>
        /// Defines the mainboard product name matched by this sensor profile.
        /// </summary>
        const string ProductName = @"PRIME Z590-A";

        #endregion
    }
}
