// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.EmbeddedController.Reader;
using BlackSharp.Hardware.SuperIO.Identity;
using BlackSharp.Hardware.SuperIO.Models;

namespace BlackSharp.Hardware.EmbeddedController.Tests.Provider
{
    public sealed partial class AcpiEmbeddedControllerSensorProviderTests
    {
        #region Public

        /// <summary>
        /// Verifies SMI fan names for desktop board variants and the docking flag.
        /// </summary>
        /// <param name="fanType">The firmware fan type, including any docking flag.</param>
        /// <param name="productName">The fixture board's product name.</param>
        /// <param name="expectedName">The neutral fan label.</param>
        [TestMethod]
        [DataRow(0x01, "Alienware Aurora R16", "Top Fan")]
        [DataRow(0x02, "Alienware Aurora R16", "Front Fan")]
        [DataRow(0x11, "Precision WorkStation 490", "Motherboard (Docking)")]
        [DataRow(0x02, "Precision WorkStation 490", "GPU")]
        [DataRow(0x03, "Precision WorkStation 490", "PSU")]
        [DataRow(0x04, "Precision WorkStation 490", "Chipset")]
        [DataRow(0x05, "Precision WorkStation 490", "Memory")]
        [DataRow(0x06, "Precision WorkStation 490", "PCI")]
        [DataRow(0x07, "Precision WorkStation 490", "HDD")]
        [DataRow(0x08, "Precision WorkStation 490", "CPU Fan")]
        [DataRow(0x0F, "Precision WorkStation 490", "Other")]
        public void ReadSensors_UsesSmiFanTypeAndBoardIdentity(int fanType, string productName, string expectedName)
        {
            // Arrange
            var chip = CreateAcpiEmbeddedControllerChip(0xF0EC0101);
            var access = new TestMainboardChipAccess(chip);

            var options = new EmbeddedControllerReaderOptions
            {
                Mainboard = new MainboardIdentity("Dell Inc.", productName),
                SmiAccess = new TestSmiCallAccess { FanTypeResult = (byte)fanType },
            };

            var provider = CreateProvider();

            // Act
            var readings = provider.ReadSensors(access, options.Mainboard, chip, options);

            // Assert
            var fan = readings.Single(reading => reading.SensorType == MainboardSensorType.Fan);
            Assert.AreEqual(expectedName, fan.Name );
            Assert.AreEqual(1200.0      , fan.Value);
        }

        /// <summary>
        /// Verifies SMI temperature types retain their semantic labels or the numbered fallback.
        /// </summary>
        /// <param name="firmwareType">The firmware temperature type.</param>
        /// <param name="expectedName">The neutral temperature label.</param>
        [TestMethod]
        [DataRow(1 , "GPU")]
        [DataRow(2 , "SODIMM")]
        [DataRow(3 , "Other")]
        [DataRow(4 , "Ambient")]
        [DataRow(5 , "HDD")]
        [DataRow(6 , "CPU Internal")]
        [DataRow(7 , "SODIMM2")]
        [DataRow(8 , "Chipset")]
        [DataRow(9 , "Charger")]
        [DataRow(10, "Backlight")]
        [DataRow(11, "Memory")]
        [DataRow(20, "Temperature #0")]
        public void ReadSensors_UsesSmiTemperatureType(int firmwareType, string expectedName)
        {
            // Arrange
            var chip = CreateAcpiEmbeddedControllerChip(0xF0EC0101);
            var access = new TestMainboardChipAccess(chip);
            var options = new EmbeddedControllerReaderOptions
            {
                Mainboard = new MainboardIdentity("Dell Inc.", "Precision WorkStation 490"),
                SmiAccess = new TestSmiCallAccess { TemperatureTypeResult = (byte)firmwareType },
            };
            var provider = CreateProvider();

            // Act
            var readings = provider.ReadSensors(access, options.Mainboard, chip, options);

            // Assert
            var temperature = readings.Single(reading => reading.SensorType == MainboardSensorType.Temperature);
            Assert.AreEqual(expectedName, temperature.Name );
            Assert.AreEqual(65.0        , temperature.Value);
        }

        /// <summary>
        /// Verifies dynamic NUC voltage labels plus conversion from firmware millivolts.
        /// </summary>
        /// <param name="firmwareType">The type reported beside the voltage measurement.</param>
        /// <param name="expectedName">The neutral voltage label.</param>
        [TestMethod]
        [DataRow(0x02, "CPU I/O")]
        [DataRow(0x03, "+3.3V VSB")]
        [DataRow(0x04, "+3.3V")]
        [DataRow(0x05, "+5V VSB")]
        [DataRow(0x06, "+5V")]
        [DataRow(0x07, "DIMM")]
        [DataRow(0x0A, "DC Input")]
        [DataRow(0x0C, "iGPU")]
        [DataRow(0x0D, "GPU Core")]
        [DataRow(0x7E, "Unknown (7e)")]
        public void ReadSensors_DecodesNucFirmwareVoltageTypeAndMeasurement(int firmwareType, string expectedName)
        {
            // Arrange
            var chip           = CreateAcpiEmbeddedControllerChip(0xFEC8600A);
            var access         = new TestMainboardChipAccess(chip);
            var externalAccess = new TestAcpiEcExternalAccess();
            SetIntelNucFirmwareSignature(externalAccess, "NUE EC");
            SetIntelNucFirmwareByte(externalAccess, 46, (byte)firmwareType);
            SetIntelNucFirmwareBigEndianWord(externalAccess, 47, 3300);

            var board    = new MainboardIdentity("Intel", "Reference Board");
            var options  = new EmbeddedControllerReaderOptions { ExternalAccess = externalAccess };
            var provider = CreateProvider();

            // Act
            var readings = provider.ReadSensors(access, board, chip, options);

            // Assert
            var voltage = readings.Single(reading => reading.SensorType == MainboardSensorType.Voltage);
            Assert.AreEqual(expectedName, voltage.Name );
            Assert.AreEqual(3.3         , voltage.Value);
        }

        /// <summary>
        /// Verifies shared NUC temperature type IDs use the label defined by their firmware variant.
        /// </summary>
        /// <param name="nue">Whether to use the NUE register layout.</param>
        /// <param name="firmwareType">The type reported beside the temperature.</param>
        /// <param name="expectedName">The neutral temperature label.</param>
        [TestMethod]
        [DataRow(false, 1   , "Internal Ambient")]
        [DataRow(false, 3   , "dGPU VRM")]
        [DataRow(false, 4   , "Motherboard Ambient (M.2 Slot 1)")]
        [DataRow(false, 6   , "Motherboard Ambient (Memory)")]
        [DataRow(false, 8   , "Motherboard Ambient (Fan air vent)")]
        [DataRow(false, 9   , "Motherboard Ambient (M.2 Slot 2)")]
        [DataRow(false, 0x10, "Motherboard Ambient (M.2 Slot 3)")]
        [DataRow(false, 0x11, "Motherboard Ambient (M.2 Slot 4)")]
        [DataRow(false, 0x7E, "Unknown (7e)")]
        [DataRow(true,  1   , "Internal Ambient")]
        [DataRow(true,  2   , "CPU VRM")]
        [DataRow(true,  3   , "dGPU VRM")]
        [DataRow(true,  4   , "Motherboard Ambient (M.2)")]
        [DataRow(true,  5   , "Motherboard Ambient (M.2 Slot 3)")]
        [DataRow(true,  6   , "Motherboard Ambient (Memory)")]
        [DataRow(true,  8   , "Motherboard Ambient (Fan air vent)")]
        [DataRow(true,  9   , "Baseboard Ambient")]
        [DataRow(true,  0x7E, "Unknown (7e)")]
        public void ReadSensors_SelectsNucFirmwareSpecificTemperatureLabel(bool nue, int firmwareType, string expectedName)
        {
            // Arrange
            var chip           = CreateAcpiEmbeddedControllerChip(nue ? 0xFEC8600Au : 0xFEC86009u);
            var access         = new TestMainboardChipAccess(chip);
            var externalAccess = new TestAcpiEcExternalAccess();

            uint typeOffset = nue ? 16u : 13u;

            SetIntelNucFirmwareSignature(externalAccess, nue ? "NUE EC" : "ELM EC");
            SetIntelNucFirmwareByte(externalAccess, typeOffset, (byte)firmwareType);
            SetIntelNucFirmwareByte(externalAccess, typeOffset + 1, 53);

            var board    = new MainboardIdentity("Intel", "Reference Board");
            var options  = new EmbeddedControllerReaderOptions { ExternalAccess = externalAccess };
            var provider = CreateProvider();

            // Act
            var readings = provider.ReadSensors(access, board, chip, options);

            // Assert
            var temperature = readings.Single(reading => reading.SensorType == MainboardSensorType.Temperature);
            Assert.AreEqual(expectedName, temperature.Name );
            Assert.AreEqual(53.0        , temperature.Value);
        }

        #endregion
    }
}
