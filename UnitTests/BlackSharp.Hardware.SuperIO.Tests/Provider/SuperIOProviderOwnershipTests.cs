// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Driver.Interop.Enums;
using BlackSharp.Driver.Interop.Structures;
using BlackSharp.Driver.Mainboard;
using BlackSharp.Driver.Models;
using BlackSharp.Hardware.SuperIO.Access;
using BlackSharp.Hardware.SuperIO.Identity;
using BlackSharp.Hardware.SuperIO.Models;
using BlackSharp.Hardware.SuperIO.Provider;
using BlackSharp.Hardware.SuperIO.Reader;

namespace BlackSharp.Hardware.SuperIO.Tests.Provider
{
    /// <summary>
    /// Verifies the behavior of super I/O provider ownership.
    /// </summary>
    [TestClass]
    public sealed class SuperIOProviderOwnershipTests
    {
        #region Public

        /// <summary>
        /// Verifies provider filtering for the ASUS AS99127.
        /// </summary>
        [TestMethod]
        public void AsusAs99127IsNotSupportedBySuperIOProviders()
        {
            // Arrange
            var chip = new MainboardChipDevice(
                0,
                new MainboardChipInfo(),
                new MainboardChipIdentity(
                    MainboardChipVendor.AsusEmbeddedController,
                    MainboardChipModel.AsusAS99127,
                    "ASUS",
                    "AS99127"));

            // Act and assert
            Assert.IsFalse(SuperIOReader.CreateDefaultProviders().Any(provider => provider.Supports(chip)));
        }

        /// <summary>
        /// Verifies that reader keeps MSI Z790 NCT6687D layout.
        /// </summary>
        [TestMethod]
        public void ReaderKeepsMsiZ790Nct6687DLayout()
        {
            // Arrange
            var provider = new CapturingSensorProvider(MainboardChipModel.NuvotonNCT6687D);

            var reader = CreateReader(provider, "MEG Z790 GODLIKE MAX (MS-7D85)");

            // Act
            var readings = reader.ReadSensors(CreateNct6687DChip());

            // Assert
            Assert.AreEqual(1                                 , readings.Count                     );
            Assert.AreEqual(MainboardChipModel.NuvotonNCT6687D, provider.LastChip.Identity.Chip    );
            Assert.AreEqual("NCT6687D"                        , provider.LastChip.Identity.ChipName);
        }

        /// <summary>
        /// Verifies that reader promotes MSI Z890 NCT6687D to dr layout.
        /// </summary>
        [TestMethod]
        public void ReaderPromotesMsiZ890Nct6687DToDrLayout()
        {
            // Arrange
            var provider = new CapturingSensorProvider(MainboardChipModel.NuvotonNCT6687DR);

            var reader = CreateReader(provider, "MEG Z890 GODLIKE (MS-7E48)");

            // Act
            var readings = reader.ReadSensors(CreateNct6687DChip());

            // Assert
            Assert.AreEqual(1                                  , readings.Count                     );
            Assert.AreEqual(MainboardChipModel.NuvotonNCT6687DR, provider.LastChip.Identity.Chip    );
            Assert.AreEqual("NCT6687D-R"                       , provider.LastChip.Identity.ChipName);
        }

        #endregion

        #region Private

        /// <summary>
        /// Verifies that create reader.
        /// </summary>
        /// <param name="provider">The provider used by the operation.</param>
        /// <param name="productName">The product name used by the operation.</param>
        /// <returns>A new reader instance.</returns>
        private static SuperIOReader CreateReader(ISuperIOSensorProvider provider, string productName)
        {
            return new SuperIOReader(new EmptyMainboardChipAccess(), new[] { provider }, new SuperIOReaderOptions { Mainboard = new MainboardIdentity("Micro-Star International Co., Ltd.", productName), });
        }

        /// <summary>
        /// Verifies that create NCT6687D chip.
        /// </summary>
        /// <returns>A new NCT6687D chip instance.</returns>
        private static MainboardChipDevice CreateNct6687DChip()
        {
            var info = new MainboardChipInfo
            {
                RawChipID = 0xD5920401,
            };

            return new MainboardChipDevice(
                0,
                info,
                new MainboardChipIdentity(
                    MainboardChipVendor.NuvotonWinbond,
                    MainboardChipModel.NuvotonNCT6687D,
                    "Nuvoton",
                    "NCT6687D"));
        }

        #endregion

        #region Nested Types

        /// <summary>
        /// Provides capturing sensor services to the hardware monitoring pipeline.
        /// </summary>
        private sealed class CapturingSensorProvider : ISuperIOBoardAwareSensorProvider
        {
            #region Constructor

            /// <summary>
            /// Initializes a new instance of the <see cref="CapturingSensorProvider"/> class.
            /// </summary>
            /// <param name="supportedChip">The supported chip used by the operation.</param>
            public CapturingSensorProvider(MainboardChipModel supportedChip)
            {
                _supportedChip = supportedChip;
            }

            #endregion

            #region Fields

            /// <summary>
            /// Stores the supported chip state associated with this instance.
            /// </summary>
            private readonly MainboardChipModel _supportedChip;

            #endregion

            #region Properties

            /// <summary>
            /// Gets or sets the last chip.
            /// </summary>
            public MainboardChipDevice LastChip { get; private set; }

            #endregion

            #region Public

            /// <inheritdoc/>
            public bool Supports(MainboardChipDevice chip)
            {
                return chip != null && chip.Identity.Chip == _supportedChip;
            }

            /// <inheritdoc/>
            public IReadOnlyList<MainboardSensorReading> ReadSensors(IMainboardChipAccess access, MainboardChipDevice chip)
            {
                return ReadSensors(access, MainboardIdentity.Empty, chip);
            }

            /// <inheritdoc/>
            public IReadOnlyList<MainboardSensorReading> ReadSensors(
                IMainboardChipAccess access,
                MainboardIdentity mainboard,
                MainboardChipDevice chip)
            {
                LastChip = chip;

                return new[]
                {
                    new MainboardSensorReading
                    {
                        ChipIndex  = chip.Index,
                        Vendor     = chip.Identity.Vendor,
                        Chip       = chip.Identity.Chip,
                        VendorName = chip.Identity.VendorName,
                        ChipName   = chip.Identity.ChipName,
                        SensorType = MainboardSensorType.Voltage,
                        SensorID   = "TEST.VIN0",
                        Name       = "Test",
                        Value      = 1.0,
                    },
                };
            }

            #endregion
        }

        /// <summary>
        /// Provides the empty mainboard chip access implementation used by the hardware monitoring system.
        /// </summary>
        private sealed class EmptyMainboardChipAccess : IMainboardChipAccess
        {
            #region Public

            /// <inheritdoc/>
            public bool TryGetMainboardChips(out IReadOnlyList<MainboardChipDevice> chips, out DriverIoctlFailure? failure)
            {
                failure = null;
                chips   = Array.Empty<MainboardChipDevice>();

                return true;
            }

            /// <inheritdoc/>
            public bool TryReadRegister(
                uint chipIndex,
                MainboardChipRegisterSpace space,
                byte registerIndex,
                byte bank,
                MainboardChipRegisterAccessFlags flags,
                out byte value,
                out DriverIoctlFailure? failure)
            {
                failure = null;
                value   = 0;

                return false;
            }

            /// <inheritdoc/>
            public bool TryWriteRegister(
                uint chipIndex,
                MainboardChipRegisterSpace space,
                byte registerIndex,
                byte value,
                byte bank,
                MainboardChipRegisterAccessFlags flags,
                out DriverIoctlFailure? failure)
            {
                failure = null;

                return false;
            }

            #endregion
        }

        #endregion
    }
}
