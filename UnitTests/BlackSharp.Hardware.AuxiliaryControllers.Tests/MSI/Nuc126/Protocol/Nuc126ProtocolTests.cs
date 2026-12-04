// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Extensions;
using BlackSharp.Hardware.AuxiliaryControllers.MSI.Nuc126.Protocol;

namespace BlackSharp.Hardware.AuxiliaryControllers.Tests.MSI.Nuc126.Protocol
{
    /// <summary>
    /// Verifies the behavior of nuc 126 protocol.
    /// </summary>
    [TestClass]
    public sealed class Nuc126ProtocolTests
    {
        #region Public

        /// <summary>
        /// Verifies that alternate boards use alternate sensor selector.
        /// </summary>
        [TestMethod]
        public void CreateReadSensorsRequest_AlternateBoardsUseAlternateSensorSelector()
        {
            // Act
            var request = Nuc126Protocol.CreateReadSensorsRequest(0x7B12);

            // Assert
            Assert.AreEqual((byte)0xFE, request[10]);
        }

        /// <summary>
        /// Verifies that legacy payloads use expected register groups.
        /// </summary>
        [TestMethod]
        public void CreateLegacySensorPayload_LegacyPayloadsUseExpectedRegisterGroups()
        {
            // Arrange
            var first  = Nuc126Protocol.CreateLegacySensorPayload(0);
            var second = Nuc126Protocol.CreateLegacySensorPayload(1);

            // Act
            var third = Nuc126Protocol.CreateLegacySensorPayload(2);

            // Assert
            CollectionAssert.AreEqual(
                new byte[] { 1, 5, 2, 5, 3, 5 },
                new[] { first[2], first[7], first[12], first[17], first[22], first[27] });
            CollectionAssert.AreEqual(
                new byte[] { 12, 15, 13, 15, 14, 15 },
                new[] { second[2], second[7], second[12], second[17], second[22], second[27] });
            CollectionAssert.AreEqual(
                new byte[] { 16, 19, 17, 19, 18, 19 },
                new[] { third[2], third[7], third[12], third[17], third[22], third[27] });
        }

        /// <summary>
        /// Verifies that legacy sensor data decodes voltage fan and rtd values.
        /// </summary>
        [TestMethod]
        public void DecodeSensorData_LegacySensorDataDecodesVoltageFanAndRtdValues()
        {
            // Arrange
            var basePayload = new byte[53];

            var groupA = CreateBlocks();
            var groupB = CreateBlocks();

            groupA[1][4]  = 125;
            groupA[2][4]  = 42;
            groupA[2][9]  = 48;
            groupB[0][4]  = 30;
            groupB[0][9]  = 96;
            groupB[0][14] = 31;
            groupB[0][19] = 64;
            groupB[2][4]  = 45;
            groupB[2][9]  = 0;

            // Act
            var snapshot = Nuc126Protocol.DecodeSensorData(0x7C34, basePayload, null, groupA, groupB);

            // Assert
            Assert.AreEqual(1.0   , snapshot.Voltages[4].Value    , 0.000001);
            Assert.AreEqual(1000.0, snapshot.FanSpeeds[0].Value   , 0.000001);
            Assert.AreEqual(937.0 , snapshot.FanSpeeds[4].Value   , 0.000001);
            Assert.AreEqual(30.375, snapshot.Temperatures[7].Value, 0.000001);
            Assert.AreEqual(31.25 , snapshot.Temperatures[8].Value, 0.000001);
        }

        /// <summary>
        /// Verifies that legacy 7B10 decodes second voltage group.
        /// </summary>
        [TestMethod]
        public void DecodeSensorData_Legacy7B10DecodesSecondVoltageGroup()
        {
            // Arrange
            var basePayload = new byte[53];

            var groupA = CreateBlocks();
            var groupB = CreateBlocks();

            groupB[1][4] = 125;

            // Act
            var snapshot = Nuc126Protocol.DecodeSensorData(0x7B10, basePayload, null, groupA, groupB);

            // Assert
            Assert.AreEqual(1.0, snapshot.Voltages[7].Value, 0.000001);
        }

        /// <summary>
        /// Verifies that modern sensor data decodes additional voltages.
        /// </summary>
        [TestMethod]
        public void DecodeSensorData_ModernSensorDataDecodesAdditionalVoltages()
        {
            // Arrange
            var payload = new byte[53];

            payload.WriteUInt16LittleEndian(18, 1100);

            // Act
            var snapshot = Nuc126Protocol.DecodeSensorData(0x7D85, payload, null, null, null);

            // Assert
            Assert.AreEqual(1.1, snapshot.Voltages[6].Value, 0.000001);
        }

        /// <summary>
        /// Verifies that modern extended voltages are ignored for unsupported products.
        /// </summary>
        [TestMethod]
        public void DecodeSensorData_IgnoresUnsupportedExtendedVoltages()
        {
            // Arrange
            var payload = new byte[53];

            payload.WriteUInt16LittleEndian(18, 1100);

            // Act
            var snapshot = Nuc126Protocol.DecodeSensorData(0x7D75, payload, null, null, null);

            // Assert
            Assert.IsFalse(snapshot.Voltages[6].HasValue);
        }

        /// <summary>
        /// Verifies that read sensors request uses expected frame layout.
        /// </summary>
        [TestMethod]
        public void CreateReadSensorsRequest_UsesExpectedFrameLayout()
        {
            // Act
            var request = Nuc126Protocol.CreateReadSensorsRequest(0x7D75);

            // Assert
            Assert.AreEqual(64        , request.Length);
            Assert.AreEqual((byte)0xFA, request[0]    );
            Assert.AreEqual((byte)0xA0, request[1]    );
            Assert.AreEqual((byte)1   , request[2]    );
            Assert.AreEqual((byte)0   , request[3]    );
            Assert.AreEqual((byte)1   , request[9]    );
            Assert.AreEqual((byte)0xFC, request[10]   );
        }

        /// <summary>
        /// Verifies that read sensors payload extraction accepts leading report ID.
        /// </summary>
        [TestMethod]
        public void ReadSensorsPayloadExtractionAcceptsLeadingReportID()
        {
            // Arrange
            var response = CreateResponse(1, 1000, 1100, 1200, 1300);

            // Act
            var succeeded = Nuc126Protocol.TryExtractResponsePayload(
                response,
                response.Length,
                Nuc126Protocol.ReadSensorsCommand,
                0xFC,
                53,
                out var payload);

            var snapshot = Nuc126Protocol.DecodeSensorData(0x7D75, payload, null, null, null);

            // Assert
            Assert.IsTrue(succeeded);

            Assert.AreEqual(1.3, snapshot.Voltages[3].Value, 0.000001);
        }

        /// <summary>
        /// Verifies that read sensors payload extraction and sensor decoding preserve voltage values.
        /// </summary>
        [TestMethod]
        public void ReadSensorsPayloadExtractionPreservesVoltageValues()
        {
            // Arrange
            var response = CreateResponse(0, 1100, 1800, 925, 1200);

            // Act
            var succeeded = Nuc126Protocol.TryExtractResponsePayload(
                response,
                response.Length,
                Nuc126Protocol.ReadSensorsCommand,
                0xFC,
                53,
                out var payload);

            var snapshot = Nuc126Protocol.DecodeSensorData(0x7D75, payload, null, null, null);

            // Assert
            Assert.IsTrue(succeeded);

            Assert.AreEqual(1.1  , snapshot.Voltages[0].Value, 0.000001);
            Assert.AreEqual(1.8  , snapshot.Voltages[1].Value, 0.000001);
            Assert.AreEqual(0.925, snapshot.Voltages[2].Value, 0.000001);
            Assert.AreEqual(1.2  , snapshot.Voltages[3].Value, 0.000001);
        }

        /// <summary>
        /// Verifies that read sensors payload extraction rejects unexpected echo.
        /// </summary>
        [TestMethod]
        public void ReadSensorsPayloadExtractionRejectsUnexpectedEcho()
        {
            // Act
            var response = CreateResponse(0, 1000, 1100, 1200, 1300);

            response[10] = 0;

            // Assert
            Assert.IsFalse(Nuc126Protocol.TryExtractResponsePayload(
                response,
                response.Length,
                Nuc126Protocol.ReadSensorsCommand,
                0xFC,
                53,
                out _));
        }

        /// <summary>
        /// Verifies that read sensors payload extraction rejects invalid byte count.
        /// </summary>
        [TestMethod]
        public void ReadSensorsPayloadExtractionRejectsInvalidByteCount()
        {
            // Act
            var response = CreateResponse(0, 1000, 1100, 1200, 1300);

            // Assert
            Assert.IsFalse(Nuc126Protocol.TryExtractResponsePayload(
                response,
                response.Length - 1,
                Nuc126Protocol.ReadSensorsCommand,
                0xFC,
                53,
                out _));
            Assert.IsFalse(Nuc126Protocol.TryExtractResponsePayload(
                response,
                response.Length + 1,
                Nuc126Protocol.ReadSensorsCommand,
                0xFC,
                53,
                out _));
        }

        /// <summary>
        /// Verifies that sensor data decodes base temperatures and water flow.
        /// </summary>
        [TestMethod]
        public void DecodeSensorData_DecodesBaseTemperaturesAndWaterFlow()
        {
            // Arrange
            var basePayload = new byte[53];

            basePayload[10] = 35;

            var waterPayload = new byte[55];

            waterPayload[1] = 1;

            waterPayload.WriteUInt16LittleEndian(3, 392);

            // Act
            var snapshot = Nuc126Protocol.DecodeSensorData(0x7E17, basePayload, waterPayload, null, null);

            // Assert
            Assert.AreEqual(35.0, snapshot.Temperatures[0].Value, 0.000001);
            Assert.AreEqual(10.0, snapshot.WaterFlow.Value      , 0.000001);
        }

        /// <summary>
        /// Verifies that water flow requires availability flag.
        /// </summary>
        [TestMethod]
        public void DecodeSensorData_WaterFlowRequiresAvailabilityFlag()
        {
            // Arrange
            var basePayload  = new byte[53];
            var waterPayload = new byte[55];

            waterPayload.WriteUInt16LittleEndian(3, 392);

            // Act
            var snapshot = Nuc126Protocol.DecodeSensorData(0x7E17, basePayload, waterPayload, null, null);

            // Assert
            Assert.IsFalse(snapshot.WaterFlow.HasValue);
        }

        #endregion

        #region Private

        /// <summary>
        /// Verifies that create blocks.
        /// </summary>
        /// <returns>The newly created blocks entries.</returns>
        private static byte[][] CreateBlocks()
        {
            return new[]
            {
                new byte[40],
                new byte[40],
                new byte[40],
            };
        }

        /// <summary>
        /// Verifies that create response.
        /// </summary>
        /// <param name="frameOffset">The frame offset used by the operation.</param>
        /// <param name="rawValues">The raw values used by the operation.</param>
        /// <returns>The newly created response entries.</returns>
        private static byte[] CreateResponse(int frameOffset, params ushort[] rawValues)
        {
            var response = new byte[64 + frameOffset];

            response[frameOffset]      = 0xFA;
            response[frameOffset + 1]  = 0xA0;
            response[frameOffset + 10] = 0xFC;

            for (int index = 0; index < rawValues.Length; ++index)
            {
                response.WriteUInt16LittleEndian(frameOffset + 11 + index * 2, rawValues[index]);
            }

            return response;
        }

        #endregion
    }
}
