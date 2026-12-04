// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Msi.Nct6687D.Exact
{
    /// <summary>
    /// Provides the sensor mapping for the MSI MEG X870E UNIFY-X MAX mainboard.
    /// </summary>
    public sealed class MsiMegX870EUnifyXMax : MsiNct6687DExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MsiMegX870EUnifyXMax"/> class.
        /// </summary>
        public MsiMegX870EUnifyXMax()
            : base(BoardCode, MsiNct6687DMappings.CreateMegX870EAceAndUnifyMappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed board code value used by this component.
        /// </summary>
        const string BoardCode      = "MS-7E73";
        const string BoardNameValue = "MEG X870E UNIFY-X MAX";

        #endregion

        #region Properties

        /// <inheritdoc/>
        protected override string BoardName => BoardNameValue;

        #endregion
    }
}
