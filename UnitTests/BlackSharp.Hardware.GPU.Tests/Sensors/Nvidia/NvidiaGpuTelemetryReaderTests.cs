// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.GPU.Models;
using BlackSharp.Hardware.GPU.Sensors.Nvidia;
using System.Buffers.Binary;

namespace BlackSharp.Hardware.GPU.Tests.Sensors.Nvidia
{
    /// <summary>
    /// Verifies NVIDIA GPU thermal policy and electrical rail packet decoding.
    /// </summary>
    [TestClass]
    public sealed class NvidiaGpuTelemetryReaderTests
    {
        #region Public

        /// <summary>
        /// Verifies rail units and duplicate IDs.
        /// </summary>
        [TestMethod]
        public void PowerMonitorReadsReportedRailsAndTheirNativeUnits()
        {
            // Arrange
            uint availableChannels = 0x8000003F;
            uint infoVersion       = 0;
            uint statusVersion     = 0;
            uint requestMask       = 0;
            var snapshot = new GPULiveSensorSnapshot();
            var reader = NvidiaGpuPowerMonitorReader.Create(info =>
            {
                infoVersion = BinaryPrimitives.ReadUInt32LittleEndian(info);
                info[4] = 1;

                WriteUInt32(info, 16  , availableChannels);

                WriteChannelInfo(info, 0 , 6, 246);
                WriteChannelInfo(info, 1 , 6, 246);
                WriteChannelInfo(info, 2 , 1, 218);
                WriteChannelInfo(info, 3 , 7, 254);
                WriteChannelInfo(info, 4 , 2, 250);
                WriteChannelInfo(info, 5 , 6, 254);
                WriteChannelInfo(info, 31, 6, 219);

                info[57] = 0xA5;

                return true;
            });
            Assert.IsNotNull(reader);

            // Act
            reader.Read(status =>
            {
                statusVersion = BinaryPrimitives.ReadUInt32LittleEndian(status);
                requestMask   = BinaryPrimitives.ReadUInt32LittleEndian(status.AsSpan(4));

                WriteUInt32(status, 4   , availableChannels);

                WriteChannelStatus(status, 0 , 15000 , 1350, 12375000);
                WriteChannelStatus(status, 1 , 25000 , 2000, 12005000);
                WriteChannelStatus(status, 2 , 500000, 1000, 12000000);
                WriteChannelStatus(status, 3 , 500   , 1000, 3300000 );
                WriteChannelStatus(status, 4 , 700   , 1000, 3300000 );
                WriteChannelStatus(status, 5 , 800   , 250 , 3300000 );
                WriteChannelStatus(status, 31, 12500 , 1230, 11000000);

                return true;
            }, snapshot);

            // Assert
            Assert.AreEqual(0x00030CA8u   , infoVersion  );
            Assert.AreEqual(0x0001059Cu   , statusVersion);
            Assert.AreEqual(availableChannels, requestMask);
            Assert.AreEqual(6, snapshot.PowerRails.Count);
            Assert.AreEqual(246   , snapshot.PowerRails[0].RailID );
            Assert.AreEqual(15.0  , snapshot.PowerRails[0].Power  );
            Assert.AreEqual(1.35  , snapshot.PowerRails[0].Current);
            Assert.AreEqual(12.375, snapshot.PowerRails[0].Voltage);
            Assert.AreEqual(1    , snapshot.PowerRails[1].ChannelIndex);
            Assert.AreEqual(25.0 , snapshot.PowerRails[1].Power  );

            Assert.IsTrue(snapshot.PowerRails[0].HasDuplicateRailID);
            Assert.IsTrue(snapshot.PowerRails[1].HasDuplicateRailID);

            Assert.AreEqual(218  , snapshot.PowerRails[2].RailID);
            Assert.AreEqual(500.0, snapshot.PowerRails[2].Power );

            Assert.IsTrue(snapshot.PowerRails[2].IsSummation);

            Assert.IsNull(snapshot.PowerRails[2].Voltage);
            Assert.IsNull(snapshot.PowerRails[2].Current);

            Assert.IsFalse(snapshot.PowerRails.Any(rail => rail.ChannelIndex == 3));

            Assert.AreEqual(250, snapshot.PowerRails[3].RailID);
            Assert.AreEqual(0.7, snapshot.PowerRails[3].Power);

            Assert.IsTrue(snapshot.PowerRails[3].IsEstimated);

            Assert.IsNull(snapshot.PowerRails[3].Voltage);

            Assert.AreEqual(254 , snapshot.PowerRails[4].RailID);
            Assert.AreEqual(0.8 , snapshot.PowerRails[4].Power);
            Assert.AreEqual(3.3 , snapshot.PowerRails[4].Voltage);
            Assert.AreEqual(219 , snapshot.PowerRails[5].RailID);
            Assert.AreEqual(31  , snapshot.PowerRails[5].ChannelIndex);

            Assert.IsNull(snapshot.PowerLimit);
            Assert.IsNull(snapshot.BoardPower);
        }

        /// <summary>
        /// Verifies status masks and sentinels with a valid zero-watt sample.
        /// </summary>
        [TestMethod]
        public void PowerMonitorFiltersMissingChannelsAndSamples()
        {
            // Arrange
            var snapshot = new GPULiveSensorSnapshot();
            var reader = NvidiaGpuPowerMonitorReader.Create(info =>
            {
                info[4] = 1;

                WriteUInt32(info, 16, 31);

                WriteChannelInfo(info, 0, 6, 246);
                WriteChannelInfo(info, 1, 6, 241);
                WriteChannelInfo(info, 2, 6, 254);
                WriteChannelInfo(info, 3, 6, 245);
                WriteChannelInfo(info, 4, 6, 221);

                return true;
            });
            Assert.IsNotNull(reader);

            // Act
            reader.Read(status =>
            {
                WriteUInt32(status, 4, 27);

                WriteChannelStatus(status, 0, 0            , 0            , 12000000);
                WriteChannelStatus(status, 1, uint.MaxValue, uint.MaxValue, 12000000);
                WriteChannelStatus(status, 2, 450          , 1            , 3300000 );
                WriteChannelStatus(status, 3, 0            , 255          , 264     );

                return true;
            }, snapshot);

            // Assert
            Assert.AreEqual(2, snapshot.PowerRails.Count);
            Assert.AreEqual(0   , snapshot.PowerRails[0].ChannelIndex);
            Assert.AreEqual(0.0 , snapshot.PowerRails[0].Power);
            Assert.AreEqual(0.0 , snapshot.PowerRails[0].Current);
            Assert.AreEqual(12.0, snapshot.PowerRails[1].Voltage);

            Assert.IsNull(snapshot.PowerRails[1].Current);
            Assert.IsNull(snapshot.PowerRails[1].Power);
        }

        /// <summary>
        /// Verifies that the monitor can read the alternate packet formats and reuse the successful status layout.
        /// </summary>
        [TestMethod]
        public void PowerMonitorReadsAlternatePacketLayouts()
        {
            // Arrange
            var infoVersions   = new List<uint>();
            var statusVersions = new List<uint>();

            var snapshot = new GPULiveSensorSnapshot();

            var reader = NvidiaGpuPowerMonitorReader.Create(info =>
            {
                var version = BinaryPrimitives.ReadUInt32LittleEndian(info);
                infoVersions.Add(version);

                if (version != 0x00010AA8u)
                {
                    return false;
                }

                info[4] = 1;
                WriteUInt32(info, 16, 0x80000000);
                WriteChannelInfo(info, 31, 6, 218);

                return true;
            });
            Assert.IsNotNull(reader);

            // Act
            reader.Read(QueryStatus, snapshot);
            reader.Read(QueryStatus, new GPULiveSensorSnapshot());

            // Assert
            CollectionAssert.AreEqual(new uint[] { 0x00030CA8, 0x00010AA8 }, infoVersions);
            CollectionAssert.AreEqual(new uint[] { 0x0001059C, 0x000124D8, 0x000124D8 }, statusVersions);

            var rail = snapshot.PowerRails.Single();

            Assert.AreEqual(31   , rail.ChannelIndex);
            Assert.AreEqual(218  , rail.RailID);
            Assert.AreEqual(250.0, rail.Power);
            Assert.AreEqual(20.0 , rail.Current);
            Assert.AreEqual(12.5 , rail.Voltage);

            bool QueryStatus(byte[] status)
            {
                var version = BinaryPrimitives.ReadUInt32LittleEndian(status);
                statusVersions.Add(version);

                if (version != 0x000124D8u)
                {
                    return false;
                }

                WriteUInt32(status, 0x5C + 31 * 0xD8, 20000);
                WriteUInt32(status, 0x60 + 31 * 0xD8, 12500000);

                return true;
            }
        }

        /// <summary>
        /// Verifies that the decoder selects the internal GPU thermal policy and reads its fixed-point target.
        /// </summary>
        [TestMethod]
        public void ThermalPolicyReadsInternalControllerTarget()
        {
            // Arrange
            var status = new byte[56];

            WriteUInt32(status, 0 , 0x00020038u);
            WriteUInt32(status, 4 , 2          );
            WriteUInt32(status, 8 , 2          );
            WriteUInt32(status, 12, 90 * 256   );
            WriteUInt32(status, 20, 1          );
            WriteUInt32(status, 24, 75 * 256   );

            // Act
            var target = NvidiaGpuThermalPolicyReader.Decode(status);

            // Assert
            Assert.AreEqual(75.0, target);
        }

        /// <summary>
        /// Verifies that the decoder rejects an invalid policy count and a missing target.
        /// </summary>
        /// <param name="policyCount">The reported number of policies.</param>
        /// <param name="policyTarget">The encoded internal GPU target.</param>
        [DataRow(5u, 19200u)]
        [DataRow(1u, 0u)]
        [TestMethod]
        public void ThermalPolicyRejectsInvalidResponse(uint policyCount, uint policyTarget)
        {
            // Arrange
            var status = new byte[56];

            WriteUInt32(status, 0 , 0x00020038u);
            WriteUInt32(status, 4 , policyCount);
            WriteUInt32(status, 8 , 1          );
            WriteUInt32(status, 12, policyTarget);

            // Act
            var target = NvidiaGpuThermalPolicyReader.Decode(status);

            // Assert
            Assert.IsNull(target);
        }

        #endregion

        #region Private

        /// <summary>
        /// Writes the channel type and rail identifier to an information packet entry.
        /// </summary>
        /// <param name="packet">The scripted information packet.</param>
        /// <param name="channel">The native channel index.</param>
        /// <param name="type">The native channel type.</param>
        /// <param name="rail">The native rail ID.</param>
        private static void WriteChannelInfo(byte[] packet, int channel, uint type, byte rail)
        {
            int offset = 40 + channel * 60;
            WriteUInt32(packet, offset + 12, type);
            packet[offset + 16] = rail;
        }

        /// <summary>
        /// Writes electrical readings to a standard status packet entry.
        /// </summary>
        /// <param name="packet">The scripted status packet.</param>
        /// <param name="channel">The native channel index.</param>
        /// <param name="milliwatts">The power in milliwatts.</param>
        /// <param name="milliamps">The current in milliamperes.</param>
        /// <param name="microvolts">The voltage in microvolts.</param>
        private static void WriteChannelStatus(byte[] packet, int channel, uint milliwatts, uint milliamps, uint microvolts)
        {
            int offset = 28 + channel * 44;
            WriteUInt32(packet, offset     , milliwatts);
            WriteUInt32(packet, offset + 12, milliamps );
            WriteUInt32(packet, offset + 16, microvolts);
        }

        /// <summary>
        /// Writes a little-endian 32-bit value into a scripted native packet.
        /// </summary>
        /// <param name="packet">The native packet buffer.</param>
        /// <param name="offset">The byte offset of the value.</param>
        /// <param name="value">The value to write.</param>
        private static void WriteUInt32(byte[] packet, int offset, uint value)
        {
            BinaryPrimitives.WriteUInt32LittleEndian(packet.AsSpan(offset), value);
        }

        #endregion
    }
}
