// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.GPU.Interop.AMD.Enums
{
    /// <summary>
    /// Defines the supported AMD display library temperature type values.
    /// </summary>
    internal enum AmdDisplayLibraryTemperatureType
    {
        /// <summary>
        /// Identifies the edge AMD display library temperature type option.
        /// </summary>
        Edge    = 1,

        /// <summary>
        /// Identifies the memory AMD display library temperature type option.
        /// </summary>
        Memory  = 2,

        /// <summary>
        /// Identifies the vrvddc AMD display library temperature type option.
        /// </summary>
        Vrvddc  = 3,

        /// <summary>
        /// Identifies the vrmvdd AMD display library temperature type option.
        /// </summary>
        Vrmvdd  = 4,

        /// <summary>
        /// Identifies the liquid AMD display library temperature type option.
        /// </summary>
        Liquid  = 5,

        /// <summary>
        /// Identifies the plx AMD display library temperature type option.
        /// </summary>
        Plx     = 6,

        /// <summary>
        /// Identifies the hot spot AMD display library temperature type option.
        /// </summary>
        HotSpot = 7,
    }
}
