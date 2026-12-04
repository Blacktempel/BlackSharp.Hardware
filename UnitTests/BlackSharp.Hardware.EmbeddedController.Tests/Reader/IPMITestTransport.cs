// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Driver.Interop;
using BlackSharp.Hardware.EmbeddedController.Access;
using System.Text;

namespace BlackSharp.Hardware.EmbeddedController.Tests.Reader
{
    /// <summary>
    /// Simulates a reserved SDR repository and live sensor readings.
    /// </summary>
    internal sealed class IPMITestTransport : IIPMITransport
    {
        #region Properties

        /// <summary>
        /// Gets the repository records in traversal order.
        /// </summary>
        public List<byte[]> Records { get; } = new() { CreateRecord(1, 3) };

        /// <summary>
        /// Gets or sets the repository-change timestamp.
        /// </summary>
        public byte Generation { get; set; } = 1;

        /// <summary>
        /// Gets or sets the firmware revision and initialization flag.
        /// </summary>
        public byte FirmwareRevision { get; set; } = 2;

        /// <summary>
        /// Gets or sets whether the repository changes after each metadata query.
        /// </summary>
        public bool ChangeGenerationAfterMetadataRead { get; set; }

        /// <summary>
        /// Gets or sets the largest supported SDR fragment.
        /// </summary>
        public int MaximumFragmentLength { get; set; } = 32;

        /// <summary>
        /// Gets or sets whether one reservation should be cancelled during partial reading.
        /// </summary>
        public bool CancelReservationOnce { get; set; }

        /// <summary>
        /// Gets or sets whether the optional reservation command is implemented.
        /// </summary>
        public bool SupportsReservation { get; set; } = true;

        /// <summary>
        /// Gets the number of attempted transport exchanges.
        /// </summary>
        public int Calls { get; private set; }

        /// <summary>
        /// Gets or sets whether all transport operations should fail.
        /// </summary>
        public bool FailTransport { get; set; }

        /// <summary>
        /// Gets or sets whether the repository contains a cyclic next-record pointer.
        /// </summary>
        public bool CyclicRepository { get; set; }

        /// <summary>
        /// Gets or sets the wire value returned for every sensor.
        /// </summary>
        public byte Reading { get; set; } = 42;

        /// <summary>
        /// Gets or sets the sensor availability and scanning flags.
        /// </summary>
        public byte SensorStatus { get; set; } = 0x40;

        /// <summary>
        /// Gets the number of inventory metadata requests.
        /// </summary>
        public int InventoryReads { get; private set; }

        /// <summary>
        /// Gets the number of reservation requests.
        /// </summary>
        public int Reservations { get; private set; }

        /// <summary>
        /// Gets the number of successful or rejected SDR fragments.
        /// </summary>
        public int FragmentReads { get; private set; }

        #endregion

        #region Public

        /// <inheritdoc/>
        public bool TryExecute(byte netFn, byte lun, byte command, byte[] request, out byte completionCode, out byte[] response)
        {
            ++Calls;

            completionCode = 0;
            response = Array.Empty<byte>();

            if (FailTransport)
            {
                return false;
            }

            if (netFn == IPMIConstants.ApplicationNetFn && command == IPMIConstants.GetDeviceID)
            {
                response = new byte[] { 0x42, 1, FirmwareRevision, 0x13, 2, 0, 0, 0, 0, 0, 0 };
            }
            else if (netFn == IPMIConstants.StorageNetFn && command == IPMIConstants.GetRepositoryInfo)
            {
                ++InventoryReads;

                response = new byte[14];
                response[0] = 0x51;
                response[1] = (byte)Records.Count;
                response[2] = (byte)(Records.Count >> 8);
                response[5] = Generation;

                if (ChangeGenerationAfterMetadataRead)
                {
                    ++Generation;
                }
            }
            else if (netFn == IPMIConstants.StorageNetFn && command == IPMIConstants.ReserveRepository)
            {
                ++Reservations;

                if (SupportsReservation)
                {
                    response = new byte[] { (byte)Reservations, 0 };
                }
                else
                {
                    completionCode = 0xC1;
                }
            }
            else if (netFn == IPMIConstants.StorageNetFn && command == IPMIConstants.GetSDR)
            {
                ++FragmentReads;

                var recordID = request[2] | (request[3] << 8);

                // Zero selects the first record; other requests resolve the on-wire record ID independently of list order.
                var index = recordID == 0 ? 0 : Records.FindIndex(record => (record[0] | (record[1] << 8)) == recordID);

                var offset = request[4];
                var count = request[5];

                if (CancelReservationOnce && offset > 0)
                {
                    // Fail after the header was read so the reader must discard a partial snapshot and reserve again.
                    CancelReservationOnce = false;

                    completionCode = 0xC5;
                }
                else if (count > MaximumFragmentLength)
                {
                    completionCode = 0xCA;
                }
                else if (index < 0 || index >= Records.Count || offset + count > Records[index].Length)
                {
                    completionCode = 0xCB;
                }
                else
                {
                    var nextID = index + 1 < Records.Count
                        ? Records[index + 1][0] | (Records[index + 1][1] << 8)
                        : ushort.MaxValue;

                    if (CyclicRepository)
                    {
                        nextID = Records[index][0] | (Records[index][1] << 8);
                    }

                    response = new byte[count + 2];
                    response[0] = (byte)nextID;
                    response[1] = (byte)(nextID >> 8);

                    Buffer.BlockCopy(Records[index], offset, response, 2, count);
                }
            }
            else if (netFn == IPMIConstants.SensorNetFn && command == IPMIConstants.GetSensorReading)
            {
                response = new byte[] { Reading, SensorStatus };
            }
            else
            {
                completionCode = 0xC1;
            }

            return true;
        }

        /// <summary>
        /// Builds a complete numeric SDR with independently configurable signed coefficients.
        /// </summary>
        /// <param name="recordID">The repository record identifier.</param>
        /// <param name="number">The sensor number on the BMC.</param>
        /// <param name="unit">The IPMI base-unit code.</param>
        /// <param name="format">The analog data format.</param>
        /// <param name="multiplier">The signed sensor multiplier.</param>
        /// <param name="offset">The signed sensor offset.</param>
        /// <param name="resultExponent">The signed result exponent.</param>
        /// <param name="offsetExponent">The signed offset exponent.</param>
        /// <param name="linearization">The standard linearization function.</param>
        /// <param name="name">The firmware-provided sensor name.</param>
        /// <returns>A complete full-sensor SDR record.</returns>
        public static byte[] CreateRecord(ushort recordID, byte number, byte unit = 1, byte format = 0,
            int multiplier = 1, int offset = 0, int resultExponent = 0, int offsetExponent = 0,
            byte linearization = 0, string name = "Board sensor")
        {
            var text = Encoding.ASCII.GetBytes(name);

            var record = new byte[48 + text.Length];
            record[ 0] = (byte)recordID;
            record[ 1] = (byte)(recordID >> 8);
            record[ 2] = 0x51;
            record[ 3] = 1;
            record[ 4] = (byte)(record.Length - 5);
            record[ 5] = 0x20;
            record[ 7] = number;
            record[13] = 1;
            record[20] = (byte)(format << 6);
            record[21] = unit;
            record[23] = linearization;
            // Pack signed test coefficients into the same split bit fields and exponent nibbles used by real SDR records.
            record[24] = (byte)multiplier;
            record[25] = (byte)((multiplier >> 2) & 0xC0);
            record[26] = (byte)offset;
            record[27] = (byte)((offset >> 2) & 0xC0);
            record[29] = (byte)(((resultExponent & 15) << 4) | (offsetExponent & 15));
            record[47] = (byte)(0xC0 | text.Length);

            Buffer.BlockCopy(text, 0, record, 48, text.Length);
            return record;
        }

        #endregion
    }
}
