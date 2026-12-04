// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.Abstractions
{
    /// <summary>
    /// Defines the stable, shared segments used to construct hardware IDs.
    /// </summary>
    public static class HardwareIDSegments
    {
        #region Fields

        /// <summary>
        /// Defines the fixed battery hardware ID segment.
        /// </summary>
        public const string Battery            = nameof(Battery);

        /// <summary>
        /// Defines the fixed control hardware ID segment.
        /// </summary>
        public const string Control            = nameof(Control);

        /// <summary>
        /// Defines the fixed cooler hardware ID segment.
        /// </summary>
        public const string Cooler             = nameof(Cooler);

        /// <summary>
        /// Defines the fixed CPU hardware ID segment.
        /// </summary>
        public const string CPU                = nameof(CPU);

        /// <summary>
        /// Defines the fixed display hardware ID segment.
        /// </summary>
        public const string Display            = nameof(Display);

        /// <summary>
        /// Defines the fixed embedded controller hardware ID segment.
        /// </summary>
        public const string EmbeddedController = nameof(EmbeddedController);

        /// <summary>
        /// Defines the fixed fan hardware ID segment.
        /// </summary>
        public const string Fan                = nameof(Fan);

        /// <summary>
        /// Defines the fixed GPU hardware ID segment.
        /// </summary>
        public const string GPU                = nameof(GPU);

        /// <summary>
        /// Defines the fixed information hardware ID segment.
        /// </summary>
        public const string Information        = nameof(Information);

        /// <summary>
        /// Defines the fixed memory hardware ID segment.
        /// </summary>
        public const string Memory             = nameof(Memory);

        /// <summary>
        /// Defines the fixed network hardware ID segment.
        /// </summary>
        public const string Network            = nameof(Network);

        /// <summary>
        /// Defines the fixed power monitor hardware ID segment.
        /// </summary>
        public const string PowerMonitor       = nameof(PowerMonitor);

        /// <summary>
        /// Defines the fixed PSU hardware ID segment.
        /// </summary>
        public const string PSU                = nameof(PSU);

        /// <summary>
        /// Defines the fixed sensor hardware ID segment.
        /// </summary>
        public const string Sensor             = nameof(Sensor);

        /// <summary>
        /// Defines the fixed SMBIOS hardware ID segment.
        /// </summary>
        public const string SMBIOS             = nameof(SMBIOS);

        /// <summary>
        /// Defines the fixed storage hardware ID segment.
        /// </summary>
        public const string Storage            = nameof(Storage);

        /// <summary>
        /// Defines the fixed super I/O hardware ID segment.
        /// </summary>
        public const string SuperIO            = nameof(SuperIO);

        #endregion
    }
}
