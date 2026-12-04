// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Driver.Interop.Enums;
using BlackSharp.Driver.Interop.Structures;
using BlackSharp.Driver.Mainboard;
using BlackSharp.Driver.Models;
using BlackSharp.Hardware.EmbeddedController.BoardProfiles;
using BlackSharp.Hardware.EmbeddedController.Interfaces;
using BlackSharp.Hardware.EmbeddedController.Reader;
using BlackSharp.Hardware.SuperIO.Access;
using BlackSharp.Hardware.SuperIO.Identity;
using BlackSharp.Hardware.SuperIO.Models;

namespace BlackSharp.Hardware.EmbeddedController.Tests.Reader
{
    /// <summary>
    /// Verifies the behavior of embedded controller.
    /// </summary>
    [TestClass]
    public sealed class EmbeddedControllerTests
    {
        #region Public

        /// <summary>
        /// Verifies that the default profile catalog is created only once.
        /// </summary>
        [TestMethod]
        public void DefaultProfileCatalogIsShared()
        {
            // Act
            var first  = EmbeddedControllerBoardProfileDatabase.CreateDefaultProfiles();
            var second = EmbeddedControllerBoardProfileDatabase.CreateDefaultProfiles();

            // Assert
            Assert.AreSame(first, second);
        }

        /// <summary>
        /// Verifies that ASUS AS99127 is supported by embedded controller providers.
        /// </summary>
        [TestMethod]
        public void AsusAs99127IsSupportedByEmbeddedControllerProviders()
        {
            // Act
            var chip = CreateAsusAs99127Chip();

            // Assert
            Assert.IsTrue(EmbeddedControllerReader.CreateDefaultProviders().Any(provider => provider.Supports(chip)));
        }

        /// <summary>
        /// Verifies that ASUS A 7 V 266 exact profile maps embedded controller sensors.
        /// </summary>
        [TestMethod]
        public void AsusA7V266ExactProfileMapsEmbeddedControllerSensors()
        {
            // Arrange
            var profile = EmbeddedControllerBoardProfileDatabase.CreateDefaultProfiles()
                .Single(item => item.Name == "ASUS A7V266");

            var readings = new[]
            {
                CreateVoltageReading("WINBOND.VIN1"),
                CreateFanReading("WINBOND.FAN1"),
            };

            // Act
            var mapped = profile.Apply(new MainboardIdentity("ASUSTeK COMPUTER INC.", "A7V266"), CreateAsusAs99127Chip(), readings);

            // Assert
            Assert.AreEqual(2        , mapped.Count                                                     );
            Assert.AreEqual("+3.3V"  , mapped.Single(reading => reading.SensorID == "WINBOND.VIN1").Name);
            Assert.AreEqual("CPU Fan", mapped.Single(reading => reading.SensorID == "WINBOND.FAN1").Name);
        }

        /// <summary>
        /// Verifies that embedded controller reader applies ASUS board profile.
        /// </summary>
        [TestMethod]
        public void EmbeddedControllerReaderAppliesAsusBoardProfile()
        {
            // Arrange
            var chip = CreateAsusAs99127Chip();

            var options = new EmbeddedControllerReaderOptions
            {
                Mainboard = new MainboardIdentity("ASUSTeK COMPUTER INC.", "A7V266"),
            };

            var reader = new EmbeddedControllerReader(new TestMainboardChipAccess(chip), new[] { new TestEmbeddedControllerSensorProvider() }, options);

            // Act
            var readings = reader.ReadSensors(chip);

            // Assert
            Assert.AreEqual(1            , readings.Count         );
            Assert.AreEqual("+3.3V"      , readings[0].Name       );
            Assert.AreEqual("ASUS A7V266", readings[0].ProfileName);
        }

        /// <summary>
        /// Verifies that generic ASUS AS99127 profile maps unknown boards.
        /// </summary>
        [TestMethod]
        public void GenericAsusAs99127ProfileMapsUnknownBoards()
        {
            // Arrange
            var chip      = CreateAsusAs99127Chip();
            var mainboard = new MainboardIdentity("ASUSTeK COMPUTER INC.", "Unknown ASUS Board");

            var profile = EmbeddedControllerBoardProfileDatabase.CreateDefaultProfiles()
                .Single(item => item.Name == "ASUS AS99127 Embedded Controller");

            // Act
            var mapped = profile.Apply(
                mainboard,
                chip,
                new[] { CreateVoltageReading("WINBOND.VIN3") });

            // Assert
            Assert.AreEqual(1     , mapped.Count  );
            Assert.AreEqual("+12V", mapped[0].Name);
        }

        #endregion

        #region Private

        /// <summary>
        /// Verifies that create ASUS AS99127 chip.
        /// </summary>
        /// <returns>A new ASUS AS99127 chip instance.</returns>
        private static MainboardChipDevice CreateAsusAs99127Chip()
        {
            return new MainboardChipDevice(
                0,
                new MainboardChipInfo(),
                new MainboardChipIdentity(
                    MainboardChipVendor.AsusEmbeddedController,
                    MainboardChipModel.AsusAS99127,
                    "ASUS",
                    "AS99127"));
        }

        /// <summary>
        /// Verifies that create voltage reading.
        /// </summary>
        /// <param name="sensorID">The sensor identifier.</param>
        /// <returns>A new voltage reading instance.</returns>
        private static MainboardSensorReading CreateVoltageReading(string sensorID)
        {
            return new MainboardSensorReading
            {
                SensorType = MainboardSensorType.Voltage,
                SensorID   = sensorID,
                Name       = sensorID.Substring(sensorID.LastIndexOf('.') + 1),
                Value      = 1.0,
                Unit       = "V",
            };
        }

        /// <summary>
        /// Verifies that create fan reading.
        /// </summary>
        /// <param name="sensorID">The sensor identifier.</param>
        /// <returns>A new fan reading instance.</returns>
        private static MainboardSensorReading CreateFanReading(string sensorID)
        {
            return new MainboardSensorReading
            {
                SensorType = MainboardSensorType.Fan,
                SensorID   = sensorID,
                Name       = sensorID.Substring(sensorID.LastIndexOf('.') + 1),
                Value      = 1000.0,
                Unit       = "RPM",
            };
        }

        #endregion

        #region Nested Types

        /// <summary>
        /// Provides test embedded controller sensor services to the hardware monitoring pipeline.
        /// </summary>
        sealed class TestEmbeddedControllerSensorProvider : IEmbeddedControllerSensorProvider
        {
            #region Public

            /// <inheritdoc/>
            public bool Supports(MainboardChipDevice chip)
            {
                return true;
            }

            /// <inheritdoc/>
            public IReadOnlyList<MainboardSensorReading> ReadSensors(
                IMainboardChipAccess access,
                MainboardIdentity mainboard,
                MainboardChipDevice chip,
                EmbeddedControllerReaderOptions options)
            {
                return new[] { CreateVoltageReading("WINBOND.VIN1") };
            }

            #endregion
        }

        /// <summary>
        /// Provides the test mainboard chip access implementation used by the hardware monitoring system.
        /// </summary>
        sealed class TestMainboardChipAccess : IMainboardChipAccess
        {
            #region Constructor

            /// <summary>
            /// Initializes a new instance of the <see cref="TestMainboardChipAccess"/> class.
            /// </summary>
            /// <param name="chips">The chips used by the operation.</param>
            public TestMainboardChipAccess(params MainboardChipDevice[] chips)
            {
                _Chips = chips;
            }

            #endregion

            #region Fields

            /// <summary>
            /// Stores the known chips entries used by this component.
            /// </summary>
            readonly IReadOnlyList<MainboardChipDevice> _Chips;

            #endregion

            #region Public

            /// <inheritdoc/>
            public bool TryGetMainboardChips(out IReadOnlyList<MainboardChipDevice> chips, out DriverIoctlFailure? failure)
            {
                failure = null;
                chips   = _Chips;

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

                return true;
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

                return true;
            }

            #endregion
        }

        #endregion
    }
}
