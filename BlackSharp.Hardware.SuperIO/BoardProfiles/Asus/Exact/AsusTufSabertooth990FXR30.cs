// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Driver.Interop.Enums;

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Asus.Exact
{
    /// <summary>
    /// Defines the Super I/O sensor profile for the ASUS SABERTOOTH 990FX R3.0 mainboard.
    /// </summary>
    public sealed class AsusTufSabertooth990FXR30 : AsusIteExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="AsusTufSabertooth990FXR30"/> class.
        /// </summary>
        public AsusTufSabertooth990FXR30()
            : base(DisplayName, ProductName, MainboardChipModel.IteIT8721F, AsusIteMappings.CreateSabertooth990FxR30Mappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed display name value used by this component.
        /// </summary>
        const string DisplayName = "SABERTOOTH 990FX R3.0";

        /// <summary>
        /// Defines the mainboard product name matched by this sensor profile.
        /// </summary>
        const string ProductName = "SABERTOOTH 990FX R3.0";

        #endregion
    }
}
