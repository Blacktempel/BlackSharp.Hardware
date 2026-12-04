// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Asus.Exact
{
    /// <summary>
    /// Defines the Super I/O sensor profile for the ASUS PRIME X470 mainboard.
    /// </summary>
    public sealed class AsusPrimeX470 : AsusIteExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="AsusPrimeX470"/> class.
        /// </summary>
        public AsusPrimeX470()
            : base(DisplayName, ProductName, IteIT8665E, AsusIteMappings.CreatePrimeX370X470AndStrixX470FMappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed display name value used by this component.
        /// </summary>
        const string DisplayName = "PRIME X470";

        /// <summary>
        /// Defines the mainboard product name matched by this sensor profile.
        /// </summary>
        const string ProductName = "PRIME X470";

        #endregion
    }
}
