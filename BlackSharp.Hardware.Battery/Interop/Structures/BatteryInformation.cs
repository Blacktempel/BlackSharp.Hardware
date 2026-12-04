// SPDX-License-Identifier: MPL-2.0

using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.Battery.Interop.Structures
{
    /// <summary>
    /// Represents battery information data exchanged with the underlying platform.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    internal struct BatteryInformation
    {
        #region Fields

        /// <summary>
        /// Carries the capabilities value exchanged with the native API.
        /// </summary>
        public uint Capabilities;

        /// <summary>
        /// Carries the technology value exchanged with the native API.
        /// </summary>
        public byte Technology;

        /// <summary>
        /// Carries the reserved 0 value exchanged with the native API.
        /// </summary>
        public byte Reserved0;

        /// <summary>
        /// Carries the reserved 1 value exchanged with the native API.
        /// </summary>
        public byte Reserved1;

        /// <summary>
        /// Carries the reserved 2 value exchanged with the native API.
        /// </summary>
        public byte Reserved2;

        /// <summary>
        /// Carries the chemistry 0 value exchanged with the native API.
        /// </summary>
        public byte Chemistry0;

        /// <summary>
        /// Carries the chemistry 1 value exchanged with the native API.
        /// </summary>
        public byte Chemistry1;

        /// <summary>
        /// Carries the chemistry 2 value exchanged with the native API.
        /// </summary>
        public byte Chemistry2;

        /// <summary>
        /// Carries the chemistry 3 value exchanged with the native API.
        /// </summary>
        public byte Chemistry3;

        /// <summary>
        /// Carries the designed capacity value exchanged with the native API.
        /// </summary>
        public uint DesignedCapacity;

        /// <summary>
        /// Carries the full charged capacity value exchanged with the native API.
        /// </summary>
        public uint FullChargedCapacity;

        /// <summary>
        /// Defines the first default battery alert threshold.
        /// </summary>
        public uint DefaultAlert1;

        /// <summary>
        /// Defines the second default battery alert threshold.
        /// </summary>
        public uint DefaultAlert2;

        /// <summary>
        /// Carries the critical bias value exchanged with the native API.
        /// </summary>
        public uint CriticalBias;

        /// <summary>
        /// Defines the expected size of cycle count.
        /// </summary>
        public uint CycleCount;

        #endregion

        #region Public

        /// <summary>
        /// Retrieves chemistry.
        /// </summary>
        /// <returns>The requested chemistry entries.</returns>
        public IReadOnlyList<byte> GetChemistry()
        {
            return new[] { Chemistry0, Chemistry1, Chemistry2, Chemistry3 };
        }

        #endregion
    }
}
