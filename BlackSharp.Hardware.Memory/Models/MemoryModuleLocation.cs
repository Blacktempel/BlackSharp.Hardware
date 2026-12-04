// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.Memory.Models
{
    /// <summary>
    /// Provides the memory module location implementation used by the hardware monitoring system.
    /// </summary>
    public sealed class MemoryModuleLocation
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MemoryModuleLocation"/> class.
        /// </summary>
        /// <param name="SMBusControllerIndex">The SMBus controller index used by the operation.</param>
        /// <param name="slotIndex">The slot index used by the operation.</param>
        /// <param name="SPDAddress">The SPD address used by the operation.</param>
        /// <param name="thermalSensorAddress">The thermal sensor address used by the operation.</param>
        /// <param name="SPDHubAddress">The SPD hub address used by the operation.</param>
        /// <param name="PMICLocations">The PMIC locations used by the operation.</param>
        /// <param name="hasThermalSensor">The has thermal sensor used by the operation.</param>
        /// <param name="thermalSensorEnabled">The thermal sensor enabled used by the operation.</param>
        public MemoryModuleLocation(
            uint SMBusControllerIndex,
            int slotIndex,
            ushort SPDAddress,
            ushort? thermalSensorAddress,
            ushort? SPDHubAddress,
            IReadOnlyList<MemoryPMICLocation> PMICLocations = null,
            bool? hasThermalSensor = null,
            bool? thermalSensorEnabled = null)
        {
            this.SMBusControllerIndex = SMBusControllerIndex;
            SlotIndex                 = slotIndex;
            this.SPDAddress           = SPDAddress;
            ThermalSensorAddress      = thermalSensorAddress;
            this.SPDHubAddress        = SPDHubAddress;
            this.PMICLocations        = PMICLocations != null
                ? PMICLocations.ToArray()
                : Array.Empty<MemoryPMICLocation>();
            HasThermalSensor          = hasThermalSensor;
            ThermalSensorEnabled      = thermalSensorEnabled;
        }

        /// <summary>
        /// Creates a named DDR5 hub location on an alternate bus path.
        /// </summary>
        /// <param name="slotIndex">The slot index on the access path.</param>
        /// <param name="slotName">The physical slot label.</param>
        /// <param name="accessPath">The bus path reported for the slot.</param>
        /// <param name="SPDAddress">The SPD hub address.</param>
        /// <param name="thermalData">The results of the thermal probe.</param>
        internal MemoryModuleLocation(int slotIndex, string slotName, string accessPath, ushort SPDAddress, MemoryVolatileData thermalData)
            : this(0, slotIndex, SPDAddress, null, SPDAddress, null,
                thermalData.HasThermalSensor,
                thermalData.ThermalSensorEnabled)
        {
            SlotName   = slotName;
            AccessPath = accessPath;
        }

        #endregion

        #region Properties

        /// <summary>
        /// Gets the host SMBus controller index. Alternate bus locations use zero.
        /// </summary>
        public uint SMBusControllerIndex { get; }

        /// <summary>
        /// Gets the slot index.
        /// </summary>
        public int SlotIndex { get; }

        /// <summary>
        /// Gets the physical slot label when available.
        /// </summary>
        public string SlotName { get; private set; }

        /// <summary>
        /// Gets the description of an alternate bus path, when available.
        /// </summary>
        internal string AccessPath { get; private set; }

        /// <summary>
        /// Gets the SPD address.
        /// </summary>
        public ushort SPDAddress { get; }

        /// <summary>
        /// Gets the thermal sensor address.
        /// </summary>
        public ushort? ThermalSensorAddress { get; }

        /// <summary>
        /// Gets the SPD hub address.
        /// </summary>
        public ushort? SPDHubAddress { get; }

        /// <summary>
        /// Gets the PMIC locations associated with this instance.
        /// </summary>
        public IReadOnlyList<MemoryPMICLocation> PMICLocations { get; }

        /// <summary>
        /// Gets a value indicating whether this instance has thermal sensor.
        /// </summary>
        public bool? HasThermalSensor { get; }

        /// <summary>
        /// Gets the thermal sensor enabled.
        /// </summary>
        public bool? ThermalSensorEnabled { get; }

        #endregion

        #region Public

        /// <summary>
        /// Processes with thermal sensor probe for the memory module location component.
        /// </summary>
        /// <param name="probeData">The probe data used by the operation.</param>
        /// <returns>The value produced by with thermal sensor probe.</returns>
        public MemoryModuleLocation WithThermalSensorProbe(MemoryVolatileData probeData)
        {
            bool hasThermalSensor = probeData?.HasThermalSensor == true;

            var thermalSensorEnabled = hasThermalSensor
                ? probeData.ThermalSensorEnabled ?? true
                : false;

            return new MemoryModuleLocation(
                SMBusControllerIndex,
                SlotIndex,
                SPDAddress,
                hasThermalSensor ? ThermalSensorAddress : null,
                SPDHubAddress,
                PMICLocations,
                hasThermalSensor,
                thermalSensorEnabled)
            {
                SlotName   = SlotName,
                AccessPath = AccessPath,
            };
        }

        /// <summary>
        /// Processes with PMIC probe for the memory module location component.
        /// </summary>
        /// <param name="PMICLocations">The PMIC locations used by the operation.</param>
        /// <returns>The value produced by with PMIC probe.</returns>
        public MemoryModuleLocation WithPMICProbe(IReadOnlyList<MemoryPMICLocation> PMICLocations)
        {
            return new MemoryModuleLocation(
                SMBusControllerIndex,
                SlotIndex,
                SPDAddress,
                ThermalSensorAddress,
                SPDHubAddress,
                PMICLocations,
                HasThermalSensor,
                ThermalSensorEnabled)
            {
                SlotName   = SlotName,
                AccessPath = AccessPath,
            };
        }

        #endregion
    }
}
