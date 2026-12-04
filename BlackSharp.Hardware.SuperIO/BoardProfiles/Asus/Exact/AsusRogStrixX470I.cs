// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Asus.Exact
{
    /// <summary>
    /// Defines the Super I/O sensor profile for the ASUS STRIX X470-I mainboard.
    /// </summary>
    public sealed class AsusRogStrixX470I : AsusIteExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="AsusRogStrixX470I"/> class.
        /// </summary>
        public AsusRogStrixX470I()
            : base(DisplayName, ProductName, IteIT8665E, AsusIteMappings.CreateStrixB450IAndX470IMappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed display name value used by this component.
        /// </summary>
        const string DisplayName = "ROG STRIX X470-I";

        /// <summary>
        /// Defines the mainboard product name matched by this sensor profile.
        /// </summary>
        const string ProductName = "STRIX X470-I";

        #endregion
    }
}
