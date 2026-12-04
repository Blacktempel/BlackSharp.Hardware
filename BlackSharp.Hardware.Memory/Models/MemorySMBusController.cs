// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Memory.Enums;

namespace BlackSharp.Hardware.Memory.Models
{
    /// <summary>
    /// Describes an SMBus controller through a driver-independent model.
    /// </summary>
    public sealed class MemorySMBusController
    {
        #region Properties

        /// <summary>
        /// Gets or sets the transport-assigned controller index.
        /// </summary>
        public uint                      Index                  { get; set; }

        /// <summary>
        /// Gets or sets the controller implementation.
        /// </summary>
        public MemorySMBusControllerType Type                   { get; set; }

        /// <summary>
        /// Gets or sets the human-readable controller name.
        /// </summary>
        public string                    Name                   { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the encoded PCI address, when applicable.
        /// </summary>
        public uint                      PCIAddress             { get; set; }

        /// <summary>
        /// Gets or sets the PCI vendor identifier.
        /// </summary>
        public ushort                    VendorID               { get; set; }

        /// <summary>
        /// Gets or sets the PCI device identifier.
        /// </summary>
        public ushort                    DeviceID               { get; set; }

        /// <summary>
        /// Gets or sets whether the controller is absent from the verified controller list.
        /// </summary>
        public bool                      IsExperimental         { get; set; }

        /// <summary>
        /// Gets or sets whether the controller is enabled for transactions.
        /// </summary>
        public bool                      IsEnabled              { get; set; }

        /// <summary>
        /// Gets or sets whether regular SPD writes are blocked.
        /// </summary>
        public bool                      HasSPDWriteProtection  { get; set; }

        /// <summary>
        /// Gets or sets the decoded controller base address, when applicable.
        /// </summary>
        public ushort                    SMBusBaseAddress       { get; set; }

        /// <summary>
        /// Gets or sets the maximum reliable payload length for one transaction.
        /// </summary>
        public ushort                    MaximumTransferLength  { get; set; } = 32;

        #endregion
    }
}
