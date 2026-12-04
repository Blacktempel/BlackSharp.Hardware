// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SMBIOS.Enums;
using System.Collections.ObjectModel;

namespace BlackSharp.Hardware.SMBIOS.Models
{
    /// <summary>
    /// Provides the SMBIOS baseboard information implementation used by the hardware monitoring system.
    /// </summary>
    public sealed class SMBIOSBaseboardInformation
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="SMBIOSBaseboardInformation"/> class.
        /// </summary>
        /// <param name="structure">The structure used by the operation.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="structure"/> is <see langword="null"/>.
        /// </exception>
        internal SMBIOSBaseboardInformation(SMBIOSStructure structure)
        {
            Structure = structure ?? throw new ArgumentNullException(nameof(structure));

            Manufacturer           = structure.ReadString(0x04);
            ProductName            = structure.ReadString(0x05);
            Version                = structure.ReadString(0x06);
            SerialNumber           = structure.ReadString(0x07);
            AssetTag               = structure.ReadString(0x08);
            FeatureFlags           = (SMBIOSBaseboardFeatureFlags)structure.ReadByte(0x09);
            LocationInChassis      = structure.ReadString(0x0A);
            ChassisHandle          = structure.ReadUInt16(0x0B);
            BoardType              = (SMBIOSBaseboardType)structure.ReadByte(0x0D);
            ContainedObjectHandles = ReadContainedObjectHandles(structure);
        }

        #endregion

        #region Properties

        /// <summary>
        /// Gets the structure.
        /// </summary>
        public SMBIOSStructure Structure { get; }

        /// <summary>
        /// Gets the native handle owned or referenced by this instance.
        /// </summary>
        public ushort Handle => Structure.Handle;

        /// <summary>
        /// Gets the manufacturer.
        /// </summary>
        public string Manufacturer { get; }

        /// <summary>
        /// Gets the product name.
        /// </summary>
        public string ProductName { get; }

        /// <summary>
        /// Gets the version.
        /// </summary>
        public string Version { get; }

        /// <summary>
        /// Gets the serial number.
        /// </summary>
        public string SerialNumber { get; }

        /// <summary>
        /// Gets the asset tag.
        /// </summary>
        public string AssetTag { get; }

        /// <summary>
        /// Gets the feature flags.
        /// </summary>
        public SMBIOSBaseboardFeatureFlags FeatureFlags { get; }

        /// <summary>
        /// Gets the location in chassis.
        /// </summary>
        public string LocationInChassis { get; }

        /// <summary>
        /// Gets the native handle associated with chassis.
        /// </summary>
        public ushort ChassisHandle { get; }

        /// <summary>
        /// Gets the board type.
        /// </summary>
        public SMBIOSBaseboardType BoardType { get; }

        /// <summary>
        /// Gets the contained object handles associated with this instance.
        /// </summary>
        public IReadOnlyList<ushort> ContainedObjectHandles { get; }

        /// <summary>
        /// Gets a value indicating whether the hosting board condition is present.
        /// </summary>
        public bool IsHostingBoard => (FeatureFlags & SMBIOSBaseboardFeatureFlags.HostingBoard) != 0;

        #endregion

        #region Private

        /// <summary>
        /// Reads contained object handles from the underlying device or platform.
        /// </summary>
        /// <param name="structure">The structure used by the operation.</param>
        /// <returns>The contained object handles entries read from the underlying device or platform.</returns>
        private static IReadOnlyList<ushort> ReadContainedObjectHandles(SMBIOSStructure structure)
        {
            if (!structure.TryReadByte(0x0E, out var count) || count == 0)
            {
                return Array.Empty<ushort>();
            }

            var handles = new List<ushort>(count);
            int offset  = 0x0F;

            // Decode every contained-object handle whose two-byte entry fits within the structure.
            for (int index = 0; index < count; ++index)
            {
                if (!structure.TryReadUInt16(offset, out var handle))
                {
                    break;
                }

                handles.Add(handle);

                offset += 2;
            }

            return new ReadOnlyCollection<ushort>(handles);
        }

        #endregion
    }
}
