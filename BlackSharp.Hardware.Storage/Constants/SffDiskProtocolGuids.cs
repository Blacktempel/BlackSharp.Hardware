// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.Storage.Constants
{
    /// <summary>
    /// Provides the sff disk protocol guids implementation used by the hardware monitoring system.
    /// </summary>
    public static class SffDiskProtocolGuids
    {
        #region Fields

        /// <summary>
        /// Stores the shared secure digital state used across component instances.
        /// </summary>
        public static readonly Guid SecureDigital = new(0xAD7536A8, 0xD055, 0x4C40, 0xAA, 0x4D, 0x96, 0x31, 0x2D, 0xDB, 0x6B, 0x38);

        /// <summary>
        /// Stores the shared multi media card state used across component instances.
        /// </summary>
        public static readonly Guid MultiMediaCard = new(0xB47BECCC, 0x5782, 0x4A3C, 0xB0, 0x76, 0x0C, 0xF1, 0xB7, 0x26, 0x91, 0x63);

        #endregion
    }
}
