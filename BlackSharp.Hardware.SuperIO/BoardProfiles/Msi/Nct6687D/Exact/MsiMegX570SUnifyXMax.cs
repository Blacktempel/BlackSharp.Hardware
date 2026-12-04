// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Msi.Nct6687D.Exact
{
    /// <summary>
    /// Provides the sensor mapping for the MSI MEG X570S UNIFY-X MAX mainboard.
    /// </summary>
    public sealed class MsiMegX570SUnifyXMax : MsiNct6687DExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MsiMegX570SUnifyXMax"/> class.
        /// </summary>
        public MsiMegX570SUnifyXMax()
            : base(BoardCode, MsiNct6687DMappings.CreateMegX570SUnifyXMaxMappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed board code value used by this component.
        /// </summary>
        const string BoardCode      = "MS-7D51";
        const string BoardNameValue = "MEG X570S UNIFY-X MAX";

        #endregion

        #region Properties

        /// <inheritdoc/>
        protected override string BoardName => BoardNameValue;

        #endregion
    }
}
