// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions;
using BlackSharp.Hardware.Memory.Access;
using BlackSharp.Hardware.Memory.Enums;
using BlackSharp.Hardware.Memory.Models;

namespace BlackSharp.Hardware.Memory.Reading
{
    /// <summary>
    /// Reads DDR4 memory module data from the underlying device or platform.
    /// </summary>
    public sealed class DDR4MemoryModuleReader
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="DDR4MemoryModuleReader"/> class.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        public DDR4MemoryModuleReader(IMemorySMBusAccess access)
            : this(access, new MemoryReaderOptions())
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="DDR4MemoryModuleReader"/> class.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="options">The options that control the operation.</param>
        public DDR4MemoryModuleReader(IMemorySMBusAccess access, MemoryReaderOptions options)
            : this(access, options, null)
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="DDR4MemoryModuleReader"/> class.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="options">The options that control the operation.</param>
        /// <param name="performanceMeasurements">The performance measurements used by the operation.</param>
        internal DDR4MemoryModuleReader(
            IMemorySMBusAccess access,
            MemoryReaderOptions options,
            HardwarePerformanceMeasurementCollector performanceMeasurements)
        {
            _reader = new DDR34MemoryModuleReader(access, options, performanceMeasurements, MemoryType.DDR4);
        }

        #endregion

        #region Fields

        /// <summary>
        /// Stores the reader state associated with this instance.
        /// </summary>
        private readonly DDR34MemoryModuleReader _reader;

        #endregion

        #region Public

        /// <summary>
        /// Processes dump SPD for the DDR4 memory module component.
        /// </summary>
        /// <param name="location">The location used by the operation.</param>
        /// <returns>The dump SPD entries.</returns>
        public byte[] DumpSPD(MemoryModuleLocation location)
        {
            return _reader.DumpSPD(location);
        }

        /// <summary>
        /// Reads module from the underlying device or platform.
        /// </summary>
        /// <param name="location">The location used by the operation.</param>
        /// <returns>The module value read from the underlying device or platform.</returns>
        public MemoryModuleSnapshot ReadModule(MemoryModuleLocation location)
        {
            return _reader.ReadModule(location);
        }

        /// <summary>
        /// Probes thermal sensor.
        /// </summary>
        /// <param name="location">The location used by the operation.</param>
        /// <returns>The value produced by probe thermal sensor.</returns>
        public MemoryVolatileData ProbeThermalSensor(MemoryModuleLocation location)
        {
            return _reader.ProbeThermalSensor(location);
        }

        /// <summary>
        /// Reads volatile data from the underlying device or platform.
        /// </summary>
        /// <param name="location">The location used by the operation.</param>
        /// <returns>The volatile data value read from the underlying device or platform.</returns>
        public MemoryVolatileData ReadVolatileData(MemoryModuleLocation location)
        {
            return _reader.ReadVolatileData(location);
        }

        #endregion
    }
}
