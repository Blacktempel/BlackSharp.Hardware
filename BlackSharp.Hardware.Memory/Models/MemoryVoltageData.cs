// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.Memory.Models
{
    /// <summary>
    /// Provides the memory voltage data implementation used by the hardware monitoring system.
    /// </summary>
    public sealed class MemoryVoltageData
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MemoryVoltageData"/> class.
        /// </summary>
        /// <param name="spdByteOffset">The SPD byte offset used by the operation.</param>
        /// <param name="rail">The rail used by the operation.</param>
        /// <param name="voltageVolts">The voltage volts used by the operation.</param>
        /// <param name="capabilities">The capabilities used by the operation.</param>
        /// <param name="rawByte">The raw byte used by the operation.</param>
        /// <param name="dataKind">The data kind used by the operation.</param>
        /// <param name="regulatorIndex">The regulator index used by the operation.</param>
        /// <param name="suppliedRails">The supplied rails used by the operation.</param>
        public MemoryVoltageData(
            int spdByteOffset,
            MemoryVoltageRail rail,
            double? voltageVolts,
            MemoryVoltageCapability capabilities,
            byte rawByte,
            MemoryVoltageDataKind dataKind = MemoryVoltageDataKind.Voltage,
            int? regulatorIndex = null,
            IReadOnlyList<MemoryVoltageRail> suppliedRails = null)
        {
            SPDByteOffset  = spdByteOffset;
            Rail           = rail;
            VoltageVolts   = voltageVolts;
            Capabilities   = capabilities;
            RawByte        = rawByte;
            DataKind       = dataKind;
            RegulatorIndex = regulatorIndex;
            SuppliedRails  = Array.AsReadOnly((suppliedRails ?? Array.Empty<MemoryVoltageRail>()).ToArray());
        }

        #endregion

        #region Properties

        /// <summary>
        /// Gets the capabilities.
        /// </summary>
        public MemoryVoltageCapability         Capabilities   { get; }

        /// <summary>
        /// Gets the data kind.
        /// </summary>
        public MemoryVoltageDataKind           DataKind       { get; }

        /// <summary>
        /// Gets the raw byte.
        /// </summary>
        public byte                            RawByte        { get; }

        /// <summary>
        /// Gets the regulator index.
        /// </summary>
        public int?                            RegulatorIndex { get; }

        /// <summary>
        /// Gets the rail.
        /// </summary>
        public MemoryVoltageRail               Rail           { get; }

        /// <summary>
        /// Gets the SPD byte offset.
        /// </summary>
        public int                             SPDByteOffset  { get; }

        /// <summary>
        /// Gets the supplied rails associated with this instance.
        /// </summary>
        public IReadOnlyList<MemoryVoltageRail> SuppliedRails { get; }

        /// <summary>
        /// Gets the voltage volts.
        /// </summary>
        public double?                         VoltageVolts   { get; }

        #endregion
    }
}
