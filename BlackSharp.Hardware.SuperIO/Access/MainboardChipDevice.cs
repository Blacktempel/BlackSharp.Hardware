// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Driver.Interop.Structures;
using BlackSharp.Driver.Mainboard;

namespace BlackSharp.Hardware.SuperIO.Access
{
    /// <summary>
    /// Provides the mainboard chip device implementation used by the hardware monitoring system.
    /// </summary>
    public sealed class MainboardChipDevice
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MainboardChipDevice"/> class.
        /// </summary>
        /// <param name="index">The zero-based index of the target entry.</param>
        /// <param name="info">The info used by the operation.</param>
        /// <param name="identity">The identity used by the operation.</param>
        public MainboardChipDevice(uint index, MainboardChipInfo info, MainboardChipIdentity identity)
        {
            Index    = index;
            Info     = info;
            Identity = identity;
        }

        #endregion

        #region Properties

        /// <summary>
        /// Gets the index.
        /// </summary>
        public uint Index { get; }

        /// <summary>
        /// Gets the info.
        /// </summary>
        public MainboardChipInfo Info { get; }

        /// <summary>
        /// Gets the identity.
        /// </summary>
        public MainboardChipIdentity Identity { get; }

        #endregion
    }
}
