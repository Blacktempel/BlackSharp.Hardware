// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Driver.Devices;
using BlackSharp.Hardware.Memory.Models;

namespace BlackSharp.Hardware.Memory.Reading
{
    /// <summary>
    /// Reads H13SRA-TF DIMM thermal registers through the BMC.
    /// </summary>
    internal sealed class H13SRABmcSpdThermalReader : IMemoryVolatileDataReader
    {
        #region Constructor

        /// <summary>
        /// Initializes the reader using an open driver device.
        /// </summary>
        /// <param name="device">The caller-owned driver device.</param>
        /// <param name="options">Controls live temperature sampling. Null uses the defaults.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="device"/> is null.</exception>
        internal H13SRABmcSpdThermalReader(DriverDevice device, MemoryReaderOptions options)
        {
            _device           = device ?? throw new ArgumentNullException(nameof(device));
            _readVolatileData = (options ?? new MemoryReaderOptions()).ReadVolatileData;
        }

        #endregion

        #region Fields

        /// <summary>
        /// Selects the native IPMI interface used for the DIMM reads.
        /// </summary>
        private const uint InterfaceIndex = 0;

        /// <summary>
        /// Identifies the source of valid hub temperature data.
        /// </summary>
        private const string TemperatureSource = "SPD5118 Hub via IPMI";

        /// <summary>
        /// Holds the caller-owned driver device used to read thermal registers.
        /// </summary>
        private readonly DriverDevice _device;

        /// <summary>
        /// Indicates whether this reader collects live temperature samples.
        /// </summary>
        private readonly bool _readVolatileData;

        #endregion

        #region Internal


        /// <summary>
        /// Reads thermal configuration and optionally a temperature sample for the slot.
        /// </summary>
        /// <param name="slot">The board DIMM slot index.</param>
        /// <returns>The configuration and any live sample. An unreadable capability remains unknown.</returns>
        internal MemoryVolatileData Probe(byte slot)
        {
            var result = new MemoryVolatileData();
            var access = new ThermalRegisterAccess(_device, slot);

            DDR5MemoryThermalReader.Probe(result, null, access);

            if (result.HasThermalSensor == true)
            {
                result.TemperatureSource = TemperatureSource;

                if (_readVolatileData && result.ThermalSensorEnabled != false)
                {
                    DDR5MemoryThermalReader.ReadTemperature(result, access);
                }
            }

            return result;
        }

        /// <summary>
        /// Reads a new temperature sample when live sampling is enabled.
        /// </summary>
        /// <param name="snapshot">The module location and latest thermal probe data.</param>
        /// <returns>The refreshed data. A failed sample has no value.</returns>
        MemoryVolatileData IMemoryVolatileDataReader.ReadVolatileData(MemoryModuleSnapshot snapshot)
        {
            if (!_readVolatileData)
            {
                return new MemoryVolatileData();
            }

            var slot  = (byte)snapshot.Location.SlotIndex;
            var probe = snapshot.VolatileData;

            if (probe?.HasThermalSensor == null)
            {
                // Retry discovery when the previous transport failure left capability unknown.
                return Probe(slot);
            }

            var result = new MemoryVolatileData
            {
                HasThermalSensor             = probe.HasThermalSensor,
                ThermalSensorEnabled         = probe.ThermalSensorEnabled,
                TemperatureResolutionCelsius = probe.TemperatureResolutionCelsius,
                TemperatureSource            = probe.TemperatureSource,
            };

            if (probe.HasThermalSensor == true && probe.ThermalSensorEnabled != false)
            {
                var access = new ThermalRegisterAccess(_device, slot);
                DDR5MemoryThermalReader.ReadTemperature(result, access);
            }

            return result;
        }

        #endregion

        #region Nested Types

        /// <summary>
        /// Reads SPD hub thermal registers for one DIMM through the BMC.
        /// </summary>
        private sealed class ThermalRegisterAccess : IDDR5ThermalRegisterAccess
        {
            #region Constructor

            /// <summary>
            /// Binds thermal register reads to the selected DIMM slot.
            /// </summary>
            /// <param name="device">The caller-owned driver device.</param>
            /// <param name="slot">The board DIMM slot index.</param>
            internal ThermalRegisterAccess(DriverDevice device, byte slot)
            {
                _device = device;
                _slot   = slot;
            }

            #endregion

            #region Fields

            /// <summary>
            /// Holds the driver device used for the register reads.
            /// </summary>
            private readonly DriverDevice _device;

            /// <summary>
            /// Selects the DIMM slot for the register reads.
            /// </summary>
            private readonly byte _slot;

            #endregion

            #region Public

            /// <inheritdoc/>
            public bool TryReadByte(byte register, out byte value)
            {
                value = 0;

                if (!TryRead(register, sizeof(byte), out var response))
                {
                    return false;
                }

                value = response[0];
                return true;
            }

            /// <inheritdoc/>
            public bool TryReadWord(byte register, out ushort value)
            {
                value = 0;

                if (!TryRead(register, sizeof(ushort), out var response))
                {
                    return false;
                }

                value = (ushort)(response[0] | (response[1] << 8));
                return true;
            }

            #endregion

            #region Private

            /// <summary>
            /// Checks the completion code and length of a native thermal register read.
            /// </summary>
            /// <param name="register">The first register address.</param>
            /// <param name="length">The exact number of expected bytes.</param>
            /// <param name="response">Receives the returned bytes on success.</param>
            /// <returns>Whether the response contains a complete register value.</returns>
            private bool TryRead(byte register, int length, out byte[] response)
            {
                try
                {
                    return _device.TryReadH13SRASpdThermalRegister(InterfaceIndex, _slot, register, out var completionCode, out response, out _)
                        && completionCode == 0
                        && response?.Length == length;
                }
                catch (ObjectDisposedException)
                {
                    response = null;
                    return false;
                }
            }

            #endregion
        }

        #endregion
    }
}
