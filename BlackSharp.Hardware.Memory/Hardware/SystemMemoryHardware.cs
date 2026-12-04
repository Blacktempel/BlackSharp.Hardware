// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions;
using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Abstractions.Interfaces;
using BlackSharp.Hardware.Abstractions.Models;
using BlackSharp.Hardware.Abstractions.Units;
using BlackSharp.Hardware.Localization;
using BlackSharp.Hardware.Memory.Models;
using BlackSharp.Hardware.Memory.Reading;
using BlackSharp.Hardware.Memory.Reporting;

namespace BlackSharp.Hardware.Memory.Hardware
{
    /// <summary>
    /// Provides the system memory hardware implementation used by the hardware monitoring system.
    /// </summary>
    public sealed class SystemMemoryHardware :
        MemoryHardwareBase<SystemMemorySnapshot>,
        IHardwareReportProvider
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="SystemMemoryHardware"/> class.
        /// </summary>
        public SystemMemoryHardware()
            : this(new SystemMemoryReader(), null)
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="SystemMemoryHardware"/> class.
        /// </summary>
        /// <param name="reader">The reader used by the operation.</param>
        internal SystemMemoryHardware(ISystemMemoryReader reader)
            : this(reader, null)
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="SystemMemoryHardware"/> class.
        /// </summary>
        /// <param name="reader">The reader used by the operation.</param>
        /// <param name="sensorLifecycleOptions">The sensor lifecycle options used by the operation.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="reader"/> is <see langword="null"/>.
        /// </exception>
        internal SystemMemoryHardware(ISystemMemoryReader reader, SensorLifecycleOptions sensorLifecycleOptions)
            : base(sensorLifecycleOptions)
        {
            _reader = reader ?? throw new ArgumentNullException(nameof(reader));

            Refresh();
        }

        #endregion

        #region Fields

        /// <summary>
        /// Stores the reader state associated with this instance.
        /// </summary>
        private readonly ISystemMemoryReader _reader;

        #endregion

        #region Properties

        /// <inheritdoc/>
        public override string ID => HardwareIDUtilities.CombineSegments(HardwareIDSegments.Memory, "System");

        /// <inheritdoc/>
        public override string Name => SensorNameTranslation.GetText(SensorNameKey.SystemMemory);

        /// <summary>
        /// Gets the snapshot.
        /// </summary>
        public SystemMemorySnapshot Snapshot => CurrentSnapshot;

        #endregion

        #region Public

        /// <inheritdoc/>
        public string GetReport()
        {
            return SystemMemoryHardwareReportBuilder.Build(Snapshot);
        }

        #endregion

        #region Protected

        /// <inheritdoc/>
        protected override void AddSensors(SystemMemorySnapshot snapshot, ICollection<ISensor> sensors)
        {
            // Physical and virtual counters are independently optional on some platforms; expose each complete group
            // without manufacturing zeros for the unavailable one.
            if (snapshot.HasPhysicalMemoryData)
            {
                AddSensor(sensors, HardwareSensorID.Physical("Total"), SensorNameKey.PhysicalTotal, SensorType.Data, ToNullableDouble(snapshot.PhysicalTotalBytes), HardwareUnits.Bytes  );
                AddSensor(sensors, HardwareSensorID.Physical("Used" ), SensorNameKey.PhysicalUsed , SensorType.Data, ToNullableDouble(snapshot.PhysicalUsedBytes ), HardwareUnits.Bytes  );
                AddSensor(sensors, HardwareSensorID.Physical("Free" ), SensorNameKey.PhysicalFree , SensorType.Data, ToNullableDouble(snapshot.PhysicalFreeBytes ), HardwareUnits.Bytes  );
                AddSensor(sensors, HardwareSensorID.Physical("Load" ), SensorNameKey.PhysicalLoad , SensorType.Load, snapshot.PhysicalLoadPercent                 , HardwareUnits.Percent);
            }

            if (snapshot.HasVirtualMemoryData)
            {
                AddSensor(sensors, HardwareSensorID.Virtual("Total"), SensorNameKey.VirtualTotal, SensorType.Data, ToNullableDouble(snapshot.VirtualTotalBytes), HardwareUnits.Bytes  );
                AddSensor(sensors, HardwareSensorID.Virtual("Used" ), SensorNameKey.VirtualUsed , SensorType.Data, ToNullableDouble(snapshot.VirtualUsedBytes ), HardwareUnits.Bytes  );
                AddSensor(sensors, HardwareSensorID.Virtual("Free" ), SensorNameKey.VirtualFree , SensorType.Data, ToNullableDouble(snapshot.VirtualFreeBytes ), HardwareUnits.Bytes  );
                AddSensor(sensors, HardwareSensorID.Virtual("Load" ), SensorNameKey.VirtualLoad , SensorType.Load, snapshot.VirtualLoadPercent                 , HardwareUnits.Percent);
            }
        }

        /// <inheritdoc/>
        protected override bool HasAnyData(SystemMemorySnapshot snapshot)
        {
            return snapshot.HasAnyData;
        }

        /// <inheritdoc/>
        protected override SystemMemorySnapshot ReadSnapshot()
        {
            return _reader.Read();
        }

        #endregion

        #region Private

        /// <summary>
        /// Processes to nullable double for the system memory hardware component.
        /// </summary>
        /// <param name="value">The value to use for to nullable double.</param>
        /// <returns>The value produced by to nullable double.</returns>
        private static double? ToNullableDouble(ulong? value)
        {
            return value.HasValue ? value.Value : (double?)null;
        }

        #endregion
    }
}
