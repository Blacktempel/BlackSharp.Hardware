// SPDX-License-Identifier: MPL-2.0

using System.Globalization;

namespace BlackSharp.Hardware.GPU.Models
{
    /// <summary>
    /// Provides the GPU PCI address implementation used by the hardware monitoring system.
    /// </summary>
    public sealed class GPUPciAddress
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="GPUPciAddress"/> class.
        /// </summary>
        /// <param name="segment">The segment used by the operation.</param>
        /// <param name="bus">The bus used by the operation.</param>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="function">The function used by the operation.</param>
        public GPUPciAddress(ushort segment, byte bus, byte device, byte function)
        {
            Segment  = segment;
            Bus      = bus;
            Device   = device;
            Function = function;
        }

        #endregion

        #region Properties

        /// <summary>
        /// Gets the bus.
        /// </summary>
        public byte Bus { get; }

        /// <summary>
        /// Gets the device.
        /// </summary>
        public byte Device { get; }

        /// <summary>
        /// Gets the function.
        /// </summary>
        public byte Function { get; }

        /// <summary>
        /// Gets the segment.
        /// </summary>
        public ushort Segment { get; }

        #endregion

        #region Public

        /// <inheritdoc/>
        public override string ToString()
        {
            return Segment.ToString("X4", CultureInfo.InvariantCulture) +
                ":" +
                Bus.ToString("X2", CultureInfo.InvariantCulture) +
                ":" +
                Device.ToString("X2", CultureInfo.InvariantCulture) +
                "." +
                Function.ToString(CultureInfo.InvariantCulture);
        }

        #endregion
    }
}
