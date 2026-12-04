// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SuperIO.BoardProfiles.Nuvoton;

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Asrock
{
    /// <summary>
    /// Defines the Super I/O sensor profile for the ASRock Z77 OC mainboard.
    /// </summary>
    public sealed class AsrockZ77Oc : AsrockNuvotonExactBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="AsrockZ77Oc"/> class.
        /// </summary>
        public AsrockZ77Oc()
            : base(ProductName, NuvotonBoardProfileChipSets.Nct67xx, NuvotonNct67xxMappings.CreateAsrockMappings())
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the mainboard product name matched by this sensor profile.
        /// </summary>
        const string ProductName = "Z77 OC";

        #endregion
    }
}
