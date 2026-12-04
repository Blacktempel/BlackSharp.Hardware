// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Driver.Interop.Enums;
using BlackSharp.Driver.Interop.Structures;
using BlackSharp.Driver.Mainboard;
using BlackSharp.Hardware.SuperIO.Access;

namespace BlackSharp.Hardware.SuperIO.SMBus
{
    /// <summary>
    /// Provides the SMBus super I/O chip device implementation used by the hardware monitoring system.
    /// </summary>
    internal sealed class SMBusSuperIOChipDevice
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="SMBusSuperIOChipDevice"/> class.
        /// </summary>
        /// <param name="controllerIndex">The controller index used by the operation.</param>
        /// <param name="address">The address used by the operation.</param>
        /// <param name="vendorID">The vendor identifier.</param>
        /// <param name="chipID">The chip identifier.</param>
        public SMBusSuperIOChipDevice(uint controllerIndex, byte address, byte vendorID, byte chipID)
        {
            ControllerIndex = controllerIndex;
            Address         = address;
            VendorID        = vendorID;
            ChipID          = chipID;
            Chip            = CreateChip();
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed chip name value used by this component.
        /// </summary>
        public const string ChipName       = "NCT7511Y/NCT7802Y";

        /// <summary>
        /// Defines the stable prefix used when creating sensor ID prefix identifiers.
        /// </summary>
        public const string SensorIDPrefix = "NCT7511Y_NCT7802Y";

        /// <summary>
        /// Defines the fixed raw chip ID value used by this component.
        /// </summary>
        private const uint  RawChipID      = 0xF6007511;

        #endregion

        #region Properties

        /// <summary>
        /// Gets the address.
        /// </summary>
        public byte Address { get; }

        /// <summary>
        /// Gets the chip.
        /// </summary>
        public MainboardChipDevice Chip { get; }

        /// <summary>
        /// Gets the chip identifier.
        /// </summary>
        public byte ChipID { get; }

        /// <summary>
        /// Gets the controller index.
        /// </summary>
        public uint ControllerIndex { get; }

        /// <summary>
        /// Gets the vendor identifier.
        /// </summary>
        public byte VendorID { get; }

        #endregion

        #region Private

        /// <summary>
        /// Creates chip.
        /// </summary>
        /// <returns>A new chip instance.</returns>
        private MainboardChipDevice CreateChip()
        {
            var info = new MainboardChipInfo
            {
                Vendor      = MainboardChipVendor.NuvotonWinbond,
                AccessKind  = MainboardChipAccessKind.SMBus,
                RawChipID   = RawChipID,
                RawRevision = ChipID,
                BaseAddress = Address,
            };

            var identity = new MainboardChipIdentity(
                MainboardChipVendor.NuvotonWinbond,
                MainboardChipModel.NuvotonNCT7511YNCT7802Y,
                "Nuvoton",
                ChipName);

            return new MainboardChipDevice(CreateChipIndex(), info, identity);
        }

        /// <summary>
        /// Creates chip index.
        /// </summary>
        /// <returns>A new chip index instance.</returns>
        private uint CreateChipIndex()
        {
            return (ControllerIndex << 8) | Address;
        }

        #endregion
    }
}
