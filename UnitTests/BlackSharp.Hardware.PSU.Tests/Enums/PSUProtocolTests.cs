// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Extensions;
using BlackSharp.Hardware.PSU.Interop;
using BlackSharp.Hardware.PSU.Protocols;

namespace BlackSharp.Hardware.PSU.Tests.Enums
{
    /// <summary>
    /// Verifies the behavior of PSU protocol.
    /// </summary>
    [TestClass]
    public sealed class PSUProtocolTests
    {
        #region Public

        /// <summary>
        /// Verifies that high speed serial atx auxiliary power matches reference fallback rules.
        /// </summary>
        [TestMethod]
        public void HighSpeedSerialAtxAuxiliaryPowerMatchesReferenceFallbackRules()
        {
            // Act and assert
            Assert.AreEqual(22.0, InvokeHighSpeedAuxiliaryPower(
                channel1Power: 2.0,
                channel2Power: 22.0,
                channel4Power: 0.0,
                0,
                channel6Power: 66.0), 0.0001);
            Assert.AreEqual(0.0, InvokeHighSpeedAuxiliaryPower(
                channel1Power: 0.5,
                channel2Power: 22.0,
                channel4Power: 44.0,
                12000,
                channel6Power: 66.0), 0.0001);
            Assert.AreEqual(0.0, InvokeHighSpeedAuxiliaryPower(
                channel1Power: 0.5,
                channel2Power: 22.0,
                channel4Power: 0.0,
                5,
                channel6Power: 66.0), 0.0001);
            Assert.AreEqual(66.0, InvokeHighSpeedAuxiliaryPower(
                channel1Power: 0.5,
                channel2Power: 22.0,
                channel4Power: 0.0,
                12000,
                channel6Power: 66.0), 0.0001);
        }

        /// <summary>
        /// Verifies that high speed serial validated voltage matches reference low voltage filter.
        /// </summary>
        [TestMethod]
        public void HighSpeedSerialValidatedVoltageMatchesReferenceLowVoltageFilter()
        {
            // Arrange
            var frame = new byte[69];

            // Act
            frame.WriteUInt16BigEndian(24, 49);

            // Assert
            Assert.AreEqual((ushort)0, HighSpeedSerialPSUDevice.GetValidatedVoltage(frame, 0, 4));

            frame.WriteUInt16BigEndian(24, 50);

            Assert.AreEqual((ushort)50, HighSpeedSerialPSUDevice.GetValidatedVoltage(frame, 0, 4));
        }

        /// <summary>
        /// Verifies that serial hardware ID detection matches reference PSU com paths.
        /// </summary>
        [TestMethod]
        public void SerialHardwareIDDetectionMatchesReferencePsuComPaths()
        {
            // Act and assert
            Assert.IsTrue(PSUSerialHardwareIDs.IsHighSpeedSerial("VID_04D8&PID_000A"));
            Assert.IsTrue(PSUSerialHardwareIDs.IsHighSpeedSerial(@"USB\VID_04D8&PID_000A"));

            Assert.IsFalse(PSUSerialHardwareIDs.IsHighSpeedSerial("VID_04D8&PID_000B"));
            Assert.IsFalse(PSUSerialHardwareIDs.IsHighSpeedSerial("VID_04D8&PID_00DF&MI_00"));
            Assert.IsFalse(PSUSerialHardwareIDs.IsHighSpeedSerial("VID_04D8&PID_0ABC"));
        }

        /// <summary>
        /// Verifies that MSI AI1600TS pin current names match reference.
        /// </summary>
        [TestMethod]
        public void MsiAi1600TsPinCurrentNamesMatchReference()
        {
            // Act and assert
            Assert.AreEqual("+12V-2x6_1 Pin 1 Current", MSIPSUDevice.GetAI1600TSPinCurrentName(1, 1).Text);
            Assert.AreEqual("+12V-2x6_2 Pin 6 Current", MSIPSUDevice.GetAI1600TSPinCurrentName(2, 6).Text);
        }

        /// <summary>
        /// Verifies that cooler master legacy rail channels match reference one based frames.
        /// </summary>
        [TestMethod]
        public void CoolerMasterLegacyRailChannelsMatchReferenceOneBasedFrames()
        {
            // Act and assert
            AssertParsedCoolerMasterRailChannel('1', true , 0 );
            AssertParsedCoolerMasterRailChannel('5', true , 4 );
            AssertParsedCoolerMasterRailChannel('0', false, -1);
            AssertParsedCoolerMasterRailChannel('6', false, 5 );
        }

        /// <summary>
        /// Verifies that cooler master legacy rail names match reference.
        /// </summary>
        [TestMethod]
        public void CoolerMasterLegacyRailNamesMatchReference()
        {
            // Arrange
            var names = CoolerMasterPSUDevice.RailNames;

            // Act and assert
            Assert.AreEqual("AC"  , names[0]);
            Assert.AreEqual("3.3V", names[1]);
            Assert.AreEqual("5V"  , names[2]);
            Assert.AreEqual("12V" , names[3]);
            Assert.AreEqual("5VSB", names[4]);
        }

        /// <summary>
        /// Verifies that cooler master legacy temperature channels match reference.
        /// </summary>
        [TestMethod]
        public void CoolerMasterLegacyTemperatureChannelsMatchReference()
        {
            // Act and assert
            AssertParsedCoolerMasterTemperatureChannel('1', true , 0 );
            AssertParsedCoolerMasterTemperatureChannel('2', true , 1 );
            AssertParsedCoolerMasterTemperatureChannel('0', false, -1);
            AssertParsedCoolerMasterTemperatureChannel('3', false, 2 );
        }

        /// <summary>
        /// Verifies that cooler master legacy temperature names match reference.
        /// </summary>
        [TestMethod]
        public void CoolerMasterLegacyTemperatureNamesMatchReference()
        {
            // Arrange
            var names = CoolerMasterPSUDevice.TemperatureNames;

            // Act and assert
            Assert.AreEqual("PSU Temperature" , names[0]);
            Assert.AreEqual("PSU Temperature2", names[1]);
        }

        /// <summary>
        /// Verifies that cooler master legacy fan channels match reference.
        /// </summary>
        [TestMethod]
        public void CoolerMasterLegacyFanChannelsMatchReference()
        {
            // Act and assert
            Assert.IsTrue(CoolerMasterPSUDevice.IsFanChannel((byte)'0'));
            Assert.IsTrue(CoolerMasterPSUDevice.IsFanChannel((byte)'1'));

            Assert.IsFalse(CoolerMasterPSUDevice.IsFanChannel((byte)'2'));
            Assert.IsFalse(CoolerMasterPSUDevice.IsFanChannel((byte)'/'));
        }

        /// <summary>
        /// Verifies that Corsair R mi page echo validation matches reference policy.
        /// </summary>
        [TestMethod]
        public void CorsairRMiPageEchoValidationMatchesReferencePolicy()
        {
            // Act and assert
            Assert.IsFalse(CorsairRMiPSUDevice.IsPageEcho(null, 0));
            Assert.IsFalse(CorsairRMiPSUDevice.IsPageEcho(Array.Empty<byte>(), 0));
            Assert.IsFalse(CorsairRMiPSUDevice.IsPageEcho(new byte[] { 1 }, 0));

            Assert.IsTrue(CorsairRMiPSUDevice.IsPageEcho(new byte[] { 2 }, 2));
        }

        /// <summary>
        /// Verifies that Corsair USB xpress response header validation matches reference decode table.
        /// </summary>
        [TestMethod]
        public void CorsairUSBXpressResponseHeaderValidationMatchesReferenceDecodeTable()
        {
            // Act and assert
            Assert.IsTrue(CorsairLinkUSBXpressController.IsResponseHeader(0xA8));
            Assert.IsTrue(CorsairLinkUSBXpressController.IsResponseHeader(0xA9));
            Assert.IsTrue(CorsairLinkUSBXpressController.IsResponseHeader(0xAA));

            Assert.IsFalse(CorsairLinkUSBXpressController.IsResponseHeader(0xA7));
            Assert.IsFalse(CorsairLinkUSBXpressController.IsResponseHeader(0x55));
        }

        #endregion

        #region Private

        /// <summary>
        /// Verifies that invoke high speed auxiliary power.
        /// </summary>
        /// <param name="channel1Power">The channel 1 power used by the operation.</param>
        /// <param name="channel2Power">The channel 2 power used by the operation.</param>
        /// <param name="channel4Power">The channel 4 power used by the operation.</param>
        /// <param name="channel5Voltage">The channel 5 voltage used by the operation.</param>
        /// <param name="channel6Power">The channel 6 power used by the operation.</param>
        /// <returns>The calculated auxiliary power.</returns>
        private static double InvokeHighSpeedAuxiliaryPower(
            double channel1Power,
            double channel2Power,
            double channel4Power,
            ushort channel5Voltage,
            double channel6Power)
        {
            var powers = new double[13];

            powers[0] = channel1Power;
            powers[1] = channel2Power;
            powers[3] = channel4Power;
            powers[5] = channel6Power;

            return HighSpeedSerialPSUDevice.ResolveAtxAuxiliaryPower(powers, channel5Voltage);
        }

        /// <summary>
        /// Asserts parsed cooler master rail channel.
        /// </summary>
        /// <param name="rawChannel">The raw channel used by the operation.</param>
        /// <param name="expectedSuccess">The expected success used by the operation.</param>
        /// <param name="expectedChannel">The expected channel used by the operation.</param>
        private static void AssertParsedCoolerMasterRailChannel(char rawChannel, bool expectedSuccess, int expectedChannel)
        {
            var success = CoolerMasterPSUDevice.TryParseRailChannel((byte)rawChannel, out var channel);

            Assert.AreEqual(expectedSuccess, success);
            Assert.AreEqual(expectedChannel, channel);
        }

        /// <summary>
        /// Asserts parsed cooler master temperature channel.
        /// </summary>
        /// <param name="rawChannel">The raw channel used by the operation.</param>
        /// <param name="expectedSuccess">The expected success used by the operation.</param>
        /// <param name="expectedChannel">The expected channel used by the operation.</param>
        private static void AssertParsedCoolerMasterTemperatureChannel(char rawChannel, bool expectedSuccess, int expectedChannel)
        {
            var success = CoolerMasterPSUDevice.TryParseTemperatureChannel((byte)rawChannel, out var channel);

            Assert.AreEqual(expectedSuccess, success);
            Assert.AreEqual(expectedChannel, channel);
        }

        #endregion
    }
}
