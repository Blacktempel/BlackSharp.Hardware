// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Extensions;
using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Cooler.Protocols.Asetek;
using BlackSharp.Hardware.Cooler.Provider;
using BlackSharp.IO.Ports;

namespace BlackSharp.Hardware.Cooler.Tests.Protocols.Asetek
{
    /// <summary>
    /// Verifies the behavior of asetek hydro decoder.
    /// </summary>
    [TestClass]
    public sealed class AsetekHydroDeviceTests
    {
        #region Public

        /// <summary>
        /// Verifies that decode legacy status uses the expected block offsets.
        /// </summary>
        [TestMethod]
        public void DecodeLegacyStatus_UsesExpectedBlockOffsets()
        {
            // Arrange
            var data = new byte[32];

            data.WriteUInt16BigEndian(0, 1500);
            data.WriteUInt16BigEndian(8, 2600);

            data[10] = 31;
            data[14] = 4;

            // Act
            var status = AsetekHydroDevice.DecodeLegacyStatus(data);

            // Assert
            Assert.AreEqual(31.4, status.LiquidTemperatureCelsius.Value, 0.001);
            Assert.AreEqual(1500, status.FanRpm.Value );
            Assert.AreEqual(2600, status.PumpRpm.Value);
        }

        /// <summary>
        /// Verifies that decode legacy status treats invalid values as unavailable.
        /// </summary>
        [TestMethod]
        public void DecodeLegacyStatus_TreatsInvalidValuesAsUnavailable()
        {
            // Arrange
            var data = new byte[65];

            data.WriteUInt16BigEndian(0, ushort.MaxValue);
            data.WriteUInt16BigEndian(8, ushort.MaxValue);

            data[10] = 0x80;

            // Act
            var status = AsetekHydroDevice.DecodeLegacyStatus(data);

            // Assert
            Assert.IsFalse(status.LiquidTemperatureCelsius.HasValue);
            Assert.IsFalse(status.FanRpm.HasValue);
            Assert.IsFalse(status.PumpRpm.HasValue);
        }

        /// <summary>
        /// Verifies that decode pro value uses the expected command layouts.
        /// </summary>
        [TestMethod]
        public void DecodeProValue_UsesExpectedCommandLayouts()
        {
            // Act and assert
            Assert.AreEqual(
                27.5,
                AsetekHydroDevice.DecodeProValue(0xA9, new byte[] { 0, 0, 0, 27, 5, 0 }).Value,
                0.001);
            Assert.AreEqual(
                2800,
                AsetekHydroDevice.DecodeProValue(0x31, new byte[] { 0, 0, 0, 0x0A, 0xF0, 0 }).Value,
                0.001);
            Assert.AreEqual(
                1400,
                AsetekHydroDevice.DecodeProValue(0x41, new byte[] { 0, 0, 0, 0, 0x05, 0x78 }).Value,
                0.001);

            Assert.IsFalse(
                AsetekHydroDevice.DecodeProValue(0x31, new byte[] { 0x8F, 0, 0, 0, 0, 0 }).HasValue);
            Assert.IsFalse(
                AsetekHydroDevice.DecodeProValue(0x41, new byte[] { 0x8F, 0, 0, 0, 0, 0 }).HasValue);
        }

        /// <summary>
        /// Verifies that the Asetek support check distinguishes known USB identities from unrelated devices.
        /// </summary>
        [TestMethod]
        public void IsSupported_UsesKnownUSBIdentities()
        {
            // Act and assert
            Assert.IsTrue(AsetekHydroDevice.IsSupported(0x2433, 0xB200));
            Assert.IsTrue(AsetekHydroDevice.IsSupported(0x1B1C, 0x0C02));
            Assert.IsTrue(AsetekHydroDevice.IsSupported(0x1B1C, 0x0C12));
            Assert.IsTrue(AsetekHydroDevice.IsSupported(0x1B1C, 0x0C16));

            Assert.IsFalse(AsetekHydroDevice.IsSupported(0x1B1C, 0xFFFF));
            Assert.IsFalse(AsetekHydroDevice.IsSupported(0xFFFF, 0x0C12));
        }

        /// <summary>
        /// Verifies that Linux USB descriptors retain their identity and physical address.
        /// </summary>
        [TestMethod]
        public void DeviceInfo_CreatesDeterministicPath()
        {
            // Act
            var info = new USBDeviceInfo(0x1B1C, 0x0C12, 3, 7);

            // Assert
            Assert.AreEqual(0x1B1C, info.VendorID);
            Assert.AreEqual(0x0C12, info.ProductID);
            Assert.AreEqual((byte)3, info.BusNumber);
            Assert.AreEqual((byte)7, info.DeviceAddress);
            Assert.AreEqual("usb:1B1C:0C12:003:007", info.DevicePath);
        }

        /// <summary>
        /// Verifies legacy and Pro devices through an injected USB transport.
        /// </summary>
        [TestMethod]
        public void InjectedTransport_InitializesAndRefreshesEveryProtocolGeneration()
        {
            // Arrange
            var options = new CoolerHardwareProviderOptions { IOTimeoutMilliseconds = 25 };
            var legacyStatus = new byte[65];

            legacyStatus.WriteUInt16BigEndian(0, 1500);
            legacyStatus.WriteUInt16BigEndian(8, 2600);
            legacyStatus[10] = 31;
            legacyStatus[14] = 4;

            using var legacy = AsetekHydroDevice.Create(
                options,
                new USBDeviceInfo("legacy", 0x2433, 0xB111),
                "serial",
                new TestAsetekHydroTransport(_ => legacyStatus));

            using var pro = AsetekHydroDevice.Create(
                options,
                new USBDeviceInfo("pro", 0x1B1C, 0x0C12),
                null,
                new TestAsetekHydroTransport(request =>
                {
                    var response = new byte[32];

                    switch (request[0])
                    {
                        case 0xA9:
                            response[3] = 27;
                            response[4] = 5;
                            break;
                        case 0x31:
                            response.WriteUInt16BigEndian(3, 2800);
                            break;
                        case 0x41:
                            response.WriteUInt16BigEndian(4, (ushort)(1400 + request[1] * 100));
                            break;
                    }

                    return response;
                }));

            // Act and assert
            Assert.IsNotNull(legacy);
            Assert.IsTrue(legacy.Initialize());
            Assert.IsTrue(legacy.Refresh());
            Assert.IsTrue(legacy.Sensors.All(sensor => sensor.Value.HasValue));
            Assert.IsTrue(legacy.FanControls.All(control => control.CurrentMode == FanControlMode.Unknown));

            Assert.IsNotNull(pro);
            Assert.IsTrue(pro.Initialize());
            Assert.IsTrue(pro.Refresh());
            Assert.IsTrue(pro.Sensors.All(sensor => sensor.Value.HasValue));
            Assert.IsTrue(pro.FanControls.All(control => control.CurrentMode == FanControlMode.Unknown));
        }

        /// <summary>
        /// Verifies injected factory validation and unsupported identities.
        /// </summary>
        [TestMethod]
        public void Create_ValidatesFactoryAndIdentity()
        {
            // Arrange
            var options = new CoolerHardwareProviderOptions();

            // Act and assert
            Assert.ThrowsExactly<ArgumentNullException>(() => AsetekHydroDevice.Create(
                options,
                null,
                null));
            Assert.IsNull(AsetekHydroDevice.Create(
                options,
                new USBDeviceInfo("unsupported", 0xFFFF, 0xFFFF),
                null));
        }

        /// <summary>
        /// Verifies Asetek transport validation, partial reads and contained I/O failures.
        /// </summary>
        [TestMethod]
        public void TryExchangeCore_HandlesEveryTransportOutcome()
        {
            // Arrange
            byte[] request = { 1, 2 };

            // Act and assert
            Assert.IsTrue(AsetekHydroTransport.TryExchangeCore(
                request,
                4,
                25,
                true,
                _ => true,
                (buffer, _) => buffer.Length,
                (buffer, _) =>
                {
                    buffer[0] = 7;
                    buffer[1] = 8;

                    return 2;
                },
                out var response));

            CollectionAssert.AreEqual(new byte[] { 7, 8 }, response);

            Assert.IsFalse(AsetekHydroTransport.TryExchangeCore(null   , 4, 25, false, _ => true , (buffer, _) => buffer.Length, (_, _) => 1, out _));
            Assert.IsFalse(AsetekHydroTransport.TryExchangeCore(request, 0, 25, false, _ => true , (buffer, _) => buffer.Length, (_, _) => 1, out _));
            Assert.IsFalse(AsetekHydroTransport.TryExchangeCore(request, 4,  0, false, _ => true , (buffer, _) => buffer.Length, (_, _) => 1, out _));
            Assert.IsFalse(AsetekHydroTransport.TryExchangeCore(request, 4, 25, true , _ => false, (buffer, _) => buffer.Length, (_, _) => 1, out _));
            Assert.IsFalse(AsetekHydroTransport.TryExchangeCore(request, 4, 25, false, _ => true , (_, _) => 1, (_, _) => 1, out _));
            Assert.IsFalse(AsetekHydroTransport.TryExchangeCore(request, 4, 25, false, _ => true , (buffer, _) => buffer.Length, (_, _) => 0, out _));
            Assert.IsFalse(AsetekHydroTransport.TryExchangeCore(request, 4, 25, false, _ => true , (buffer, _) => buffer.Length, (buffer, _) => buffer.Length + 1, out _));

            foreach (var exception in new Exception[]
            {
                new IOException("USB"),
                new TimeoutException("USB"),
                new UnauthorizedAccessException("USB"),
                new ObjectDisposedException("USB"),
            })
            {
                Assert.IsFalse(AsetekHydroTransport.TryExchangeCore(
                    request,
                    4,
                    25,
                    false,
                    _ => true,
                    (_, _) => throw exception,
                    (_, _) => 1,
                    out _));
            }
        }

        #endregion

        #region Nested Types

        /// <summary>
        /// Provides deterministic Asetek protocol responses.
        /// </summary>
        private sealed class TestAsetekHydroTransport : IAsetekHydroTransport, IAsetekHydroTransportFactory
        {
            #region Constructor

            /// <summary>
            /// Initializes a new instance of the <see cref="TestAsetekHydroTransport"/> class.
            /// </summary>
            /// <param name="responseFactory">Creates a response for a request.</param>
            public TestAsetekHydroTransport(Func<byte[], byte[]> responseFactory)
            {
                _responseFactory = responseFactory;
            }

            #endregion

            #region Fields

            /// <summary>
            /// Creates a response for a request.
            /// </summary>
            private readonly Func<byte[], byte[]> _responseFactory;

            #endregion

            #region Public

            /// <inheritdoc/>
            public void Dispose()
            {
            }

            /// <inheritdoc/>
            public IAsetekHydroTransport Open(USBDeviceInfo device, bool usesProProtocol, int timeoutMilliseconds)
            {
                return this;
            }

            /// <inheritdoc/>
            public bool TryExchange(
                byte[] request,
                int responseLength,
                int timeoutMilliseconds,
                out byte[] response)
            {
                response = _responseFactory(request);

                return response != null;
            }

            #endregion
        }

        #endregion
    }
}
