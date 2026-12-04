// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Asus.Exact
{
    /// <summary>
    /// Defines the Super I/O sensor profile for the ASUS TUF X470 mainboard.
    /// </summary>
    public sealed class AsusTufX470 : AsusIteExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="AsusTufX470"/> class.
        /// </summary>
        public AsusTufX470()
            : base(DisplayName, ProductName, IteIT8655EAndIT8665E, AsusIteMappings.CreateAmd300400MainstreamMappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed display name value used by this component.
        /// </summary>
        const string DisplayName = "TUF X470";

        /// <summary>
        /// Defines the mainboard product name matched by this sensor profile.
        /// </summary>
        const string ProductName = "TUF X470";

        #endregion
    }
}
