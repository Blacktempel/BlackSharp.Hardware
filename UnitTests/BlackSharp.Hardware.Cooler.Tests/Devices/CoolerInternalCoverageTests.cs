// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions;
using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Cooler.Devices;
using BlackSharp.Hardware.Cooler.Interop;
using BlackSharp.Hardware.Cooler.Models;

namespace BlackSharp.Hardware.Cooler.Tests.Devices
{
    /// <summary>
    /// Verifies the behavior of cooler internal coverage.
    /// </summary>
    [TestClass]
    public sealed class CoolerInternalCoverageTests
    {
        #region Public

        /// <summary>
        /// Verifies that cooler hardware constructor rejects null device.
        /// </summary>
        [TestMethod]
        public void CoolerHardwareConstructorRejectsNullDevice()
        {
            // Act and assert
            Assert.ThrowsExactly<ArgumentNullException>(() => new CoolerHardware(null));
        }

        /// <summary>
        /// Verifies that cooler device base static helpers decode reference values.
        /// </summary>
        [TestMethod]
        public void CoolerDeviceBaseStaticHelpersDecodeReferenceValues()
        {
            // Arrange
            byte[] data = { 0x34, 0x12, 0xFE, 0xFF };

            // Act and assert
            Assert.AreEqual((ushort)0x1234             , CoolerDeviceBaseAccessor.ReadUInt16LittleEndianValue(data, 0));
            Assert.AreEqual((short)-2                  , CoolerDeviceBaseAccessor.ReadInt16LittleEndianValue(data, 2) );
            Assert.AreEqual((ushort)0x3412             , CoolerDeviceBaseAccessor.ReadUInt16BigEndianValue(data, 0)   );
            Assert.AreEqual(unchecked((uint)0xFFFE1234), CoolerDeviceBaseAccessor.ReadUInt32LittleEndianValue(data, 0));
            Assert.AreEqual(30                         , CoolerDeviceBaseAccessor.ClampDutyValue(5, 30)               );
            Assert.AreEqual(100                        , CoolerDeviceBaseAccessor.ClampDutyValue(130, 30)             );
            Assert.AreEqual(55                         , CoolerDeviceBaseAccessor.ClampDutyValue(55, 30)              );
        }

        /// <summary>
        /// Verifies that fan control constructor normalizes restrictions and required text.
        /// </summary>
        [TestMethod]
        public void FanControlConstructorNormalizesRestrictionsAndRequiredText()
        {
            // Arrange
            var restricted = new CoolerFanControlChannel(
                "Cooler/Control/Fan",
                "Fan",
                null,
                ControlType.Fan,
                true,
                true,
                true,
                -10,
                null);

            var writable = new CoolerFanControlChannel(
                "Cooler/Control/Pump",
                "Pump",
                "Cooler/Sensor/Pump",
                ControlType.Pump,
                true,
                true,
                false,
                120,
                "safe");

            // Act and assert
            Assert.IsFalse(restricted.CanWrite);

            Assert.AreEqual(string.Empty, restricted.SensorID            );
            Assert.AreEqual(string.Empty, restricted.WriteSafetyNote     );
            Assert.AreEqual(0           , restricted.MinimumDutyPercent  );
            Assert.AreEqual(0           , restricted.SupportedModes.Count);

            Assert.IsTrue(writable.CanWrite);

            Assert.AreEqual(100, writable.MinimumDutyPercent);
            CollectionAssert.AreEqual(
                new[] { FanControlMode.ManualDuty, FanControlMode.Automatic },
                writable.SupportedModes.ToArray());
            Assert.AreEqual(ControlType.Pump, writable.ControlType);

            Assert.IsFalse(writable.CanSetCurvePoints);
            Assert.IsFalse(writable.CanSetConfiguration);

            Assert.ThrowsExactly<ArgumentNullException>(() => new CoolerFanControlChannel(
                null, "Fan", string.Empty, ControlType.Fan, true, true, false, 0, string.Empty));
            Assert.ThrowsExactly<ArgumentNullException>(() => new CoolerFanControlChannel(
                "id", null, string.Empty, ControlType.Fan, true, true, false, 0, string.Empty));
        }

        /// <summary>
        /// Verifies that identifier and serial hardware IDs use stable case insensitive matching.
        /// </summary>
        [TestMethod]
        public void IdentifierAndSerialHardwareIDsUseStableCaseInsensitiveMatching()
        {
            // Arrange
            var first  = HardwareIDUtilities.CreatePathID("Cooler", "MSICoreLiquid", @"\\?\hid#vid_0db0&pid_6a05");
            var second = HardwareIDUtilities.CreatePathID("Cooler", "MSICoreLiquid", @"\\?\HID#VID_0DB0&PID_6A05");

            // Act
            var nullPath = HardwareIDUtilities.CreatePathID("Cooler", "Test", null);

            // Assert
            Assert.AreEqual(first, second);

            StringAssert.StartsWith(first   , "Cooler/MSICoreLiquid/");
            StringAssert.StartsWith(nullPath, "Cooler/Test/"         );

            Assert.IsTrue(CoolerSerialHardwareIDs.IsEKLoopControl("USB\\VID_0483&PID_5740"));
            Assert.IsTrue(CoolerSerialHardwareIDs.IsEKLoopControl("usb\\vid_0483&pid_5740"));

            Assert.IsFalse(CoolerSerialHardwareIDs.IsEKLoopControl("USB\\VID_0483&PID_5741"));
            Assert.IsFalse(CoolerSerialHardwareIDs.IsEKLoopControl(null));
        }

        #endregion

        #region Nested Types

        /// <summary>
        /// Provides the cooler device base accessor implementation used by the hardware monitoring system.
        /// </summary>
        private sealed class CoolerDeviceBaseAccessor : CoolerDeviceBase
        {
            #region Constructor

            /// <summary>
            /// Initializes a new instance of the <see cref="CoolerDeviceBaseAccessor"/> class.
            /// </summary>
            public CoolerDeviceBaseAccessor()
                : base("Test", "Test", "Test", "Test", "Test", CoolerProtocol.Unknown)
            {
            }

            #endregion

            #region Public

            /// <inheritdoc/>
            public override bool Refresh()
            {
                return true;
            }

            /// <summary>
            /// Verifies that clamp duty value.
            /// </summary>
            /// <param name="value">The value to use for clamp duty value.</param>
            /// <param name="minimum">The minimum used by the operation.</param>
            /// <returns>The clamped duty value.</returns>
            public static int ClampDutyValue(int value, int minimum)
            {
                return ClampDuty(value, minimum);
            }

            /// <summary>
            /// Verifies that read Int16 little-endian value.
            /// </summary>
            /// <param name="data">The raw data to process.</param>
            /// <param name="offset">The zero-based byte offset at which processing begins.</param>
            /// <returns>The Int16 little-endian value read from the underlying device or platform.</returns>
            public static short ReadInt16LittleEndianValue(byte[] data, int offset)
            {
                return ReadInt16LittleEndian(data, offset);
            }

            /// <summary>
            /// Verifies that read UInt16 big-endian value.
            /// </summary>
            /// <param name="data">The raw data to process.</param>
            /// <param name="offset">The zero-based byte offset at which processing begins.</param>
            /// <returns>The UInt16 big-endian value read from the underlying device or platform.</returns>
            public static ushort ReadUInt16BigEndianValue(byte[] data, int offset)
            {
                return ReadUInt16BigEndian(data, offset);
            }

            /// <summary>
            /// Verifies that read UInt16 little-endian value.
            /// </summary>
            /// <param name="data">The raw data to process.</param>
            /// <param name="offset">The zero-based byte offset at which processing begins.</param>
            /// <returns>The UInt16 little-endian value read from the underlying device or platform.</returns>
            public static ushort ReadUInt16LittleEndianValue(byte[] data, int offset)
            {
                return ReadUInt16LittleEndian(data, offset);
            }

            /// <summary>
            /// Verifies that read UInt32 little-endian value.
            /// </summary>
            /// <param name="data">The raw data to process.</param>
            /// <param name="offset">The zero-based byte offset at which processing begins.</param>
            /// <returns>The UInt32 little-endian value read from the underlying device or platform.</returns>
            public static uint ReadUInt32LittleEndianValue(byte[] data, int offset)
            {
                return ReadUInt32LittleEndian(data, offset);
            }

            #endregion
        }

        #endregion
    }
}
