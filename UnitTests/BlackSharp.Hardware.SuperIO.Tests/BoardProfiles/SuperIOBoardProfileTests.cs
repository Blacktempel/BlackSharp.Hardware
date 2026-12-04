// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Driver.Interop.Enums;
using BlackSharp.Driver.Interop.Structures;
using BlackSharp.Driver.Mainboard;
using BlackSharp.Hardware.SuperIO.Access;
using BlackSharp.Hardware.SuperIO.BoardProfiles.Acer;
using BlackSharp.Hardware.SuperIO.BoardProfiles.Asrock.Exact;
using BlackSharp.Hardware.SuperIO.BoardProfiles.Asus;
using BlackSharp.Hardware.SuperIO.BoardProfiles.Asus.Exact;
using BlackSharp.Hardware.SuperIO.BoardProfiles.Dell;
using BlackSharp.Hardware.SuperIO.BoardProfiles.Gigabyte;
using BlackSharp.Hardware.SuperIO.BoardProfiles.Gigabyte.Exact;
using BlackSharp.Hardware.SuperIO.BoardProfiles.Hp;
using BlackSharp.Hardware.SuperIO.BoardProfiles.Lenovo.Exact;
using BlackSharp.Hardware.SuperIO.BoardProfiles.Msi.Nct6687D;
using BlackSharp.Hardware.SuperIO.BoardProfiles.Msi.Nct6687D.Exact;
using BlackSharp.Hardware.SuperIO.BoardProfiles.Msi.Nct6795D;
using BlackSharp.Hardware.SuperIO.BoardProfiles.Msi.Nct6795D.Exact;
using BlackSharp.Hardware.SuperIO.BoardProfiles.Tyan;
using BlackSharp.Hardware.SuperIO.Identity;
using BlackSharp.Hardware.SuperIO.Models;
using BlackSharp.Hardware.SuperIO.Profiles;
using BlackSharp.Hardware.SuperIO.Reader;

namespace BlackSharp.Hardware.SuperIO.Tests.BoardProfiles
{
    /// <summary>
    /// Verifies the behavior of super I/O board profile.
    /// </summary>
    [TestClass]
    public sealed class SuperIOBoardProfileTests
    {
        #region Public

        /// <summary>
        /// Verifies that the default profile catalog is created only once.
        /// </summary>
        [TestMethod]
        public void DefaultProfileCatalogIsShared()
        {
            // Act
            var first  = SuperIOBoardProfileDatabase.CreateDefaultProfiles();
            var second = SuperIOBoardProfileDatabase.CreateDefaultProfiles();

            // Assert
            Assert.AreSame(first, second);
        }

        /// <summary>
        /// Verifies that resolved board profiles expose their marketing names and retain their board-code matching.
        /// </summary>
        [TestMethod]
        public void ResolvedBoardProfilesExposeMarketingNamesAndMatchBoardCodes()
        {
            // Arrange
            var nct67xx  = CreateChip(MainboardChipVendor.NuvotonWinbond, MainboardChipModel.NuvotonNCT6795D);
            var nct6687D = CreateChip(MainboardChipVendor.NuvotonWinbond, MainboardChipModel.NuvotonNCT6687D);

            var dell    = new DellXps8700();
            var z800    = new HpZ800Workstation();
            var z400    = new HpZ400Workstation();
            var mahobay = new LenovoMahobay();

            var msiProfiles = new (ISuperIOBoardProfile Profile, string BoardCode, string Name)[]
            {
                (new MsiProH510MBIi()            , "MS-7E05", "MSI PRO H510M-B II NCT6687D"            ),
                (new MsiMagX870ETomahawkMaxWifi(), "MS-7E37", "MSI MAG X870E TOMAHAWK MAX WIFI NCT6687D"),
                (new MsiB850MGamingWifi6E()      , "MS-7E87", "MSI B850M GAMING WIFI6E NCT6687D"       ),
                (new MsiProB840MPEvoWifi6EPz()   , "MS-7E90", "MSI PRO B840M-P EVO WIFI6E PZ NCT6687D"),
                (new MsiMpgB850MEdgeTiMaxWifi()  , "MS-7E92", "MSI MPG B850M EDGE TI MAX WIFI NCT6687D"),
                (new MsiProB850MEEvo()           , "MS-7F02", "MSI PRO B850M-E EVO NCT6687D"           ),
                (new MsiMagB850MGamingPlusMaxWifi(), "MS-7F04", "MSI MAG B850M GAMING PLUS MAX WIFI NCT6687D"),
            };

            // Act and assert
            Assert.AreEqual("Dell XPS 8700", dell.Name);

            Assert.IsTrue(dell.Supports(new MainboardIdentity("Dell Inc.", "0KWVT8"), nct67xx));

            Assert.AreEqual("HP Z800 Workstation", z800.Name);

            Assert.IsTrue(z800.Supports(new MainboardIdentity("Hewlett-Packard", "0AECh"), nct67xx));

            Assert.AreEqual("HP Z400 Workstation", z400.Name);

            Assert.IsTrue(z400.Supports(new MainboardIdentity("Hewlett-Packard", "0B4Ch"), nct67xx));

            Assert.AreEqual("Lenovo MAHOBAY", mahobay.Name);

            Assert.IsTrue(mahobay.Supports(new MainboardIdentity("LENOVO", "MAHOBAY"), nct67xx));

            foreach (var (profile, boardCode, name) in msiProfiles)
            {
                Assert.AreEqual(name, profile.Name);

                Assert.IsTrue(profile.Supports(new MainboardIdentity("Micro-Star International Co., Ltd.", boardCode), nct6687D));
            }
        }

        /// <summary>
        /// Verifies that GIGABYTE ITE fallback publishes voltages under reference names.
        /// </summary>
        [TestMethod]
        public void GigabyteIteFallbackPublishesReferenceNamedVoltagesWithoutRawVinLeakage()
        {
            // Arrange
            var profile = SuperIOReader.CreateDefaultBoardProfiles()
                .Single(candidate => candidate.Name == "GIGABYTE ITE SuperIO");

            // Act
            var mapped = profile.Apply(
                new MainboardIdentity("GIGABYTE", "Z170X-Gaming"),
                CreateChip(MainboardChipVendor.Ite, MainboardChipModel.IteIT8628E),
                CreateVoltageReadings("ITE.VIN", 13))
                .ToArray();

            // Assert
            CollectionAssert.AreEqual(
                new[]
                {
                    "ITE.VIN0",
                    "ITE.VIN1",
                    "ITE.VIN2",
                    "ITE.VIN3",
                    "ITE.VIN6",
                    "ITE.VIN7",
                    "ITE.VIN8",
                },
                mapped.Select(reading => reading.SensorID).ToArray());

            AssertSensorNames(
                mapped,
                new[]
                {
                    "ITE.VIN0",
                    "ITE.VIN1",
                    "ITE.VIN2",
                    "ITE.VIN3",
                    "ITE.VIN6",
                    "ITE.VIN7",
                    "ITE.VIN8",
                },
                new[]
                {
                    "Vcore",
                    "+3.3V",
                    "+12V",
                    "+5V",
                    "DIMM",
                    "5VSB",
                    "VBAT",
                });

            Assert.IsFalse(mapped.Any(reading => reading.Name.StartsWith("VIN", StringComparison.Ordinal)));

            Assert.AreEqual(1.65, mapped.Single(reading => reading.SensorID == "ITE.VIN1").Value.Value, 0.0001);
            Assert.AreEqual(6.0 , mapped.Single(reading => reading.SensorID == "ITE.VIN2").Value.Value, 0.0001);
            Assert.AreEqual(2.5 , mapped.Single(reading => reading.SensorID == "ITE.VIN3").Value.Value, 0.0001);
            Assert.AreEqual(2.0 , mapped.Single(reading => reading.SensorID == "ITE.VIN7").Value.Value, 0.0001);
            Assert.AreEqual(2.0 , mapped.Single(reading => reading.SensorID == "ITE.VIN8").Value.Value, 0.0001);
        }

        /// <summary>
        /// Verifies that GIGABYTE Z170 X gaming 7 uses reference standby and battery voltage names.
        /// </summary>
        [TestMethod]
        public void GigabyteZ170XGaming7UsesReferenceStandbyAndBatteryVoltageNames()
        {
            // Arrange
            var profile = new GigabyteZ170XGaming7();

            // Act
            var mapped = profile.Apply(
                new MainboardIdentity("GIGABYTE", "Z170X-Gaming 7"),
                CreateChip(MainboardChipVendor.Ite, MainboardChipModel.IteIT8628E),
                CreateVoltageReadings("ITE.VIN", 10))
                .ToArray();

            // Assert
            Assert.AreEqual("5VSB", mapped.Single(reading => reading.SensorID == "ITE.VIN7").Name);
            Assert.AreEqual("VBAT", mapped.Single(reading => reading.SensorID == "ITE.VIN8").Name);

            Assert.IsFalse(mapped.Any(reading => reading.Name == "+3V Standby"));
            Assert.IsFalse(mapped.Any(reading => reading.Name == "CMOS Battery"));
        }

        /// <summary>
        /// Verifies that MSI X299 raider profile publishes the configured NCT6795D voltages.
        /// </summary>
        [TestMethod]
        public void MsiX299RaiderProfilePublishesConfiguredNct6795DVoltages()
        {
            // Arrange
            var profile = new MsiX299Raider();

            var readings = CreateVoltageReadings("NCT6795D.VIN", 22)
                .Concat(CreateVoltageReadings("NCT6795D.V", 3))
                .ToArray();

            // Act
            var mapped = profile.Apply(
                new MainboardIdentity("Micro-Star International Co., Ltd.", "X299 RAIDER (MS-7A94)"),
                CreateChip(MainboardChipVendor.NuvotonWinbond, MainboardChipModel.NuvotonNCT6795D),
                readings);

            // Assert
            CollectionAssert.AreEquivalent(
                new[]
                {
                    "NCT6795D.VIN0",
                    "NCT6795D.VIN1",
                    "NCT6795D.VIN2",
                    "NCT6795D.VIN3",
                    "NCT6795D.VIN4",
                    "NCT6795D.VIN5",
                    "NCT6795D.VIN6",
                    "NCT6795D.VIN7",
                    "NCT6795D.VIN8",
                    "NCT6795D.VIN9",
                    "NCT6795D.VIN10",
                    "NCT6795D.VIN11",
                    "NCT6795D.VIN12",
                    "NCT6795D.VIN13",
                },
                mapped.Select(reading => reading.SensorID).ToArray());

            Assert.AreEqual("CPU Vcore", mapped.Single(reading => reading.SensorID == "NCT6795D.VIN0").Name);

            var dimm = mapped.Single(reading => reading.SensorID == "NCT6795D.VIN1");

            Assert.AreEqual("DIMM", dimm.Name);
            Assert.AreEqual(2.0, dimm.Value.Value, 0.0001);

            var fiveVolt = mapped.Single(reading => reading.SensorID == "NCT6795D.VIN4");

            Assert.AreEqual("+5V", fiveVolt.Name);
            Assert.AreEqual(5.0, fiveVolt.Value.Value, 0.0001);

            Assert.IsFalse(mapped.Any(reading => reading.SensorID == "NCT6795D.VIN14"));
            Assert.IsFalse(mapped.Any(reading => reading.SensorID == "NCT6795D.V0"));
        }

        /// <summary>
        /// Verifies that MSI X299 raider profile publishes the configured NCT6795D temperatures.
        /// </summary>
        [TestMethod]
        public void MsiX299RaiderProfilePublishesConfiguredNct6795DTemperatures()
        {
            // Arrange
            var profile = new MsiX299Raider();

            var readings = Enumerable.Range(0, 12)
                .Select(index => CreateTemperatureReading("NCT6795D.TEMP" + index))
                .ToArray();

            // Act
            var mapped = profile.Apply(
                new MainboardIdentity("Micro-Star International Co., Ltd.", "X299 RAIDER (MS-7A94)"),
                CreateChip(MainboardChipVendor.NuvotonWinbond, MainboardChipModel.NuvotonNCT6795D),
                readings);

            // Assert
            CollectionAssert.AreEquivalent(
                new[]
                {
                    "NCT6795D.TEMP0",
                    "NCT6795D.TEMP1",
                    "NCT6795D.TEMP2",
                    "NCT6795D.TEMP3",
                    "NCT6795D.TEMP4",
                    "NCT6795D.TEMP5",
                    "NCT6795D.TEMP6",
                    "NCT6795D.TEMP7",
                },
                mapped.Select(reading => reading.SensorID).ToArray());

            Assert.AreEqual("System", mapped.Single(reading => reading.SensorID == "NCT6795D.TEMP0").Name);
            Assert.AreEqual("MOS"   , mapped.Single(reading => reading.SensorID == "NCT6795D.TEMP1").Name);
            Assert.AreEqual("PCIE 1", mapped.Single(reading => reading.SensorID == "NCT6795D.TEMP2").Name);
            Assert.AreEqual("M.2 1" , mapped.Single(reading => reading.SensorID == "NCT6795D.TEMP3").Name);
            Assert.AreEqual("M.2 2" , mapped.Single(reading => reading.SensorID == "NCT6795D.TEMP4").Name);
            Assert.AreEqual("CPU"   , mapped.Single(reading => reading.SensorID == "NCT6795D.TEMP7").Name);

            Assert.IsFalse(mapped.Any(reading => reading.SensorID == "NCT6795D.TEMP8"));
        }

        /// <summary>
        /// Verifies that MSI X299 raider profile filters unmapped fan channels.
        /// </summary>
        [TestMethod]
        public void MsiX299RaiderProfileFiltersUnmappedFanChannels()
        {
            // Arrange
            var profile = new MsiX299Raider();

            // Act
            var mapped = profile.Apply(
                new MainboardIdentity("Micro-Star International Co., Ltd.", "X299 RAIDER (MS-7A94)"),
                CreateChip(MainboardChipVendor.NuvotonWinbond, MainboardChipModel.NuvotonNCT6795D),
                new[]
                {
                    CreateFanReading("NCT6795D.FAN6"),
                    CreateFanReading("NCT6795D.FAN9"),
                });

            // Assert
            Assert.AreEqual(1              , mapped.Count      );
            Assert.AreEqual("NCT6795D.FAN6", mapped[0].SensorID);
            Assert.AreEqual("System Fan #4", mapped[0].Name    );
        }

        /// <summary>
        /// Verifies that MSI mag B650 tomahawk profile applies CPU VDDIO divider.
        /// </summary>
        [TestMethod]
        public void MsiMagB650TomahawkProfileAppliesCpuVddioDivider()
        {
            // Arrange
            var profile = new MsiMagB650TomahawkWifi();

            var reading = CreateVoltageReading("NCT6687D.VIN3");

            reading.Value = 0.55;

            // Act
            var mapped = profile.Apply(
                CreateMsiMagB650TomahawkIdentity(),
                CreateChip(MainboardChipVendor.NuvotonWinbond, MainboardChipModel.NuvotonNCT6687DR),
                new[] { reading });

            // Assert
            Assert.AreEqual(1          , mapped.Count  );
            Assert.AreEqual("CPU VDDIO", mapped[0].Name);
            Assert.AreEqual(1.1, mapped[0].Value.Value, 0.0001);
        }

        /// <summary>
        /// Verifies that MSI mag B650 tomahawk profile publishes only one chipset temperature.
        /// </summary>
        [TestMethod]
        public void MsiMagB650TomahawkProfilePublishesOnlyOneChipsetTemperature()
        {
            // Arrange
            var profile = new MsiMagB650TomahawkWifi();

            // Act
            var mapped = profile.Apply(
                CreateMsiMagB650TomahawkIdentity(),
                CreateChip(MainboardChipVendor.NuvotonWinbond, MainboardChipModel.NuvotonNCT6687DR),
                new[]
                {
                    CreateTemperatureReading("NCT6687D.TEMP4"),
                    CreateTemperatureReading("NCT6687D.TEMP5"),
                    CreateTemperatureReading("NCT6687D.TEMP6"),
                    CreateTemperatureReading("NCT6687D.TEMP7"),
                });

            // Assert
            Assert.AreEqual(2               , mapped.Count      );
            Assert.AreEqual("NCT6687D.TEMP4", mapped[0].SensorID);
            Assert.AreEqual("NCT6687D.TEMP5", mapped[1].SensorID);
            Assert.AreEqual("Chipset"       , mapped[0].Name    );

            Assert.IsFalse(mapped.Any(reading => reading.Name == "PCIE_1"));
        }

        /// <summary>
        /// Verifies that MSI mag B650 tomahawk profile publishes reference standby voltages.
        /// </summary>
        [TestMethod]
        public void MsiMagB650TomahawkProfilePublishesReferenceStandbyVoltages()
        {
            // Arrange
            var profile = new MsiMagB650TomahawkWifi();

            var readings = CreateVoltageReadings("NCT6687D.VIN", 14)
                .Concat(CreateVoltageReadings("NCT6687D.V", 6))
                .ToArray();

            // Act
            var mapped = profile.Apply(
                CreateMsiMagB650TomahawkIdentity(),
                CreateChip(MainboardChipVendor.NuvotonWinbond, MainboardChipModel.NuvotonNCT6687DR),
                readings);

            // Assert
            CollectionAssert.AreEquivalent(
                new[]
                {
                    "NCT6687D.VIN0",
                    "NCT6687D.VIN1",
                    "NCT6687D.VIN2",
                    "NCT6687D.VIN3",
                    "NCT6687D.VIN4",
                    "NCT6687D.VIN8",
                    "NCT6687D.VIN9",
                    "NCT6687D.VIN11",
                    "NCT6687D.VIN12",
                    "NCT6687D.VIN13",
                },
                mapped.Select(reading => reading.SensorID).ToArray());

            Assert.IsFalse(mapped.Any(reading => reading.Name.StartsWith("VIN", StringComparison.Ordinal)));

            Assert.AreEqual("VTT" , mapped.Single(reading => reading.SensorID == "NCT6687D.VIN9").Name );
            Assert.AreEqual("3VSB", mapped.Single(reading => reading.SensorID == "NCT6687D.VIN11").Name);
            Assert.AreEqual("AVSB", mapped.Single(reading => reading.SensorID == "NCT6687D.VIN12").Name);
            Assert.AreEqual("VBAT", mapped.Single(reading => reading.SensorID == "NCT6687D.VIN13").Name);
        }

        /// <summary>
        /// Verifies that MSI Z790 godlike max profile publishes all reported voltage channels.
        /// </summary>
        [TestMethod]
        public void MsiZ790GodlikeMaxProfilePublishesAllReportedVoltageChannels()
        {
            // Arrange
            var profile = new MsiMegZ790Godlike();

            var readings = CreateVoltageReadings("NCT6687D.VIN", 14)
                .Concat(CreateVoltageReadings("NCT6687D.V", 6))
                .ToArray();

            // Act
            var mapped = profile.Apply(
                new MainboardIdentity("Micro-Star International Co., Ltd.", "MEG Z790 GODLIKE MAX (MS-7D85)"),
                CreateChip(MainboardChipVendor.NuvotonWinbond, MainboardChipModel.NuvotonNCT6687D),
                readings);

            // Assert
            CollectionAssert.AreEquivalent(
                new[]
                {
                    "NCT6687D.VIN0",
                    "NCT6687D.VIN1",
                    "NCT6687D.VIN2",
                    "NCT6687D.VIN3",
                    "NCT6687D.VIN4",
                    "NCT6687D.VIN5",
                    "NCT6687D.VIN6",
                    "NCT6687D.VIN7",
                    "NCT6687D.VIN8",
                    "NCT6687D.VIN9",
                    "NCT6687D.VIN10",
                    "NCT6687D.VIN11",
                    "NCT6687D.VIN12",
                    "NCT6687D.VIN13",
                    "NCT6687D.V0",
                    "NCT6687D.V1",
                    "NCT6687D.V2",
                },
                mapped.Select(reading => reading.SensorID).ToArray());

            Assert.AreEqual("Vcore", mapped.Single(reading => reading.SensorID == "NCT6687D.VIN2").Name );
            Assert.AreEqual("VTT"  , mapped.Single(reading => reading.SensorID == "NCT6687D.VIN9").Name );
            Assert.AreEqual("VREF" , mapped.Single(reading => reading.SensorID == "NCT6687D.VIN10").Name);
            Assert.AreEqual("3VSB" , mapped.Single(reading => reading.SensorID == "NCT6687D.VIN11").Name);
            Assert.AreEqual("AVSB" , mapped.Single(reading => reading.SensorID == "NCT6687D.VIN12").Name);
            Assert.AreEqual("VBAT" , mapped.Single(reading => reading.SensorID == "NCT6687D.VIN13").Name);

            Assert.IsFalse(mapped.Any(reading => reading.SensorID == "NCT6687D.V3"));
        }

        /// <summary>
        /// Verifies that MSI Z790 godlike max profile uses reported fan names.
        /// </summary>
        [TestMethod]
        public void MsiZ790GodlikeMaxProfileUsesReportedFanNames()
        {
            // Arrange
            var profile = new MsiMegZ790Godlike();

            // Act
            var mapped = profile.Apply(
                new MainboardIdentity("Micro-Star International Co., Ltd.", "MEG Z790 GODLIKE MAX (MS-7D85)"),
                CreateChip(MainboardChipVendor.NuvotonWinbond, MainboardChipModel.NuvotonNCT6687D),
                new[]
                {
                    CreateFanReading("NCT6687D.FAN1"),
                    CreateFanReading("NCT6687D.FAN3"),
                    CreateFanReading("NCT6687D.FAN4"),
                    CreateFanReading("NCT6687D.FAN5"),
                    CreateFanReading("NCT6687D.FAN6"),
                });

            // Assert
            CollectionAssert.AreEqual(
                new[]
                {
                    "NCT6687D.FAN1",
                    "NCT6687D.FAN3",
                    "NCT6687D.FAN4",
                    "NCT6687D.FAN5",
                    "NCT6687D.FAN6",
                },
                mapped.Select(reading => reading.SensorID).ToArray());
            CollectionAssert.AreEqual(
                new[] { "CPU", "System 1", "System 2", "System 3", "System 4" },
                mapped.Select(reading => reading.Name).ToArray());
        }

        /// <summary>
        /// Verifies that MSI B550M Pro-VDH WiFi exposes PCH, VCCIO2 and the sixth system fan.
        /// </summary>
        [TestMethod]
        public void MsiB550MProVdhWifiMapsPchVccio2AndSixthSystemFan()
        {
            // Act
            var mapped = ApplyMsiNct6687DProfile(
                new MsiB550MProVdhWifi(),
                "B550M PRO-VDH WIFI (MS-7D38)",
                CreateTemperatureReading("NCT6687D.TEMP4"),
                CreateTemperatureReading("NCT6687D.TEMP6"),
                CreateVoltageReading("NCT6687D.VIN1"),
                CreateVoltageReading("NCT6687D.VIN3"),
                CreateVoltageReading("NCT6687D.V0"),
                CreateFanReading("NCT6687D.FAN8"));

            // Assert
            CollectionAssert.AreEqual(
                new[]
                {
                    "NCT6687D.TEMP4",
                    "NCT6687D.VIN1",
                    "NCT6687D.FAN8",
                },
                mapped.Select(reading => reading.SensorID).ToArray());

            Assert.AreEqual("PCH"          , mapped[0].Name);
            Assert.AreEqual("VCCIO2"       , mapped[1].Name);
            Assert.AreEqual("System Fan #6", mapped[2].Name);
        }

        /// <summary>
        /// Verifies that MSI B860M profiles map the CPU, pump and system fans.
        /// </summary>
        [TestMethod]
        public void MsiB860MProfilesMapCpuPumpAndSystemFans()
        {
            // Arrange
            var b860McEx = ApplyMsiNct6687DProfile(
                new MsiProB860MCEx(),
                "PRO B860M-C EX (MS-7E35)",
                CreateFanReading("NCT6687D.FAN1"),
                CreateFanReading("NCT6687D.FAN2"),
                CreateFanReading("NCT6687D.FAN3"),
                CreateFanReading("NCT6687D.FAN11"),
                CreateFanReading("NCT6687D.FAN12"));

            // Act
            var b860Mb = ApplyMsiNct6687DProfile(
                new MsiProB860MBWifiProB860MB(),
                "PRO B860M-B WIFI (MS-7E45)",
                CreateFanReading("NCT6687D.FAN1"),
                CreateFanReading("NCT6687D.FAN2"),
                CreateFanReading("NCT6687D.FAN3"),
                CreateFanReading("NCT6687D.FAN11"),
                CreateFanReading("NCT6687D.FAN12"));

            // Assert
            AssertMsiProB860MFanLayout(b860McEx);
            AssertMsiProB860MFanLayout(b860Mb);
        }

        /// <summary>
        /// Verifies that MSI X570 MEG NCT6797 maps board sensors and the chipset fan.
        /// </summary>
        [TestMethod]
        public void MsiX570MegNct6797ProfileMapsBoardSensorsAndChipsetFan()
        {
            // Act
            var mapped = ApplyMsiNct6797DProfile(
                new MsiMegX570AceMegX570Unify(),
                "MEG X570 ACE (MS-7C35)",
                CreateTemperatureReading("NCT6795D.TEMP0"),
                CreateTemperatureReading("NCT6795D.TEMP1"),
                CreateTemperatureReading("NCT6795D.TEMP2"),
                CreateTemperatureReading("NCT6795D.TEMP4"),
                CreateTemperatureReading("NCT6795D.TEMP6"),
                CreateTemperatureReading("NCT6795D.TEMP11"),
                CreateVoltageReading("NCT6795D.VIN0"),
                CreateVoltageReading("NCT6795D.VIN1"),
                CreateVoltageReading("NCT6795D.VIN4"),
                CreateVoltageReading("NCT6795D.VIN9"),
                CreateVoltageReading("NCT6795D.VIN10"),
                CreateVoltageReading("NCT6795D.VIN12"),
                CreateVoltageReading("NCT6795D.VIN13"),
                CreateFanReading("NCT6795D.FAN1"),
                CreateFanReading("NCT6795D.FAN2"),
                CreateFanReading("NCT6795D.FAN7"),
                CreateFanReading("NCT6795D.FAN8"));

            // Assert
            CollectionAssert.AreEqual(
                new[]
                {
                    "NCT6795D.TEMP0",
                    "NCT6795D.TEMP2",
                    "NCT6795D.TEMP4",
                    "NCT6795D.TEMP11",
                    "NCT6795D.VIN0",
                    "NCT6795D.VIN1",
                    "NCT6795D.VIN4",
                    "NCT6795D.VIN10",
                    "NCT6795D.VIN12",
                    "NCT6795D.VIN13",
                    "NCT6795D.FAN1",
                    "NCT6795D.FAN2",
                    "NCT6795D.FAN7",
                },
                mapped.Select(reading => reading.SensorID).ToArray());

            Assert.AreEqual("System" , mapped.Single(reading => reading.SensorID == "NCT6795D.TEMP0").Name );
            Assert.AreEqual("VR MOS" , mapped.Single(reading => reading.SensorID == "NCT6795D.TEMP2").Name );
            Assert.AreEqual("Chipset", mapped.Single(reading => reading.SensorID == "NCT6795D.TEMP4").Name );
            Assert.AreEqual("CPU"    , mapped.Single(reading => reading.SensorID == "NCT6795D.TEMP11").Name);
            Assert.AreEqual(5.0 , mapped.Single(reading => reading.SensorID == "NCT6795D.VIN1").Value.Value , 0.0001);
            Assert.AreEqual(12.0, mapped.Single(reading => reading.SensorID == "NCT6795D.VIN4").Value.Value , 0.0001);
            Assert.AreEqual(2.0 , mapped.Single(reading => reading.SensorID == "NCT6795D.VIN13").Value.Value, 0.0001);
            Assert.AreEqual("PUMP"       , mapped.Single(reading => reading.SensorID == "NCT6795D.FAN1").Name);
            Assert.AreEqual("CPU Fan"    , mapped.Single(reading => reading.SensorID == "NCT6795D.FAN2").Name);
            Assert.AreEqual("Chipset Fan", mapped.Single(reading => reading.SensorID == "NCT6795D.FAN7").Name);
        }

        /// <summary>
        /// Verifies that MSI X570S NCT6797 maps the supported base sensors.
        /// </summary>
        [TestMethod]
        public void MsiX570SNct6797ProfileMapsBaseSensors()
        {
            // Act
            var mapped = ApplyMsiNct6797DProfile(
                new MsiMagX570STomahawkMaxWifi(),
                "MAG X570S TOMAHAWK MAX WIFI (MS-7D54)",
                CreateTemperatureReading("NCT6795D.TEMP0"),
                CreateTemperatureReading("NCT6795D.TEMP1"),
                CreateTemperatureReading("NCT6795D.TEMP2"),
                CreateTemperatureReading("NCT6795D.TEMP4"),
                CreateVoltageReading("NCT6795D.VIN1"),
                CreateVoltageReading("NCT6795D.VIN4"),
                CreateFanReading("NCT6795D.FAN1"),
                CreateFanReading("NCT6795D.FAN6"),
                CreateFanReading("NCT6795D.FAN7"));

            // Assert
            CollectionAssert.AreEqual(
                new[]
                {
                    "NCT6795D.TEMP0",
                    "NCT6795D.TEMP1",
                    "NCT6795D.TEMP2",
                    "NCT6795D.VIN1",
                    "NCT6795D.VIN4",
                    "NCT6795D.FAN1",
                    "NCT6795D.FAN6",
                },
                mapped.Select(reading => reading.SensorID).ToArray());

            Assert.AreEqual("System"       , mapped[0].Name);
            Assert.AreEqual("CPU"          , mapped[1].Name);
            Assert.AreEqual("VR MOS"       , mapped[2].Name);
            Assert.AreEqual("+5V"          , mapped[3].Name);
            Assert.AreEqual("+12V"         , mapped[4].Name);
            Assert.AreEqual("PUMP"         , mapped[5].Name);
            Assert.AreEqual("System Fan #4", mapped[6].Name);
        }

        /// <summary>
        /// Verifies that MSI B460 NCT6797 profiles map Pro-VDH and Mortar sensors.
        /// </summary>
        [TestMethod]
        public void MsiB460Nct6797ProfilesMapProVdhAndMortarSensors()
        {
            // Act and assert
            AssertMsiB460Nct6797ReferenceMapping(new MsiB460MProVdh(), "B460M PRO-VDH (MS-7C59)");

            AssertMsiB460Nct6797ReferenceMapping(new MsiMagB460MMortar(), "MAG B460M MORTAR (MS-7C60)");
        }

        /// <summary>
        /// Verifies that MSI Intel 300-series NCT6797 profiles map their board sensors.
        /// </summary>
        [TestMethod]
        public void MsiIntel300Nct6797ProfilesMapBoardSensors()
        {
            // Act and assert
            AssertMsiIntel300Nct6797SensorMapping(new MsiIntel300SeriesNct679xBoardProfile(), "Z390");

            AssertMsiIntel300Nct6797SensorMapping(
                new MsiMpgZ390GamingEdgeAcMpgZ390GamingProCarbonNct679x(),
                "MPG Z390 GAMING EDGE AC (MS-7B17)");

            AssertMsiIntel300Nct6797SensorMapping(new MsiB360MProVdhNct679x(), "B360M PRO-VDH (MS-7B24)");
        }

        /// <summary>
        /// Verifies the fan order for MSI Z370 boards. It also checks the GODLIKE temperature labels and CPU voltage scaling.
        /// </summary>
        [TestMethod]
        public void MsiZ370Nct6795ProfilesMapBoardSpecificSensors()
        {
            // Act and assert
            AssertMsiZ370Nct6795FanOrderMapping(
                new MsiIntelZ370Nct679xBoardProfile(),
                "Z370 SLI PLUS",
                "System Fan #1",
                "System Fan #2",
                "System Fan #3",
                "System Fan #4");

            AssertMsiZ370Nct6795FanOrderMapping(
                new MsiZ370PcPro(),
                "Z370 PC PRO (MS-7B49)",
                "System Fan #3",
                "System Fan #2",
                "System Fan #4",
                "System Fan #1");

            // Act
            var godlike = ApplySupportedMsiNct6795DProfile(
                new MsiZ370Godlike(),
                "Z370 GODLIKE (MS-7A98)",
                CreateTemperatureReading("NCT6795D.TEMP0"),
                CreateTemperatureReading("NCT6795D.TEMP1"),
                CreateTemperatureReading("NCT6795D.TEMP2"),
                CreateTemperatureReading("NCT6795D.TEMP3"),
                CreateTemperatureReading("NCT6795D.TEMP4"),
                CreateTemperatureReading("NCT6795D.TEMP7"),
                CreateTemperatureReading("NCT6795D.TEMP8"),
                CreateVoltageReading("NCT6795D.VIN0"),
                CreateVoltageReading("NCT6795D.VIN1"),
                CreateVoltageReading("NCT6795D.VIN4"),
                CreateVoltageReading("NCT6795D.VIN6"),
                CreateVoltageReading("NCT6795D.VIN12"),
                CreateVoltageReading("NCT6795D.VIN13"),
                CreateFanReading("NCT6795D.FAN1"),
                CreateFanReading("NCT6795D.FAN2"),
                CreateFanReading("NCT6795D.FAN3"),
                CreateFanReading("NCT6795D.FAN4"),
                CreateFanReading("NCT6795D.FAN5"),
                CreateFanReading("NCT6795D.FAN6"),
                CreateFanReading("NCT6795D.FAN7"));

            // Assert
            CollectionAssert.AreEqual(
                new[]
                {
                    "NCT6795D.TEMP0",
                    "NCT6795D.TEMP1",
                    "NCT6795D.TEMP2",
                    "NCT6795D.TEMP3",
                    "NCT6795D.TEMP4",
                    "NCT6795D.TEMP7",
                    "NCT6795D.VIN0",
                    "NCT6795D.VIN1",
                    "NCT6795D.VIN4",
                    "NCT6795D.VIN12",
                    "NCT6795D.VIN13",
                    "NCT6795D.FAN1",
                    "NCT6795D.FAN2",
                    "NCT6795D.FAN3",
                    "NCT6795D.FAN4",
                    "NCT6795D.FAN5",
                    "NCT6795D.FAN6",
                },
                godlike.Select(reading => reading.SensorID).ToArray());

            Assert.AreEqual("System" , godlike.Single(reading => reading.SensorID == "NCT6795D.TEMP0").Name);
            Assert.AreEqual("MOS"    , godlike.Single(reading => reading.SensorID == "NCT6795D.TEMP1").Name);
            Assert.AreEqual("T SEN 1", godlike.Single(reading => reading.SensorID == "NCT6795D.TEMP2").Name);
            Assert.AreEqual("T SEN 2", godlike.Single(reading => reading.SensorID == "NCT6795D.TEMP3").Name);
            Assert.AreEqual("T SEN 3", godlike.Single(reading => reading.SensorID == "NCT6795D.TEMP4").Name);
            Assert.AreEqual("CPU"    , godlike.Single(reading => reading.SensorID == "NCT6795D.TEMP7").Name);
            Assert.AreEqual(1.2 , godlike.Single(reading => reading.SensorID == "NCT6795D.VIN0").Value.Value, 0.0001);
            Assert.AreEqual(5.0 , godlike.Single(reading => reading.SensorID == "NCT6795D.VIN1").Value.Value, 0.0001);
            Assert.AreEqual(12.0, godlike.Single(reading => reading.SensorID == "NCT6795D.VIN4").Value.Value, 0.0001);
            Assert.AreEqual("PCH" , godlike.Single(reading => reading.SensorID == "NCT6795D.VIN12").Name);
            Assert.AreEqual("DIMM", godlike.Single(reading => reading.SensorID == "NCT6795D.VIN13").Name);
            Assert.AreEqual(2.0, godlike.Single(reading => reading.SensorID == "NCT6795D.VIN13").Value.Value, 0.0001);
            Assert.AreEqual("PUMPFAN"      , godlike.Single(reading => reading.SensorID == "NCT6795D.FAN1").Name);
            Assert.AreEqual("CPU Fan"      , godlike.Single(reading => reading.SensorID == "NCT6795D.FAN2").Name);
            Assert.AreEqual("System Fan #4", godlike.Single(reading => reading.SensorID == "NCT6795D.FAN6").Name);
        }

        /// <summary>
        /// Verifies that MSI X399 NCT6795 profiles map their board sensors.
        /// </summary>
        [TestMethod]
        public void MsiX399Nct6795ProfilesMapBoardSensors()
        {
            // Act and assert
            AssertMsiX399Nct6795SensorMapping(new MsiX399Series(), "X399");

            AssertMsiX399Nct6795SensorMapping(new MsiX399GamingProCarbonAc(), "X399 GAMING PRO CARBON AC");

            AssertMsiX399Nct6795SensorMapping(new MsiX399SliPlus(), "X399 SLI PLUS");
        }

        /// <summary>
        /// Verifies that MSI MEG X399 NCT6797 maps its board sensors.
        /// </summary>
        [TestMethod]
        public void MsiMegX399Nct6797ProfileMapsBoardSensors()
        {
            // Act
            var mapped = ApplySupportedMsiNct6797DProfile(
                new MsiMegX399(),
                "MEG X399",
                CreateTemperatureReading("NCT6795D.TEMP0"),
                CreateTemperatureReading("NCT6795D.TEMP1"),
                CreateTemperatureReading("NCT6795D.TEMP2"),
                CreateTemperatureReading("NCT6795D.TEMP4"),
                CreateTemperatureReading("NCT6795D.TEMP5"),
                CreateVoltageReading("NCT6795D.VIN0"),
                CreateVoltageReading("NCT6795D.VIN1"),
                CreateVoltageReading("NCT6795D.VIN4"),
                CreateVoltageReading("NCT6795D.VIN10"),
                CreateVoltageReading("NCT6795D.VIN12"),
                CreateVoltageReading("NCT6795D.VIN13"),
                CreateVoltageReading("NCT6795D.VIN9"),
                CreateFanReading("NCT6795D.FAN1"),
                CreateFanReading("NCT6795D.FAN2"),
                CreateFanReading("NCT6795D.FAN7"),
                CreateFanReading("NCT6795D.FAN8"));

            // Assert
            CollectionAssert.AreEqual(
                new[]
                {
                    "NCT6795D.TEMP0",
                    "NCT6795D.TEMP1",
                    "NCT6795D.TEMP2",
                    "NCT6795D.TEMP4",
                    "NCT6795D.VIN0",
                    "NCT6795D.VIN1",
                    "NCT6795D.VIN4",
                    "NCT6795D.VIN10",
                    "NCT6795D.VIN12",
                    "NCT6795D.VIN13",
                    "NCT6795D.FAN1",
                    "NCT6795D.FAN2",
                    "NCT6795D.FAN7",
                },
                mapped.Select(reading => reading.SensorID).ToArray());

            Assert.AreEqual("System"     , mapped.Single(reading => reading.SensorID == "NCT6795D.TEMP0").Name);
            Assert.AreEqual("CPU"        , mapped.Single(reading => reading.SensorID == "NCT6795D.TEMP1").Name);
            Assert.AreEqual("VR MOS"     , mapped.Single(reading => reading.SensorID == "NCT6795D.TEMP2").Name);
            Assert.AreEqual("PCH"        , mapped.Single(reading => reading.SensorID == "NCT6795D.TEMP4").Name);
            Assert.AreEqual("DRAM CH_C/D", mapped.Single(reading => reading.SensorID == "NCT6795D.VIN10").Name);
            Assert.AreEqual(2.0, mapped.Single(reading => reading.SensorID == "NCT6795D.VIN10").Value.Value, 0.0001);
            Assert.AreEqual("VDD_SOC"    , mapped.Single(reading => reading.SensorID == "NCT6795D.VIN12").Name);
            Assert.AreEqual("DRAM CH_A/B", mapped.Single(reading => reading.SensorID == "NCT6795D.VIN13").Name);
            Assert.AreEqual(2.0, mapped.Single(reading => reading.SensorID == "NCT6795D.VIN13").Value.Value, 0.0001);
            Assert.AreEqual("PUMP"         , mapped.Single(reading => reading.SensorID == "NCT6795D.FAN1").Name);
            Assert.AreEqual("System Fan #5", mapped.Single(reading => reading.SensorID == "NCT6795D.FAN7").Name);
        }

        /// <summary>
        /// Verifies the fan order for selected MSI B450 boards with an NCT6797 chip.
        /// </summary>
        [TestMethod]
        public void MsiB450Nct6797ProfilesMapBoardSpecificFans()
        {
            // Act and assert
            AssertMsiB450Nct6797FanOrderMapping(
                new MsiAmd400SeriesNct679xBoardProfile(),
                "B450 TOMAHAWK MAX (MS-7C02)",
                "System Fan #3",
                "System Fan #4");

            AssertMsiB450Nct6797FanOrderMapping(
                new MsiB450AProB450GamingPlusB550GamingGen3Nct679x(),
                "B450-A PRO (MS-7B86)",
                "System Fan #3",
                "System Fan #4");

            AssertMsiB450Nct6797FanOrderMapping(
                new MsiB450GamingProCarbonAc(),
                "B450 GAMING PRO CARBON AC (MS-7B85)",
                "System Fan #4",
                "System Fan #3");
        }

        /// <summary>
        /// Verifies that MSI X470 NCT6795 applies the DIMM voltage multiplier.
        /// </summary>
        [TestMethod]
        public void MsiX470Nct6795ProfileScalesDimmVoltage()
        {
            // Act
            var mapped = ApplySupportedMsiNct6795DProfile(
                new MsiX470GamingM7Ac(),
                "X470 GAMING M7 AC (MS-7B77)",
                CreateVoltageReading("NCT6795D.VIN13"));

            // Assert
            Assert.AreEqual(1     , mapped.Length );
            Assert.AreEqual("DIMM", mapped[0].Name);
            Assert.AreEqual(2.0, mapped[0].Value.Value, 0.0001);
        }

        /// <summary>
        /// Verifies that MSI X570S NCT6687 profiles expose board-specific voltage channels.
        /// </summary>
        [TestMethod]
        public void MsiX570SNct6687ProfilesUseBoardSpecificVoltageVisibility()
        {
            // Act and assert
            AssertMsiX570SNct6687ReferenceMapping(new MsiMegX570SAceMax(), "MEG X570S ACE MAX (MS-7D50)", "CPU VDDP", true);

            AssertMsiX570SNct6687ReferenceMapping(
                new MsiMegX570SUnifyXMax(),
                "MEG X570S UNIFY-X MAX (MS-7D51)",
                "Chipset SoC",
                true);

            AssertMsiX570SNct6687ReferenceMapping(
                new MsiMpgX570SCarbonMaxWifi(),
                "MPG X570S CARBON MAX WIFI (MS-7D52)",
                "CPU VDDP",
                true);

            AssertMsiX570SNct6687ReferenceMapping(
                new MsiMpgX570SEdgeMaxWifi(),
                "MPG X570S EDGE MAX WIFI (MS-7D53)",
                "Chipset SoC",
                true);

            AssertMsiX570SNct6687ReferenceMapping(new Msi7D55(), "MS-7D55", "CPU VDDP", false);
        }

        /// <summary>
        /// Verifies the mapped sensors on MSI B550, A520 and B560 boards.
        /// </summary>
        [TestMethod]
        public void MsiB550A520AndB560Nct6687ProfilesMapBoardSpecificSensors()
        {
            // Act and assert
            AssertMsiB550Nct6687DramAndFanMappings(new MsiMagB550MMortar(), "MAG B550M MORTAR (MS-7C90)", false);

            AssertMsiB550Nct6687DramAndFanMappings(new MsiB550APro(), "B550-A PRO (MS-7C56)", true);

            AssertMsiB550MBazookaNct6687Mappings(new MsiMagB550MBazooka(), "MAG B550M BAZOOKA (MS-7C92)");

            AssertMsiB550Nct6687DramAndFanMappings(
                new MsiB560IGamingEdgeWifi(),
                "B560I GAMING EDGE WIFI (MS-7D13)",
                false);

            AssertMsiA520MNct6687Mappings(new MsiA520MVectorWifi(), "A520M VECTOR WIFI (MS-7D14)");
        }

        /// <summary>
        /// Verifies channel visibility for selected MSI X670, B650, A620, Z890 and B850 boards.
        /// </summary>
        [TestMethod]
        public void MsiX670B650A620Z890AndB850Nct6687ProfilesMapBoardSpecificSensors()
        {
            // Act and assert
            AssertMsiProAndTomahawkX670Nct6687Mappings(new MsiProX670PWifi(), "PRO X670-P WIFI (MS-7D67)");

            AssertMsiProAndTomahawkX670Nct6687Mappings(
                new MsiMagX670ETomahawkWifi(),
                "MAG X670E TOMAHAWK WIFI (MS-7E12)");

            AssertMsiProAndTomahawkX670Nct6687Mappings(new MsiX670EGamingPlusWifi(), "X670E GAMING PLUS WIFI (MS-7E16)");

            AssertMsiMegAndCarbonX670ENct6687Mappings(new MsiMegX670EAce(), "MEG X670E ACE (MS-7D68)");

            AssertMsiAm5MainstreamNct6687Mappings(new MsiB650MGamingWifiB650MBomberWifi(), "B650M GAMING WIFI (MS-7E30)");

            AssertMsiAm5MainstreamNct6687Mappings(new MsiProA620AMGEvoWifi(), "PRO A620AM-G EVO WIFI (MS-7E96)");

            AssertMsiAm5MainstreamNct6687Mappings(new MsiProZ890PWifi(), "PRO Z890-P WIFI (MS-7E34)");

            AssertMsiAm5MainstreamNct6687Mappings(new MsiB850GamingPlusWifi(), "B850 GAMING PLUS WIFI (MS-7E74)");
        }

        /// <summary>
        /// Verifies that MSI X870 and B850 NCT6687 profiles expose board-specific sensors.
        /// </summary>
        [TestMethod]
        public void MsiX870AndB850Nct6687ProfilesUseBoardSpecificSensorVisibility()
        {
            // Act and assert
            AssertMsiX870EGodlikeNct6687Mappings(new MsiMegX870EGodlike(), "MEG X870E GODLIKE (MS-7E48)");

            AssertMsiX870EAceAndUnifyNct6687Mappings(new MsiMegX870EUnifyXMax(), "MEG X870E UNIFY-X MAX (MS-7E73)");

            AssertMsiX870EAceAndUnifyNct6687Mappings(new MsiMegX870EAceMax(), "MEG X870E ACE MAX (MS-7E85)");

            AssertMsiX870ECarbonNct6687Mappings(new MsiMpgX870ECarbonWifi(), "MPG X870E CARBON WIFI (MS-7E49)");

            AssertMsiAmd800MainstreamNct6687Mappings(new Msi7E91(), "MS-7E91");

            AssertMsiAmd800MainstreamNct6687Mappings(new MsiMagX870ETomahawkWifi(), "MAG X870E TOMAHAWK WIFI (MS-7E59)");

            AssertMsiAmd800MainstreamNct6687Mappings(new MsiB850GamingPlusWifiPz(), "B850 GAMING PLUS WIFI PZ (MS-7E75)");
        }

        /// <summary>
        /// Verifies that MSI Z690 godlike and ace expose unscaled reference water flow.
        /// </summary>
        [TestMethod]
        public void MsiZ690GodlikeAndAceExposeUnscaledReferenceWaterFlow()
        {
            // Arrange
            var godlike = ApplyMsiNct6687DProfile(
                    new MsiMegZ690Godlike(),
                    "MEG Z690 GODLIKE (MS-7D26)",
                    CreateFlowReading("NCT6687D.FLOW1"))
                .Single();

            // Act
            var ace = ApplyMsiNct6687DProfile(new MsiMegZ690Ace(), "MEG Z690 ACE (MS-7D27)", CreateFlowReading("NCT6687D.FLOW1"))
                .Single();

            // Assert
            Assert.AreEqual("Water Flow", godlike.Name);
            Assert.AreEqual(40.0, godlike.Value.Value, 0.0001);
            Assert.AreEqual("Water Flow", ace.Name);
            Assert.AreEqual(40.0, ace.Value.Value, 0.0001);
        }

        /// <summary>
        /// Verifies that MSI Z690 unify applies reference water flow quarter multiplier.
        /// </summary>
        [TestMethod]
        public void MsiZ690UnifyAppliesReferenceWaterFlowQuarterMultiplier()
        {
            // Act
            var mapped = ApplyMsiNct6687DProfile(
                    new MsiMegZ690Unify(),
                    "MEG Z690 UNIFY (MS-7D28)",
                    CreateFlowReading("NCT6687D.FLOW1"))
                .Single();

            // Assert
            Assert.AreEqual("Water Flow", mapped.Name);
            Assert.AreEqual(10.0, mapped.Value.Value, 0.0001);
        }

        /// <summary>
        /// Verifies that generic Nuvoton profiles keep provider supported channels.
        /// </summary>
        [TestMethod]
        public void GenericNuvotonProfilesKeepProviderSupportedChannels()
        {
            // Arrange
            var nct67xxProfile = new AsusRogCrosshairNct67xxBoardProfile();

            var nct67xxMapped = nct67xxProfile.Apply(
                new MainboardIdentity("ASUSTeK COMPUTER INC.", "ROG CROSSHAIR VIII HERO"),
                CreateChip(MainboardChipVendor.NuvotonWinbond, MainboardChipModel.NuvotonNCT6798D),
                new[] { CreateVoltageReading("NCT6795D.VIN21") });

            var nct668xProfile = new AcerPredatorNct668xBoardProfile();

            // Act
            var nct668xMapped = nct668xProfile.Apply(
                new MainboardIdentity("Acer", "Predator"),
                CreateChip(MainboardChipVendor.NuvotonWinbond, MainboardChipModel.NuvotonNCT6687D),
                new[] { CreateVoltageReading("NCT6687D.VIN13") });

            // Assert
            Assert.AreEqual(1, nct67xxMapped.Count);
            Assert.AreEqual(1, nct668xMapped.Count);
        }

        /// <summary>
        /// Verifies that exact Nuvoton NCT67xx profile publishes mapped extended fan channels.
        /// </summary>
        [TestMethod]
        public void ExactNuvotonNct67xxProfilePublishesMappedExtendedFanChannels()
        {
            // Arrange
            var profile = new AsrockZ170Pro4();

            // Act
            var mapped = profile.Apply(
                new MainboardIdentity("ASRock", "Z170 Pro4"),
                CreateChip(MainboardChipVendor.NuvotonWinbond, MainboardChipModel.NuvotonNCT6795D),
                new[]
                {
                    CreateFanReading("NCT6795D.FAN8"),
                    CreateFanReading("NCT6795D.FAN9"),
                });

            // Assert
            CollectionAssert.AreEqual(
                new[]
                {
                    "NCT6795D.FAN8",
                    "NCT6795D.FAN9",
                },
                mapped.Select(reading => reading.SensorID).ToArray());

            Assert.AreEqual("Fan #8", mapped[0].Name);
            Assert.AreEqual("Fan #9", mapped[1].Name);
        }

        /// <summary>
        /// Verifies that exact Nuvoton product profile keeps mapped NCT668x extended channels.
        /// </summary>
        [TestMethod]
        public void ExactNuvotonProductProfileKeepsMappedNct668xExtendedChannels()
        {
            // Arrange
            var profile = new GigabyteB650AorusProAx();

            // Act
            var mapped = profile.Apply(
                new MainboardIdentity("GIGABYTE", "B650 AORUS PRO AX"),
                CreateChip(MainboardChipVendor.NuvotonWinbond, MainboardChipModel.NuvotonNCT6687D),
                new[]
                {
                    CreateTemperatureReading("NCT6687D.TEMP11"),
                    CreateVoltageReading("NCT6687D.VIN0"),
                    CreateVoltageReading("NCT6687D.VIN13"),
                    CreateVoltageReading("NCT6687D.V5"),
                });

            // Assert
            CollectionAssert.AreEqual(
                new[]
                {
                    "NCT6687D.TEMP11",
                    "NCT6687D.VIN0",
                    "NCT6687D.VIN13",
                },
                mapped.Select(reading => reading.SensorID).ToArray());

            Assert.AreEqual("Temperature #11", mapped[0].Name);
            Assert.AreEqual("+12V"           , mapped[1].Name);
            Assert.AreEqual("VIN13"          , mapped[2].Name);
        }

        /// <summary>
        /// Verifies that ASUS exact profile supports NCT66AND filters unmapped channels.
        /// </summary>
        [TestMethod]
        public void AsusExactProfileSupportsNct668xAndFiltersUnmappedChannels()
        {
            // Arrange
            var profile   = new AsusRogStrixX870E();
            var mainboard = new MainboardIdentity("ASUSTeK COMPUTER INC.", "ROG STRIX X870E-E GAMING WIFI");

            var chip = CreateChip(MainboardChipVendor.NuvotonWinbond, MainboardChipModel.NuvotonNCT6687D);

            // Act
            var mapped = profile.Apply(
                mainboard,
                chip,
                new[]
                {
                    CreateFanReading("NCT6687D.FAN9"),
                    CreateVoltageReading("NCT6687D.VIN13"),
                });

            // Assert
            Assert.IsTrue(profile.Supports(mainboard, chip));

            CollectionAssert.AreEqual(
                new[]
                {
                    "NCT6687D.FAN9",
                    "NCT6687D.VIN13",
                },
                mapped.Select(reading => reading.SensorID).ToArray());

            Assert.AreEqual("Extension Fan #1", mapped[0].Name);
            Assert.AreEqual("VIN13"           , mapped[1].Name);
        }

        /// <summary>
        /// Verifies that ASUS exact profile selection prefers longer product name.
        /// </summary>
        [TestMethod]
        public void AsusExactProfileSelectionPrefersLongerProductName()
        {
            // Act and assert
            Assert.IsTrue(new AsusZ97ProGamer().SelectionScore > new AsusZ97Pro().SelectionScore);
            Assert.IsTrue(new AsusZ97KUsb31().SelectionScore > new AsusZ97K().SelectionScore);
            Assert.IsTrue(new AsusRogMaximusViiFormula().SelectionScore > new AsusRogMaximusVii().SelectionScore);
        }

        /// <summary>
        /// Verifies the five fan channels on selected ASUS P67, H67 and Z68 boards.
        /// </summary>
        [TestMethod]
        public void AsusIntel6SeriesNct6776FProfilesMapFiveFanChannels()
        {
            // Act and assert
            AssertAsusNct6776FiveFanProfile(new AsusP8p67(), "P8P67", "Power", "CPU OPT");

            AssertAsusNct6776FiveFanProfile(new AsusRogMaximusIv(), "MAXIMUS IV FORMULA", "Power", "Chassis3");

            AssertAsusNct6776FiveFanProfile(new AsusP8h67(), "P8H67-M PRO", "Power", "Chassis3");

            AssertAsusNct6776FiveFanProfile(new AsusTufSabertoothP67(), "SABERTOOTH P67", "Power", "Chassis3");

            AssertAsusNct6776FiveFanProfile(new AsusRogMaximusIvExtremeZ(), "MAXIMUS IV EXTREME-Z", "Power", "Chassis3");

            AssertAsusNct6776FiveFanProfile(new AsusRogMaximusIvGeneZ(), "MAXIMUS IV GENE-Z", "CPU Fan OPT", "Chassis3");
        }

        /// <summary>
        /// Verifies that ASUS Rampage IV NCT6776F maps its board sensors.
        /// </summary>
        [TestMethod]
        public void AsusRampageIvNct6776FMapsBoardSensors()
        {
            // Act
            var mapped = ApplySupportedAsusNct6776FProfile(
                new AsusRogRampageIv(),
                "RAMPAGE IV FORMULA",
                CreateTemperatureReading("NCT6795D.TEMP0"),
                CreateTemperatureReading("NCT6795D.TEMP1"),
                CreateTemperatureReading("NCT6795D.TEMP7"),
                CreateTemperatureReading("NCT6795D.TEMP8"),
                CreateVoltageReading("NCT6795D.VIN0"),
                CreateVoltageReading("NCT6795D.VIN1"),
                CreateVoltageReading("NCT6795D.VIN4"),
                CreateVoltageReading("NCT6795D.VIN5"),
                CreateFanReading("NCT6795D.FAN1"),
                CreateFanReading("NCT6795D.FAN2"),
                CreateFanReading("NCT6795D.FAN3"),
                CreateFanReading("NCT6795D.FAN4"));

            // Assert
            CollectionAssert.AreEqual(
                new[]
                {
                    "NCT6795D.TEMP0",
                    "NCT6795D.TEMP7",
                    "NCT6795D.VIN0",
                    "NCT6795D.VIN1",
                    "NCT6795D.VIN4",
                    "NCT6795D.FAN1",
                    "NCT6795D.FAN2",
                    "NCT6795D.FAN3",
                },
                mapped.Select(reading => reading.SensorID).ToArray());

            AssertAsusLegacyVin1TwelveVoltages(mapped);

            Assert.AreEqual("Chassis1", mapped.Single(reading => reading.SensorID == "NCT6795D.FAN1").Name);
            Assert.AreEqual("CPU"     , mapped.Single(reading => reading.SensorID == "NCT6795D.FAN2").Name);
            Assert.AreEqual("CPU OPT" , mapped.Single(reading => reading.SensorID == "NCT6795D.FAN3").Name);
        }

        /// <summary>
        /// Verifies the five fan channels on selected ASUS Z77 and H77 boards.
        /// </summary>
        [TestMethod]
        public void AsusZ77AndH77Nct6779DProfilesMapFiveFanChannels()
        {
            // Act and assert
            AssertAsusNct6779FiveFanProfile(new AsusP8Z77V(), "P8Z77-V");

            AssertAsusNct6779FiveFanProfile(new AsusP8h77(), "P8H77");

            AssertAsusNct6779FiveFanProfile(new AsusTufSabertoothZ77(), "SABERTOOTH Z77");
        }

        /// <summary>
        /// Verifies the sensor channels for ASUS P8B75-M and P8B75 boards.
        /// </summary>
        [TestMethod]
        public void AsusB75Nct6779DProfilesMapBoardSpecificSensors()
        {
            // Act and assert
            AssertAsusB75Profile(new AsusP8B75M(), "P8B75-M", true);

            AssertAsusB75Profile(new AsusP8b75(), "P8B75", false);
        }

        /// <summary>
        /// Verifies that ASUS H61M-E NCT6791D maps its board sensors.
        /// </summary>
        [TestMethod]
        public void AsusH61MENct6791DMapsBoardSensors()
        {
            // Act
            var mapped = ApplySupportedAsusNct6791DProfile(
                new AsusH61ME(),
                "H61M-E",
                CreateTemperatureReading("NCT6795D.TEMP0"),
                CreateTemperatureReading("NCT6795D.TEMP1"),
                CreateTemperatureReading("NCT6795D.TEMP7"),
                CreateVoltageReading("NCT6795D.VIN0"),
                CreateVoltageReading("NCT6795D.VIN1"),
                CreateVoltageReading("NCT6795D.VIN4"),
                CreateVoltageReading("NCT6795D.VIN5"),
                CreateFanReading("NCT6795D.FAN1"),
                CreateFanReading("NCT6795D.FAN2"),
                CreateFanReading("NCT6795D.FAN3"),
                CreateFanReading("NCT6795D.FAN4"),
                CreateFanReading("NCT6795D.FAN5"),
                CreateFanReading("NCT6795D.FAN6"));

            // Assert
            CollectionAssert.AreEqual(
                new[]
                {
                    "NCT6795D.TEMP0",
                    "NCT6795D.TEMP1",
                    "NCT6795D.VIN0",
                    "NCT6795D.VIN1",
                    "NCT6795D.VIN4",
                    "NCT6795D.FAN1",
                    "NCT6795D.FAN2",
                    "NCT6795D.FAN3",
                    "NCT6795D.FAN4",
                    "NCT6795D.FAN5",
                },
                mapped.Select(reading => reading.SensorID).ToArray());

            Assert.AreEqual("Motherboard", mapped.Single(reading => reading.SensorID == "NCT6795D.TEMP0").Name);
            Assert.AreEqual("CPU"        , mapped.Single(reading => reading.SensorID == "NCT6795D.TEMP1").Name);
            Assert.AreEqual("Vcore"      , mapped.Single(reading => reading.SensorID == "NCT6795D.VIN0").Name );
            Assert.AreEqual("+5V"        , mapped.Single(reading => reading.SensorID == "NCT6795D.VIN1").Name );
            Assert.AreEqual(5.0, mapped.Single(reading => reading.SensorID == "NCT6795D.VIN1").Value.Value, 0.0001);
            Assert.AreEqual("+12V", mapped.Single(reading => reading.SensorID == "NCT6795D.VIN4").Name);
            Assert.AreEqual(12.0, mapped.Single(reading => reading.SensorID == "NCT6795D.VIN4").Value.Value, 0.0001);
            Assert.AreEqual("Chassis1", mapped.Single(reading => reading.SensorID == "NCT6795D.FAN1").Name);
            Assert.AreEqual("CPU"     , mapped.Single(reading => reading.SensorID == "NCT6795D.FAN2").Name);
            Assert.AreEqual("Chassis2", mapped.Single(reading => reading.SensorID == "NCT6795D.FAN3").Name);
            Assert.AreEqual("Chassis3", mapped.Single(reading => reading.SensorID == "NCT6795D.FAN4").Name);
            Assert.AreEqual("Chassis4", mapped.Single(reading => reading.SensorID == "NCT6795D.FAN5").Name);
        }

        /// <summary>
        /// Verifies that ASUS M5A87 NCT6776F maps its board sensors.
        /// </summary>
        [TestMethod]
        public void AsusM5A87Nct6776FMapsBoardSensors()
        {
            // Act
            var mapped = ApplySupportedAsusNct6776FProfile(
                new AsusM5a87(),
                "M5A87",
                CreateTemperatureReading("NCT6795D.TEMP0"),
                CreateTemperatureReading("NCT6795D.TEMP1"),
                CreateTemperatureReading("NCT6795D.TEMP7"),
                CreateVoltageReading("NCT6795D.VIN0"),
                CreateVoltageReading("NCT6795D.VIN1"),
                CreateVoltageReading("NCT6795D.VIN4"),
                CreateFanReading("NCT6795D.FAN1"),
                CreateFanReading("NCT6795D.FAN2"),
                CreateFanReading("NCT6795D.FAN3"),
                CreateFanReading("NCT6795D.FAN4"));

            // Assert
            CollectionAssert.AreEqual(
                new[]
                {
                    "NCT6795D.VIN1",
                    "NCT6795D.VIN4",
                    "NCT6795D.FAN1",
                    "NCT6795D.FAN2",
                    "NCT6795D.FAN3",
                },
                mapped.Select(reading => reading.SensorID).ToArray());

            Assert.AreEqual("+12V", mapped.Single(reading => reading.SensorID == "NCT6795D.VIN1").Name);
            Assert.AreEqual(12.0, mapped.Single(reading => reading.SensorID == "NCT6795D.VIN1").Value.Value, 0.0001);
            Assert.AreEqual("+5V", mapped.Single(reading => reading.SensorID == "NCT6795D.VIN4").Name);
            Assert.AreEqual(5.0, mapped.Single(reading => reading.SensorID == "NCT6795D.VIN4").Value.Value, 0.0001);
            Assert.AreEqual("Chassis", mapped.Single(reading => reading.SensorID == "NCT6795D.FAN1").Name);
            Assert.AreEqual("CPU"    , mapped.Single(reading => reading.SensorID == "NCT6795D.FAN2").Name);
            Assert.AreEqual("Power"  , mapped.Single(reading => reading.SensorID == "NCT6795D.FAN3").Name);
        }

        /// <summary>
        /// Verifies that ASUS A55M NCT6779D maps its board sensors.
        /// </summary>
        [TestMethod]
        public void AsusA55MNct6779DMapsBoardSensors()
        {
            // Act
            var mapped = ApplySupportedAsusNct6779DProfile(
                new AsusA55M(),
                "A55M",
                CreateTemperatureReading("NCT6795D.TEMP0"),
                CreateTemperatureReading("NCT6795D.TEMP1"),
                CreateTemperatureReading("NCT6795D.TEMP7"),
                CreateVoltageReading("NCT6795D.VIN0"),
                CreateVoltageReading("NCT6795D.VIN1"),
                CreateVoltageReading("NCT6795D.VIN4"),
                CreateFanReading("NCT6795D.FAN1"),
                CreateFanReading("NCT6795D.FAN2"),
                CreateFanReading("NCT6795D.FAN3"));

            // Assert
            CollectionAssert.AreEqual(
                new[]
                {
                    "NCT6795D.VIN1",
                    "NCT6795D.VIN4",
                    "NCT6795D.FAN1",
                    "NCT6795D.FAN2",
                },
                mapped.Select(reading => reading.SensorID).ToArray());

            Assert.AreEqual("+5V", mapped.Single(reading => reading.SensorID == "NCT6795D.VIN1").Name);
            Assert.AreEqual(5.0, mapped.Single(reading => reading.SensorID == "NCT6795D.VIN1").Value.Value, 0.0001);
            Assert.AreEqual("+12V", mapped.Single(reading => reading.SensorID == "NCT6795D.VIN4").Name);
            Assert.AreEqual(12.0, mapped.Single(reading => reading.SensorID == "NCT6795D.VIN4").Value.Value, 0.0001);
            Assert.AreEqual("Chassis", mapped.Single(reading => reading.SensorID == "NCT6795D.FAN1").Name);
            Assert.AreEqual("CPU"    , mapped.Single(reading => reading.SensorID == "NCT6795D.FAN2").Name);
        }

        /// <summary>
        /// Verifies that ASUS E35M1, P8H67 and P8H61 ITE profiles map their board sensors.
        /// </summary>
        [TestMethod]
        public void AsusE35M1AndP8H67AndP8H61IteProfilesMapBoardSensors()
        {
            // Act and assert
            AssertAsusE35M1AndP8H61P8H67IteProfile(new AsusE35M1I(), "E35M1-I");

            AssertAsusE35M1AndP8H61P8H67IteProfile(new AsusP8H67MLe(), "P8H67-M LE");

            AssertAsusE35M1AndP8H61P8H67IteProfile(new AsusP8H67MLx(), "P8H67-M LX");

            AssertAsusE35M1AndP8H61P8H67IteProfile(new AsusP8H67I(), "P8H67-I");

            AssertAsusE35M1AndP8H61P8H67IteProfile(new AsusP8H61I(), "P8H61-I");
        }

        /// <summary>
        /// Verifies that ASUS P8H77 ITE profiles map their board sensors.
        /// </summary>
        [TestMethod]
        public void AsusP8H77IteProfilesMapBoardSensors()
        {
            // Act and assert
            AssertAsusP8H77IteProfile(new AsusP8H77I(), "P8H77-I");

            AssertAsusP8H77IteProfile(new AsusP8H77VLe(), "P8H77-V LE");
        }

        /// <summary>
        /// Verifies the IT8721F sensor mappings for the ASUS 970 PRO and SABERTOOTH 990FX boards.
        /// </summary>
        [TestMethod]
        public void Asus970AndSabertoothIT8721FProfilesMapBoardSpecificSensors()
        {
            // Act and assert
            AssertAsusAmd970ProIteProfile(new Asus970Pro(), "970 PRO");

            AssertAsusSabertooth990FxR30IteProfile(new AsusTufSabertooth990FXR30(), "SABERTOOTH 990FX R3.0");

            AssertAsusSabertooth990FxIteProfile(new AsusTufSabertooth990FX(), "SABERTOOTH 990FX");
        }

        /// <summary>
        /// Verifies that ASUS F1-series IT8728F profiles map their board sensors.
        /// </summary>
        [TestMethod]
        public void AsusF1SeriesIteIT8728FProfilesMapBoardSensors()
        {
            // Act and assert
            AssertAsusF1SeriesIteProfile(new AsusF1A75MLe(), "F1A75-M LE");

            AssertAsusF1SeriesIteProfile(new AsusF1a75(), "F1A75");

            AssertAsusF1SeriesIteProfile(new AsusF1a55(), "F1A55");
        }

        /// <summary>
        /// Verifies that ASUS FM2 IT8603F and IT8623E profiles map their board sensors.
        /// </summary>
        [TestMethod]
        public void AsusFm2IteIT8603FAndIT8623EProfilesMapBoardSensors()
        {
            // Act and assert
            AssertAsusFm2AndAm1IteProfile(new AsusF2a55(), "F2A55");

            AssertAsusFm2AndAm1IteProfile(new AsusM11BB(), "M11BB");

            AssertAsusFm2AndAm1IteProfile(new AsusF2a85(), "F2A85");

            AssertAsusFm2AndAm1IteProfile(new AsusA88X(), "A88X");

            AssertAsusFm2AndAm1IteProfile(new AsusCrossblade(), "CROSSBLADE");

            AssertAsusFm2AndAm1IteProfile(new AsusA88XM(), "A88XM");

            AssertAsusFm2AndAm1IteProfile(new AsusAM1M(), "AM1M");

            // Act and assert
            AssertAsusFm2AndAm1IteProfile(new AsusA78M(), "A78M");

            // Assert
            Assert.IsTrue(new AsusA88XM().SelectionScore > new AsusA88X().SelectionScore);
        }

        /// <summary>
        /// Verifies that ASUS AMD 300/400-series IT8655E and IT8665E profiles map mainstream sensors.
        /// </summary>
        [TestMethod]
        public void AsusAmd300400IteIT8655EAndIT8665EProfilesMapMainstreamSensors()
        {
            // Act and assert
            AssertAsusAmd300400MainstreamIteProfile(new AsusPrimeA320(), "PRIME A320");

            AssertAsusAmd300400MainstreamIteProfile(new AsusPrimeB350(), "PRIME B350");

            AssertAsusAmd300400MainstreamIteProfile(new AsusPrimeX370A(), "PRIME X370-A");

            AssertAsusAmd300400MainstreamIteProfile(new AsusTufB350M(), "TUF B350M");

            AssertAsusAmd300400MainstreamIteProfile(new AsusB350MDragon(), "B350M-DRAGON");

            AssertAsusAmd300400MainstreamIteProfile(new AsusTufX470(), "TUF X470");

            AssertAsusAmd300400MainstreamIteProfile(new AsusB450IteBoardProfile(), "PRIME B450-PLUS");
        }

        /// <summary>
        /// Verifies that ASUS Prime X370/X470 and Strix X470-F ITE profiles map their board sensors.
        /// </summary>
        [TestMethod]
        public void AsusPrimeX370X470AndStrixX470FIteProfilesMapBoardSensors()
        {
            // Act and assert
            AssertAsusPrimeX370X470AndStrixX470FIteProfile(new AsusPrimeX370(), "PRIME X370");

            AssertAsusPrimeX370X470AndStrixX470FIteProfile(new AsusPrimeX470(), "PRIME X470");

            // Act and assert
            AssertAsusPrimeX370X470AndStrixX470FIteProfile(new AsusRogStrixX470F(), "STRIX X470-F");

            // Assert
            Assert.IsTrue(new AsusPrimeX370A().SelectionScore > new AsusPrimeX370().SelectionScore);
        }

        /// <summary>
        /// Verifies sensor mappings for ASUS Strix X370, B350 and B450 boards with an IT8665E chip.
        /// </summary>
        [TestMethod]
        public void AsusStrixIT8665EProfilesMapBoardSpecificSensors()
        {
            // Act and assert
            AssertAsusStrixX370FIteProfile(new AsusRogStrixX370F(), "STRIX X370-F");

            AssertAsusStrixX370IAndB350B450IteProfile(new AsusRogStrixX370I(), "STRIX X370-I");

            AssertAsusStrixX370IAndB350B450IteProfile(new AsusRogStrixB350(), "STRIX B350");

            AssertAsusStrixX370IAndB350B450IteProfile(new AsusRogStrixB450E(), "STRIX B450-E");

            // Act and assert
            AssertAsusStrixX370IAndB350B450IteProfile(new AsusRogStrixB450F(), "STRIX B450-F");

            // Assert
            Assert.IsTrue(new AsusRogStrixB450E().SelectionScore > new AsusB450IteBoardProfile().SelectionScore);
            Assert.IsTrue(new AsusRogStrixB450F().SelectionScore > new AsusB450IteBoardProfile().SelectionScore);
        }

        /// <summary>
        /// Verifies the IT8665E sensor mappings for selected ASUS Crosshair and Strix boards.
        /// </summary>
        [TestMethod]
        public void AsusCrosshairAndStrixIT8665EProfilesMapBoardSpecificSensors()
        {
            // Act and assert
            AssertAsusCrosshairViIteProfile(new AsusRogCrosshairVi(), "CROSSHAIR VI HERO");

            AssertAsusCrosshairViExtremeIteProfile(new AsusRogCrosshairViExtreme(), "CROSSHAIR VI EXTREME");

            AssertAsusCrosshairViiIteProfile(new AsusRogCrosshairVii(), "CROSSHAIR VII HERO");

            AssertAsusStrixB450IAndX470IIteProfile(new AsusRogStrixB450I(), "STRIX B450-I");

            // Act and assert
            AssertAsusStrixB450IAndX470IIteProfile(new AsusRogStrixX470I(), "STRIX X470-I");

            // Assert
            Assert.IsTrue(new AsusRogCrosshairViExtreme().SelectionScore > new AsusRogCrosshairVi().SelectionScore);
            Assert.IsTrue(new AsusRogStrixB450I().SelectionScore > new AsusB450IteBoardProfile().SelectionScore);
        }

        /// <summary>
        /// Verifies that ASUS Zenith Extreme IT8665E profiles map their board sensors.
        /// </summary>
        [TestMethod]
        public void AsusZenithExtremeIteIT8665EProfilesMapBoardSensors()
        {
            // Act and assert
            AssertAsusZenithExtremeIteProfile(new AsusRogZenithExtremeAlpha(), "ZENITH EXTREME ALPHA");

            // Act and assert
            AssertAsusZenithExtremeIteProfile(new AsusRogZenithExtreme(), "ZENITH EXTREME");

            // Assert
            Assert.IsTrue(new AsusRogZenithExtremeAlpha().SelectionScore > new AsusRogZenithExtreme().SelectionScore);
        }

        /// <summary>
        /// Verifies the sensor mappings for selected ASUS Crosshair VIII and X570 boards.
        /// </summary>
        [TestMethod]
        public void AsusCrosshairViiiAndX570Nct6798DProfilesMapBoardSpecificSensors()
        {
            // Act and assert
            AssertAsusCrosshairViiiNct6798Profile(new AsusRogCrosshairViii(), "ROG CROSSHAIR VIII HERO");

            AssertAsusCrosshairViiiNct6798Profile(new AsusRogCrosshairViiiImpact(), "ROG CROSSHAIR VIII IMPACT");

            AssertAsusCrosshairViiiDarkAndProWsX570Nct6798Profile(new AsusRogCrosshairViiiDark(), "ROG CROSSHAIR VIII DARK HERO");

            AssertAsusCrosshairViiiDarkAndProWsX570Nct6798Profile(new AsusProWsX570(), "Pro WS X570-ACE");

            AssertAsusCrosshairViiiExtremeNct6798Profile(new AsusRogCrosshairViiiExtreme(), "ROG CROSSHAIR VIII EXTREME");

            AssertAsusPrimeX570PAndTufX570Nct6798Profile(new AsusPrimeX570P(), "PRIME X570-P");

            AssertAsusPrimeX570PAndTufX570Nct6798Profile(new AsusTufGamingX570(), "TUF GAMING X570-PLUS");

            AssertAsusStrixX570Nct6798Profile(new AsusRogStrixX570I(), "ROG STRIX X570-I GAMING");

            AssertAsusStrixX570Nct6798Profile(new AsusRogStrixX570(), "ROG STRIX X570-E GAMING");

            AssertAsusPrimeX570ProNct6798Profile(new AsusPrimeX570Pro(), "PRIME X570-PRO");

            AssertAsusZenithIiNct6798Profile(new AsusRogZenithIi(), "ROG ZENITH II EXTREME");

            // Act and assert
            AssertAsusProArtX570Nct6798Profile(new AsusProArtX570(), "ProArt X570-CREATOR WIFI");

            // Assert
            Assert.IsTrue(new AsusRogCrosshairViiiExtreme().SelectionScore > new AsusRogCrosshairViii().SelectionScore);
            Assert.IsTrue(new AsusRogStrixX570I().SelectionScore > new AsusRogStrixX570().SelectionScore);
        }

        /// <summary>
        /// Verifies the sensor mappings for selected ASUS B550 boards with an NCT6798D chip.
        /// </summary>
        [TestMethod]
        public void AsusB550Nct6798DProfilesMapBoardSpecificSensors()
        {
            // Act and assert
            AssertAsusTufB550MAndPrimeB550Nct6798Profile(new AsusTufGamingB550M(), "TUF GAMING B550M-PLUS");

            AssertAsusTufB550MAndPrimeB550Nct6798Profile(new AsusPrimeB550(), "PRIME B550M-A");

            AssertAsusStrixB550XeEINct6798Profile(new AsusRogStrixB550Xe(), "ROG STRIX B550-XE GAMING WIFI");

            AssertAsusStrixB550XeEINct6798Profile(new AsusRogStrixB550I(), "ROG STRIX B550-I GAMING");

            AssertAsusStrixB550XeEINct6798Profile(new AsusRogStrixB550E(), "ROG STRIX B550-E GAMING");

            AssertAsusStrixB550AndTufPrimeB550PlusNct6798Profile(new AsusRogStrixB550(), "ROG STRIX B550-F GAMING");

            AssertAsusStrixB550AndTufPrimeB550PlusNct6798Profile(new AsusTufGamingB550(), "TUF GAMING B550-PLUS");

            AssertAsusStrixB550AndTufPrimeB550PlusNct6798Profile(new AsusPrimeB550Plus(), "PRIME B550-PLUS");

            // Act and assert
            AssertAsusProArtB550Nct6798Profile(new AsusProArtB550(), "ProArt B550-CREATOR");

            // Assert
            Assert.IsTrue(new AsusRogStrixB550E().SelectionScore > new AsusRogStrixB550().SelectionScore);
            Assert.IsTrue(new AsusPrimeB550Plus().SelectionScore > new AsusPrimeB550().SelectionScore);
            Assert.IsTrue(new AsusTufGamingB550M().SelectionScore > new AsusTufGamingB550().SelectionScore);
        }

        /// <summary>
        /// Verifies the sensor mappings for selected ASUS X670 boards with an NCT6799D chip.
        /// </summary>
        [TestMethod]
        public void AsusX670Nct6799DProfilesMapBoardSpecificSensors()
        {
            // Act and assert
            AssertAsusCrosshairX670EExtremeNct6799Profile(new AsusRogCrosshairX670EExtreme(), "ROG CROSSHAIR X670E EXTREME");

            AssertAsusCrosshairX670Nct6799Profile(new AsusRogCrosshairX670(), "ROG CROSSHAIR X670E HERO");

            AssertAsusProArtAndStrixX670ENct6799Profile(new AsusProArtX670(), "ProArt X670E-CREATOR WIFI");

            AssertAsusProArtAndStrixX670ENct6799Profile(new AsusRogStrixX670E(), "ROG STRIX X670E-E GAMING WIFI");

            AssertAsusStrixX670EIAndB650EINct6799Profile(new AsusRogStrixX670EI(), "ROG STRIX X670E-I GAMING WIFI");

            AssertAsusTufPrimeX670EAndStrixB650EENct6799Profile(new AsusTufGamingX670E(), "TUF GAMING X670E-PLUS WIFI");

            AssertAsusTufPrimeX670EAndStrixB650EENct6799Profile(new AsusPrimeX670EPro(), "PRIME X670E-PRO WIFI");

            // Act and assert
            AssertAsusPrimeX670PNct6799Profile(new AsusPrimeX670P(), "PRIME X670-P WIFI");

            // Assert
            Assert.IsTrue(new AsusRogCrosshairX670EExtreme().SelectionScore > new AsusRogCrosshairX670().SelectionScore);
            Assert.IsTrue(new AsusRogStrixX670EI().SelectionScore > new AsusRogStrixX670E().SelectionScore);
        }

        /// <summary>
        /// Verifies the sensor mappings for selected ASUS B650 boards with an NCT6799D chip.
        /// </summary>
        [TestMethod]
        public void AsusB650Nct6799DProfilesMapBoardSpecificSensors()
        {
            // Act and assert
            AssertAsusStrixX670EIAndB650EINct6799Profile(new AsusRogStrixB650EI(), "ROG STRIX B650E-I GAMING WIFI");

            AssertAsusTufPrimeX670EAndStrixB650EENct6799Profile(new AsusRogStrixB650EE(), "ROG STRIX B650E-E GAMING WIFI");

            AssertAsusB650MNct6799Profile(new AsusB650M(), "B650M-PLUS");

            AssertAsusStrixAndProArtB650Nct6799Profile(new AsusRogStrixB650(), "ROG STRIX B650-A GAMING WIFI");

            // Act and assert
            AssertAsusStrixAndProArtB650Nct6799Profile(new AsusProArtB650(), "ProArt B650-CREATOR");

            // Assert
            Assert.IsTrue(new AsusRogStrixB650EE().SelectionScore > new AsusRogStrixB650().SelectionScore);
            Assert.IsTrue(new AsusRogStrixB650EI().SelectionScore > new AsusRogStrixB650().SelectionScore);
        }

        /// <summary>
        /// Verifies the sensor mappings for the ASUS Pro WS TRX50-SAGE WIFI II and WRX90E-SAGE SE.
        /// </summary>
        [TestMethod]
        public void AsusTrx50AndWrx90Nct67xxProfilesMapBoardSpecificSensors()
        {
            // Act and assert
            AssertAsusTrx50Nct6798Profile(new AsusProWsTrx50SageWifiIi(), "Pro WS TRX50-SAGE WIFI II");

            AssertAsusTrx50Nct6701Profile(new AsusProWsTrx50SageWifiIi(), "Pro WS TRX50-SAGE WIFI II");

            AssertAsusWrx90Nct6798Profile(new AsusProWsWrx90(), "Pro WS WRX90E-SAGE SE");
        }

        /// <summary>
        /// Verifies the sensor mappings for selected ASUS X870 boards with an NCT6701D chip.
        /// </summary>
        [TestMethod]
        public void AsusX870Nct6701DProfilesMapBoardSpecificSensors()
        {
            // Act and assert
            AssertAsusCrosshairX870EExtremeNct6701Profile(new AsusRogCrosshairX870EExtreme(), "ROG CROSSHAIR X870E EXTREME");

            AssertAsusCrosshairX870Nct6701Profile(new AsusRogCrosshairX870EApex(), "ROG CROSSHAIR X870E APEX");

            AssertAsusCrosshairX870Nct6701Profile(new AsusRogCrosshairX870EHeroBtf(), "ROG CROSSHAIR X870E HERO BTF");

            AssertAsusCrosshairX870Nct6701Profile(new AsusRogCrosshairX870(), "ROG CROSSHAIR X870E HERO");

            AssertAsusStrixAndProArtX870ENct6701Profile(new AsusRogStrixX870E(), "ROG STRIX X870E-E GAMING WIFI");

            AssertAsusStrixAndProArtX870ENct6701Profile(new AsusProArtX870E(), "ProArt X870E-CREATOR WIFI");

            AssertAsusStrixX870Nct6701Profile(new AsusRogStrixX870(), "ROG STRIX X870-A GAMING WIFI");

            AssertAsusStrixX870INct6701Profile(new AsusRogStrixX870I(), "ROG STRIX X870-I GAMING WIFI");

            AssertAsusTufX870Nct6701Profile(new AsusTufGamingX870(), "TUF GAMING X870-PLUS WIFI");

            // Act and assert
            AssertAsusPrimeX870Nct6701Profile(new AsusPrimeX870(), "PRIME X870-P WIFI");

            // Assert
            Assert.IsTrue(new AsusRogCrosshairX870EExtreme().SelectionScore > new AsusRogCrosshairX870().SelectionScore);
            Assert.IsTrue(new AsusRogStrixX870I().SelectionScore > new AsusRogStrixX870().SelectionScore);
        }

        /// <summary>
        /// Verifies the sensor mappings for selected ASUS B850 boards with an NCT6701D chip.
        /// </summary>
        [TestMethod]
        public void AsusB850Nct6701DProfilesMapBoardSpecificSensors()
        {
            // Act and assert
            AssertAsusStrixB850ENct6701Profile(new AsusRogStrixB850E(), "ROG STRIX B850-E GAMING WIFI");

            AssertAsusStrixB850INct6701Profile(new AsusRogStrixB850I(), "ROG STRIX B850-I GAMING WIFI");

            AssertAsusStrixB850Nct6701Profile(new AsusRogStrixB850(), "ROG STRIX B850-F GAMING WIFI");

            // Act and assert
            AssertAsusB850MNct6701Profile(new AsusB850M(), "B850M-PLUS WIFI");

            // Assert
            Assert.IsTrue(new AsusRogStrixB850E().SelectionScore > new AsusRogStrixB850().SelectionScore);
            Assert.IsTrue(new AsusRogStrixB850I().SelectionScore > new AsusRogStrixB850().SelectionScore);
        }

        /// <summary>
        /// Verifies the IT8721F sensor mappings for the ASUS M5A88, M5A97 and M5A99 boards.
        /// </summary>
        [TestMethod]
        public void AsusM5SeriesIT8721FProfilesMapBoardSpecificSensors()
        {
            // Act and assert
            AssertAsusM5A88IteProfile(new AsusM5a88(), "M5A88");

            AssertAsusM5A97IteProfile(new AsusM5a97(), "M5A97");

            AssertAsusM5A99IteProfile(new AsusM5a99(), "M5A99");
        }

        /// <summary>
        /// Verifies that ASUS P9X79 NCT6776F maps its board sensors.
        /// </summary>
        [TestMethod]
        public void AsusP9x79Nct6776FMapsBoardSensors()
        {
            // Act
            var mapped = ApplySupportedAsusNct6776FProfile(
                new AsusP9x79(),
                "P9X79",
                CreateTemperatureReading("NCT6795D.TEMP0"),
                CreateTemperatureReading("NCT6795D.TEMP1"),
                CreateTemperatureReading("NCT6795D.TEMP7"),
                CreateTemperatureReading("NCT6795D.TEMP8"),
                CreateVoltageReading("NCT6795D.VIN0"),
                CreateVoltageReading("NCT6795D.VIN1"),
                CreateVoltageReading("NCT6795D.VIN4"),
                CreateVoltageReading("NCT6795D.VIN5"),
                CreateFanReading("NCT6795D.FAN1"),
                CreateFanReading("NCT6795D.FAN2"),
                CreateFanReading("NCT6795D.FAN3"),
                CreateFanReading("NCT6795D.FAN4"));

            // Assert
            CollectionAssert.AreEqual(
                new[]
                {
                    "NCT6795D.TEMP0",
                    "NCT6795D.TEMP7",
                    "NCT6795D.VIN0",
                    "NCT6795D.VIN1",
                    "NCT6795D.VIN4",
                    "NCT6795D.FAN1",
                    "NCT6795D.FAN2",
                    "NCT6795D.FAN3",
                },
                mapped.Select(reading => reading.SensorID).ToArray());

            Assert.AreEqual("Motherboard", mapped.Single(reading => reading.SensorID == "NCT6795D.TEMP0").Name);
            Assert.AreEqual("CPU"        , mapped.Single(reading => reading.SensorID == "NCT6795D.TEMP7").Name);
            Assert.AreEqual("Vcore"      , mapped.Single(reading => reading.SensorID == "NCT6795D.VIN0").Name );
            Assert.AreEqual(12.0, mapped.Single(reading => reading.SensorID == "NCT6795D.VIN1").Value.Value, 0.0001);
            Assert.AreEqual(5.0 , mapped.Single(reading => reading.SensorID == "NCT6795D.VIN4").Value.Value, 0.0001);
            Assert.AreEqual("Chassis1", mapped.Single(reading => reading.SensorID == "NCT6795D.FAN1").Name);
            Assert.AreEqual("CPU"     , mapped.Single(reading => reading.SensorID == "NCT6795D.FAN2").Name);
            Assert.AreEqual("CPU OPT" , mapped.Single(reading => reading.SensorID == "NCT6795D.FAN3").Name);
        }

        /// <summary>
        /// Verifies that ASUS Sabertooth X79 NCT6776F maps its board sensors.
        /// </summary>
        [TestMethod]
        public void AsusSabertoothX79Nct6776FMapsBoardSensors()
        {
            // Act
            var mapped = ApplySupportedAsusNct6776FProfile(
                new AsusTufSabertoothX79(),
                "SABERTOOTH X79",
                CreateTemperatureReading("NCT6795D.TEMP0"),
                CreateTemperatureReading("NCT6795D.TEMP1"),
                CreateTemperatureReading("NCT6795D.TEMP7"),
                CreateTemperatureReading("NCT6795D.TEMP8"),
                CreateVoltageReading("NCT6795D.VIN0"),
                CreateVoltageReading("NCT6795D.VIN1"),
                CreateVoltageReading("NCT6795D.VIN4"),
                CreateVoltageReading("NCT6795D.VIN5"),
                CreateFanReading("NCT6795D.FAN1"),
                CreateFanReading("NCT6795D.FAN2"),
                CreateFanReading("NCT6795D.FAN3"),
                CreateFanReading("NCT6795D.FAN4"),
                CreateFanReading("NCT6795D.FAN5"));

            // Assert
            CollectionAssert.AreEqual(
                new[]
                {
                    "NCT6795D.TEMP0",
                    "NCT6795D.TEMP7",
                    "NCT6795D.VIN0",
                    "NCT6795D.VIN1",
                    "NCT6795D.VIN4",
                    "NCT6795D.FAN1",
                    "NCT6795D.FAN2",
                    "NCT6795D.FAN3",
                    "NCT6795D.FAN4",
                },
                mapped.Select(reading => reading.SensorID).ToArray());

            Assert.AreEqual("Motherboard", mapped.Single(reading => reading.SensorID == "NCT6795D.TEMP0").Name);
            Assert.AreEqual("CPU"        , mapped.Single(reading => reading.SensorID == "NCT6795D.TEMP7").Name);
            Assert.AreEqual("Vcore"      , mapped.Single(reading => reading.SensorID == "NCT6795D.VIN0").Name );
            Assert.AreEqual(12.0, mapped.Single(reading => reading.SensorID == "NCT6795D.VIN1").Value.Value, 0.0001);
            Assert.AreEqual(5.0 , mapped.Single(reading => reading.SensorID == "NCT6795D.VIN4").Value.Value, 0.0001);
            Assert.AreEqual("Chassis1" , mapped.Single(reading => reading.SensorID == "NCT6795D.FAN1").Name);
            Assert.AreEqual("CPU"      , mapped.Single(reading => reading.SensorID == "NCT6795D.FAN2").Name);
            Assert.AreEqual("CPU OPT"  , mapped.Single(reading => reading.SensorID == "NCT6795D.FAN3").Name);
            Assert.AreEqual("Assistant", mapped.Single(reading => reading.SensorID == "NCT6795D.FAN4").Name);
        }

        /// <summary>
        /// Verifies that ASUS Maximus VI NCT6791D maps its board sensors.
        /// </summary>
        [TestMethod]
        public void AsusMaximusViNct6791DMapsBoardSensors()
        {
            // Act
            var mapped = ApplySupportedAsusNct6791DProfile(
                new AsusRogMaximusVi(),
                "MAXIMUS VI HERO",
                CreateTemperatureReading("NCT6795D.TEMP0"),
                CreateTemperatureReading("NCT6795D.TEMP1"),
                CreateTemperatureReading("NCT6795D.TEMP2"),
                CreateTemperatureReading("NCT6795D.TEMP6"),
                CreateTemperatureReading("NCT6795D.TEMP7"),
                CreateTemperatureReading("NCT6795D.TEMP8"),
                CreateVoltageReading("NCT6795D.VIN0"),
                CreateVoltageReading("NCT6795D.VIN1"),
                CreateVoltageReading("NCT6795D.VIN4"),
                CreateVoltageReading("NCT6795D.VIN6"),
                CreateVoltageReading("NCT6795D.VIN10"),
                CreateVoltageReading("NCT6795D.VIN11"),
                CreateVoltageReading("NCT6795D.VIN12"),
                CreateVoltageReading("NCT6795D.VIN13"),
                CreateVoltageReading("NCT6795D.VIN14"),
                CreateFanReading("NCT6795D.FAN1"),
                CreateFanReading("NCT6795D.FAN2"),
                CreateFanReading("NCT6795D.FAN3"),
                CreateFanReading("NCT6795D.FAN4"),
                CreateFanReading("NCT6795D.FAN5"),
                CreateFanReading("NCT6795D.FAN6"),
                CreateFanReading("NCT6795D.FAN7"));

            // Assert
            CollectionAssert.AreEqual(
                new[]
                {
                    "NCT6795D.TEMP0",
                    "NCT6795D.TEMP1",
                    "NCT6795D.TEMP6",
                    "NCT6795D.TEMP7",
                    "NCT6795D.TEMP8",
                    "NCT6795D.VIN0",
                    "NCT6795D.VIN1",
                    "NCT6795D.VIN4",
                    "NCT6795D.VIN6",
                    "NCT6795D.VIN10",
                    "NCT6795D.VIN11",
                    "NCT6795D.VIN12",
                    "NCT6795D.VIN13",
                    "NCT6795D.VIN14",
                    "NCT6795D.FAN1",
                    "NCT6795D.FAN2",
                    "NCT6795D.FAN3",
                    "NCT6795D.FAN4",
                    "NCT6795D.FAN5",
                    "NCT6795D.FAN6",
                },
                mapped.Select(reading => reading.SensorID).ToArray());

            Assert.AreEqual("T1"         , mapped.Single(reading => reading.SensorID == "NCT6795D.TEMP0").Name);
            Assert.AreEqual("T2"         , mapped.Single(reading => reading.SensorID == "NCT6795D.TEMP1").Name);
            Assert.AreEqual("Motherboard", mapped.Single(reading => reading.SensorID == "NCT6795D.TEMP6").Name);
            Assert.AreEqual("CPU"        , mapped.Single(reading => reading.SensorID == "NCT6795D.TEMP7").Name);
            Assert.AreEqual("CPU"        , mapped.Single(reading => reading.SensorID == "NCT6795D.TEMP8").Name);
            Assert.AreEqual("VCCIN"      , mapped.Single(reading => reading.SensorID == "NCT6795D.VIN0").Name );
            Assert.AreEqual(2.0 , mapped.Single(reading => reading.SensorID == "NCT6795D.VIN0").Value.Value, 0.0001);
            Assert.AreEqual(5.0 , mapped.Single(reading => reading.SensorID == "NCT6795D.VIN1").Value.Value, 0.0001);
            Assert.AreEqual(12.0, mapped.Single(reading => reading.SensorID == "NCT6795D.VIN4").Value.Value, 0.0001);
            Assert.AreEqual("IGPU"  , mapped.Single(reading => reading.SensorID == "NCT6795D.VIN10").Name);
            Assert.AreEqual("VCCSA" , mapped.Single(reading => reading.SensorID == "NCT6795D.VIN11").Name);
            Assert.AreEqual("Vcore0", mapped.Single(reading => reading.SensorID == "NCT6795D.VIN14").Name);
            Assert.AreEqual(2.0, mapped.Single(reading => reading.SensorID == "NCT6795D.VIN14").Value.Value, 0.0001);
            Assert.AreEqual("Chassis2", mapped.Single(reading => reading.SensorID == "NCT6795D.FAN1").Name);
            Assert.AreEqual("CPU"     , mapped.Single(reading => reading.SensorID == "NCT6795D.FAN3").Name);
        }

        /// <summary>
        /// Verifies that ASUS Z97 Pro Gamer NCT6791D maps its board sensors.
        /// </summary>
        [TestMethod]
        public void AsusZ97ProGamerNct6791DMapsBoardSensors()
        {
            // Act
            var mapped = ApplySupportedAsusNct6791DProfile(
                new AsusZ97ProGamer(),
                "Z97-PRO GAMER",
                CreateTemperatureReading("NCT6795D.TEMP0"),
                CreateTemperatureReading("NCT6795D.TEMP1"),
                CreateTemperatureReading("NCT6795D.TEMP2"),
                CreateTemperatureReading("NCT6795D.TEMP3"),
                CreateTemperatureReading("NCT6795D.TEMP7"),
                CreateTemperatureReading("NCT6795D.TEMP8"),
                CreateVoltageReading("NCT6795D.VIN0"),
                CreateVoltageReading("NCT6795D.VIN1"),
                CreateVoltageReading("NCT6795D.VIN4"),
                CreateVoltageReading("NCT6795D.VIN11"),
                CreateVoltageReading("NCT6795D.VIN12"),
                CreateVoltageReading("NCT6795D.VIN14"),
                CreateFanReading("NCT6795D.FAN1"),
                CreateFanReading("NCT6795D.FAN2"),
                CreateFanReading("NCT6795D.FAN3"),
                CreateFanReading("NCT6795D.FAN4"),
                CreateFanReading("NCT6795D.FAN5"),
                CreateFanReading("NCT6795D.FAN6"));

            // Assert
            CollectionAssert.AreEqual(
                new[]
                {
                    "NCT6795D.TEMP0",
                    "NCT6795D.TEMP1",
                    "NCT6795D.TEMP2",
                    "NCT6795D.TEMP3",
                    "NCT6795D.TEMP7",
                    "NCT6795D.TEMP8",
                    "NCT6795D.VIN0",
                    "NCT6795D.VIN1",
                    "NCT6795D.VIN4",
                    "NCT6795D.VIN11",
                    "NCT6795D.VIN12",
                    "NCT6795D.VIN14",
                    "NCT6795D.FAN1",
                    "NCT6795D.FAN2",
                    "NCT6795D.FAN3",
                    "NCT6795D.FAN4",
                    "NCT6795D.FAN6",
                },
                mapped.Select(reading => reading.SensorID).ToArray());

            Assert.AreEqual("Motherboard" , mapped.Single(reading => reading.SensorID == "NCT6795D.TEMP0").Name);
            Assert.AreEqual("CPU (socket)", mapped.Single(reading => reading.SensorID == "NCT6795D.TEMP1").Name);
            Assert.AreEqual("VRM"         , mapped.Single(reading => reading.SensorID == "NCT6795D.TEMP2").Name);
            Assert.AreEqual("SENSOR"      , mapped.Single(reading => reading.SensorID == "NCT6795D.TEMP3").Name);
            Assert.AreEqual("CPU"         , mapped.Single(reading => reading.SensorID == "NCT6795D.TEMP7").Name);
            Assert.AreEqual("Vcore"       , mapped.Single(reading => reading.SensorID == "NCT6795D.VIN12").Name);
            Assert.AreEqual(2.0, mapped.Single(reading => reading.SensorID == "NCT6795D.VIN12").Value.Value, 0.0001);
            Assert.AreEqual("IGPU"    , mapped.Single(reading => reading.SensorID == "NCT6795D.VIN14").Name);
            Assert.AreEqual("Chassis3", mapped.Single(reading => reading.SensorID == "NCT6795D.FAN1").Name );
            Assert.AreEqual("Chassis3", mapped.Single(reading => reading.SensorID == "NCT6795D.FAN6").Name );
        }

        /// <summary>
        /// Verifies that ASUS X99-Deluxe II NCT6791D maps its board sensors.
        /// </summary>
        [TestMethod]
        public void AsusX99DeluxeIiNct6791DMapsBoardSensors()
        {
            // Act
            var mapped = ApplySupportedAsusNct6791DProfile(
                new AsusX99DeluxeIi(),
                "X99-DELUXE II",
                CreateTemperatureReading("NCT6795D.TEMP0"),
                CreateTemperatureReading("NCT6795D.TEMP3"),
                CreateTemperatureReading("NCT6795D.TEMP5"),
                CreateTemperatureReading("NCT6795D.TEMP6"),
                CreateTemperatureReading("NCT6795D.TEMP7"),
                CreateTemperatureReading("NCT6795D.TEMP8"),
                CreateVoltageReading("NCT6795D.VIN0"),
                CreateVoltageReading("NCT6795D.VIN1"),
                CreateVoltageReading("NCT6795D.VIN4"),
                CreateVoltageReading("NCT6795D.VIN9"),
                CreateVoltageReading("NCT6795D.VIN11"),
                CreateVoltageReading("NCT6795D.VIN12"),
                CreateFanReading("NCT6795D.FAN1"),
                CreateFanReading("NCT6795D.FAN2"),
                CreateFanReading("NCT6795D.FAN3"),
                CreateFanReading("NCT6795D.FAN4"),
                CreateFanReading("NCT6795D.FAN5"),
                CreateFanReading("NCT6795D.FAN6"),
                CreateFanReading("NCT6795D.FAN7"));

            // Assert
            CollectionAssert.AreEqual(
                new[]
                {
                    "NCT6795D.TEMP3",
                    "NCT6795D.TEMP5",
                    "NCT6795D.TEMP6",
                    "NCT6795D.TEMP7",
                    "NCT6795D.TEMP8",
                    "NCT6795D.VIN0",
                    "NCT6795D.VIN1",
                    "NCT6795D.VIN4",
                    "NCT6795D.VIN9",
                    "NCT6795D.VIN11",
                    "NCT6795D.FAN1",
                    "NCT6795D.FAN2",
                    "NCT6795D.FAN3",
                    "NCT6795D.FAN4",
                    "NCT6795D.FAN5",
                    "NCT6795D.FAN6",
                },
                mapped.Select(reading => reading.SensorID).ToArray());

            Assert.AreEqual("PCIEX16_1 Slot" , mapped.Single(reading => reading.SensorID == "NCT6795D.TEMP3").Name);
            Assert.AreEqual("PCIEX16_3 Slot" , mapped.Single(reading => reading.SensorID == "NCT6795D.TEMP5").Name);
            Assert.AreEqual("Motherboard"    , mapped.Single(reading => reading.SensorID == "NCT6795D.TEMP6").Name);
            Assert.AreEqual("CPU"            , mapped.Single(reading => reading.SensorID == "NCT6795D.TEMP7").Name);
            Assert.AreEqual("VCCIO CPU 1.05V", mapped.Single(reading => reading.SensorID == "NCT6795D.VIN9").Name );
            Assert.AreEqual("VCCSA"          , mapped.Single(reading => reading.SensorID == "NCT6795D.VIN11").Name);
            Assert.AreEqual("CPU Fan OPT"    , mapped.Single(reading => reading.SensorID == "NCT6795D.FAN1").Name );
            Assert.AreEqual("Water Pump"     , mapped.Single(reading => reading.SensorID == "NCT6795D.FAN6").Name );
        }

        /// <summary>
        /// Verifies that ITE profiles keep provider supported channels.
        /// </summary>
        [TestMethod]
        public void IteProfilesKeepProviderSupportedChannels()
        {
            // Arrange
            var profile = SuperIOBoardProfileDatabase.CreateDefaultProfiles()
                .Single(item => item.Name == "MSI ITE SuperIO");

            // Act
            var mapped = profile.Apply(
                new MainboardIdentity("Micro-Star International Co., Ltd.", "MSI"),
                CreateChip(MainboardChipVendor.Ite, MainboardChipModel.IteIT8688E),
                new[] { CreateVoltageReading("ITE.VIN10") });

            // Assert
            Assert.AreEqual(1          , mapped.Count      );
            Assert.AreEqual("ITE.VIN10", mapped[0].SensorID);
        }

        /// <summary>
        /// Verifies that legacy ITE profiles keep provider supported channels.
        /// </summary>
        [TestMethod]
        public void LegacyIteProfilesKeepProviderSupportedChannels()
        {
            // Arrange
            var profile = new TyanIteBoardProfile();

            // Act
            var mapped = profile.Apply(
                new MainboardIdentity("Tyan", "Legacy ITE"),
                CreateChip(MainboardChipVendor.Ite, MainboardChipModel.IteIT8688E),
                new[] { CreateVoltageReading("ITE.VIN10") });

            // Assert
            Assert.AreEqual(1          , mapped.Count      );
            Assert.AreEqual("ITE.VIN10", mapped[0].SensorID);
        }

        /// <summary>
        /// Verifies that Fintek profiles expose ninth voltage channel.
        /// </summary>
        [TestMethod]
        public void FintekProfilesExposeNinthVoltageChannel()
        {
            // Arrange
            var profile = SuperIOBoardProfileDatabase.CreateDefaultProfiles()
                .Single(item => item.Name == "MSI Fintek SuperIO");

            // Act
            var mapped = profile.Apply(
                new MainboardIdentity("Micro-Star International Co., Ltd.", "MSI"),
                CreateChip(MainboardChipVendor.Fintek, MainboardChipModel.FintekF71879AF71889A),
                new[] { CreateVoltageReading("FINTEK.VIN8") });

            // Assert
            Assert.AreEqual(1     , mapped.Count  );
            Assert.AreEqual("VIN8", mapped[0].Name);
        }

        /// <summary>
        /// Verifies that explicit hidden mappings still hide sensors.
        /// </summary>
        [TestMethod]
        public void ExplicitHiddenMappingsStillHideSensors()
        {
            // Arrange
            var profile = new MsiZ170Gaming();

            var readings = new[]
            {
                CreateTemperatureReading("NCT6795D.TEMP5"),
                CreateTemperatureReading("NCT6795D.TEMP6"),
            };

            // Act
            var mapped = profile.Apply(
                new MainboardIdentity("Micro-Star International Co., Ltd.", "MS-7A12"),
                CreateChip(MainboardChipVendor.NuvotonWinbond, MainboardChipModel.NuvotonNCT6795D),
                readings);

            // Assert
            Assert.AreEqual(1               , mapped.Count      );
            Assert.AreEqual("NCT6795D.TEMP5", mapped[0].SensorID);
        }

        /// <summary>
        /// Verifies that explicit hidden mappings can expose sensors for diagnostics.
        /// </summary>
        [TestMethod]
        public void ExplicitHiddenMappingsCanExposeSensorsForDiagnostics()
        {
            // Arrange
            var profile = new MsiZ170Gaming();

            var readings = new[]
            {
                CreateTemperatureReading("NCT6795D.TEMP5"),
                CreateTemperatureReading("NCT6795D.TEMP6"),
            };

            // Act
            var mapped = profile.Apply(
                new MainboardIdentity("Micro-Star International Co., Ltd.", "MS-7A12"),
                CreateChip(MainboardChipVendor.NuvotonWinbond, MainboardChipModel.NuvotonNCT6795D),
                readings,
                true);

            // Assert
            CollectionAssert.AreEqual(
                new[]
                {
                    "NCT6795D.TEMP5",
                    "NCT6795D.TEMP6",
                },
                mapped.Select(reading => reading.SensorID).ToArray());
        }

        #endregion

        #region Private

        /// <summary>
        /// Verifies that create MSI mag B650 tomahawk identity.
        /// </summary>
        /// <returns>A new MSI mag B650 tomahawk identity instance.</returns>
        private static MainboardIdentity CreateMsiMagB650TomahawkIdentity()
        {
            return new MainboardIdentity("Micro-Star International Co., Ltd.", "MAG B650 TOMAHAWK WIFI (MS-7D75)");
        }

        /// <summary>
        /// Verifies that create chip.
        /// </summary>
        /// <param name="vendor">The detected hardware vendor.</param>
        /// <param name="model">The model used by the operation.</param>
        /// <returns>A new chip instance.</returns>
        private static MainboardChipDevice CreateChip(MainboardChipVendor vendor, MainboardChipModel model)
        {
            return new MainboardChipDevice(
                0,
                new MainboardChipInfo(),
                new MainboardChipIdentity(vendor, model, vendor.ToString(), model.ToString()));
        }

        /// <summary>
        /// Verifies that apply MSI NCT6687D profile.
        /// </summary>
        /// <param name="profile">The hardware or device profile that controls interpretation of the data.</param>
        /// <param name="productName">The product name used by the operation.</param>
        /// <param name="readings">The readings used by the operation.</param>
        /// <returns>The apply MSI NCT6687D profile entries.</returns>
        private static MainboardSensorReading[] ApplyMsiNct6687DProfile(
            ISuperIOBoardProfile profile,
            string productName,
            params MainboardSensorReading[] readings)
        {
            return profile.Apply(
                    new MainboardIdentity("Micro-Star International Co., Ltd.", productName),
                    CreateChip(MainboardChipVendor.NuvotonWinbond, MainboardChipModel.NuvotonNCT6687D),
                    readings)
                .ToArray();
        }

        /// <summary>
        /// Verifies that apply MSI NCT6797D profile.
        /// </summary>
        /// <param name="profile">The hardware or device profile that controls interpretation of the data.</param>
        /// <param name="productName">The product name used by the operation.</param>
        /// <param name="readings">The readings used by the operation.</param>
        /// <returns>The apply MSI NCT6797D profile entries.</returns>
        private static MainboardSensorReading[] ApplyMsiNct6797DProfile(
            ISuperIOBoardProfile profile,
            string productName,
            params MainboardSensorReading[] readings)
        {
            return profile.Apply(
                    new MainboardIdentity("Micro-Star International Co., Ltd.", productName),
                    CreateChip(MainboardChipVendor.NuvotonWinbond, MainboardChipModel.NuvotonNCT6797D),
                    readings)
                .ToArray();
        }

        /// <summary>
        /// Verifies that apply supported MSI NCT6795D profile.
        /// </summary>
        /// <param name="profile">The hardware or device profile that controls interpretation of the data.</param>
        /// <param name="productName">The product name used by the operation.</param>
        /// <param name="readings">The readings used by the operation.</param>
        /// <returns>The apply supported MSI NCT6795D profile entries.</returns>
        private static MainboardSensorReading[] ApplySupportedMsiNct6795DProfile(
            ISuperIOBoardProfile profile,
            string productName,
            params MainboardSensorReading[] readings)
        {
            var identity = new MainboardIdentity("Micro-Star International Co., Ltd.", productName);

            var chip = CreateChip(MainboardChipVendor.NuvotonWinbond, MainboardChipModel.NuvotonNCT6795D);

            Assert.IsTrue(profile.Supports(identity, chip));

            return profile.Apply(identity, chip, readings).ToArray();
        }

        /// <summary>
        /// Verifies that apply supported MSI NCT6797D profile.
        /// </summary>
        /// <param name="profile">The hardware or device profile that controls interpretation of the data.</param>
        /// <param name="productName">The product name used by the operation.</param>
        /// <param name="readings">The readings used by the operation.</param>
        /// <returns>The apply supported MSI NCT6797D profile entries.</returns>
        private static MainboardSensorReading[] ApplySupportedMsiNct6797DProfile(
            ISuperIOBoardProfile profile,
            string productName,
            params MainboardSensorReading[] readings)
        {
            var identity = new MainboardIdentity("Micro-Star International Co., Ltd.", productName);

            var chip = CreateChip(MainboardChipVendor.NuvotonWinbond, MainboardChipModel.NuvotonNCT6797D);

            Assert.IsTrue(profile.Supports(identity, chip));

            return profile.Apply(identity, chip, readings).ToArray();
        }

        /// <summary>
        /// Verifies that apply supported ASUS NCT6776F profile.
        /// </summary>
        /// <param name="profile">The hardware or device profile that controls interpretation of the data.</param>
        /// <param name="productName">The product name used by the operation.</param>
        /// <param name="readings">The readings used by the operation.</param>
        /// <returns>The apply supported ASUS NCT6776F profile entries.</returns>
        private static MainboardSensorReading[] ApplySupportedAsusNct6776FProfile(
            ISuperIOBoardProfile profile,
            string productName,
            params MainboardSensorReading[] readings)
        {
            var identity = new MainboardIdentity("ASUSTeK COMPUTER INC.", productName);

            var chip = CreateChip(MainboardChipVendor.NuvotonWinbond, MainboardChipModel.NuvotonNCT6776F);

            Assert.IsTrue(profile.Supports(identity, chip));

            return profile.Apply(identity, chip, readings).ToArray();
        }

        /// <summary>
        /// Verifies that apply supported ASUS NCT6779D profile.
        /// </summary>
        /// <param name="profile">The hardware or device profile that controls interpretation of the data.</param>
        /// <param name="productName">The product name used by the operation.</param>
        /// <param name="readings">The readings used by the operation.</param>
        /// <returns>The apply supported ASUS NCT6779D profile entries.</returns>
        private static MainboardSensorReading[] ApplySupportedAsusNct6779DProfile(
            ISuperIOBoardProfile profile,
            string productName,
            params MainboardSensorReading[] readings)
        {
            var identity = new MainboardIdentity("ASUSTeK COMPUTER INC.", productName);

            var chip = CreateChip(MainboardChipVendor.NuvotonWinbond, MainboardChipModel.NuvotonNCT6779D);

            Assert.IsTrue(profile.Supports(identity, chip));

            return profile.Apply(identity, chip, readings).ToArray();
        }

        /// <summary>
        /// Verifies that apply supported ASUS NCT6791D profile.
        /// </summary>
        /// <param name="profile">The hardware or device profile that controls interpretation of the data.</param>
        /// <param name="productName">The product name used by the operation.</param>
        /// <param name="readings">The readings used by the operation.</param>
        /// <returns>The apply supported ASUS NCT6791D profile entries.</returns>
        private static MainboardSensorReading[] ApplySupportedAsusNct6791DProfile(
            ISuperIOBoardProfile profile,
            string productName,
            params MainboardSensorReading[] readings)
        {
            var identity = new MainboardIdentity("ASUSTeK COMPUTER INC.", productName);

            var chip = CreateChip(MainboardChipVendor.NuvotonWinbond, MainboardChipModel.NuvotonNCT6791D);

            Assert.IsTrue(profile.Supports(identity, chip));

            return profile.Apply(identity, chip, readings).ToArray();
        }

        /// <summary>
        /// Verifies that apply supported ASUS NCT6798D profile.
        /// </summary>
        /// <param name="profile">The hardware or device profile that controls interpretation of the data.</param>
        /// <param name="productName">The product name used by the operation.</param>
        /// <param name="readings">The readings used by the operation.</param>
        /// <returns>The apply supported ASUS NCT6798D profile entries.</returns>
        private static MainboardSensorReading[] ApplySupportedAsusNct6798DProfile(
            ISuperIOBoardProfile profile,
            string productName,
            params MainboardSensorReading[] readings)
        {
            var identity = new MainboardIdentity("ASUSTeK COMPUTER INC.", productName);

            var chip = CreateChip(MainboardChipVendor.NuvotonWinbond, MainboardChipModel.NuvotonNCT6798D);

            Assert.IsTrue(profile.Supports(identity, chip));

            return profile.Apply(identity, chip, readings).ToArray();
        }

        /// <summary>
        /// Verifies that apply supported ASUS NCT6799D profile.
        /// </summary>
        /// <param name="profile">The hardware or device profile that controls interpretation of the data.</param>
        /// <param name="productName">The product name used by the operation.</param>
        /// <param name="readings">The readings used by the operation.</param>
        /// <returns>The apply supported ASUS NCT6799D profile entries.</returns>
        private static MainboardSensorReading[] ApplySupportedAsusNct6799DProfile(
            ISuperIOBoardProfile profile,
            string productName,
            params MainboardSensorReading[] readings)
        {
            var identity = new MainboardIdentity("ASUSTeK COMPUTER INC.", productName);

            var chip = CreateChip(MainboardChipVendor.NuvotonWinbond, MainboardChipModel.NuvotonNCT6799D);

            Assert.IsTrue(profile.Supports(identity, chip));

            return profile.Apply(identity, chip, readings).ToArray();
        }

        /// <summary>
        /// Verifies that apply supported ASUS NCT6701D profile.
        /// </summary>
        /// <param name="profile">The hardware or device profile that controls interpretation of the data.</param>
        /// <param name="productName">The product name used by the operation.</param>
        /// <param name="readings">The readings used by the operation.</param>
        /// <returns>The apply supported ASUS NCT6701D profile entries.</returns>
        private static MainboardSensorReading[] ApplySupportedAsusNct6701DProfile(
            ISuperIOBoardProfile profile,
            string productName,
            params MainboardSensorReading[] readings)
        {
            var identity = new MainboardIdentity("ASUSTeK COMPUTER INC.", productName);

            var chip = CreateChip(MainboardChipVendor.NuvotonWinbond, MainboardChipModel.NuvotonNCT6701D);

            Assert.IsTrue(profile.Supports(identity, chip));

            return profile.Apply(identity, chip, readings).ToArray();
        }

        /// <summary>
        /// Verifies that apply supported ASUS ITE IT8771F profile.
        /// </summary>
        /// <param name="profile">The hardware or device profile that controls interpretation of the data.</param>
        /// <param name="productName">The product name used by the operation.</param>
        /// <param name="readings">The readings used by the operation.</param>
        /// <returns>The apply supported ASUS ITE IT8771F profile entries.</returns>
        private static MainboardSensorReading[] ApplySupportedAsusIteIT8771FProfile(
            ISuperIOBoardProfile profile,
            string productName,
            params MainboardSensorReading[] readings)
        {
            return ApplySupportedAsusIteProfile(profile, productName, MainboardChipModel.IteIT8771F, readings);
        }

        /// <summary>
        /// Verifies that apply supported ASUS ITE profile.
        /// </summary>
        /// <param name="profile">The hardware or device profile that controls interpretation of the data.</param>
        /// <param name="productName">The product name used by the operation.</param>
        /// <param name="chipModel">The chip model used by the operation.</param>
        /// <param name="readings">The readings used by the operation.</param>
        /// <returns>The apply supported ASUS ITE profile entries.</returns>
        private static MainboardSensorReading[] ApplySupportedAsusIteProfile(
            ISuperIOBoardProfile profile,
            string productName,
            MainboardChipModel chipModel,
            params MainboardSensorReading[] readings)
        {
            var identity = new MainboardIdentity("ASUSTeK COMPUTER INC.", productName);

            var chip = CreateChip(MainboardChipVendor.Ite, chipModel);

            Assert.IsTrue(profile.Supports(identity, chip));

            return profile.Apply(identity, chip, readings).ToArray();
        }

        /// <summary>
        /// Asserts the ASUS E35M1/P8H61/P8H67 ITE mappings.
        /// </summary>
        /// <param name="profile">The hardware or device profile that controls interpretation of the data.</param>
        /// <param name="productName">The product name used by the operation.</param>
        private static void AssertAsusE35M1AndP8H61P8H67IteProfile(ISuperIOBoardProfile profile, string productName)
        {
            var mapped = ApplySupportedAsusIteIT8771FProfile(
                profile,
                productName,
                CreateTemperatureReading("ITE.TEMP1"),
                CreateTemperatureReading("ITE.TEMP2"),
                CreateTemperatureReading("ITE.TEMP3"),
                CreateVoltageReading("ITE.VIN0"),
                CreateVoltageReading("ITE.VIN1"),
                CreateVoltageReading("ITE.VIN2"),
                CreateVoltageReading("ITE.VIN3"),
                CreateVoltageReading("ITE.VIN4"),
                CreateVoltageReading("ITE.VIN5"),
                CreateFanReading("ITE.FAN1"),
                CreateFanReading("ITE.FAN2"));

            CollectionAssert.AreEqual(
                new[]
                {
                    "ITE.TEMP1",
                    "ITE.TEMP2",
                    "ITE.VIN2",
                    "ITE.VIN3",
                    "ITE.VIN5",
                },
                mapped.Select(reading => reading.SensorID).ToArray());

            Assert.AreEqual("CPU"        , mapped.Single(reading => reading.SensorID == "ITE.TEMP1").Name);
            Assert.AreEqual("Motherboard", mapped.Single(reading => reading.SensorID == "ITE.TEMP2").Name);
            Assert.AreEqual("+12V"       , mapped.Single(reading => reading.SensorID == "ITE.VIN2").Name );
            Assert.AreEqual(4.16, mapped.Single(reading => reading.SensorID == "ITE.VIN2").Value.Value, 0.0001);
            Assert.AreEqual("+3.3V", mapped.Single(reading => reading.SensorID == "ITE.VIN3").Name);
            Assert.AreEqual(2.0, mapped.Single(reading => reading.SensorID == "ITE.VIN3").Value.Value, 0.0001);
            Assert.AreEqual("+5V", mapped.Single(reading => reading.SensorID == "ITE.VIN5").Name);
            Assert.AreEqual(1.75, mapped.Single(reading => reading.SensorID == "ITE.VIN5").Value.Value, 0.0001);
        }

        /// <summary>
        /// Asserts the ASUS P8H77 ITE mappings.
        /// </summary>
        /// <param name="profile">The hardware or device profile that controls interpretation of the data.</param>
        /// <param name="productName">The product name used by the operation.</param>
        private static void AssertAsusP8H77IteProfile(ISuperIOBoardProfile profile, string productName)
        {
            var mapped = ApplySupportedAsusIteIT8771FProfile(
                profile,
                productName,
                CreateTemperatureReading("ITE.TEMP1"),
                CreateTemperatureReading("ITE.TEMP2"),
                CreateTemperatureReading("ITE.TEMP3"),
                CreateVoltageReading("ITE.VIN0"),
                CreateVoltageReading("ITE.VIN2"),
                CreateVoltageReading("ITE.VIN3"),
                CreateVoltageReading("ITE.VIN4"),
                CreateVoltageReading("ITE.VIN5"),
                CreateFanReading("ITE.FAN1"),
                CreateFanReading("ITE.FAN2"),
                CreateFanReading("ITE.FAN3"));

            CollectionAssert.AreEqual(
                new[]
                {
                    "ITE.TEMP1",
                    "ITE.TEMP2",
                    "ITE.VIN2",
                    "ITE.VIN3",
                    "ITE.VIN4",
                    "ITE.FAN1",
                    "ITE.FAN2",
                },
                mapped.Select(reading => reading.SensorID).ToArray());

            Assert.AreEqual("CPU"        , mapped.Single(reading => reading.SensorID == "ITE.TEMP1").Name);
            Assert.AreEqual("Motherboard", mapped.Single(reading => reading.SensorID == "ITE.TEMP2").Name);
            Assert.AreEqual("+12V"       , mapped.Single(reading => reading.SensorID == "ITE.VIN2").Name );
            Assert.AreEqual(6.0, mapped.Single(reading => reading.SensorID == "ITE.VIN2").Value.Value, 0.0001);
            Assert.AreEqual("+5V", mapped.Single(reading => reading.SensorID == "ITE.VIN3").Name);
            Assert.AreEqual(2.5, mapped.Single(reading => reading.SensorID == "ITE.VIN3").Value.Value, 0.0001);
            Assert.AreEqual("+3.3V", mapped.Single(reading => reading.SensorID == "ITE.VIN4").Name);
            Assert.AreEqual(1.649, mapped.Single(reading => reading.SensorID == "ITE.VIN4").Value.Value, 0.0001);
            Assert.AreEqual("CPU"     , mapped.Single(reading => reading.SensorID == "ITE.FAN1").Name);
            Assert.AreEqual("Chassis1", mapped.Single(reading => reading.SensorID == "ITE.FAN2").Name);
        }

        /// <summary>
        /// Asserts the ASUS 970 Pro ITE mappings.
        /// </summary>
        /// <param name="profile">The hardware or device profile that controls interpretation of the data.</param>
        /// <param name="productName">The product name used by the operation.</param>
        private static void AssertAsusAmd970ProIteProfile(ISuperIOBoardProfile profile, string productName)
        {
            var mapped = ApplySupportedAsusIteProfile(
                profile,
                productName,
                MainboardChipModel.IteIT8721F,
                CreateTemperatureReading("ITE.TEMP1"),
                CreateTemperatureReading("ITE.TEMP2"),
                CreateTemperatureReading("ITE.TEMP3"),
                CreateVoltageReading("ITE.VIN0"),
                CreateVoltageReading("ITE.VIN1"),
                CreateVoltageReading("ITE.VIN2"),
                CreateVoltageReading("ITE.VIN3"),
                CreateVoltageReading("ITE.VIN4"),
                CreateVoltageReading("ITE.VIN5"),
                CreateFanReading("ITE.FAN1"),
                CreateFanReading("ITE.FAN2"),
                CreateFanReading("ITE.FAN3"),
                CreateFanReading("ITE.FAN4"),
                CreateFanReading("ITE.FAN5"),
                CreateFanReading("ITE.FAN6"));

            CollectionAssert.AreEqual(
                new[]
                {
                    "ITE.TEMP1",
                    "ITE.TEMP2",
                    "ITE.VIN0",
                    "ITE.VIN1",
                    "ITE.VIN2",
                    "ITE.VIN3",
                    "ITE.VIN5",
                    "ITE.FAN1",
                    "ITE.FAN2",
                    "ITE.FAN3",
                    "ITE.FAN4",
                    "ITE.FAN5",
                },
                mapped.Select(reading => reading.SensorID).ToArray());

            Assert.AreEqual("CPU"        , mapped.Single(reading => reading.SensorID == "ITE.TEMP1").Name);
            Assert.AreEqual("Motherboard", mapped.Single(reading => reading.SensorID == "ITE.TEMP2").Name);
            Assert.AreEqual("+12V"       , mapped.Single(reading => reading.SensorID == "ITE.VIN0").Name );
            Assert.AreEqual(4.29, mapped.Single(reading => reading.SensorID == "ITE.VIN0").Value.Value, 0.0001);
            Assert.AreEqual("+5V", mapped.Single(reading => reading.SensorID == "ITE.VIN1").Name);
            Assert.AreEqual(1.78571428571429, mapped.Single(reading => reading.SensorID == "ITE.VIN1").Value.Value, 0.0001);
            Assert.AreEqual("Vcore", mapped.Single(reading => reading.SensorID == "ITE.VIN2").Name);
            Assert.AreEqual("+3.3V", mapped.Single(reading => reading.SensorID == "ITE.VIN3").Name);
            Assert.AreEqual(2.0, mapped.Single(reading => reading.SensorID == "ITE.VIN3").Value.Value, 0.0001);
            Assert.AreEqual("VDDA"      , mapped.Single(reading => reading.SensorID == "ITE.VIN5").Name);
            Assert.AreEqual("CPU"       , mapped.Single(reading => reading.SensorID == "ITE.FAN1").Name);
            Assert.AreEqual("Water Pump", mapped.Single(reading => reading.SensorID == "ITE.FAN2").Name);
            Assert.AreEqual("Chassis 1" , mapped.Single(reading => reading.SensorID == "ITE.FAN3").Name);
            Assert.AreEqual("Chassis 2" , mapped.Single(reading => reading.SensorID == "ITE.FAN4").Name);
            Assert.AreEqual("Chassis 3" , mapped.Single(reading => reading.SensorID == "ITE.FAN5").Name);
        }

        /// <summary>
        /// Asserts the ASUS Sabertooth 990FX R3.0 ITE mappings.
        /// </summary>
        /// <param name="profile">The hardware or device profile that controls interpretation of the data.</param>
        /// <param name="productName">The product name used by the operation.</param>
        private static void AssertAsusSabertooth990FxR30IteProfile(ISuperIOBoardProfile profile, string productName)
        {
            var mapped = ApplySupportedAsusIteProfile(
                profile,
                productName,
                MainboardChipModel.IteIT8721F,
                CreateTemperatureReading("ITE.TEMP1"),
                CreateTemperatureReading("ITE.TEMP2"),
                CreateTemperatureReading("ITE.TEMP3"),
                CreateVoltageReading("ITE.VIN0"),
                CreateVoltageReading("ITE.VIN1"),
                CreateVoltageReading("ITE.VIN2"),
                CreateVoltageReading("ITE.VIN3"),
                CreateVoltageReading("ITE.VIN4"),
                CreateVoltageReading("ITE.VIN5"),
                CreateFanReading("ITE.FAN1"),
                CreateFanReading("ITE.FAN2"),
                CreateFanReading("ITE.FAN3"),
                CreateFanReading("ITE.FAN4"),
                CreateFanReading("ITE.FAN5"),
                CreateFanReading("ITE.FAN6"));

            CollectionAssert.AreEqual(
                new[]
                {
                    "ITE.TEMP1",
                    "ITE.TEMP2",
                    "ITE.VIN0",
                    "ITE.VIN1",
                    "ITE.VIN2",
                    "ITE.VIN3",
                    "ITE.VIN5",
                    "ITE.FAN1",
                    "ITE.FAN2",
                    "ITE.FAN3",
                    "ITE.FAN4",
                    "ITE.FAN5",
                },
                mapped.Select(reading => reading.SensorID).ToArray());

            Assert.AreEqual("CPU"        , mapped.Single(reading => reading.SensorID == "ITE.TEMP1").Name);
            Assert.AreEqual("Motherboard", mapped.Single(reading => reading.SensorID == "ITE.TEMP2").Name);
            Assert.AreEqual("+12V"       , mapped.Single(reading => reading.SensorID == "ITE.VIN0").Name );
            Assert.AreEqual(4.29317269076305, mapped.Single(reading => reading.SensorID == "ITE.VIN0").Value.Value, 0.0001);
            Assert.AreEqual("+5V", mapped.Single(reading => reading.SensorID == "ITE.VIN1").Name);
            Assert.AreEqual(1.78666666666667, mapped.Single(reading => reading.SensorID == "ITE.VIN1").Value.Value, 0.0001);
            Assert.AreEqual("Vcore", mapped.Single(reading => reading.SensorID == "ITE.VIN2").Name);
            Assert.AreEqual("+3.3V", mapped.Single(reading => reading.SensorID == "ITE.VIN3").Name);
            Assert.AreEqual(2.0, mapped.Single(reading => reading.SensorID == "ITE.VIN3").Value.Value, 0.0001);
            Assert.AreEqual("VDDA"      , mapped.Single(reading => reading.SensorID == "ITE.VIN5").Name);
            Assert.AreEqual("CPU"       , mapped.Single(reading => reading.SensorID == "ITE.FAN1").Name);
            Assert.AreEqual("Water Pump", mapped.Single(reading => reading.SensorID == "ITE.FAN2").Name);
            Assert.AreEqual("Chassis1"  , mapped.Single(reading => reading.SensorID == "ITE.FAN3").Name);
            Assert.AreEqual("Chassis2"  , mapped.Single(reading => reading.SensorID == "ITE.FAN4").Name);
            Assert.AreEqual("Chassis3"  , mapped.Single(reading => reading.SensorID == "ITE.FAN5").Name);
        }

        /// <summary>
        /// Asserts the ASUS Sabertooth 990FX ITE mappings.
        /// </summary>
        /// <param name="profile">The hardware or device profile that controls interpretation of the data.</param>
        /// <param name="productName">The product name used by the operation.</param>
        private static void AssertAsusSabertooth990FxIteProfile(ISuperIOBoardProfile profile, string productName)
        {
            var mapped = ApplySupportedAsusIteProfile(
                profile,
                productName,
                MainboardChipModel.IteIT8721F,
                CreateTemperatureReading("ITE.TEMP1"),
                CreateTemperatureReading("ITE.TEMP2"),
                CreateTemperatureReading("ITE.TEMP3"),
                CreateVoltageReading("ITE.VIN0"),
                CreateVoltageReading("ITE.VIN1"),
                CreateVoltageReading("ITE.VIN2"),
                CreateVoltageReading("ITE.VIN3"),
                CreateVoltageReading("ITE.VIN4"),
                CreateVoltageReading("ITE.VIN5"),
                CreateFanReading("ITE.FAN1"),
                CreateFanReading("ITE.FAN2"),
                CreateFanReading("ITE.FAN3"),
                CreateFanReading("ITE.FAN4"));

            CollectionAssert.AreEqual(
                new[]
                {
                    "ITE.TEMP1",
                    "ITE.TEMP2",
                    "ITE.VIN0",
                    "ITE.VIN1",
                    "ITE.VIN2",
                    "ITE.VIN3",
                    "ITE.VIN5",
                    "ITE.FAN1",
                    "ITE.FAN2",
                    "ITE.FAN3",
                },
                mapped.Select(reading => reading.SensorID).ToArray());

            Assert.AreEqual("CPU"        , mapped.Single(reading => reading.SensorID == "ITE.TEMP1").Name);
            Assert.AreEqual("Motherboard", mapped.Single(reading => reading.SensorID == "ITE.TEMP2").Name);
            Assert.AreEqual("+12V"       , mapped.Single(reading => reading.SensorID == "ITE.VIN0").Name );
            Assert.AreEqual(4.29317269076305, mapped.Single(reading => reading.SensorID == "ITE.VIN0").Value.Value, 0.0001);
            Assert.AreEqual("+5V", mapped.Single(reading => reading.SensorID == "ITE.VIN1").Name);
            Assert.AreEqual(1.78666666666667, mapped.Single(reading => reading.SensorID == "ITE.VIN1").Value.Value, 0.0001);
            Assert.AreEqual("Vcore", mapped.Single(reading => reading.SensorID == "ITE.VIN2").Name);
            Assert.AreEqual("+3.3V", mapped.Single(reading => reading.SensorID == "ITE.VIN3").Name);
            Assert.AreEqual(2.0, mapped.Single(reading => reading.SensorID == "ITE.VIN3").Value.Value, 0.0001);
            Assert.AreEqual("VDDA"    , mapped.Single(reading => reading.SensorID == "ITE.VIN5").Name);
            Assert.AreEqual("CPU"     , mapped.Single(reading => reading.SensorID == "ITE.FAN1").Name);
            Assert.AreEqual("OPT"     , mapped.Single(reading => reading.SensorID == "ITE.FAN2").Name);
            Assert.AreEqual("Chassis1", mapped.Single(reading => reading.SensorID == "ITE.FAN3").Name);
        }

        /// <summary>
        /// Asserts the ASUS F1-series ITE mappings.
        /// </summary>
        /// <param name="profile">The hardware or device profile that controls interpretation of the data.</param>
        /// <param name="productName">The product name used by the operation.</param>
        private static void AssertAsusF1SeriesIteProfile(ISuperIOBoardProfile profile, string productName)
        {
            var mapped = ApplySupportedAsusIteProfile(
                profile,
                productName,
                MainboardChipModel.IteIT8728F,
                CreateTemperatureReading("ITE.TEMP1"),
                CreateTemperatureReading("ITE.TEMP2"),
                CreateTemperatureReading("ITE.TEMP3"),
                CreateVoltageReading("ITE.VIN0"),
                CreateVoltageReading("ITE.VIN1"),
                CreateVoltageReading("ITE.VIN2"),
                CreateVoltageReading("ITE.VIN3"),
                CreateVoltageReading("ITE.VIN4"),
                CreateVoltageReading("ITE.VIN5"),
                CreateFanReading("ITE.FAN1"),
                CreateFanReading("ITE.FAN2"),
                CreateFanReading("ITE.FAN3"),
                CreateFanReading("ITE.FAN4"),
                CreateFanReading("ITE.FAN5"),
                CreateFanReading("ITE.FAN6"));

            CollectionAssert.AreEqual(
                new[]
                {
                    "ITE.TEMP1",
                    "ITE.TEMP2",
                    "ITE.VIN0",
                    "ITE.VIN2",
                    "ITE.VIN3",
                    "ITE.VIN4",
                    "ITE.FAN1",
                    "ITE.FAN2",
                    "ITE.FAN3",
                    "ITE.FAN4",
                    "ITE.FAN5",
                },
                mapped.Select(reading => reading.SensorID).ToArray());

            Assert.AreEqual("CPU"        , mapped.Single(reading => reading.SensorID == "ITE.TEMP1").Name);
            Assert.AreEqual("Motherboard", mapped.Single(reading => reading.SensorID == "ITE.TEMP2").Name);
            Assert.AreEqual("Vcore"      , mapped.Single(reading => reading.SensorID == "ITE.VIN0").Name );
            Assert.AreEqual("+12V"       , mapped.Single(reading => reading.SensorID == "ITE.VIN2").Name );
            Assert.AreEqual(6.42553191489362, mapped.Single(reading => reading.SensorID == "ITE.VIN2").Value.Value, 0.0001);
            Assert.AreEqual("+5V", mapped.Single(reading => reading.SensorID == "ITE.VIN3").Name);
            Assert.AreEqual(2.5, mapped.Single(reading => reading.SensorID == "ITE.VIN3").Value.Value, 0.0001);
            Assert.AreEqual("+3.3V", mapped.Single(reading => reading.SensorID == "ITE.VIN4").Name);
            Assert.AreEqual(1.65, mapped.Single(reading => reading.SensorID == "ITE.VIN4").Value.Value, 0.0001);
            Assert.AreEqual("CPU"     , mapped.Single(reading => reading.SensorID == "ITE.FAN1").Name);
            Assert.AreEqual("Chassis1", mapped.Single(reading => reading.SensorID == "ITE.FAN2").Name);
            Assert.AreEqual("Chassis2", mapped.Single(reading => reading.SensorID == "ITE.FAN3").Name);
            Assert.AreEqual("Power"   , mapped.Single(reading => reading.SensorID == "ITE.FAN4").Name);
            Assert.AreEqual("Chassis3", mapped.Single(reading => reading.SensorID == "ITE.FAN5").Name);
        }

        /// <summary>
        /// Asserts the ASUS FM2/AM1 ITE mappings.
        /// </summary>
        /// <param name="profile">The hardware or device profile that controls interpretation of the data.</param>
        /// <param name="productName">The product name used by the operation.</param>
        private static void AssertAsusFm2AndAm1IteProfile(ISuperIOBoardProfile profile, string productName)
        {
            AssertAsusFm2AndAm1IteProfile(profile, productName, MainboardChipModel.IteIT8603F);
            AssertAsusFm2AndAm1IteProfile(profile, productName, MainboardChipModel.IteIT8623E);
        }

        /// <summary>
        /// Asserts the ASUS AMD 300/400-series mainstream ITE mappings.
        /// </summary>
        /// <param name="profile">The hardware or device profile that controls interpretation of the data.</param>
        /// <param name="productName">The product name used by the operation.</param>
        private static void AssertAsusAmd300400MainstreamIteProfile(ISuperIOBoardProfile profile, string productName)
        {
            AssertAsusAmd300400MainstreamIteProfile(profile, productName, MainboardChipModel.IteIT8655E);
            AssertAsusAmd300400MainstreamIteProfile(profile, productName, MainboardChipModel.IteIT8665E);
        }

        /// <summary>
        /// Asserts the ASUS AMD 300/400-series mainstream ITE mappings.
        /// </summary>
        /// <param name="profile">The hardware or device profile that controls interpretation of the data.</param>
        /// <param name="productName">The product name used by the operation.</param>
        /// <param name="chipModel">The chip model used by the operation.</param>
        private static void AssertAsusAmd300400MainstreamIteProfile(
            ISuperIOBoardProfile profile,
            string productName,
            MainboardChipModel chipModel)
        {
            var mapped = ApplySupportedAsusIteProfile(
                profile,
                productName,
                chipModel,
                CreateTemperatureReading("ITE.TEMP1"),
                CreateTemperatureReading("ITE.TEMP2"),
                CreateTemperatureReading("ITE.TEMP3"),
                CreateVoltageReading("ITE.VIN0"),
                CreateVoltageReading("ITE.VIN1"),
                CreateVoltageReading("ITE.VIN2"),
                CreateVoltageReading("ITE.VIN3"),
                CreateVoltageReading("ITE.VIN4"),
                CreateFanReading("ITE.FAN1"),
                CreateFanReading("ITE.FAN2"),
                CreateFanReading("ITE.FAN3"),
                CreateFanReading("ITE.FAN4"),
                CreateFanReading("ITE.FAN5"),
                CreateFanReading("ITE.FAN6"));

            CollectionAssert.AreEqual(
                new[]
                {
                    "ITE.TEMP1",
                    "ITE.TEMP2",
                    "ITE.VIN0",
                    "ITE.VIN2",
                    "ITE.VIN3",
                    "ITE.FAN1",
                    "ITE.FAN2",
                    "ITE.FAN3",
                    "ITE.FAN4",
                    "ITE.FAN6",
                },
                mapped.Select(reading => reading.SensorID).ToArray());

            Assert.AreEqual("CPU"        , mapped.Single(reading => reading.SensorID == "ITE.TEMP1").Name);
            Assert.AreEqual("Motherboard", mapped.Single(reading => reading.SensorID == "ITE.TEMP2").Name);
            Assert.AreEqual("VDDCR CPU"  , mapped.Single(reading => reading.SensorID == "ITE.VIN0").Name );
            Assert.AreEqual("+12V"       , mapped.Single(reading => reading.SensorID == "ITE.VIN2").Name );
            Assert.AreEqual(6.0, mapped.Single(reading => reading.SensorID == "ITE.VIN2").Value.Value, 0.0001);
            Assert.AreEqual("+5V", mapped.Single(reading => reading.SensorID == "ITE.VIN3").Name);
            Assert.AreEqual(2.5, mapped.Single(reading => reading.SensorID == "ITE.VIN3").Value.Value, 0.0001);
            Assert.AreEqual("CPU"     , mapped.Single(reading => reading.SensorID == "ITE.FAN1").Name);
            Assert.AreEqual("Chassis1", mapped.Single(reading => reading.SensorID == "ITE.FAN2").Name);
            Assert.AreEqual("Chassis2", mapped.Single(reading => reading.SensorID == "ITE.FAN3").Name);
            Assert.AreEqual("Chassis3", mapped.Single(reading => reading.SensorID == "ITE.FAN4").Name);
            Assert.AreEqual("AIO Pump", mapped.Single(reading => reading.SensorID == "ITE.FAN6").Name);
        }

        /// <summary>
        /// Asserts the ASUS Prime X370/X470 and Strix X470-F ITE mappings.
        /// </summary>
        /// <param name="profile">The hardware or device profile that controls interpretation of the data.</param>
        /// <param name="productName">The product name used by the operation.</param>
        private static void AssertAsusPrimeX370X470AndStrixX470FIteProfile(
            ISuperIOBoardProfile profile,
            string productName)
        {
            var mapped = ApplySupportedAsusIteProfile(
                profile,
                productName,
                MainboardChipModel.IteIT8665E,
                CreateTemperatureReading("ITE.TEMP1"),
                CreateTemperatureReading("ITE.TEMP2"),
                CreateTemperatureReading("ITE.TEMP3"),
                CreateVoltageReading("ITE.VIN0"),
                CreateVoltageReading("ITE.VIN1"),
                CreateVoltageReading("ITE.VIN2"),
                CreateVoltageReading("ITE.VIN3"),
                CreateVoltageReading("ITE.VIN4"),
                CreateFanReading("ITE.FAN1"),
                CreateFanReading("ITE.FAN2"),
                CreateFanReading("ITE.FAN3"),
                CreateFanReading("ITE.FAN4"),
                CreateFanReading("ITE.FAN5"),
                CreateFanReading("ITE.FAN6"));

            CollectionAssert.AreEqual(
                new[]
                {
                    "ITE.TEMP1",
                    "ITE.TEMP2",
                    "ITE.VIN0",
                    "ITE.VIN2",
                    "ITE.VIN3",
                    "ITE.FAN1",
                    "ITE.FAN2",
                    "ITE.FAN3",
                    "ITE.FAN4",
                    "ITE.FAN5",
                    "ITE.FAN6",
                },
                mapped.Select(reading => reading.SensorID).ToArray());

            Assert.AreEqual("CPU"        , mapped.Single(reading => reading.SensorID == "ITE.TEMP1").Name);
            Assert.AreEqual("Motherboard", mapped.Single(reading => reading.SensorID == "ITE.TEMP2").Name);
            Assert.AreEqual("VDDCR CPU"  , mapped.Single(reading => reading.SensorID == "ITE.VIN0").Name );
            Assert.AreEqual("+12V"       , mapped.Single(reading => reading.SensorID == "ITE.VIN2").Name );
            Assert.AreEqual(6.0, mapped.Single(reading => reading.SensorID == "ITE.VIN2").Value.Value, 0.0001);
            Assert.AreEqual("+5V", mapped.Single(reading => reading.SensorID == "ITE.VIN3").Name);
            Assert.AreEqual(2.5, mapped.Single(reading => reading.SensorID == "ITE.VIN3").Value.Value, 0.0001);
            Assert.AreEqual("CPU"        , mapped.Single(reading => reading.SensorID == "ITE.FAN1").Name);
            Assert.AreEqual("Chassis1"   , mapped.Single(reading => reading.SensorID == "ITE.FAN2").Name);
            Assert.AreEqual("Chassis2"   , mapped.Single(reading => reading.SensorID == "ITE.FAN3").Name);
            Assert.AreEqual("Chassis3"   , mapped.Single(reading => reading.SensorID == "ITE.FAN4").Name);
            Assert.AreEqual("AIO Pump"   , mapped.Single(reading => reading.SensorID == "ITE.FAN5").Name);
            Assert.AreEqual("Water Pump+", mapped.Single(reading => reading.SensorID == "ITE.FAN6").Name);
        }

        /// <summary>
        /// Asserts the ASUS Strix X370-F ITE mappings.
        /// </summary>
        /// <param name="profile">The hardware or device profile that controls interpretation of the data.</param>
        /// <param name="productName">The product name used by the operation.</param>
        private static void AssertAsusStrixX370FIteProfile(ISuperIOBoardProfile profile, string productName)
        {
            var mapped = ApplySupportedAsusIteProfile(
                profile,
                productName,
                MainboardChipModel.IteIT8665E,
                CreateTemperatureReading("ITE.TEMP1"),
                CreateTemperatureReading("ITE.TEMP2"),
                CreateTemperatureReading("ITE.TEMP3"),
                CreateVoltageReading("ITE.VIN0"),
                CreateVoltageReading("ITE.VIN1"),
                CreateVoltageReading("ITE.VIN2"),
                CreateVoltageReading("ITE.VIN3"),
                CreateVoltageReading("ITE.VIN4"),
                CreateFanReading("ITE.FAN1"),
                CreateFanReading("ITE.FAN2"),
                CreateFanReading("ITE.FAN3"),
                CreateFanReading("ITE.FAN4"),
                CreateFanReading("ITE.FAN5"),
                CreateFanReading("ITE.FAN6"));

            AssertAsusPrimeX370X470AndStrixX470FSensorLayout(mapped);

            Assert.AreEqual(1.95357142857143, mapped.Single(reading => reading.SensorID == "ITE.VIN0").Value.Value, 0.0001);
        }

        /// <summary>
        /// Asserts the ASUS Strix X370-I/B350/B450 ITE mappings.
        /// </summary>
        /// <param name="profile">The hardware or device profile that controls interpretation of the data.</param>
        /// <param name="productName">The product name used by the operation.</param>
        private static void AssertAsusStrixX370IAndB350B450IteProfile(ISuperIOBoardProfile profile, string productName)
        {
            var mapped = ApplySupportedAsusIteProfile(
                profile,
                productName,
                MainboardChipModel.IteIT8665E,
                CreateTemperatureReading("ITE.TEMP1"),
                CreateTemperatureReading("ITE.TEMP2"),
                CreateTemperatureReading("ITE.TEMP3"),
                CreateVoltageReading("ITE.VIN0"),
                CreateVoltageReading("ITE.VIN1"),
                CreateVoltageReading("ITE.VIN2"),
                CreateVoltageReading("ITE.VIN3"),
                CreateVoltageReading("ITE.VIN4"),
                CreateFanReading("ITE.FAN1"),
                CreateFanReading("ITE.FAN2"),
                CreateFanReading("ITE.FAN3"),
                CreateFanReading("ITE.FAN4"),
                CreateFanReading("ITE.FAN5"),
                CreateFanReading("ITE.FAN6"));

            CollectionAssert.AreEqual(
                new[]
                {
                    "ITE.TEMP1",
                    "ITE.TEMP2",
                    "ITE.VIN0",
                    "ITE.VIN2",
                    "ITE.VIN3",
                    "ITE.FAN1",
                    "ITE.FAN2",
                    "ITE.FAN3",
                    "ITE.FAN4",
                    "ITE.FAN6",
                },
                mapped.Select(reading => reading.SensorID).ToArray());

            Assert.AreEqual("CPU"        , mapped.Single(reading => reading.SensorID == "ITE.TEMP1").Name);
            Assert.AreEqual("Motherboard", mapped.Single(reading => reading.SensorID == "ITE.TEMP2").Name);
            Assert.AreEqual("VDDCR CPU"  , mapped.Single(reading => reading.SensorID == "ITE.VIN0").Name );
            Assert.AreEqual("+12V"       , mapped.Single(reading => reading.SensorID == "ITE.VIN2").Name );
            Assert.AreEqual(6.0, mapped.Single(reading => reading.SensorID == "ITE.VIN2").Value.Value, 0.0001);
            Assert.AreEqual("+5V", mapped.Single(reading => reading.SensorID == "ITE.VIN3").Name);
            Assert.AreEqual(2.5, mapped.Single(reading => reading.SensorID == "ITE.VIN3").Value.Value, 0.0001);
            Assert.AreEqual("CPU"     , mapped.Single(reading => reading.SensorID == "ITE.FAN1").Name);
            Assert.AreEqual("Chassis1", mapped.Single(reading => reading.SensorID == "ITE.FAN2").Name);
            Assert.AreEqual("Chassis2", mapped.Single(reading => reading.SensorID == "ITE.FAN3").Name);
            Assert.AreEqual("Chassis3", mapped.Single(reading => reading.SensorID == "ITE.FAN4").Name);
            Assert.AreEqual("AIO Pump", mapped.Single(reading => reading.SensorID == "ITE.FAN6").Name);
        }

        /// <summary>
        /// Asserts the ASUS Prime X370/X470 and Strix X470-F sensor layout mappings.
        /// </summary>
        /// <param name="mapped">The mapped used by the operation.</param>
        private static void AssertAsusPrimeX370X470AndStrixX470FSensorLayout(MainboardSensorReading[] mapped)
        {
            CollectionAssert.AreEqual(
                new[]
                {
                    "ITE.TEMP1",
                    "ITE.TEMP2",
                    "ITE.VIN0",
                    "ITE.VIN2",
                    "ITE.VIN3",
                    "ITE.FAN1",
                    "ITE.FAN2",
                    "ITE.FAN3",
                    "ITE.FAN4",
                    "ITE.FAN5",
                    "ITE.FAN6",
                },
                mapped.Select(reading => reading.SensorID).ToArray());

            Assert.AreEqual("CPU"        , mapped.Single(reading => reading.SensorID == "ITE.TEMP1").Name);
            Assert.AreEqual("Motherboard", mapped.Single(reading => reading.SensorID == "ITE.TEMP2").Name);
            Assert.AreEqual("VDDCR CPU"  , mapped.Single(reading => reading.SensorID == "ITE.VIN0").Name );
            Assert.AreEqual("+12V"       , mapped.Single(reading => reading.SensorID == "ITE.VIN2").Name );
            Assert.AreEqual(6.0, mapped.Single(reading => reading.SensorID == "ITE.VIN2").Value.Value, 0.0001);
            Assert.AreEqual("+5V", mapped.Single(reading => reading.SensorID == "ITE.VIN3").Name);
            Assert.AreEqual(2.5, mapped.Single(reading => reading.SensorID == "ITE.VIN3").Value.Value, 0.0001);
            Assert.AreEqual("CPU"        , mapped.Single(reading => reading.SensorID == "ITE.FAN1").Name);
            Assert.AreEqual("Chassis1"   , mapped.Single(reading => reading.SensorID == "ITE.FAN2").Name);
            Assert.AreEqual("Chassis2"   , mapped.Single(reading => reading.SensorID == "ITE.FAN3").Name);
            Assert.AreEqual("Chassis3"   , mapped.Single(reading => reading.SensorID == "ITE.FAN4").Name);
            Assert.AreEqual("AIO Pump"   , mapped.Single(reading => reading.SensorID == "ITE.FAN5").Name);
            Assert.AreEqual("Water Pump+", mapped.Single(reading => reading.SensorID == "ITE.FAN6").Name);
        }

        /// <summary>
        /// Asserts the ASUS Crosshair VI ITE mappings.
        /// </summary>
        /// <param name="profile">The hardware or device profile that controls interpretation of the data.</param>
        /// <param name="productName">The product name used by the operation.</param>
        private static void AssertAsusCrosshairViIteProfile(ISuperIOBoardProfile profile, string productName)
        {
            var mapped = ApplySupportedAsusIteProfile(
                profile,
                productName,
                MainboardChipModel.IteIT8665E,
                CreateCrosshairSensorReadings());

            AssertAsusCrosshairCoreProfileShape(mapped);

            Assert.AreEqual("CPU"        , mapped.Single(reading => reading.SensorID == "ITE.FAN1").Name);
            Assert.AreEqual("Chassis1"   , mapped.Single(reading => reading.SensorID == "ITE.FAN2").Name);
            Assert.AreEqual("Chassis2"   , mapped.Single(reading => reading.SensorID == "ITE.FAN3").Name);
            Assert.AreEqual("Chassis3"   , mapped.Single(reading => reading.SensorID == "ITE.FAN4").Name);
            Assert.AreEqual("AIO Pump"   , mapped.Single(reading => reading.SensorID == "ITE.FAN5").Name);
            Assert.AreEqual("Water Pump+", mapped.Single(reading => reading.SensorID == "ITE.FAN6").Name);
        }

        /// <summary>
        /// Asserts the ASUS Crosshair VI Extreme ITE mappings.
        /// </summary>
        /// <param name="profile">The hardware or device profile that controls interpretation of the data.</param>
        /// <param name="productName">The product name used by the operation.</param>
        private static void AssertAsusCrosshairViExtremeIteProfile(ISuperIOBoardProfile profile, string productName)
        {
            var mapped = ApplySupportedAsusIteProfile(
                profile,
                productName,
                MainboardChipModel.IteIT8665E,
                CreateCrosshairSensorReadings());

            CollectionAssert.AreEqual(
                new[]
                {
                    "ITE.TEMP1",
                    "ITE.TEMP2",
                    "ITE.TEMP3",
                    "ITE.VIN0",
                    "ITE.VIN1",
                    "ITE.VIN2",
                    "ITE.VIN3",
                    "ITE.VIN4",
                    "ITE.VIN5",
                    "ITE.VIN6",
                    "ITE.FAN1",
                    "ITE.FAN2",
                    "ITE.FAN3",
                    "ITE.FAN4",
                    "ITE.FAN6",
                },
                mapped.Select(reading => reading.SensorID).ToArray());

            AssertAsusCrosshairCoreNamesAndVoltages(mapped);

            Assert.AreEqual("CPU"        , mapped.Single(reading => reading.SensorID == "ITE.FAN1").Name);
            Assert.AreEqual("Chassis"    , mapped.Single(reading => reading.SensorID == "ITE.FAN2").Name);
            Assert.AreEqual("RAD fan 1"  , mapped.Single(reading => reading.SensorID == "ITE.FAN3").Name);
            Assert.AreEqual("RAD fan 2"  , mapped.Single(reading => reading.SensorID == "ITE.FAN4").Name);
            Assert.AreEqual("Water Pump+", mapped.Single(reading => reading.SensorID == "ITE.FAN6").Name);
        }

        /// <summary>
        /// Asserts the ASUS Crosshair VII ITE mappings.
        /// </summary>
        /// <param name="profile">The hardware or device profile that controls interpretation of the data.</param>
        /// <param name="productName">The product name used by the operation.</param>
        private static void AssertAsusCrosshairViiIteProfile(ISuperIOBoardProfile profile, string productName)
        {
            var mapped = ApplySupportedAsusIteProfile(
                profile,
                productName,
                MainboardChipModel.IteIT8665E,
                CreateCrosshairSensorReadings());

            CollectionAssert.AreEqual(
                new[]
                {
                    "ITE.TEMP1",
                    "ITE.TEMP2",
                    "ITE.TEMP3",
                    "ITE.VIN0",
                    "ITE.VIN1",
                    "ITE.VIN2",
                    "ITE.VIN3",
                    "ITE.VIN4",
                    "ITE.VIN6",
                    "ITE.FAN1",
                    "ITE.FAN2",
                    "ITE.FAN3",
                    "ITE.FAN4",
                    "ITE.FAN5",
                    "ITE.FAN6",
                },
                mapped.Select(reading => reading.SensorID).ToArray());

            Assert.AreEqual("CPU"         , mapped.Single(reading => reading.SensorID == "ITE.TEMP1").Name);
            Assert.AreEqual("Motherboard" , mapped.Single(reading => reading.SensorID == "ITE.TEMP2").Name);
            Assert.AreEqual("CPU (socket)", mapped.Single(reading => reading.SensorID == "ITE.TEMP3").Name);
            Assert.AreEqual("Vcore"       , mapped.Single(reading => reading.SensorID == "ITE.VIN0").Name );
            Assert.AreEqual("DRAM"        , mapped.Single(reading => reading.SensorID == "ITE.VIN1").Name );
            Assert.AreEqual("+12V"        , mapped.Single(reading => reading.SensorID == "ITE.VIN2").Name );
            Assert.AreEqual(5.0, mapped.Single(reading => reading.SensorID == "ITE.VIN2").Value.Value, 0.0001);
            Assert.AreEqual("+5V", mapped.Single(reading => reading.SensorID == "ITE.VIN3").Name);
            Assert.AreEqual(2.5, mapped.Single(reading => reading.SensorID == "ITE.VIN3").Value.Value, 0.0001);
            Assert.AreEqual("VDDSOC"  , mapped.Single(reading => reading.SensorID == "ITE.VIN4").Name);
            Assert.AreEqual("1.8V PLL", mapped.Single(reading => reading.SensorID == "ITE.VIN6").Name);
            Assert.AreEqual(2.0, mapped.Single(reading => reading.SensorID == "ITE.VIN6").Value.Value, 0.0001);
            Assert.AreEqual("CPU"        , mapped.Single(reading => reading.SensorID == "ITE.FAN1").Name);
            Assert.AreEqual("Chassis1"   , mapped.Single(reading => reading.SensorID == "ITE.FAN2").Name);
            Assert.AreEqual("Chassis2"   , mapped.Single(reading => reading.SensorID == "ITE.FAN3").Name);
            Assert.AreEqual("Chassis3"   , mapped.Single(reading => reading.SensorID == "ITE.FAN4").Name);
            Assert.AreEqual("HAMP fan"   , mapped.Single(reading => reading.SensorID == "ITE.FAN5").Name);
            Assert.AreEqual("Water Pump+", mapped.Single(reading => reading.SensorID == "ITE.FAN6").Name);
        }

        /// <summary>
        /// Asserts the ASUS Strix B450-I/X470-I ITE mappings.
        /// </summary>
        /// <param name="profile">The hardware or device profile that controls interpretation of the data.</param>
        /// <param name="productName">The product name used by the operation.</param>
        private static void AssertAsusStrixB450IAndX470IIteProfile(ISuperIOBoardProfile profile, string productName)
        {
            var mapped = ApplySupportedAsusIteProfile(
                profile,
                productName,
                MainboardChipModel.IteIT8665E,
                CreateCrosshairSensorReadings());

            CollectionAssert.AreEqual(
                new[]
                {
                    "ITE.TEMP1",
                    "ITE.TEMP2",
                    "ITE.VIN2",
                    "ITE.VIN3",
                    "ITE.FAN1",
                    "ITE.FAN2",
                    "ITE.FAN6",
                },
                mapped.Select(reading => reading.SensorID).ToArray());

            Assert.AreEqual("CPU"        , mapped.Single(reading => reading.SensorID == "ITE.TEMP1").Name);
            Assert.AreEqual("Motherboard", mapped.Single(reading => reading.SensorID == "ITE.TEMP2").Name);
            Assert.AreEqual("+12V"       , mapped.Single(reading => reading.SensorID == "ITE.VIN2").Name );
            Assert.AreEqual(6.0, mapped.Single(reading => reading.SensorID == "ITE.VIN2").Value.Value, 0.0001);
            Assert.AreEqual("+5V", mapped.Single(reading => reading.SensorID == "ITE.VIN3").Name);
            Assert.AreEqual(2.5, mapped.Single(reading => reading.SensorID == "ITE.VIN3").Value.Value, 0.0001);
            Assert.AreEqual("CPU"     , mapped.Single(reading => reading.SensorID == "ITE.FAN1").Name);
            Assert.AreEqual("Chassis" , mapped.Single(reading => reading.SensorID == "ITE.FAN2").Name);
            Assert.AreEqual("AIO Pump", mapped.Single(reading => reading.SensorID == "ITE.FAN6").Name);
        }

        /// <summary>
        /// Asserts the ASUS Zenith Extreme ITE mappings.
        /// </summary>
        /// <param name="profile">The hardware or device profile that controls interpretation of the data.</param>
        /// <param name="productName">The product name used by the operation.</param>
        private static void AssertAsusZenithExtremeIteProfile(ISuperIOBoardProfile profile, string productName)
        {
            var mapped = ApplySupportedAsusIteProfile(
                profile,
                productName,
                MainboardChipModel.IteIT8665E,
                CreateCrosshairSensorReadings());

            AssertSensorIDs(
                mapped,
                "ITE.TEMP1",
                "ITE.TEMP2",
                "ITE.TEMP3",
                "ITE.VIN0",
                "ITE.VIN1",
                "ITE.VIN2",
                "ITE.VIN3",
                "ITE.VIN4",
                "ITE.VIN5",
                "ITE.VIN6",
                "ITE.FAN1",
                "ITE.FAN2",
                "ITE.FAN3",
                "ITE.FAN4",
                "ITE.FAN6");

            Assert.AreEqual("CPU"         , mapped.Single(reading => reading.SensorID == "ITE.TEMP1").Name);
            Assert.AreEqual("Motherboard" , mapped.Single(reading => reading.SensorID == "ITE.TEMP2").Name);
            Assert.AreEqual("CPU (socket)", mapped.Single(reading => reading.SensorID == "ITE.TEMP3").Name);
            Assert.AreEqual("Vcore"       , mapped.Single(reading => reading.SensorID == "ITE.VIN0").Name );
            Assert.AreEqual(2.0, mapped.Single(reading => reading.SensorID == "ITE.VIN0").Value.Value, 0.0001);
            Assert.AreEqual("DRAM AB", mapped.Single(reading => reading.SensorID == "ITE.VIN1").Name);
            Assert.AreEqual(2.0, mapped.Single(reading => reading.SensorID == "ITE.VIN1").Value.Value, 0.0001);
            Assert.AreEqual("+12V", mapped.Single(reading => reading.SensorID == "ITE.VIN2").Name);
            Assert.AreEqual(6.0, mapped.Single(reading => reading.SensorID == "ITE.VIN2").Value.Value, 0.0001);
            Assert.AreEqual("+5V", mapped.Single(reading => reading.SensorID == "ITE.VIN3").Name);
            Assert.AreEqual(2.5, mapped.Single(reading => reading.SensorID == "ITE.VIN3").Value.Value, 0.0001);
            Assert.AreEqual("VDDSOC", mapped.Single(reading => reading.SensorID == "ITE.VIN4").Name);
            Assert.AreEqual(2.0, mapped.Single(reading => reading.SensorID == "ITE.VIN4").Value.Value, 0.0001);
            Assert.AreEqual("DRAM CD", mapped.Single(reading => reading.SensorID == "ITE.VIN5").Name);
            Assert.AreEqual(2.0, mapped.Single(reading => reading.SensorID == "ITE.VIN5").Value.Value, 0.0001);
            Assert.AreEqual("1.8V PLL", mapped.Single(reading => reading.SensorID == "ITE.VIN6").Name);
            Assert.AreEqual(2.0, mapped.Single(reading => reading.SensorID == "ITE.VIN6").Value.Value, 0.0001);
            Assert.AreEqual("CPU"        , mapped.Single(reading => reading.SensorID == "ITE.FAN1").Name);
            Assert.AreEqual("Chassis 1"  , mapped.Single(reading => reading.SensorID == "ITE.FAN2").Name);
            Assert.AreEqual("Chassis 2"  , mapped.Single(reading => reading.SensorID == "ITE.FAN3").Name);
            Assert.AreEqual("HAMP fan"   , mapped.Single(reading => reading.SensorID == "ITE.FAN4").Name);
            Assert.AreEqual("Water Pump+", mapped.Single(reading => reading.SensorID == "ITE.FAN6").Name);
        }

        /// <summary>
        /// Asserts the ASUS Crosshair VIII NCT6798 mappings.
        /// </summary>
        /// <param name="profile">The hardware or device profile that controls interpretation of the data.</param>
        /// <param name="productName">The product name used by the operation.</param>
        private static void AssertAsusCrosshairViiiNct6798Profile(ISuperIOBoardProfile profile, string productName)
        {
            var mapped = ApplySupportedAsusNct6798DProfile(profile, productName, CreateAsusNct6798Readings());

            AssertSensorIDs(
                mapped,
                "NCT6795D.TEMP0",
                "NCT6795D.TEMP7",
                "NCT6795D.TEMP8",
                "NCT6795D.VIN0",
                "NCT6795D.VIN1",
                "NCT6795D.VIN4",
                "NCT6795D.VIN6",
                "NCT6795D.VIN9",
                "NCT6795D.VIN10",
                "NCT6795D.VIN12",
                "NCT6795D.VIN13",
                "NCT6795D.VIN14",
                "NCT6795D.FAN1",
                "NCT6795D.FAN2",
                "NCT6795D.FAN3",
                "NCT6795D.FAN4",
                "NCT6795D.FAN5",
                "NCT6795D.FAN6",
                "NCT6795D.FAN7");

            AssertAsusNct6798CrosshairVoltages(mapped, true);

            AssertAsusCoreTemperatures(mapped);

            Assert.AreEqual("Chassis 1"     , mapped.Single(reading => reading.SensorID == "NCT6795D.FAN1").Name);
            Assert.AreEqual("CPU"           , mapped.Single(reading => reading.SensorID == "NCT6795D.FAN2").Name);
            Assert.AreEqual("Chassis 2/Rad1", mapped.Single(reading => reading.SensorID == "NCT6795D.FAN3").Name);
            Assert.AreEqual("Chassis 3"     , mapped.Single(reading => reading.SensorID == "NCT6795D.FAN4").Name);
            Assert.AreEqual("HAMP fan"      , mapped.Single(reading => reading.SensorID == "NCT6795D.FAN5").Name);
            Assert.AreEqual("W_PUMP+"       , mapped.Single(reading => reading.SensorID == "NCT6795D.FAN6").Name);
            Assert.AreEqual("AIO Pump"      , mapped.Single(reading => reading.SensorID == "NCT6795D.FAN7").Name);
        }

        /// <summary>
        /// Asserts the ASUS Crosshair VIII Dark/Pro WS X570 NCT6798 mappings.
        /// </summary>
        /// <param name="profile">The hardware or device profile that controls interpretation of the data.</param>
        /// <param name="productName">The product name used by the operation.</param>
        private static void AssertAsusCrosshairViiiDarkAndProWsX570Nct6798Profile(
            ISuperIOBoardProfile profile,
            string productName)
        {
            var mapped = ApplySupportedAsusNct6798DProfile(profile, productName, CreateAsusNct6798Readings());

            AssertAsusNct6798CrosshairA15LikeShape(mapped);

            AssertAsusNct6798CrosshairVoltages(mapped, false);

            AssertAsusCoreTemperatures(mapped);

            Assert.AreEqual("HAMP fan", mapped.Single(reading => reading.SensorID == "NCT6795D.FAN5").Name);
        }

        /// <summary>
        /// Asserts the ASUS Crosshair VIII Extreme NCT6798 mappings.
        /// </summary>
        /// <param name="profile">The hardware or device profile that controls interpretation of the data.</param>
        /// <param name="productName">The product name used by the operation.</param>
        private static void AssertAsusCrosshairViiiExtremeNct6798Profile(
            ISuperIOBoardProfile profile,
            string productName)
        {
            var mapped = ApplySupportedAsusNct6798DProfile(profile, productName, CreateAsusNct6798Readings());

            AssertAsusNct6798CrosshairA15LikeShape(mapped, true);

            AssertAsusNct6798CrosshairVoltages(mapped, false);

            AssertAsusCoreTemperatures(mapped);

            Assert.AreEqual("Chipset"     , mapped.Single(reading => reading.SensorID == "NCT6795D.TEMP13").Name);
            Assert.AreEqual("High Amp Fan", mapped.Single(reading => reading.SensorID == "NCT6795D.FAN5").Name  );
        }

        /// <summary>
        /// Asserts the ASUS Prime X570-P/TUF X570 NCT6798 mappings.
        /// </summary>
        /// <param name="profile">The hardware or device profile that controls interpretation of the data.</param>
        /// <param name="productName">The product name used by the operation.</param>
        private static void AssertAsusPrimeX570PAndTufX570Nct6798Profile(
            ISuperIOBoardProfile profile,
            string productName)
        {
            var mapped = ApplySupportedAsusNct6798DProfile(profile, productName, CreateAsusNct6798Readings());

            AssertSensorIDs(
                mapped,
                "NCT6795D.TEMP0",
                "NCT6795D.TEMP7",
                "NCT6795D.TEMP8",
                "NCT6795D.VIN0",
                "NCT6795D.VIN1",
                "NCT6795D.VIN4",
                "NCT6795D.FAN1",
                "NCT6795D.FAN2",
                "NCT6795D.FAN3",
                "NCT6795D.FAN4",
                "NCT6795D.FAN5",
                "NCT6795D.FAN6",
                "NCT6795D.FAN7");

            AssertAsusNct6798ModernVoltages(mapped, 1.0);

            AssertAsusCoreTemperatures(mapped);

            Assert.AreEqual("PCH"     , mapped.Single(reading => reading.SensorID == "NCT6795D.FAN5").Name);
            Assert.AreEqual("AIO Pump", mapped.Single(reading => reading.SensorID == "NCT6795D.FAN6").Name);
            Assert.AreEqual("CPU_OPT" , mapped.Single(reading => reading.SensorID == "NCT6795D.FAN7").Name);
        }

        /// <summary>
        /// Asserts the ASUS Strix X570 NCT6798 mappings.
        /// </summary>
        /// <param name="profile">The hardware or device profile that controls interpretation of the data.</param>
        /// <param name="productName">The product name used by the operation.</param>
        private static void AssertAsusStrixX570Nct6798Profile(ISuperIOBoardProfile profile, string productName)
        {
            var mapped = ApplySupportedAsusNct6798DProfile(profile, productName, CreateAsusNct6798Readings());

            AssertAsusNct6798ModernSixFanShape(mapped, true, "M.2 Fan");

            AssertAsusNct6798ModernVoltages(mapped, 1.0);

            AssertAsusCoreTemperatures(mapped);

            Assert.AreEqual("Chipset", mapped.Single(reading => reading.SensorID == "NCT6795D.TEMP13").Name);
            Assert.AreEqual("M.2 Fan", mapped.Single(reading => reading.SensorID == "NCT6795D.FAN4").Name  );
        }

        /// <summary>
        /// Asserts the ASUS Prime X570-Pro NCT6798 mappings.
        /// </summary>
        /// <param name="profile">The hardware or device profile that controls interpretation of the data.</param>
        /// <param name="productName">The product name used by the operation.</param>
        private static void AssertAsusPrimeX570ProNct6798Profile(ISuperIOBoardProfile profile, string productName)
        {
            var mapped = ApplySupportedAsusNct6798DProfile(profile, productName, CreateAsusNct6798Readings());

            AssertAsusNct6798ModernSixFanShape(mapped, false);

            AssertAsusNct6798ModernVoltages(mapped, 1.0);

            AssertAsusCoreTemperatures(mapped);
        }

        /// <summary>
        /// Asserts the ASUS TUF B550M/Prime B550 NCT6798 mappings.
        /// </summary>
        /// <param name="profile">The hardware or device profile that controls interpretation of the data.</param>
        /// <param name="productName">The product name used by the operation.</param>
        private static void AssertAsusTufB550MAndPrimeB550Nct6798Profile(
            ISuperIOBoardProfile profile,
            string productName)
        {
            var mapped = ApplySupportedAsusNct6798DProfile(profile, productName, CreateAsusNct6798Readings());

            AssertSensorIDs(
                mapped,
                "NCT6795D.TEMP0",
                "NCT6795D.TEMP7",
                "NCT6795D.TEMP8",
                "NCT6795D.VIN0",
                "NCT6795D.VIN1",
                "NCT6795D.VIN4",
                "NCT6795D.FAN1",
                "NCT6795D.FAN2",
                "NCT6795D.FAN3",
                "NCT6795D.FAN4",
                "NCT6795D.FAN6",
                "NCT6795D.FAN7");

            AssertAsusNct6798ModernVoltages(mapped, 2.0);

            AssertAsusCoreTemperatures(mapped);

            Assert.AreEqual("AIO Pump", mapped.Single(reading => reading.SensorID == "NCT6795D.FAN6").Name);
            Assert.AreEqual("CPU_OPT" , mapped.Single(reading => reading.SensorID == "NCT6795D.FAN7").Name);
        }

        /// <summary>
        /// Asserts the ASUS Strix B550-XE/-E/-I NCT6798 mappings.
        /// </summary>
        /// <param name="profile">The hardware or device profile that controls interpretation of the data.</param>
        /// <param name="productName">The product name used by the operation.</param>
        private static void AssertAsusStrixB550XeEINct6798Profile(ISuperIOBoardProfile profile, string productName)
        {
            var mapped = ApplySupportedAsusNct6798DProfile(profile, productName, CreateAsusNct6798Readings());

            AssertSensorIDs(
                mapped,
                "NCT6795D.TEMP0",
                "NCT6795D.TEMP7",
                "NCT6795D.TEMP8",
                "NCT6795D.VIN0",
                "NCT6795D.VIN1",
                "NCT6795D.VIN4",
                "NCT6795D.FAN1",
                "NCT6795D.FAN2",
                "NCT6795D.FAN3",
                "NCT6795D.FAN4",
                "NCT6795D.FAN5");

            AssertAsusNct6798ModernVoltages(mapped, 2.0);

            AssertAsusCoreTemperatures(mapped);

            Assert.AreEqual("AIO Pump", mapped.Single(reading => reading.SensorID == "NCT6795D.FAN5").Name);
        }

        /// <summary>
        /// Asserts the ASUS Strix B550/TUF B550-Plus/Prime B550-Plus NCT6798 mappings.
        /// </summary>
        /// <param name="profile">The hardware or device profile that controls interpretation of the data.</param>
        /// <param name="productName">The product name used by the operation.</param>
        private static void AssertAsusStrixB550AndTufPrimeB550PlusNct6798Profile(
            ISuperIOBoardProfile profile,
            string productName)
        {
            var mapped = ApplySupportedAsusNct6798DProfile(profile, productName, CreateAsusNct6798Readings());

            AssertSensorIDs(
                mapped,
                "NCT6795D.TEMP0",
                "NCT6795D.TEMP3",
                "NCT6795D.TEMP4",
                "NCT6795D.TEMP7",
                "NCT6795D.TEMP8",
                "NCT6795D.VIN0",
                "NCT6795D.VIN1",
                "NCT6795D.VIN4",
                "NCT6795D.FAN1",
                "NCT6795D.FAN2",
                "NCT6795D.FAN3",
                "NCT6795D.FAN4",
                "NCT6795D.FAN6",
                "NCT6795D.FAN7");

            AssertAsusNct6798ModernVoltages(mapped, 2.0);

            Assert.AreEqual("Motherboard", mapped.Single(reading => reading.SensorID == "NCT6795D.TEMP0").Name);
            Assert.AreEqual("Chipset"    , mapped.Single(reading => reading.SensorID == "NCT6795D.TEMP3").Name);
            Assert.AreEqual("T Sensor"   , mapped.Single(reading => reading.SensorID == "NCT6795D.TEMP4").Name);
            Assert.AreEqual("CPU Package", mapped.Single(reading => reading.SensorID == "NCT6795D.TEMP7").Name);
            Assert.AreEqual("CPU"        , mapped.Single(reading => reading.SensorID == "NCT6795D.TEMP8").Name);
            Assert.AreEqual("AIO Pump"   , mapped.Single(reading => reading.SensorID == "NCT6795D.FAN6").Name );
            Assert.AreEqual("CPU_OPT"    , mapped.Single(reading => reading.SensorID == "NCT6795D.FAN7").Name );
        }

        /// <summary>
        /// Asserts the ASUS ProArt B550 NCT6798 mappings.
        /// </summary>
        /// <param name="profile">The hardware or device profile that controls interpretation of the data.</param>
        /// <param name="productName">The product name used by the operation.</param>
        private static void AssertAsusProArtB550Nct6798Profile(ISuperIOBoardProfile profile, string productName)
        {
            var mapped = ApplySupportedAsusNct6798DProfile(profile, productName, CreateAsusNct6798Readings());

            AssertAsusNct6798ModernSixFanShape(mapped, false, fan5Name: "Chassis4", fan6Name: "AIO Pump");

            AssertAsusNct6798ModernVoltages(mapped, 2.0);

            AssertAsusCoreTemperatures(mapped);

            Assert.AreEqual("Chassis4", mapped.Single(reading => reading.SensorID == "NCT6795D.FAN5").Name);
            Assert.AreEqual("AIO Pump", mapped.Single(reading => reading.SensorID == "NCT6795D.FAN6").Name);
        }

        /// <summary>
        /// Asserts the ASUS Zenith II NCT6798 mappings.
        /// </summary>
        /// <param name="profile">The hardware or device profile that controls interpretation of the data.</param>
        /// <param name="productName">The product name used by the operation.</param>
        private static void AssertAsusZenithIiNct6798Profile(ISuperIOBoardProfile profile, string productName)
        {
            var mapped = ApplySupportedAsusNct6798DProfile(profile, productName, CreateAsusNct6798Readings());

            AssertSensorIDs(
                mapped,
                "NCT6795D.TEMP0",
                "NCT6795D.TEMP7",
                "NCT6795D.TEMP8",
                "NCT6795D.VIN0",
                "NCT6795D.VIN1",
                "NCT6795D.VIN4",
                "NCT6795D.VIN5",
                "NCT6795D.VIN6",
                "NCT6795D.VIN9",
                "NCT6795D.VIN11",
                "NCT6795D.VIN12",
                "NCT6795D.VIN13",
                "NCT6795D.VIN14",
                "NCT6795D.FAN1",
                "NCT6795D.FAN2",
                "NCT6795D.FAN3",
                "NCT6795D.FAN4",
                "NCT6795D.FAN5",
                "NCT6795D.FAN6",
                "NCT6795D.FAN7");

            AssertAsusCoreTemperatures(mapped);

            Assert.AreEqual("+5V", mapped.Single(reading => reading.SensorID == "NCT6795D.VIN1").Name);
            Assert.AreEqual(5.0, mapped.Single(reading => reading.SensorID == "NCT6795D.VIN1").Value.Value, 0.0001);
            Assert.AreEqual("+12V", mapped.Single(reading => reading.SensorID == "NCT6795D.VIN4").Name);
            Assert.AreEqual(7.0, mapped.Single(reading => reading.SensorID == "NCT6795D.VIN4").Value.Value, 0.0001);
            Assert.AreEqual("Chipset", mapped.Single(reading => reading.SensorID == "NCT6795D.VIN5").Name);
            Assert.AreEqual(2.0, mapped.Single(reading => reading.SensorID == "NCT6795D.VIN5").Value.Value, 0.0001);
            Assert.AreEqual("DRAM CD" , mapped.Single(reading => reading.SensorID == "NCT6795D.VIN11").Name);
            Assert.AreEqual("DRAM AB" , mapped.Single(reading => reading.SensorID == "NCT6795D.VIN13").Name);
            Assert.AreEqual("W_PUMP+1", mapped.Single(reading => reading.SensorID == "NCT6795D.FAN6").Name );
            Assert.AreEqual("W_PUMP+2", mapped.Single(reading => reading.SensorID == "NCT6795D.FAN7").Name );
        }

        /// <summary>
        /// Asserts the ASUS ProArt X570 NCT6798 mappings.
        /// </summary>
        /// <param name="profile">The hardware or device profile that controls interpretation of the data.</param>
        /// <param name="productName">The product name used by the operation.</param>
        private static void AssertAsusProArtX570Nct6798Profile(ISuperIOBoardProfile profile, string productName)
        {
            var mapped = ApplySupportedAsusNct6798DProfile(profile, productName, CreateAsusNct6798Readings());

            AssertAsusNct6798CrosshairA15LikeShape(
                mapped,
                true,
                "Chassis1",
                "Chassis2",
                "Chassis3");

            AssertAsusNct6798CrosshairVoltages(mapped, false);

            AssertAsusCoreTemperatures(mapped);

            Assert.AreEqual("Chipset" , mapped.Single(reading => reading.SensorID == "NCT6795D.TEMP13").Name);
            Assert.AreEqual("Chassis4", mapped.Single(reading => reading.SensorID == "NCT6795D.FAN5").Name  );
            Assert.AreEqual("W_PUMP+" , mapped.Single(reading => reading.SensorID == "NCT6795D.FAN6").Name  );
            Assert.AreEqual("AIO Pump", mapped.Single(reading => reading.SensorID == "NCT6795D.FAN7").Name  );
        }

        /// <summary>
        /// Asserts the ASUS Crosshair X670 NCT6799 mappings.
        /// </summary>
        /// <param name="profile">The hardware or device profile that controls interpretation of the data.</param>
        /// <param name="productName">The product name used by the operation.</param>
        private static void AssertAsusCrosshairX670Nct6799Profile(ISuperIOBoardProfile profile, string productName)
        {
            var mapped = ApplySupportedAsusNct6799DProfile(profile, productName, CreateAsusNct6799Readings());

            AssertAsusNct6799CrosshairShape(mapped);

            AssertAsusNct6799CrosshairVoltages(mapped);

            AssertAsusNct6799CrosshairTemperatures(mapped);

            Assert.AreEqual("Chassis1", mapped.Single(reading => reading.SensorID == "NCT6795D.FAN1").Name);
            Assert.AreEqual("CPU"     , mapped.Single(reading => reading.SensorID == "NCT6795D.FAN2").Name);
            Assert.AreEqual("Chassis2", mapped.Single(reading => reading.SensorID == "NCT6795D.FAN3").Name);
            Assert.AreEqual("Chassis3", mapped.Single(reading => reading.SensorID == "NCT6795D.FAN4").Name);
            Assert.AreEqual("Chassis4", mapped.Single(reading => reading.SensorID == "NCT6795D.FAN5").Name);
            Assert.AreEqual("W_PUMP+" , mapped.Single(reading => reading.SensorID == "NCT6795D.FAN6").Name);
            Assert.AreEqual("AIO Pump", mapped.Single(reading => reading.SensorID == "NCT6795D.FAN7").Name);
        }

        /// <summary>
        /// Asserts the ASUS Crosshair X670E Extreme NCT6799 mappings.
        /// </summary>
        /// <param name="profile">The hardware or device profile that controls interpretation of the data.</param>
        /// <param name="productName">The product name used by the operation.</param>
        private static void AssertAsusCrosshairX670EExtremeNct6799Profile(
            ISuperIOBoardProfile profile,
            string productName)
        {
            var mapped = ApplySupportedAsusNct6799DProfile(profile, productName, CreateAsusNct6799Readings());

            AssertAsusNct6799CrosshairShape(mapped);

            AssertAsusNct6799CrosshairVoltages(mapped);

            AssertAsusNct6799CrosshairTemperatures(mapped);

            Assert.AreEqual("Chassis1"      , mapped.Single(reading => reading.SensorID == "NCT6795D.FAN1").Name);
            Assert.AreEqual("CPU"           , mapped.Single(reading => reading.SensorID == "NCT6795D.FAN2").Name);
            Assert.AreEqual("Chassis2"      , mapped.Single(reading => reading.SensorID == "NCT6795D.FAN3").Name);
            Assert.AreEqual("Radiator Fan 1", mapped.Single(reading => reading.SensorID == "NCT6795D.FAN4").Name);
            Assert.AreEqual("Radiator Fan 2", mapped.Single(reading => reading.SensorID == "NCT6795D.FAN5").Name);
            Assert.AreEqual("Water Pump+ 1" , mapped.Single(reading => reading.SensorID == "NCT6795D.FAN6").Name);
            Assert.AreEqual("Water Pump+ 2" , mapped.Single(reading => reading.SensorID == "NCT6795D.FAN7").Name);
        }

        /// <summary>
        /// Asserts the ASUS ProArt/Strix X670E NCT6799 mappings.
        /// </summary>
        /// <param name="profile">The hardware or device profile that controls interpretation of the data.</param>
        /// <param name="productName">The product name used by the operation.</param>
        private static void AssertAsusProArtAndStrixX670ENct6799Profile(
            ISuperIOBoardProfile profile,
            string productName)
        {
            var mapped = ApplySupportedAsusNct6799DProfile(profile, productName, CreateAsusNct6799Readings());

            AssertAsusNct6799CrosshairShape(mapped);

            AssertAsusNct6799CrosshairVoltages(mapped);

            AssertAsusNct6799CrosshairTemperatures(mapped);

            Assert.AreEqual("Chassis1", mapped.Single(reading => reading.SensorID == "NCT6795D.FAN1").Name);
            Assert.AreEqual("CPU"     , mapped.Single(reading => reading.SensorID == "NCT6795D.FAN2").Name);
            Assert.AreEqual("Chassis2", mapped.Single(reading => reading.SensorID == "NCT6795D.FAN3").Name);
            Assert.AreEqual("Chassis3", mapped.Single(reading => reading.SensorID == "NCT6795D.FAN4").Name);
            Assert.AreEqual("Chassis4", mapped.Single(reading => reading.SensorID == "NCT6795D.FAN5").Name);
            Assert.AreEqual("Chassis5", mapped.Single(reading => reading.SensorID == "NCT6795D.FAN6").Name);
            Assert.AreEqual("AIO Pump", mapped.Single(reading => reading.SensorID == "NCT6795D.FAN7").Name);
        }

        /// <summary>
        /// Asserts the ASUS Strix X670E-I/B650E-I NCT6799 mappings.
        /// </summary>
        /// <param name="profile">The hardware or device profile that controls interpretation of the data.</param>
        /// <param name="productName">The product name used by the operation.</param>
        private static void AssertAsusStrixX670EIAndB650EINct6799Profile(
            ISuperIOBoardProfile profile,
            string productName)
        {
            var mapped = ApplySupportedAsusNct6799DProfile(profile, productName, CreateAsusNct6799Readings());

            AssertSensorIDs(
                mapped,
                "NCT6795D.TEMP0",
                "NCT6795D.TEMP5",
                "NCT6795D.TEMP7",
                "NCT6795D.TEMP8",
                "NCT6795D.VIN0",
                "NCT6795D.VIN1",
                "NCT6795D.VIN4",
                "NCT6795D.VIN10",
                "NCT6795D.VIN11",
                "NCT6795D.VIN12",
                "NCT6795D.VIN17",
                "NCT6795D.FAN1",
                "NCT6795D.FAN2",
                "NCT6795D.FAN6",
                "NCT6795D.FAN7");

            AssertAsusNct6799CoreVoltages(mapped, includeVmisc: true, includeStandby: true, includeSoc: true);

            AssertAsusNct6799B650Temperatures(mapped, includeVrmThermistor: false, includeTSensor: true);

            Assert.AreEqual("Chassis" , mapped.Single(reading => reading.SensorID == "NCT6795D.FAN1").Name);
            Assert.AreEqual("CPU"     , mapped.Single(reading => reading.SensorID == "NCT6795D.FAN2").Name);
            Assert.AreEqual("Chipset" , mapped.Single(reading => reading.SensorID == "NCT6795D.FAN6").Name);
            Assert.AreEqual("AIO Pump", mapped.Single(reading => reading.SensorID == "NCT6795D.FAN7").Name);
        }

        /// <summary>
        /// Asserts the ASUS TUF/Prime X670E and Strix B650E-E NCT6799 mappings.
        /// </summary>
        /// <param name="profile">The hardware or device profile that controls interpretation of the data.</param>
        /// <param name="productName">The product name used by the operation.</param>
        private static void AssertAsusTufPrimeX670EAndStrixB650EENct6799Profile(
            ISuperIOBoardProfile profile,
            string productName)
        {
            var mapped = ApplySupportedAsusNct6799DProfile(profile, productName, CreateAsusNct6799Readings());

            AssertSensorIDs(
                mapped,
                "NCT6795D.TEMP0",
                "NCT6795D.TEMP5",
                "NCT6795D.TEMP7",
                "NCT6795D.TEMP8",
                "NCT6795D.VIN0",
                "NCT6795D.VIN1",
                "NCT6795D.VIN4",
                "NCT6795D.VIN10",
                "NCT6795D.VIN11",
                "NCT6795D.VIN12",
                "NCT6795D.VIN17",
                "NCT6795D.FAN1",
                "NCT6795D.FAN2",
                "NCT6795D.FAN3",
                "NCT6795D.FAN4",
                "NCT6795D.FAN5",
                "NCT6795D.FAN6",
                "NCT6795D.FAN7");

            AssertAsusNct6799CoreVoltages(mapped, includeVmisc: true, includeStandby: true, includeSoc: true);

            AssertAsusNct6799B650Temperatures(mapped, includeVrmThermistor: false, includeTSensor: true);

            Assert.AreEqual("Chassis1"   , mapped.Single(reading => reading.SensorID == "NCT6795D.FAN1").Name);
            Assert.AreEqual("CPU"        , mapped.Single(reading => reading.SensorID == "NCT6795D.FAN2").Name);
            Assert.AreEqual("Chassis2"   , mapped.Single(reading => reading.SensorID == "NCT6795D.FAN3").Name);
            Assert.AreEqual("Chassis3"   , mapped.Single(reading => reading.SensorID == "NCT6795D.FAN4").Name);
            Assert.AreEqual("Chassis4"   , mapped.Single(reading => reading.SensorID == "NCT6795D.FAN5").Name);
            Assert.AreEqual("Water Pump+", mapped.Single(reading => reading.SensorID == "NCT6795D.FAN6").Name);
            Assert.AreEqual("AIO Pump"   , mapped.Single(reading => reading.SensorID == "NCT6795D.FAN7").Name);
        }

        /// <summary>
        /// Asserts the ASUS B650M NCT6799 mappings.
        /// </summary>
        /// <param name="profile">The hardware or device profile that controls interpretation of the data.</param>
        /// <param name="productName">The product name used by the operation.</param>
        private static void AssertAsusB650MNct6799Profile(ISuperIOBoardProfile profile, string productName)
        {
            var mapped = ApplySupportedAsusNct6799DProfile(profile, productName, CreateAsusNct6799Readings());

            AssertSensorIDs(
                mapped,
                "NCT6795D.TEMP0",
                "NCT6795D.TEMP7",
                "NCT6795D.TEMP8",
                "NCT6795D.VIN0",
                "NCT6795D.VIN1",
                "NCT6795D.VIN4",
                "NCT6795D.VIN10",
                "NCT6795D.FAN1",
                "NCT6795D.FAN2",
                "NCT6795D.FAN3",
                "NCT6795D.FAN4",
                "NCT6795D.FAN5",
                "NCT6795D.FAN7");

            AssertAsusNct6799CoreVoltages(mapped, includeVmisc: false, includeStandby: false, includeSoc: false);

            AssertAsusNct6799B650Temperatures(mapped, includeVrmThermistor: false, includeTSensor: false);

            Assert.AreEqual("Chassis1", mapped.Single(reading => reading.SensorID == "NCT6795D.FAN1").Name);
            Assert.AreEqual("CPU"     , mapped.Single(reading => reading.SensorID == "NCT6795D.FAN2").Name);
            Assert.AreEqual("Chassis2", mapped.Single(reading => reading.SensorID == "NCT6795D.FAN3").Name);
            Assert.AreEqual("Chassis3", mapped.Single(reading => reading.SensorID == "NCT6795D.FAN4").Name);
            Assert.AreEqual("CPU_OPT" , mapped.Single(reading => reading.SensorID == "NCT6795D.FAN5").Name);
            Assert.AreEqual("AIO Pump", mapped.Single(reading => reading.SensorID == "NCT6795D.FAN7").Name);
        }

        /// <summary>
        /// Asserts the ASUS Prime X670-P NCT6799 mappings.
        /// </summary>
        /// <param name="profile">The hardware or device profile that controls interpretation of the data.</param>
        /// <param name="productName">The product name used by the operation.</param>
        private static void AssertAsusPrimeX670PNct6799Profile(ISuperIOBoardProfile profile, string productName)
        {
            var mapped = ApplySupportedAsusNct6799DProfile(profile, productName, CreateAsusNct6799Readings());

            AssertSensorIDs(
                mapped,
                "NCT6795D.TEMP0",
                "NCT6795D.TEMP2",
                "NCT6795D.TEMP7",
                "NCT6795D.TEMP8",
                "NCT6795D.VIN0",
                "NCT6795D.VIN1",
                "NCT6795D.VIN4",
                "NCT6795D.VIN10",
                "NCT6795D.VIN12",
                "NCT6795D.VIN17",
                "NCT6795D.FAN1",
                "NCT6795D.FAN2",
                "NCT6795D.FAN3",
                "NCT6795D.FAN4",
                "NCT6795D.FAN5",
                "NCT6795D.FAN7");

            AssertAsusNct6799CoreVoltages(mapped, includeVmisc: false, includeStandby: true, includeSoc: true);

            AssertAsusNct6799B650Temperatures(mapped, includeVrmThermistor: true, includeTSensor: false);

            Assert.AreEqual("CPU_OPT" , mapped.Single(reading => reading.SensorID == "NCT6795D.FAN5").Name);
            Assert.AreEqual("AIO Pump", mapped.Single(reading => reading.SensorID == "NCT6795D.FAN7").Name);
        }

        /// <summary>
        /// Asserts the ASUS Strix/ProArt B650 NCT6799 mappings.
        /// </summary>
        /// <param name="profile">The hardware or device profile that controls interpretation of the data.</param>
        /// <param name="productName">The product name used by the operation.</param>
        private static void AssertAsusStrixAndProArtB650Nct6799Profile(ISuperIOBoardProfile profile, string productName)
        {
            var mapped = ApplySupportedAsusNct6799DProfile(profile, productName, CreateAsusNct6799Readings());

            AssertSensorIDs(
                mapped,
                "NCT6795D.TEMP0",
                "NCT6795D.TEMP2",
                "NCT6795D.TEMP5",
                "NCT6795D.TEMP7",
                "NCT6795D.TEMP8",
                "NCT6795D.VIN0",
                "NCT6795D.VIN1",
                "NCT6795D.VIN4",
                "NCT6795D.VIN10",
                "NCT6795D.VIN12",
                "NCT6795D.VIN17",
                "NCT6795D.FAN1",
                "NCT6795D.FAN2",
                "NCT6795D.FAN3",
                "NCT6795D.FAN4",
                "NCT6795D.FAN5",
                "NCT6795D.FAN6",
                "NCT6795D.FAN7");

            AssertAsusNct6799CoreVoltages(mapped, includeVmisc: false, includeStandby: true, includeSoc: true);

            AssertAsusNct6799B650Temperatures(mapped, includeVrmThermistor: true, includeTSensor: true);

            Assert.AreEqual("CPU_OPT" , mapped.Single(reading => reading.SensorID == "NCT6795D.FAN5").Name);
            Assert.AreEqual("Chassis4", mapped.Single(reading => reading.SensorID == "NCT6795D.FAN6").Name);
            Assert.AreEqual("AIO Pump", mapped.Single(reading => reading.SensorID == "NCT6795D.FAN7").Name);
        }

        /// <summary>
        /// Asserts ASUS NCT6799 crosshair shape.
        /// </summary>
        /// <param name="mapped">The mapped used by the operation.</param>
        private static void AssertAsusNct6799CrosshairShape(MainboardSensorReading[] mapped)
        {
            AssertSensorIDs(
                mapped,
                "NCT6795D.TEMP0",
                "NCT6795D.TEMP7",
                "NCT6795D.TEMP8",
                "NCT6795D.TEMP14",
                "NCT6795D.VIN0",
                "NCT6795D.VIN1",
                "NCT6795D.VIN4",
                "NCT6795D.VIN5",
                "NCT6795D.VIN6",
                "NCT6795D.VIN10",
                "NCT6795D.VIN11",
                "NCT6795D.VIN12",
                "NCT6795D.VIN13",
                "NCT6795D.VIN14",
                "NCT6795D.FAN1",
                "NCT6795D.FAN2",
                "NCT6795D.FAN3",
                "NCT6795D.FAN4",
                "NCT6795D.FAN5",
                "NCT6795D.FAN6",
                "NCT6795D.FAN7");
        }

        /// <summary>
        /// Asserts ASUS NCT6799 crosshair temperatures.
        /// </summary>
        /// <param name="mapped">The mapped used by the operation.</param>
        private static void AssertAsusNct6799CrosshairTemperatures(MainboardSensorReading[] mapped)
        {
            Assert.AreEqual("Motherboard", mapped.Single(reading => reading.SensorID == "NCT6795D.TEMP0").Name );
            Assert.AreEqual("CPU Package", mapped.Single(reading => reading.SensorID == "NCT6795D.TEMP7").Name );
            Assert.AreEqual("CPU"        , mapped.Single(reading => reading.SensorID == "NCT6795D.TEMP8").Name );
            Assert.AreEqual("T_Sensor"   , mapped.Single(reading => reading.SensorID == "NCT6795D.TEMP14").Name);
        }

        /// <summary>
        /// Asserts ASUS NCT6799 crosshair voltages.
        /// </summary>
        /// <param name="mapped">The mapped used by the operation.</param>
        private static void AssertAsusNct6799CrosshairVoltages(MainboardSensorReading[] mapped)
        {
            Assert.AreEqual("Vcore", mapped.Single(reading => reading.SensorID == "NCT6795D.VIN0").Name);
            Assert.AreEqual(1.11001100110011, mapped.Single(reading => reading.SensorID == "NCT6795D.VIN0").Value.Value, 0.0001);
            Assert.AreEqual("+5V", mapped.Single(reading => reading.SensorID == "NCT6795D.VIN1").Name);
            Assert.AreEqual(5.0, mapped.Single(reading => reading.SensorID == "NCT6795D.VIN1").Value.Value, 0.0001);
            Assert.AreEqual("+12V", mapped.Single(reading => reading.SensorID == "NCT6795D.VIN4").Name);
            Assert.AreEqual(12.0, mapped.Single(reading => reading.SensorID == "NCT6795D.VIN4").Value.Value, 0.0001);
            Assert.AreEqual("VMISC", mapped.Single(reading => reading.SensorID == "NCT6795D.VIN5").Name);
            Assert.AreEqual(1.11001100110011, mapped.Single(reading => reading.SensorID == "NCT6795D.VIN5").Value.Value, 0.0001);
            Assert.AreEqual("CPU SOC", mapped.Single(reading => reading.SensorID == "NCT6795D.VIN6").Name);
            Assert.AreEqual(1.11001100110011, mapped.Single(reading => reading.SensorID == "NCT6795D.VIN6").Value.Value, 0.0001);
            Assert.AreEqual("Chipset0 +1.05V", mapped.Single(reading => reading.SensorID == "NCT6795D.VIN10").Name);
            Assert.AreEqual("Chipset1 +1.05V", mapped.Single(reading => reading.SensorID == "NCT6795D.VIN11").Name);
            Assert.AreEqual("1.8V_ALW"       , mapped.Single(reading => reading.SensorID == "NCT6795D.VIN12").Name);
            Assert.AreEqual(1.76595744680851, mapped.Single(reading => reading.SensorID == "NCT6795D.VIN12").Value.Value, 0.0001);
            Assert.AreEqual("CPU VDDIO / MC", mapped.Single(reading => reading.SensorID == "NCT6795D.VIN13").Name);
            Assert.AreEqual(1.11001100110011, mapped.Single(reading => reading.SensorID == "NCT6795D.VIN13").Value.Value, 0.0001);
            Assert.AreEqual("1.8V_RUN", mapped.Single(reading => reading.SensorID == "NCT6795D.VIN14").Name);
            Assert.AreEqual(1.47275405007364, mapped.Single(reading => reading.SensorID == "NCT6795D.VIN14").Value.Value, 0.0001);
        }

        /// <summary>
        /// Asserts ASUS NCT6799 core voltages.
        /// </summary>
        /// <param name="mapped">The mapped used by the operation.</param>
        /// <param name="includeVmisc">The include vmisc used by the operation.</param>
        /// <param name="includeStandby">The include standby used by the operation.</param>
        /// <param name="includeSoc">The include soc used by the operation.</param>
        private static void AssertAsusNct6799CoreVoltages(
            MainboardSensorReading[] mapped,
            bool includeVmisc,
            bool includeStandby,
            bool includeSoc)
        {
            Assert.AreEqual("Vcore", mapped.Single(reading => reading.SensorID == "NCT6795D.VIN0").Name);
            Assert.AreEqual(1.0, mapped.Single(reading => reading.SensorID == "NCT6795D.VIN0").Value.Value, 0.0001);
            Assert.AreEqual("+5V", mapped.Single(reading => reading.SensorID == "NCT6795D.VIN1").Name);
            Assert.AreEqual(5.02, mapped.Single(reading => reading.SensorID == "NCT6795D.VIN1").Value.Value, 0.0001);
            Assert.AreEqual("+12V", mapped.Single(reading => reading.SensorID == "NCT6795D.VIN4").Name);
            Assert.AreEqual(11.98, mapped.Single(reading => reading.SensorID == "NCT6795D.VIN4").Value.Value, 0.0001);
            Assert.AreEqual("CPU VDDIO / MC", mapped.Single(reading => reading.SensorID == "NCT6795D.VIN10").Name);

            if (includeVmisc)
            {
                Assert.AreEqual("VMISC", mapped.Single(reading => reading.SensorID == "NCT6795D.VIN11").Name);
            }
            else
            {
                Assert.IsFalse(mapped.Any(reading => reading.SensorID == "NCT6795D.VIN11"));
            }

            if (includeStandby)
            {
                Assert.AreEqual("1.8V Standby", mapped.Single(reading => reading.SensorID == "NCT6795D.VIN12").Name);
                Assert.AreEqual(1.76595744680851, mapped.Single(reading => reading.SensorID == "NCT6795D.VIN12").Value.Value, 0.0001);
            }
            else
            {
                Assert.IsFalse(mapped.Any(reading => reading.SensorID == "NCT6795D.VIN12"));
            }

            if (includeSoc)
            {
                Assert.AreEqual("CPU SOC", mapped.Single(reading => reading.SensorID == "NCT6795D.VIN17").Name);
            }
            else
            {
                Assert.IsFalse(mapped.Any(reading => reading.SensorID == "NCT6795D.VIN17"));
            }
        }

        /// <summary>
        /// Asserts ASUS NCT6799 B650 temperature mapping.
        /// </summary>
        /// <param name="mapped">The mapped used by the operation.</param>
        /// <param name="includeVrmThermistor">The include VRM thermistor used by the operation.</param>
        /// <param name="includeTSensor">The include T sensor used by the operation.</param>
        private static void AssertAsusNct6799B650Temperatures(
            MainboardSensorReading[] mapped,
            bool includeVrmThermistor,
            bool includeTSensor)
        {
            Assert.AreEqual("Motherboard", mapped.Single(reading => reading.SensorID == "NCT6795D.TEMP0").Name);
            Assert.AreEqual("CPU Package", mapped.Single(reading => reading.SensorID == "NCT6795D.TEMP7").Name);
            Assert.AreEqual("CPU"        , mapped.Single(reading => reading.SensorID == "NCT6795D.TEMP8").Name);

            if (includeVrmThermistor)
            {
                Assert.AreEqual("VRM Thermistor", mapped.Single(reading => reading.SensorID == "NCT6795D.TEMP2").Name);
            }
            else
            {
                Assert.IsFalse(mapped.Any(reading => reading.SensorID == "NCT6795D.TEMP2"));
            }

            if (includeTSensor)
            {
                Assert.AreEqual("T_Sensor", mapped.Single(reading => reading.SensorID == "NCT6795D.TEMP5").Name);
            }
            else
            {
                Assert.IsFalse(mapped.Any(reading => reading.SensorID == "NCT6795D.TEMP5"));
            }
        }

        /// <summary>
        /// Asserts the ASUS TRX50 NCT6798 mappings.
        /// </summary>
        /// <param name="profile">The hardware or device profile that controls interpretation of the data.</param>
        /// <param name="productName">The product name used by the operation.</param>
        private static void AssertAsusTrx50Nct6798Profile(ISuperIOBoardProfile profile, string productName)
        {
            var mapped = ApplySupportedAsusNct6798DProfile(profile, productName, CreateAsusHedtNctReadings());

            AssertAsusNct67xxHedtShape(mapped, false);

            AssertAsusNct67xxHedtVoltages(
                mapped,
                "DRAM VDD",
                vin11Multiplier: 1.11001100110011,
                vin14Multiplier: 1.11001100110011);

            AssertAsusCoreTemperatures(mapped);

            AssertAsusNct67xxHedtFans(mapped, false);
        }

        /// <summary>
        /// Asserts the ASUS TRX50 NCT6701 mappings.
        /// </summary>
        /// <param name="profile">The hardware or device profile that controls interpretation of the data.</param>
        /// <param name="productName">The product name used by the operation.</param>
        private static void AssertAsusTrx50Nct6701Profile(ISuperIOBoardProfile profile, string productName)
        {
            var mapped = ApplySupportedAsusNct6701DProfile(profile, productName, CreateAsusHedtNctReadings());

            AssertAsusNct67xxHedtShape(mapped, false);

            AssertAsusNct67xxHedtVoltages(
                mapped,
                "VDD_11_S3 / MC",
                vin11Multiplier: 1.11001100110011,
                vin14Multiplier: 1.11001100110011);

            AssertAsusCoreTemperatures(mapped);

            AssertAsusNct67xxHedtFans(mapped, false);
        }

        /// <summary>
        /// Asserts the ASUS WRX90 NCT6798 mappings.
        /// </summary>
        /// <param name="profile">The hardware or device profile that controls interpretation of the data.</param>
        /// <param name="productName">The product name used by the operation.</param>
        private static void AssertAsusWrx90Nct6798Profile(ISuperIOBoardProfile profile, string productName)
        {
            var mapped = ApplySupportedAsusNct6798DProfile(profile, productName, CreateAsusHedtNctReadings());

            AssertAsusNct67xxHedtShape(mapped, true);

            AssertAsusNct67xxHedtVoltages(
                mapped,
                "DRAM VDD",
                vin11Multiplier: 1.0,
                vin14Multiplier: 1.47275405007364);

            AssertAsusCoreTemperatures(mapped);

            AssertAsusNct67xxHedtFans(mapped, true);
        }

        /// <summary>
        /// Asserts the ASUS Crosshair X870 NCT6701 mappings.
        /// </summary>
        /// <param name="profile">The hardware or device profile that controls interpretation of the data.</param>
        /// <param name="productName">The product name used by the operation.</param>
        private static void AssertAsusCrosshairX870Nct6701Profile(ISuperIOBoardProfile profile, string productName)
        {
            var mapped = ApplySupportedAsusNct6701DProfile(profile, productName, CreateAsusNct6701Readings());

            AssertAsusNct6701LongShape(mapped, true);

            AssertAsusNct6701LongVoltages(mapped, true);

            AssertAsusNct6701LongTemperatures(mapped);

            AssertSensorNames(
                mapped,
                new[] { "NCT6795D.FAN1", "NCT6795D.FAN2", "NCT6795D.FAN3", "NCT6795D.FAN4", "NCT6795D.FAN5", "NCT6795D.FAN6", "NCT6795D.FAN7" },
                new[] { "Chassis1", "CPU", "Chassis2", "Chassis3/XF", "Chassis4", "W_PUMP+", "AIO Pump" });
        }

        /// <summary>
        /// Asserts the ASUS Crosshair X870E Extreme NCT6701 mappings.
        /// </summary>
        /// <param name="profile">The hardware or device profile that controls interpretation of the data.</param>
        /// <param name="productName">The product name used by the operation.</param>
        private static void AssertAsusCrosshairX870EExtremeNct6701Profile(
            ISuperIOBoardProfile profile,
            string productName)
        {
            var mapped = ApplySupportedAsusNct6701DProfile(profile, productName, CreateAsusNct6701Readings());

            AssertAsusNct6701LongShape(mapped, true);

            AssertAsusNct6701LongVoltages(mapped, true);

            AssertAsusNct6701LongTemperatures(mapped);

            AssertSensorNames(
                mapped,
                new[] { "NCT6795D.FAN1", "NCT6795D.FAN2", "NCT6795D.FAN3", "NCT6795D.FAN4", "NCT6795D.FAN5", "NCT6795D.FAN6", "NCT6795D.FAN7" },
                new[] { "Chassis1", "CPU", "Chassis2", "Radiator Fan 1", "Radiator Fan 2", "Water Pump+ 1", "Water Pump+ 2" });
        }

        /// <summary>
        /// Asserts the ASUS Strix/ProArt X870E NCT6701 mappings.
        /// </summary>
        /// <param name="profile">The hardware or device profile that controls interpretation of the data.</param>
        /// <param name="productName">The product name used by the operation.</param>
        private static void AssertAsusStrixAndProArtX870ENct6701Profile(
            ISuperIOBoardProfile profile,
            string productName)
        {
            var mapped = ApplySupportedAsusNct6701DProfile(profile, productName, CreateAsusNct6701Readings());

            AssertAsusNct6701LongShape(mapped, true);

            AssertAsusNct6701LongVoltages(mapped, true);

            AssertAsusNct6701LongTemperatures(mapped);

            AssertAsusNct6701Chassis5Fans(mapped);
        }

        /// <summary>
        /// Asserts the ASUS TUF X870 NCT6701 mappings.
        /// </summary>
        /// <param name="profile">The hardware or device profile that controls interpretation of the data.</param>
        /// <param name="productName">The product name used by the operation.</param>
        private static void AssertAsusTufX870Nct6701Profile(ISuperIOBoardProfile profile, string productName)
        {
            var mapped = ApplySupportedAsusNct6701DProfile(profile, productName, CreateAsusNct6701Readings());

            AssertAsusNct6701CompactShape(
                mapped,
                true,
                new[] { "NCT6795D.TEMP0", "NCT6795D.TEMP7", "NCT6795D.TEMP8", "NCT6795D.TEMP15" },
                new[] { "NCT6795D.FAN1", "NCT6795D.FAN2", "NCT6795D.FAN3", "NCT6795D.FAN4", "NCT6795D.FAN5", "NCT6795D.FAN6", "NCT6795D.FAN7" });

            AssertAsusNct6701CompactVoltages(mapped, true);

            AssertAsusCoreTemperatures(mapped);

            Assert.AreEqual("T_Sensor", mapped.Single(reading => reading.SensorID == "NCT6795D.TEMP15").Name);

            AssertSensorNames(
                mapped,
                new[] { "NCT6795D.FAN1", "NCT6795D.FAN2", "NCT6795D.FAN3", "NCT6795D.FAN4", "NCT6795D.FAN5", "NCT6795D.FAN6", "NCT6795D.FAN7" },
                new[] { "Chassis1", "CPU", "Chassis2", "Chassis3", "Chassis4", "W_PUMP+", "AIO Pump" });
        }

        /// <summary>
        /// Asserts the ASUS Strix B850-E NCT6701 mappings.
        /// </summary>
        /// <param name="profile">The hardware or device profile that controls interpretation of the data.</param>
        /// <param name="productName">The product name used by the operation.</param>
        private static void AssertAsusStrixB850ENct6701Profile(ISuperIOBoardProfile profile, string productName)
        {
            var mapped = ApplySupportedAsusNct6701DProfile(profile, productName, CreateAsusNct6701Readings());

            AssertAsusNct6701CompactShape(
                mapped,
                true,
                new[] { "NCT6795D.TEMP0", "NCT6795D.TEMP7", "NCT6795D.TEMP8", "NCT6795D.TEMP15" },
                new[] { "NCT6795D.FAN1", "NCT6795D.FAN2", "NCT6795D.FAN3", "NCT6795D.FAN4", "NCT6795D.FAN5", "NCT6795D.FAN6", "NCT6795D.FAN7" });

            AssertAsusNct6701CompactVoltages(mapped, true);

            AssertAsusCoreTemperatures(mapped);

            Assert.AreEqual("T_Sensor", mapped.Single(reading => reading.SensorID == "NCT6795D.TEMP15").Name);

            AssertAsusNct6701Chassis5Fans(mapped);
        }

        /// <summary>
        /// Asserts the ASUS Prime X870 NCT6701 mappings.
        /// </summary>
        /// <param name="profile">The hardware or device profile that controls interpretation of the data.</param>
        /// <param name="productName">The product name used by the operation.</param>
        private static void AssertAsusPrimeX870Nct6701Profile(ISuperIOBoardProfile profile, string productName)
        {
            var mapped = ApplySupportedAsusNct6701DProfile(profile, productName, CreateAsusNct6701Readings());

            AssertAsusNct6701CompactShape(
                mapped,
                true,
                new[] { "NCT6795D.TEMP0", "NCT6795D.TEMP7", "NCT6795D.TEMP8", "NCT6795D.TEMP9", "NCT6795D.TEMP14" },
                new[] { "NCT6795D.FAN1", "NCT6795D.FAN2", "NCT6795D.FAN3", "NCT6795D.FAN4", "NCT6795D.FAN5", "NCT6795D.FAN6", "NCT6795D.FAN7" });

            AssertAsusNct6701CompactVoltages(mapped, true);

            AssertAsusCoreTemperatures(mapped);

            Assert.AreEqual("VRM Thermistor", mapped.Single(reading => reading.SensorID == "NCT6795D.TEMP9").Name );
            Assert.AreEqual("T_Sensor"      , mapped.Single(reading => reading.SensorID == "NCT6795D.TEMP14").Name);

            AssertAsusNct6701CpuOptFans(mapped);
        }

        /// <summary>
        /// Asserts the ASUS Strix B850 NCT6701 mappings.
        /// </summary>
        /// <param name="profile">The hardware or device profile that controls interpretation of the data.</param>
        /// <param name="productName">The product name used by the operation.</param>
        private static void AssertAsusStrixB850Nct6701Profile(ISuperIOBoardProfile profile, string productName)
        {
            var mapped = ApplySupportedAsusNct6701DProfile(profile, productName, CreateAsusNct6701Readings());

            AssertAsusNct6701CompactShape(
                mapped,
                false,
                new[] { "NCT6795D.TEMP0", "NCT6795D.TEMP7", "NCT6795D.TEMP8", "NCT6795D.TEMP9", "NCT6795D.TEMP15" },
                new[] { "NCT6795D.FAN1", "NCT6795D.FAN2", "NCT6795D.FAN3", "NCT6795D.FAN4", "NCT6795D.FAN5", "NCT6795D.FAN6", "NCT6795D.FAN7" });

            AssertAsusNct6701CompactVoltages(mapped, false);

            AssertAsusCoreTemperatures(mapped);

            Assert.AreEqual("VRM"     , mapped.Single(reading => reading.SensorID == "NCT6795D.TEMP9").Name );
            Assert.AreEqual("T_Sensor", mapped.Single(reading => reading.SensorID == "NCT6795D.TEMP15").Name);

            AssertAsusNct6701CpuOptFans(mapped);
        }

        /// <summary>
        /// Asserts the ASUS Strix X870-I NCT6701 mappings.
        /// </summary>
        /// <param name="profile">The hardware or device profile that controls interpretation of the data.</param>
        /// <param name="productName">The product name used by the operation.</param>
        private static void AssertAsusStrixX870INct6701Profile(ISuperIOBoardProfile profile, string productName)
        {
            var mapped = ApplySupportedAsusNct6701DProfile(profile, productName, CreateAsusNct6701Readings());

            AssertAsusNct6701CompactShape(
                mapped,
                true,
                new[] { "NCT6795D.TEMP0", "NCT6795D.TEMP5", "NCT6795D.TEMP7", "NCT6795D.TEMP8" },
                new[] { "NCT6795D.FAN1", "NCT6795D.FAN2", "NCT6795D.FAN6", "NCT6795D.FAN7" });

            AssertAsusNct6701CompactVoltages(mapped, true);

            AssertAsusCoreTemperatures(mapped);

            Assert.AreEqual("T_Sensor", mapped.Single(reading => reading.SensorID == "NCT6795D.TEMP5").Name);

            AssertSensorNames(
                mapped,
                new[] { "NCT6795D.FAN1", "NCT6795D.FAN2", "NCT6795D.FAN6", "NCT6795D.FAN7" },
                new[] { "Chassis", "CPU", "Chipset", "AIO Pump" });
        }

        /// <summary>
        /// Asserts the ASUS Strix B850-I NCT6701 mappings.
        /// </summary>
        /// <param name="profile">The hardware or device profile that controls interpretation of the data.</param>
        /// <param name="productName">The product name used by the operation.</param>
        private static void AssertAsusStrixB850INct6701Profile(ISuperIOBoardProfile profile, string productName)
        {
            var mapped = ApplySupportedAsusNct6701DProfile(profile, productName, CreateAsusNct6701Readings());

            AssertAsusNct6701CompactShape(
                mapped,
                true,
                new[] { "NCT6795D.TEMP0", "NCT6795D.TEMP5", "NCT6795D.TEMP7", "NCT6795D.TEMP8" },
                new[] { "NCT6795D.FAN1", "NCT6795D.FAN2", "NCT6795D.FAN6", "NCT6795D.FAN7" });

            AssertAsusNct6701CompactVoltages(mapped, true);

            AssertAsusCoreTemperatures(mapped);

            Assert.AreEqual("T_Sensor", mapped.Single(reading => reading.SensorID == "NCT6795D.TEMP5").Name);

            AssertSensorNames(
                mapped,
                new[] { "NCT6795D.FAN1", "NCT6795D.FAN2", "NCT6795D.FAN6", "NCT6795D.FAN7" },
                new[] { "Chassis", "CPU", "Extra Flow Fan", "AIO Pump" });
        }

        /// <summary>
        /// Asserts the ASUS B850M NCT6701 mappings.
        /// </summary>
        /// <param name="profile">The hardware or device profile that controls interpretation of the data.</param>
        /// <param name="productName">The product name used by the operation.</param>
        private static void AssertAsusB850MNct6701Profile(ISuperIOBoardProfile profile, string productName)
        {
            var mapped = ApplySupportedAsusNct6701DProfile(profile, productName, CreateAsusNct6701Readings());

            AssertAsusNct6701CompactShape(
                mapped,
                false,
                new[] { "NCT6795D.TEMP0", "NCT6795D.TEMP7", "NCT6795D.TEMP8" },
                new[] { "NCT6795D.FAN1", "NCT6795D.FAN2", "NCT6795D.FAN3", "NCT6795D.FAN4", "NCT6795D.FAN5", "NCT6795D.FAN6", "NCT6795D.FAN7" });

            AssertAsusNct6701CompactVoltages(mapped, false);

            AssertAsusCoreTemperatures(mapped);

            Assert.IsFalse(mapped.Any(reading => reading.SensorID == "NCT6795D.TEMP9"));
            Assert.IsFalse(mapped.Any(reading => reading.Name == "T_Sensor"));

            AssertAsusNct6701CpuOptFans(mapped);
        }

        /// <summary>
        /// Asserts the ASUS Strix X870 NCT6701 mappings.
        /// </summary>
        /// <param name="profile">The hardware or device profile that controls interpretation of the data.</param>
        /// <param name="productName">The product name used by the operation.</param>
        private static void AssertAsusStrixX870Nct6701Profile(ISuperIOBoardProfile profile, string productName)
        {
            var mapped = ApplySupportedAsusNct6701DProfile(profile, productName, CreateAsusNct6701Readings());

            AssertAsusNct6701LongShape(mapped, false);

            AssertAsusNct6701LongVoltages(mapped, false);

            AssertAsusNct6701LongTemperatures(mapped);

            AssertAsusNct6701Chassis5Fans(mapped);
        }

        /// <summary>
        /// Asserts ASUS NCT6701 long shape.
        /// </summary>
        /// <param name="mapped">The mapped used by the operation.</param>
        /// <param name="includeChipset1">The include chipset 1 used by the operation.</param>
        private static void AssertAsusNct6701LongShape(MainboardSensorReading[] mapped, bool includeChipset1)
        {
            var expectedSensorIDs = new List<string>
            {
                "NCT6795D.TEMP0",
                "NCT6795D.TEMP7",
                "NCT6795D.TEMP8",
                "NCT6795D.TEMP14",
                "NCT6795D.VIN0",
                "NCT6795D.VIN1",
                "NCT6795D.VIN4",
                "NCT6795D.VIN5",
                "NCT6795D.VIN6",
                "NCT6795D.VIN10",
            };

            if (includeChipset1)
            {
                expectedSensorIDs.Add("NCT6795D.VIN11");
            }

            expectedSensorIDs.AddRange(new[]
            {
                "NCT6795D.VIN12",
                "NCT6795D.VIN13",
                "NCT6795D.VIN14",
                "NCT6795D.FAN1",
                "NCT6795D.FAN2",
                "NCT6795D.FAN3",
                "NCT6795D.FAN4",
                "NCT6795D.FAN5",
                "NCT6795D.FAN6",
                "NCT6795D.FAN7",
            });

            AssertSensorIDs(mapped, expectedSensorIDs.ToArray());

            Assert.IsFalse(mapped.Any(reading => reading.SensorID == "NCT6795D.TEMP15"));
            Assert.IsFalse(mapped.Any(reading => reading.SensorID == "NCT6795D.VIN17"));
        }

        /// <summary>
        /// Asserts ASUS NCT6701 compact shape.
        /// </summary>
        /// <param name="mapped">The mapped used by the operation.</param>
        /// <param name="includeVmisc">The include vmisc used by the operation.</param>
        /// <param name="temperatureSensorIDs">The temperature sensor IDs used by the operation.</param>
        /// <param name="fanSensorIDs">The fan sensor IDs used by the operation.</param>
        private static void AssertAsusNct6701CompactShape(
            MainboardSensorReading[] mapped,
            bool includeVmisc,
            string[] temperatureSensorIDs,
            string[] fanSensorIDs)
        {
            var expectedSensorIDs = new List<string>();

            expectedSensorIDs.AddRange(temperatureSensorIDs);
            expectedSensorIDs.AddRange(new[]
            {
                "NCT6795D.VIN0",
                "NCT6795D.VIN1",
                "NCT6795D.VIN4",
                "NCT6795D.VIN10",
            });

            if (includeVmisc)
            {
                expectedSensorIDs.Add("NCT6795D.VIN11");
            }

            expectedSensorIDs.Add("NCT6795D.VIN12");
            expectedSensorIDs.Add("NCT6795D.VIN17");

            expectedSensorIDs.AddRange(fanSensorIDs);

            AssertSensorIDs(mapped, expectedSensorIDs.ToArray());

            Assert.IsFalse(mapped.Any(reading => reading.SensorID == "NCT6795D.VIN5"));
            Assert.IsFalse(mapped.Any(reading => reading.SensorID == "NCT6795D.VIN6"));
            Assert.IsFalse(mapped.Any(reading => reading.SensorID == "NCT6795D.VIN13"));
            Assert.IsFalse(mapped.Any(reading => reading.SensorID == "NCT6795D.VIN14"));
        }

        /// <summary>
        /// Asserts ASUS NCT6701 long temperatures.
        /// </summary>
        /// <param name="mapped">The mapped used by the operation.</param>
        private static void AssertAsusNct6701LongTemperatures(MainboardSensorReading[] mapped)
        {
            AssertAsusCoreTemperatures(mapped);

            Assert.AreEqual("T_Sensor", mapped.Single(reading => reading.SensorID == "NCT6795D.TEMP14").Name);

            Assert.IsFalse(mapped.Any(reading => reading.SensorID == "NCT6795D.TEMP9"));
        }

        /// <summary>
        /// Asserts ASUS core temperatures.
        /// </summary>
        /// <param name="mapped">The mapped used by the operation.</param>
        private static void AssertAsusCoreTemperatures(MainboardSensorReading[] mapped)
        {
            Assert.AreEqual("Motherboard", mapped.Single(reading => reading.SensorID == "NCT6795D.TEMP0").Name);
            Assert.AreEqual("CPU Package", mapped.Single(reading => reading.SensorID == "NCT6795D.TEMP7").Name);
            Assert.AreEqual("CPU"        , mapped.Single(reading => reading.SensorID == "NCT6795D.TEMP8").Name);
        }

        /// <summary>
        /// Asserts ASUS NCT6701 long voltages.
        /// </summary>
        /// <param name="mapped">The mapped used by the operation.</param>
        /// <param name="includeChipset1">The include chipset 1 used by the operation.</param>
        private static void AssertAsusNct6701LongVoltages(MainboardSensorReading[] mapped, bool includeChipset1)
        {
            Assert.AreEqual("Vcore", mapped.Single(reading => reading.SensorID == "NCT6795D.VIN0").Name);
            Assert.AreEqual(1.11001100110011, mapped.Single(reading => reading.SensorID == "NCT6795D.VIN0").Value.Value, 0.0001);
            Assert.AreEqual("+5V", mapped.Single(reading => reading.SensorID == "NCT6795D.VIN1").Name);
            Assert.AreEqual(5.0, mapped.Single(reading => reading.SensorID == "NCT6795D.VIN1").Value.Value, 0.0001);
            Assert.AreEqual("+12V", mapped.Single(reading => reading.SensorID == "NCT6795D.VIN4").Name);
            Assert.AreEqual(12.0, mapped.Single(reading => reading.SensorID == "NCT6795D.VIN4").Value.Value, 0.0001);
            Assert.AreEqual("VMISC", mapped.Single(reading => reading.SensorID == "NCT6795D.VIN5").Name);
            Assert.AreEqual(1.11001100110011, mapped.Single(reading => reading.SensorID == "NCT6795D.VIN5").Value.Value, 0.0001);
            Assert.AreEqual("CPU SOC", mapped.Single(reading => reading.SensorID == "NCT6795D.VIN6").Name);
            Assert.AreEqual(1.11001100110011, mapped.Single(reading => reading.SensorID == "NCT6795D.VIN6").Value.Value, 0.0001);
            Assert.AreEqual("Chipset0 VDD", mapped.Single(reading => reading.SensorID == "NCT6795D.VIN10").Name);

            if (includeChipset1)
            {
                Assert.AreEqual("Chipset1 VDD", mapped.Single(reading => reading.SensorID == "NCT6795D.VIN11").Name);
            }
            else
            {
                Assert.IsFalse(mapped.Any(reading => reading.SensorID == "NCT6795D.VIN11"));
            }

            Assert.AreEqual("CHIPSET Standby", mapped.Single(reading => reading.SensorID == "NCT6795D.VIN12").Name);
            Assert.AreEqual("CPU VDDIO / MC" , mapped.Single(reading => reading.SensorID == "NCT6795D.VIN13").Name);
            Assert.AreEqual(1.11001100110011, mapped.Single(reading => reading.SensorID == "NCT6795D.VIN13").Value.Value, 0.0001);
            Assert.AreEqual("1.8V PLL", mapped.Single(reading => reading.SensorID == "NCT6795D.VIN14").Name);
            Assert.AreEqual(1.47272727272727, mapped.Single(reading => reading.SensorID == "NCT6795D.VIN14").Value.Value, 0.0001);
        }

        /// <summary>
        /// Asserts ASUS NCT6701 compact voltages.
        /// </summary>
        /// <param name="mapped">The mapped used by the operation.</param>
        /// <param name="includeVmisc">The include vmisc used by the operation.</param>
        private static void AssertAsusNct6701CompactVoltages(MainboardSensorReading[] mapped, bool includeVmisc)
        {
            Assert.AreEqual("Vcore", mapped.Single(reading => reading.SensorID == "NCT6795D.VIN0").Name);
            Assert.AreEqual("+5V"  , mapped.Single(reading => reading.SensorID == "NCT6795D.VIN1").Name);
            Assert.AreEqual(5.02, mapped.Single(reading => reading.SensorID == "NCT6795D.VIN1").Value.Value, 0.0001);
            Assert.AreEqual("+12V", mapped.Single(reading => reading.SensorID == "NCT6795D.VIN4").Name);
            Assert.AreEqual(11.98, mapped.Single(reading => reading.SensorID == "NCT6795D.VIN4").Value.Value, 0.0001);
            Assert.AreEqual("CPU VDDIO / MC", mapped.Single(reading => reading.SensorID == "NCT6795D.VIN10").Name);

            if (includeVmisc)
            {
                Assert.AreEqual("VMISC", mapped.Single(reading => reading.SensorID == "NCT6795D.VIN11").Name);
            }
            else
            {
                Assert.IsFalse(mapped.Any(reading => reading.SensorID == "NCT6795D.VIN11"));
            }

            Assert.AreEqual("1.8V Standby", mapped.Single(reading => reading.SensorID == "NCT6795D.VIN12").Name);
            Assert.AreEqual(1.76595744680851, mapped.Single(reading => reading.SensorID == "NCT6795D.VIN12").Value.Value, 0.0001);
            Assert.AreEqual("CPU SOC", mapped.Single(reading => reading.SensorID == "NCT6795D.VIN17").Name);
        }

        /// <summary>
        /// Asserts ASUS NCT6701CPU opt fans.
        /// </summary>
        /// <param name="mapped">The mapped used by the operation.</param>
        private static void AssertAsusNct6701CpuOptFans(MainboardSensorReading[] mapped)
        {
            AssertSensorNames(
                mapped,
                new[] { "NCT6795D.FAN1", "NCT6795D.FAN2", "NCT6795D.FAN3", "NCT6795D.FAN4", "NCT6795D.FAN5", "NCT6795D.FAN6", "NCT6795D.FAN7" },
                new[] { "Chassis1", "CPU", "Chassis2", "Chassis3", "CPU_OPT", "Chassis4", "AIO Pump" });
        }

        /// <summary>
        /// Asserts ASUS NCT6701 chassis 5 fans.
        /// </summary>
        /// <param name="mapped">The mapped used by the operation.</param>
        private static void AssertAsusNct6701Chassis5Fans(MainboardSensorReading[] mapped)
        {
            AssertSensorNames(
                mapped,
                new[] { "NCT6795D.FAN1", "NCT6795D.FAN2", "NCT6795D.FAN3", "NCT6795D.FAN4", "NCT6795D.FAN5", "NCT6795D.FAN6", "NCT6795D.FAN7" },
                new[] { "Chassis1", "CPU", "Chassis2", "Chassis3", "Chassis4", "Chassis 5", "AIO Pump" });
        }

        /// <summary>
        /// Asserts ASUS NCT67xx HEDT shape.
        /// </summary>
        /// <param name="mapped">The mapped used by the operation.</param>
        /// <param name="includeFan7">The include fan 7 used by the operation.</param>
        private static void AssertAsusNct67xxHedtShape(MainboardSensorReading[] mapped, bool includeFan7)
        {
            var expectedSensorIDs = new List<string>
            {
                "NCT6795D.TEMP0",
                "NCT6795D.TEMP7",
                "NCT6795D.TEMP8",
                "NCT6795D.VIN0",
                "NCT6795D.VIN1",
                "NCT6795D.VIN4",
                "NCT6795D.VIN5",
                "NCT6795D.VIN6",
                "NCT6795D.VIN10",
                "NCT6795D.VIN11",
                "NCT6795D.VIN13",
                "NCT6795D.VIN14",
                "NCT6795D.FAN1",
                "NCT6795D.FAN2",
                "NCT6795D.FAN3",
                "NCT6795D.FAN4",
                "NCT6795D.FAN5",
                "NCT6795D.FAN6",
            };

            if (includeFan7)
            {
                expectedSensorIDs.Add("NCT6795D.FAN7");
            }

            AssertSensorIDs(mapped, expectedSensorIDs.ToArray());

            Assert.IsFalse(mapped.Any(reading => reading.SensorID == "NCT6795D.VIN17"));
            Assert.IsFalse(mapped.Any(reading => reading.SensorID == "NCT6795D.VIN18"));
            Assert.IsFalse(mapped.Any(reading => reading.SensorID == "NCT6795D.VIN19"));
            Assert.IsFalse(mapped.Any(reading => reading.SensorID == "NCT6795D.VIN20"));
            Assert.IsFalse(mapped.Any(reading => reading.SensorID == "NCT6795D.VIN21"));
        }

        /// <summary>
        /// Asserts ASUS NCT67xx HEDT voltages.
        /// </summary>
        /// <param name="mapped">The mapped used by the operation.</param>
        /// <param name="vin11Name">The VIN 11 name used by the operation.</param>
        /// <param name="vin11Multiplier">The VIN 11 multiplier used by the operation.</param>
        /// <param name="vin14Multiplier">The VIN 14 multiplier used by the operation.</param>
        private static void AssertAsusNct67xxHedtVoltages(
            MainboardSensorReading[] mapped,
            string vin11Name,
            double vin11Multiplier,
            double vin14Multiplier)
        {
            Assert.AreEqual("Vcore", mapped.Single(reading => reading.SensorID == "NCT6795D.VIN0").Name);
            Assert.AreEqual(1.11001100110011, mapped.Single(reading => reading.SensorID == "NCT6795D.VIN0").Value.Value, 0.0001);
            Assert.AreEqual("+5V", mapped.Single(reading => reading.SensorID == "NCT6795D.VIN1").Name);
            Assert.AreEqual(5.0, mapped.Single(reading => reading.SensorID == "NCT6795D.VIN1").Value.Value, 0.0001);
            Assert.AreEqual("+12V", mapped.Single(reading => reading.SensorID == "NCT6795D.VIN4").Name);
            Assert.AreEqual(12.0, mapped.Single(reading => reading.SensorID == "NCT6795D.VIN4").Value.Value, 0.0001);
            Assert.AreEqual("CPU VDDIO", mapped.Single(reading => reading.SensorID == "NCT6795D.VIN5").Name);
            Assert.AreEqual(1.11001100110011, mapped.Single(reading => reading.SensorID == "NCT6795D.VIN5").Value.Value, 0.0001);
            Assert.AreEqual("CPU Core1", mapped.Single(reading => reading.SensorID == "NCT6795D.VIN6").Name);
            Assert.AreEqual(1.11001100110011, mapped.Single(reading => reading.SensorID == "NCT6795D.VIN6").Value.Value, 0.0001);
            Assert.AreEqual("CHIPSET1 1.0V", mapped.Single(reading => reading.SensorID == "NCT6795D.VIN10").Name);
            Assert.AreEqual(vin11Name      , mapped.Single(reading => reading.SensorID == "NCT6795D.VIN11").Name);
            Assert.AreEqual(vin11Multiplier, mapped.Single(reading => reading.SensorID == "NCT6795D.VIN11").Value.Value, 0.0001);
            Assert.AreEqual("CPU VSOC", mapped.Single(reading => reading.SensorID == "NCT6795D.VIN13").Name);
            Assert.AreEqual(1.11001100110011, mapped.Single(reading => reading.SensorID == "NCT6795D.VIN13").Value.Value, 0.0001);
            Assert.AreEqual("CHIPSET1 1.8V", mapped.Single(reading => reading.SensorID == "NCT6795D.VIN14").Name);
            Assert.AreEqual(vin14Multiplier, mapped.Single(reading => reading.SensorID == "NCT6795D.VIN14").Value.Value, 0.0001);
        }

        /// <summary>
        /// Asserts ASUS NCT67xx HEDT fans.
        /// </summary>
        /// <param name="mapped">The mapped used by the operation.</param>
        /// <param name="includeFan7">The include fan 7 used by the operation.</param>
        private static void AssertAsusNct67xxHedtFans(MainboardSensorReading[] mapped, bool includeFan7)
        {
            Assert.AreEqual("Chassis 1"                              , mapped.Single(reading => reading.SensorID == "NCT6795D.FAN1").Name);
            Assert.AreEqual("CPU"                                    , mapped.Single(reading => reading.SensorID == "NCT6795D.FAN2").Name);
            Assert.AreEqual("Chassis 2"                              , mapped.Single(reading => reading.SensorID == "NCT6795D.FAN3").Name);
            Assert.AreEqual("Chassis 3"                              , mapped.Single(reading => reading.SensorID == "NCT6795D.FAN4").Name);
            Assert.AreEqual("Chassis 4"                              , mapped.Single(reading => reading.SensorID == "NCT6795D.FAN5").Name);
            Assert.AreEqual(includeFan7 ? "Chassis 5" : "Water Pump+", mapped.Single(reading => reading.SensorID == "NCT6795D.FAN6").Name);

            if (includeFan7)
            {
                Assert.AreEqual("Water Pump+", mapped.Single(reading => reading.SensorID == "NCT6795D.FAN7").Name);
            }
        }

        /// <summary>
        /// Asserts ASUS NCT6798 crosshair A15-like shape.
        /// </summary>
        /// <param name="mapped">The mapped used by the operation.</param>
        /// <param name="includeChipset">The include chipset used by the operation.</param>
        /// <param name="fan1Name">The fan 1 name used by the operation.</param>
        /// <param name="fan3Name">The fan 3 name used by the operation.</param>
        /// <param name="fan4Name">The fan 4 name used by the operation.</param>
        private static void AssertAsusNct6798CrosshairA15LikeShape(
            MainboardSensorReading[] mapped,
            bool includeChipset = false,
            string fan1Name = "Chassis 1",
            string fan3Name = "Chassis 2",
            string fan4Name = "Chassis 3")
        {
            var expectedSensorIDs = new List<string>
            {
                "NCT6795D.TEMP0",
                "NCT6795D.TEMP7",
                "NCT6795D.TEMP8",
            };

            if (includeChipset)
            {
                expectedSensorIDs.Add("NCT6795D.TEMP13");
            }

            expectedSensorIDs.AddRange(new[]
            {
                "NCT6795D.VIN0",
                "NCT6795D.VIN1",
                "NCT6795D.VIN4",
                "NCT6795D.VIN6",
                "NCT6795D.VIN9",
                "NCT6795D.VIN12",
                "NCT6795D.VIN13",
                "NCT6795D.VIN14",
                "NCT6795D.FAN1",
                "NCT6795D.FAN2",
                "NCT6795D.FAN3",
                "NCT6795D.FAN4",
                "NCT6795D.FAN5",
                "NCT6795D.FAN6",
                "NCT6795D.FAN7",
            });

            AssertSensorIDs(mapped, expectedSensorIDs.ToArray());

            Assert.AreEqual(fan1Name  , mapped.Single(reading => reading.SensorID == "NCT6795D.FAN1").Name);
            Assert.AreEqual("CPU"     , mapped.Single(reading => reading.SensorID == "NCT6795D.FAN2").Name);
            Assert.AreEqual(fan3Name  , mapped.Single(reading => reading.SensorID == "NCT6795D.FAN3").Name);
            Assert.AreEqual(fan4Name  , mapped.Single(reading => reading.SensorID == "NCT6795D.FAN4").Name);
            Assert.AreEqual("W_PUMP+" , mapped.Single(reading => reading.SensorID == "NCT6795D.FAN6").Name);
            Assert.AreEqual("AIO Pump", mapped.Single(reading => reading.SensorID == "NCT6795D.FAN7").Name);
        }

        /// <summary>
        /// Asserts ASUS NCT6798 modern six fan shape.
        /// </summary>
        /// <param name="mapped">The mapped used by the operation.</param>
        /// <param name="includeChipset">The include chipset used by the operation.</param>
        /// <param name="fan4Name">The fan 4 name used by the operation.</param>
        /// <param name="fan5Name">The fan 5 name used by the operation.</param>
        /// <param name="fan6Name">The fan 6 name used by the operation.</param>
        private static void AssertAsusNct6798ModernSixFanShape(
            MainboardSensorReading[] mapped,
            bool includeChipset,
            string fan4Name = "Chassis3",
            string fan5Name = "AIO Pump",
            string fan6Name = "W_PUMP+")
        {
            var expectedSensorIDs = new List<string>
            {
                "NCT6795D.TEMP0",
                "NCT6795D.TEMP7",
                "NCT6795D.TEMP8",
            };

            if (includeChipset)
            {
                expectedSensorIDs.Add("NCT6795D.TEMP13");
            }

            expectedSensorIDs.AddRange(new[]
            {
                "NCT6795D.VIN0",
                "NCT6795D.VIN1",
                "NCT6795D.VIN4",
                "NCT6795D.FAN1",
                "NCT6795D.FAN2",
                "NCT6795D.FAN3",
                "NCT6795D.FAN4",
                "NCT6795D.FAN5",
                "NCT6795D.FAN6",
            });

            AssertSensorIDs(mapped, expectedSensorIDs.ToArray());

            Assert.AreEqual("Chassis1", mapped.Single(reading => reading.SensorID == "NCT6795D.FAN1").Name);
            Assert.AreEqual("CPU"     , mapped.Single(reading => reading.SensorID == "NCT6795D.FAN2").Name);
            Assert.AreEqual("Chassis2", mapped.Single(reading => reading.SensorID == "NCT6795D.FAN3").Name);
            Assert.AreEqual(fan4Name  , mapped.Single(reading => reading.SensorID == "NCT6795D.FAN4").Name);
            Assert.AreEqual(fan5Name  , mapped.Single(reading => reading.SensorID == "NCT6795D.FAN5").Name);
            Assert.AreEqual(fan6Name  , mapped.Single(reading => reading.SensorID == "NCT6795D.FAN6").Name);
        }

        /// <summary>
        /// Asserts ASUS NCT6798 crosshair voltages.
        /// </summary>
        /// <param name="mapped">The mapped used by the operation.</param>
        /// <param name="includeVddp">The include vddp used by the operation.</param>
        private static void AssertAsusNct6798CrosshairVoltages(MainboardSensorReading[] mapped, bool includeVddp)
        {
            Assert.AreEqual("Vcore", mapped.Single(reading => reading.SensorID == "NCT6795D.VIN0").Name);
            Assert.AreEqual("+5V"  , mapped.Single(reading => reading.SensorID == "NCT6795D.VIN1").Name);
            Assert.AreEqual(5.0, mapped.Single(reading => reading.SensorID == "NCT6795D.VIN1").Value.Value, 0.0001);
            Assert.AreEqual("+12V", mapped.Single(reading => reading.SensorID == "NCT6795D.VIN4").Name);
            Assert.AreEqual(7.0, mapped.Single(reading => reading.SensorID == "NCT6795D.VIN4").Value.Value, 0.0001);
            Assert.AreEqual("CPU SOC" , mapped.Single(reading => reading.SensorID == "NCT6795D.VIN6").Name );
            Assert.AreEqual("1.8V PLL", mapped.Single(reading => reading.SensorID == "NCT6795D.VIN9").Name );
            Assert.AreEqual("1.8V_ALW", mapped.Single(reading => reading.SensorID == "NCT6795D.VIN12").Name);
            Assert.AreEqual(1.8, mapped.Single(reading => reading.SensorID == "NCT6795D.VIN12").Value.Value, 0.0001);
            Assert.AreEqual("DRAM"    , mapped.Single(reading => reading.SensorID == "NCT6795D.VIN13").Name);
            Assert.AreEqual("1.8V_RUN", mapped.Single(reading => reading.SensorID == "NCT6795D.VIN14").Name);
            Assert.AreEqual(2.0, mapped.Single(reading => reading.SensorID == "NCT6795D.VIN14").Value.Value, 0.0001);

            if (includeVddp)
            {
                Assert.AreEqual("VDDP", mapped.Single(reading => reading.SensorID == "NCT6795D.VIN10").Name);
            }
            else
            {
                Assert.IsFalse(mapped.Any(reading => reading.SensorID == "NCT6795D.VIN10"));
            }
        }

        /// <summary>
        /// Asserts ASUS NCT6798 modern voltages.
        /// </summary>
        /// <param name="mapped">The mapped used by the operation.</param>
        /// <param name="vcoreMultiplier">The vcore multiplier used by the operation.</param>
        private static void AssertAsusNct6798ModernVoltages(MainboardSensorReading[] mapped, double vcoreMultiplier)
        {
            Assert.AreEqual("Vcore", mapped.Single(reading => reading.SensorID == "NCT6795D.VIN0").Name);
            Assert.AreEqual(vcoreMultiplier, mapped.Single(reading => reading.SensorID == "NCT6795D.VIN0").Value.Value, 0.0001);
            Assert.AreEqual("+5V", mapped.Single(reading => reading.SensorID == "NCT6795D.VIN1").Name);
            Assert.AreEqual(5.02, mapped.Single(reading => reading.SensorID == "NCT6795D.VIN1").Value.Value, 0.0001);
            Assert.AreEqual("+12V", mapped.Single(reading => reading.SensorID == "NCT6795D.VIN4").Name);
            Assert.AreEqual(11.98, mapped.Single(reading => reading.SensorID == "NCT6795D.VIN4").Value.Value, 0.0001);
        }

        /// <summary>
        /// Verifies that create ASUS NCT6798 readings.
        /// </summary>
        /// <returns>The newly created ASUS NCT6798 readings entries.</returns>
        private static MainboardSensorReading[] CreateAsusNct6798Readings()
        {
            return new[]
            {
                CreateTemperatureReading("NCT6795D.TEMP0"),
                CreateTemperatureReading("NCT6795D.TEMP1"),
                CreateTemperatureReading("NCT6795D.TEMP2"),
                CreateTemperatureReading("NCT6795D.TEMP3"),
                CreateTemperatureReading("NCT6795D.TEMP4"),
                CreateTemperatureReading("NCT6795D.TEMP5"),
                CreateTemperatureReading("NCT6795D.TEMP6"),
                CreateTemperatureReading("NCT6795D.TEMP7"),
                CreateTemperatureReading("NCT6795D.TEMP8"),
                CreateTemperatureReading("NCT6795D.TEMP13"),
                CreateVoltageReading("NCT6795D.VIN0"),
                CreateVoltageReading("NCT6795D.VIN1"),
                CreateVoltageReading("NCT6795D.VIN4"),
                CreateVoltageReading("NCT6795D.VIN5"),
                CreateVoltageReading("NCT6795D.VIN6"),
                CreateVoltageReading("NCT6795D.VIN9"),
                CreateVoltageReading("NCT6795D.VIN10"),
                CreateVoltageReading("NCT6795D.VIN11"),
                CreateVoltageReading("NCT6795D.VIN12"),
                CreateVoltageReading("NCT6795D.VIN13"),
                CreateVoltageReading("NCT6795D.VIN14"),
                CreateFanReading("NCT6795D.FAN1"),
                CreateFanReading("NCT6795D.FAN2"),
                CreateFanReading("NCT6795D.FAN3"),
                CreateFanReading("NCT6795D.FAN4"),
                CreateFanReading("NCT6795D.FAN5"),
                CreateFanReading("NCT6795D.FAN6"),
                CreateFanReading("NCT6795D.FAN7"),
            };
        }

        /// <summary>
        /// Verifies that create ASUS NCT6799 readings.
        /// </summary>
        /// <returns>The newly created ASUS NCT6799 readings entries.</returns>
        private static MainboardSensorReading[] CreateAsusNct6799Readings()
        {
            return new[]
            {
                CreateTemperatureReading("NCT6795D.TEMP0"),
                CreateTemperatureReading("NCT6795D.TEMP1"),
                CreateTemperatureReading("NCT6795D.TEMP2"),
                CreateTemperatureReading("NCT6795D.TEMP3"),
                CreateTemperatureReading("NCT6795D.TEMP4"),
                CreateTemperatureReading("NCT6795D.TEMP5"),
                CreateTemperatureReading("NCT6795D.TEMP6"),
                CreateTemperatureReading("NCT6795D.TEMP7"),
                CreateTemperatureReading("NCT6795D.TEMP8"),
                CreateTemperatureReading("NCT6795D.TEMP14"),
                CreateVoltageReading("NCT6795D.VIN0"),
                CreateVoltageReading("NCT6795D.VIN1"),
                CreateVoltageReading("NCT6795D.VIN4"),
                CreateVoltageReading("NCT6795D.VIN5"),
                CreateVoltageReading("NCT6795D.VIN6"),
                CreateVoltageReading("NCT6795D.VIN10"),
                CreateVoltageReading("NCT6795D.VIN11"),
                CreateVoltageReading("NCT6795D.VIN12"),
                CreateVoltageReading("NCT6795D.VIN13"),
                CreateVoltageReading("NCT6795D.VIN14"),
                CreateVoltageReading("NCT6795D.VIN17"),
                CreateFanReading("NCT6795D.FAN1"),
                CreateFanReading("NCT6795D.FAN2"),
                CreateFanReading("NCT6795D.FAN3"),
                CreateFanReading("NCT6795D.FAN4"),
                CreateFanReading("NCT6795D.FAN5"),
                CreateFanReading("NCT6795D.FAN6"),
                CreateFanReading("NCT6795D.FAN7"),
            };
        }

        /// <summary>
        /// Verifies that create ASUS NCT6701 readings.
        /// </summary>
        /// <returns>The newly created ASUS NCT6701 readings entries.</returns>
        private static MainboardSensorReading[] CreateAsusNct6701Readings()
        {
            return new[]
            {
                CreateTemperatureReading("NCT6795D.TEMP0"),
                CreateTemperatureReading("NCT6795D.TEMP1"),
                CreateTemperatureReading("NCT6795D.TEMP2"),
                CreateTemperatureReading("NCT6795D.TEMP3"),
                CreateTemperatureReading("NCT6795D.TEMP4"),
                CreateTemperatureReading("NCT6795D.TEMP5"),
                CreateTemperatureReading("NCT6795D.TEMP6"),
                CreateTemperatureReading("NCT6795D.TEMP7"),
                CreateTemperatureReading("NCT6795D.TEMP8"),
                CreateTemperatureReading("NCT6795D.TEMP9"),
                CreateTemperatureReading("NCT6795D.TEMP11"),
                CreateTemperatureReading("NCT6795D.TEMP12"),
                CreateTemperatureReading("NCT6795D.TEMP13"),
                CreateTemperatureReading("NCT6795D.TEMP14"),
                CreateTemperatureReading("NCT6795D.TEMP15"),
                CreateVoltageReading("NCT6795D.VIN0"),
                CreateVoltageReading("NCT6795D.VIN1"),
                CreateVoltageReading("NCT6795D.VIN4"),
                CreateVoltageReading("NCT6795D.VIN5"),
                CreateVoltageReading("NCT6795D.VIN6"),
                CreateVoltageReading("NCT6795D.VIN10"),
                CreateVoltageReading("NCT6795D.VIN11"),
                CreateVoltageReading("NCT6795D.VIN12"),
                CreateVoltageReading("NCT6795D.VIN13"),
                CreateVoltageReading("NCT6795D.VIN14"),
                CreateVoltageReading("NCT6795D.VIN17"),
                CreateFanReading("NCT6795D.FAN1"),
                CreateFanReading("NCT6795D.FAN2"),
                CreateFanReading("NCT6795D.FAN3"),
                CreateFanReading("NCT6795D.FAN4"),
                CreateFanReading("NCT6795D.FAN5"),
                CreateFanReading("NCT6795D.FAN6"),
                CreateFanReading("NCT6795D.FAN7"),
            };
        }

        /// <summary>
        /// Verifies that create ASUS HEDT NCT readings.
        /// </summary>
        /// <returns>The newly created ASUS HEDT NCT readings entries.</returns>
        private static MainboardSensorReading[] CreateAsusHedtNctReadings()
        {
            return new[]
            {
                CreateTemperatureReading("NCT6795D.TEMP0"),
                CreateTemperatureReading("NCT6795D.TEMP1"),
                CreateTemperatureReading("NCT6795D.TEMP3"),
                CreateTemperatureReading("NCT6795D.TEMP4"),
                CreateTemperatureReading("NCT6795D.TEMP7"),
                CreateTemperatureReading("NCT6795D.TEMP8"),
                CreateVoltageReading("NCT6795D.VIN0"),
                CreateVoltageReading("NCT6795D.VIN1"),
                CreateVoltageReading("NCT6795D.VIN4"),
                CreateVoltageReading("NCT6795D.VIN5"),
                CreateVoltageReading("NCT6795D.VIN6"),
                CreateVoltageReading("NCT6795D.VIN10"),
                CreateVoltageReading("NCT6795D.VIN11"),
                CreateVoltageReading("NCT6795D.VIN13"),
                CreateVoltageReading("NCT6795D.VIN14"),
                CreateVoltageReading("NCT6795D.VIN17"),
                CreateVoltageReading("NCT6795D.VIN18"),
                CreateVoltageReading("NCT6795D.VIN19"),
                CreateVoltageReading("NCT6795D.VIN20"),
                CreateVoltageReading("NCT6795D.VIN21"),
                CreateFanReading("NCT6795D.FAN1"),
                CreateFanReading("NCT6795D.FAN2"),
                CreateFanReading("NCT6795D.FAN3"),
                CreateFanReading("NCT6795D.FAN4"),
                CreateFanReading("NCT6795D.FAN5"),
                CreateFanReading("NCT6795D.FAN6"),
                CreateFanReading("NCT6795D.FAN7"),
            };
        }

        /// <summary>
        /// Verifies that create crosshair sensor readings.
        /// </summary>
        /// <returns>The newly created crosshair sensor readings entries.</returns>
        private static MainboardSensorReading[] CreateCrosshairSensorReadings()
        {
            return new[]
            {
                CreateTemperatureReading("ITE.TEMP1"),
                CreateTemperatureReading("ITE.TEMP2"),
                CreateTemperatureReading("ITE.TEMP3"),
                CreateTemperatureReading("ITE.TEMP4"),
                CreateVoltageReading("ITE.VIN0"),
                CreateVoltageReading("ITE.VIN1"),
                CreateVoltageReading("ITE.VIN2"),
                CreateVoltageReading("ITE.VIN3"),
                CreateVoltageReading("ITE.VIN4"),
                CreateVoltageReading("ITE.VIN5"),
                CreateVoltageReading("ITE.VIN6"),
                CreateFanReading("ITE.FAN1"),
                CreateFanReading("ITE.FAN2"),
                CreateFanReading("ITE.FAN3"),
                CreateFanReading("ITE.FAN4"),
                CreateFanReading("ITE.FAN5"),
                CreateFanReading("ITE.FAN6"),
            };
        }

        /// <summary>
        /// Asserts ASUS crosshair core profile shape.
        /// </summary>
        /// <param name="mapped">The mapped used by the operation.</param>
        private static void AssertAsusCrosshairCoreProfileShape(MainboardSensorReading[] mapped)
        {
            CollectionAssert.AreEqual(
                new[]
                {
                    "ITE.TEMP1",
                    "ITE.TEMP2",
                    "ITE.TEMP3",
                    "ITE.VIN0",
                    "ITE.VIN1",
                    "ITE.VIN2",
                    "ITE.VIN3",
                    "ITE.VIN4",
                    "ITE.VIN5",
                    "ITE.VIN6",
                    "ITE.FAN1",
                    "ITE.FAN2",
                    "ITE.FAN3",
                    "ITE.FAN4",
                    "ITE.FAN5",
                    "ITE.FAN6",
                },
                mapped.Select(reading => reading.SensorID).ToArray());

            AssertAsusCrosshairCoreNamesAndVoltages(mapped);
        }

        /// <summary>
        /// Asserts ASUS crosshair core names and voltages.
        /// </summary>
        /// <param name="mapped">The mapped used by the operation.</param>
        private static void AssertAsusCrosshairCoreNamesAndVoltages(MainboardSensorReading[] mapped)
        {
            Assert.AreEqual("CPU"         , mapped.Single(reading => reading.SensorID == "ITE.TEMP1").Name);
            Assert.AreEqual("Motherboard" , mapped.Single(reading => reading.SensorID == "ITE.TEMP2").Name);
            Assert.AreEqual("CPU (socket)", mapped.Single(reading => reading.SensorID == "ITE.TEMP3").Name);
            Assert.AreEqual("Vcore"       , mapped.Single(reading => reading.SensorID == "ITE.VIN0").Name );
            Assert.AreEqual(2.0, mapped.Single(reading => reading.SensorID == "ITE.VIN0").Value.Value, 0.0001);
            Assert.AreEqual("DRAM", mapped.Single(reading => reading.SensorID == "ITE.VIN1").Name);
            Assert.AreEqual(2.0, mapped.Single(reading => reading.SensorID == "ITE.VIN1").Value.Value, 0.0001);
            Assert.AreEqual("+12V", mapped.Single(reading => reading.SensorID == "ITE.VIN2").Name);
            Assert.AreEqual(6.0, mapped.Single(reading => reading.SensorID == "ITE.VIN2").Value.Value, 0.0001);
            Assert.AreEqual("+5V", mapped.Single(reading => reading.SensorID == "ITE.VIN3").Name);
            Assert.AreEqual(2.5, mapped.Single(reading => reading.SensorID == "ITE.VIN3").Value.Value, 0.0001);
            Assert.AreEqual("VDDSOC", mapped.Single(reading => reading.SensorID == "ITE.VIN4").Name);
            Assert.AreEqual(2.0, mapped.Single(reading => reading.SensorID == "ITE.VIN4").Value.Value, 0.0001);
            Assert.AreEqual("VDDP", mapped.Single(reading => reading.SensorID == "ITE.VIN5").Name);
            Assert.AreEqual(2.0, mapped.Single(reading => reading.SensorID == "ITE.VIN5").Value.Value, 0.0001);
            Assert.AreEqual("1.8V PLL", mapped.Single(reading => reading.SensorID == "ITE.VIN6").Name);
            Assert.AreEqual(2.0, mapped.Single(reading => reading.SensorID == "ITE.VIN6").Value.Value, 0.0001);
        }

        /// <summary>
        /// Asserts the ASUS FM2/AM1 ITE mappings.
        /// </summary>
        /// <param name="profile">The hardware or device profile that controls interpretation of the data.</param>
        /// <param name="productName">The product name used by the operation.</param>
        /// <param name="chipModel">The chip model used by the operation.</param>
        private static void AssertAsusFm2AndAm1IteProfile(
            ISuperIOBoardProfile profile,
            string productName,
            MainboardChipModel chipModel)
        {
            var mapped = ApplySupportedAsusIteProfile(
                profile,
                productName,
                chipModel,
                CreateTemperatureReading("ITE.TEMP1"),
                CreateTemperatureReading("ITE.TEMP2"),
                CreateTemperatureReading("ITE.TEMP3"),
                CreateVoltageReading("ITE.VIN0"),
                CreateVoltageReading("ITE.VIN1"),
                CreateVoltageReading("ITE.VIN2"),
                CreateVoltageReading("ITE.VIN3"),
                CreateVoltageReading("ITE.VIN4"),
                CreateVoltageReading("ITE.VIN5"),
                CreateVoltageReading("ITE.VIN9"),
                CreateFanReading("ITE.FAN1"),
                CreateFanReading("ITE.FAN2"),
                CreateFanReading("ITE.FAN3"),
                CreateFanReading("ITE.FAN4"),
                CreateFanReading("ITE.FAN5"),
                CreateFanReading("ITE.FAN6"));

            CollectionAssert.AreEqual(
                new[]
                {
                    "ITE.TEMP1",
                    "ITE.TEMP2",
                    "ITE.VIN0",
                    "ITE.VIN2",
                    "ITE.VIN3",
                    "ITE.VIN9",
                    "ITE.FAN1",
                    "ITE.FAN2",
                    "ITE.FAN3",
                    "ITE.FAN4",
                    "ITE.FAN5",
                },
                mapped.Select(reading => reading.SensorID).ToArray());

            Assert.AreEqual("CPU"        , mapped.Single(reading => reading.SensorID == "ITE.TEMP1").Name);
            Assert.AreEqual("Motherboard", mapped.Single(reading => reading.SensorID == "ITE.TEMP2").Name);
            Assert.AreEqual("Vcore"      , mapped.Single(reading => reading.SensorID == "ITE.VIN0").Name );
            Assert.AreEqual("+12V"       , mapped.Single(reading => reading.SensorID == "ITE.VIN2").Name );
            Assert.AreEqual(6.0, mapped.Single(reading => reading.SensorID == "ITE.VIN2").Value.Value, 0.0001);
            Assert.AreEqual("+5V", mapped.Single(reading => reading.SensorID == "ITE.VIN3").Name);
            Assert.AreEqual(2.5, mapped.Single(reading => reading.SensorID == "ITE.VIN3").Value.Value, 0.0001);
            Assert.AreEqual("+3.3V"   , mapped.Single(reading => reading.SensorID == "ITE.VIN9").Name);
            Assert.AreEqual("CPU"     , mapped.Single(reading => reading.SensorID == "ITE.FAN1").Name);
            Assert.AreEqual("Chassis1", mapped.Single(reading => reading.SensorID == "ITE.FAN2").Name);
            Assert.AreEqual("Chassis2", mapped.Single(reading => reading.SensorID == "ITE.FAN3").Name);
            Assert.AreEqual("Power"   , mapped.Single(reading => reading.SensorID == "ITE.FAN4").Name);
            Assert.AreEqual("Chassis3", mapped.Single(reading => reading.SensorID == "ITE.FAN5").Name);
        }

        /// <summary>
        /// Asserts the ASUS M5A88 ITE mappings.
        /// </summary>
        /// <param name="profile">The hardware or device profile that controls interpretation of the data.</param>
        /// <param name="productName">The product name used by the operation.</param>
        private static void AssertAsusM5A88IteProfile(ISuperIOBoardProfile profile, string productName)
        {
            var mapped = ApplySupportedAsusIteProfile(
                profile,
                productName,
                MainboardChipModel.IteIT8721F,
                CreateTemperatureReading("ITE.TEMP1"),
                CreateTemperatureReading("ITE.TEMP2"),
                CreateTemperatureReading("ITE.TEMP3"),
                CreateVoltageReading("ITE.VIN0"),
                CreateVoltageReading("ITE.VIN1"),
                CreateVoltageReading("ITE.VIN2"),
                CreateVoltageReading("ITE.VIN3"),
                CreateVoltageReading("ITE.VIN4"),
                CreateVoltageReading("ITE.VIN5"),
                CreateFanReading("ITE.FAN1"),
                CreateFanReading("ITE.FAN2"),
                CreateFanReading("ITE.FAN3"),
                CreateFanReading("ITE.FAN4"));

            CollectionAssert.AreEqual(
                new[]
                {
                    "ITE.TEMP1",
                    "ITE.TEMP2",
                    "ITE.VIN0",
                    "ITE.VIN1",
                    "ITE.VIN2",
                    "ITE.VIN3",
                    "ITE.FAN1",
                    "ITE.FAN2",
                    "ITE.FAN3",
                },
                mapped.Select(reading => reading.SensorID).ToArray());

            Assert.AreEqual("CPU"        , mapped.Single(reading => reading.SensorID == "ITE.TEMP1").Name);
            Assert.AreEqual("Motherboard", mapped.Single(reading => reading.SensorID == "ITE.TEMP2").Name);
            Assert.AreEqual("+12V"       , mapped.Single(reading => reading.SensorID == "ITE.VIN0").Name );
            Assert.AreEqual(4.16, mapped.Single(reading => reading.SensorID == "ITE.VIN0").Value.Value, 0.0001);
            Assert.AreEqual("+5V", mapped.Single(reading => reading.SensorID == "ITE.VIN1").Name);
            Assert.AreEqual(1.75, mapped.Single(reading => reading.SensorID == "ITE.VIN1").Value.Value, 0.0001);
            Assert.AreEqual("Vcore", mapped.Single(reading => reading.SensorID == "ITE.VIN2").Name);
            Assert.AreEqual("+3.3V", mapped.Single(reading => reading.SensorID == "ITE.VIN3").Name);
            Assert.AreEqual(2.0, mapped.Single(reading => reading.SensorID == "ITE.VIN3").Value.Value, 0.0001);
            Assert.AreEqual("CPU"    , mapped.Single(reading => reading.SensorID == "ITE.FAN1").Name);
            Assert.AreEqual("Chassis", mapped.Single(reading => reading.SensorID == "ITE.FAN2").Name);
            Assert.AreEqual("Power"  , mapped.Single(reading => reading.SensorID == "ITE.FAN3").Name);
        }

        /// <summary>
        /// Asserts the ASUS M5A97 ITE mappings.
        /// </summary>
        /// <param name="profile">The hardware or device profile that controls interpretation of the data.</param>
        /// <param name="productName">The product name used by the operation.</param>
        private static void AssertAsusM5A97IteProfile(ISuperIOBoardProfile profile, string productName)
        {
            AssertAsusM5A97AndM5A99IteProfile(profile, productName);
        }

        /// <summary>
        /// Asserts the ASUS M5A99 ITE mappings.
        /// </summary>
        /// <param name="profile">The hardware or device profile that controls interpretation of the data.</param>
        /// <param name="productName">The product name used by the operation.</param>
        private static void AssertAsusM5A99IteProfile(ISuperIOBoardProfile profile, string productName)
        {
            AssertAsusM5A97AndM5A99IteProfile(profile, productName);
        }

        /// <summary>
        /// Asserts the ASUS M5A97/M5A99 ITE mappings.
        /// </summary>
        /// <param name="profile">The hardware or device profile that controls interpretation of the data.</param>
        /// <param name="productName">The product name used by the operation.</param>
        private static void AssertAsusM5A97AndM5A99IteProfile(ISuperIOBoardProfile profile, string productName)
        {
            var mapped = ApplySupportedAsusIteProfile(
                profile,
                productName,
                MainboardChipModel.IteIT8721F,
                CreateTemperatureReading("ITE.TEMP1"),
                CreateTemperatureReading("ITE.TEMP2"),
                CreateTemperatureReading("ITE.TEMP3"),
                CreateVoltageReading("ITE.VIN0"),
                CreateVoltageReading("ITE.VIN1"),
                CreateVoltageReading("ITE.VIN2"),
                CreateVoltageReading("ITE.VIN3"),
                CreateVoltageReading("ITE.VIN4"),
                CreateVoltageReading("ITE.VIN5"),
                CreateFanReading("ITE.FAN1"),
                CreateFanReading("ITE.FAN2"),
                CreateFanReading("ITE.FAN3"),
                CreateFanReading("ITE.FAN4"));

            CollectionAssert.AreEqual(
                new[]
                {
                    "ITE.TEMP1",
                    "ITE.TEMP2",
                    "ITE.VIN0",
                    "ITE.VIN1",
                    "ITE.VIN2",
                    "ITE.VIN3",
                    "ITE.VIN5",
                    "ITE.FAN1",
                    "ITE.FAN2",
                    "ITE.FAN3",
                },
                mapped.Select(reading => reading.SensorID).ToArray());

            Assert.AreEqual("CPU"        , mapped.Single(reading => reading.SensorID == "ITE.TEMP1").Name);
            Assert.AreEqual("Motherboard", mapped.Single(reading => reading.SensorID == "ITE.TEMP2").Name);
            Assert.AreEqual("+12V"       , mapped.Single(reading => reading.SensorID == "ITE.VIN0").Name );
            Assert.AreEqual(4.29, mapped.Single(reading => reading.SensorID == "ITE.VIN0").Value.Value, 0.0001);
            Assert.AreEqual("+5V", mapped.Single(reading => reading.SensorID == "ITE.VIN1").Name);
            Assert.AreEqual(1.78571428571429, mapped.Single(reading => reading.SensorID == "ITE.VIN1").Value.Value, 0.0001);
            Assert.AreEqual("Vcore", mapped.Single(reading => reading.SensorID == "ITE.VIN2").Name);
            Assert.AreEqual("+3.3V", mapped.Single(reading => reading.SensorID == "ITE.VIN3").Name);
            Assert.AreEqual(2.0, mapped.Single(reading => reading.SensorID == "ITE.VIN3").Value.Value, 0.0001);
            Assert.AreEqual("+VDDA"   , mapped.Single(reading => reading.SensorID == "ITE.VIN5").Name);
            Assert.AreEqual("CPU"     , mapped.Single(reading => reading.SensorID == "ITE.FAN1").Name);
            Assert.AreEqual("Chassis1", mapped.Single(reading => reading.SensorID == "ITE.FAN2").Name);
            Assert.AreEqual("Chassis2", mapped.Single(reading => reading.SensorID == "ITE.FAN3").Name);
        }

        /// <summary>
        /// Asserts ASUS NCT6776 five fan profile.
        /// </summary>
        /// <param name="profile">The hardware or device profile that controls interpretation of the data.</param>
        /// <param name="productName">The product name used by the operation.</param>
        /// <param name="fan3Name">The fan 3 name used by the operation.</param>
        /// <param name="fan5Name">The fan 5 name used by the operation.</param>
        private static void AssertAsusNct6776FiveFanProfile(
            ISuperIOBoardProfile profile,
            string productName,
            string fan3Name,
            string fan5Name)
        {
            var mapped = ApplySupportedAsusNct6776FProfile(
                profile,
                productName,
                CreateTemperatureReading("NCT6795D.TEMP0"),
                CreateTemperatureReading("NCT6795D.TEMP1"),
                CreateTemperatureReading("NCT6795D.TEMP7"),
                CreateTemperatureReading("NCT6795D.TEMP8"),
                CreateVoltageReading("NCT6795D.VIN0"),
                CreateVoltageReading("NCT6795D.VIN1"),
                CreateVoltageReading("NCT6795D.VIN4"),
                CreateVoltageReading("NCT6795D.VIN5"),
                CreateFanReading("NCT6795D.FAN1"),
                CreateFanReading("NCT6795D.FAN2"),
                CreateFanReading("NCT6795D.FAN3"),
                CreateFanReading("NCT6795D.FAN4"),
                CreateFanReading("NCT6795D.FAN5"),
                CreateFanReading("NCT6795D.FAN6"));

            CollectionAssert.AreEqual(
                new[]
                {
                    "NCT6795D.TEMP0",
                    "NCT6795D.TEMP7",
                    "NCT6795D.VIN0",
                    "NCT6795D.VIN1",
                    "NCT6795D.VIN4",
                    "NCT6795D.FAN1",
                    "NCT6795D.FAN2",
                    "NCT6795D.FAN3",
                    "NCT6795D.FAN4",
                    "NCT6795D.FAN5",
                },
                mapped.Select(reading => reading.SensorID).ToArray());

            AssertAsusLegacyVin1TwelveVoltages(mapped);

            Assert.AreEqual("Motherboard", mapped.Single(reading => reading.SensorID == "NCT6795D.TEMP0").Name);
            Assert.AreEqual("CPU"        , mapped.Single(reading => reading.SensorID == "NCT6795D.TEMP7").Name);
            Assert.AreEqual("Chassis1"   , mapped.Single(reading => reading.SensorID == "NCT6795D.FAN1").Name );
            Assert.AreEqual("CPU"        , mapped.Single(reading => reading.SensorID == "NCT6795D.FAN2").Name );
            Assert.AreEqual(fan3Name     , mapped.Single(reading => reading.SensorID == "NCT6795D.FAN3").Name );
            Assert.AreEqual("Chassis2"   , mapped.Single(reading => reading.SensorID == "NCT6795D.FAN4").Name );
            Assert.AreEqual(fan5Name     , mapped.Single(reading => reading.SensorID == "NCT6795D.FAN5").Name );
        }

        /// <summary>
        /// Asserts ASUS NCT6779 five fan profile.
        /// </summary>
        /// <param name="profile">The hardware or device profile that controls interpretation of the data.</param>
        /// <param name="productName">The product name used by the operation.</param>
        private static void AssertAsusNct6779FiveFanProfile(ISuperIOBoardProfile profile, string productName)
        {
            var mapped = ApplySupportedAsusNct6779DProfile(
                profile,
                productName,
                CreateTemperatureReading("NCT6795D.TEMP0"),
                CreateTemperatureReading("NCT6795D.TEMP1"),
                CreateTemperatureReading("NCT6795D.TEMP7"),
                CreateTemperatureReading("NCT6795D.TEMP8"),
                CreateVoltageReading("NCT6795D.VIN0"),
                CreateVoltageReading("NCT6795D.VIN1"),
                CreateVoltageReading("NCT6795D.VIN4"),
                CreateVoltageReading("NCT6795D.VIN5"),
                CreateFanReading("NCT6795D.FAN1"),
                CreateFanReading("NCT6795D.FAN2"),
                CreateFanReading("NCT6795D.FAN3"),
                CreateFanReading("NCT6795D.FAN4"),
                CreateFanReading("NCT6795D.FAN5"),
                CreateFanReading("NCT6795D.FAN6"));

            CollectionAssert.AreEqual(
                new[]
                {
                    "NCT6795D.TEMP0",
                    "NCT6795D.TEMP7",
                    "NCT6795D.VIN0",
                    "NCT6795D.VIN1",
                    "NCT6795D.VIN4",
                    "NCT6795D.FAN1",
                    "NCT6795D.FAN2",
                    "NCT6795D.FAN3",
                    "NCT6795D.FAN4",
                    "NCT6795D.FAN5",
                },
                mapped.Select(reading => reading.SensorID).ToArray());

            Assert.AreEqual("Motherboard", mapped.Single(reading => reading.SensorID == "NCT6795D.TEMP0").Name);
            Assert.AreEqual("CPU"        , mapped.Single(reading => reading.SensorID == "NCT6795D.TEMP7").Name);
            Assert.AreEqual("Vcore"      , mapped.Single(reading => reading.SensorID == "NCT6795D.VIN0").Name );
            Assert.AreEqual("+5V"        , mapped.Single(reading => reading.SensorID == "NCT6795D.VIN1").Name );
            Assert.AreEqual(5.0, mapped.Single(reading => reading.SensorID == "NCT6795D.VIN1").Value.Value, 0.0001);
            Assert.AreEqual("+12V", mapped.Single(reading => reading.SensorID == "NCT6795D.VIN4").Name);
            Assert.AreEqual(12.0, mapped.Single(reading => reading.SensorID == "NCT6795D.VIN4").Value.Value, 0.0001);
            Assert.AreEqual("Chassis1", mapped.Single(reading => reading.SensorID == "NCT6795D.FAN1").Name);
            Assert.AreEqual("CPU"     , mapped.Single(reading => reading.SensorID == "NCT6795D.FAN2").Name);
            Assert.AreEqual("Chassis2", mapped.Single(reading => reading.SensorID == "NCT6795D.FAN3").Name);
            Assert.AreEqual("Chassis3", mapped.Single(reading => reading.SensorID == "NCT6795D.FAN4").Name);
            Assert.AreEqual("Chassis4", mapped.Single(reading => reading.SensorID == "NCT6795D.FAN5").Name);
        }

        /// <summary>
        /// Asserts ASUS B75 profile.
        /// </summary>
        /// <param name="profile">The hardware or device profile that controls interpretation of the data.</param>
        /// <param name="productName">The product name used by the operation.</param>
        /// <param name="vin1IsFiveVolt">The VIN 1 is five volt used by the operation.</param>
        private static void AssertAsusB75Profile(ISuperIOBoardProfile profile, string productName, bool vin1IsFiveVolt)
        {
            var mapped = ApplySupportedAsusNct6779DProfile(
                profile,
                productName,
                CreateTemperatureReading("NCT6795D.TEMP0"),
                CreateTemperatureReading("NCT6795D.TEMP1"),
                CreateTemperatureReading("NCT6795D.TEMP2"),
                CreateTemperatureReading("NCT6795D.TEMP3"),
                CreateTemperatureReading("NCT6795D.TEMP4"),
                CreateTemperatureReading("NCT6795D.TEMP7"),
                CreateVoltageReading("NCT6795D.VIN0"),
                CreateVoltageReading("NCT6795D.VIN1"),
                CreateVoltageReading("NCT6795D.VIN4"),
                CreateVoltageReading("NCT6795D.VIN5"),
                CreateFanReading("NCT6795D.FAN1"),
                CreateFanReading("NCT6795D.FAN2"),
                CreateFanReading("NCT6795D.FAN3"),
                CreateFanReading("NCT6795D.FAN4"),
                CreateFanReading("NCT6795D.FAN5"));

            CollectionAssert.AreEqual(
                new[]
                {
                    "NCT6795D.TEMP0",
                    "NCT6795D.TEMP1",
                    "NCT6795D.VIN0",
                    "NCT6795D.VIN1",
                    "NCT6795D.VIN4",
                    "NCT6795D.FAN1",
                    "NCT6795D.FAN2",
                    "NCT6795D.FAN3",
                    "NCT6795D.FAN4",
                },
                mapped.Select(reading => reading.SensorID).ToArray());

            Assert.AreEqual("Motherboard", mapped.Single(reading => reading.SensorID == "NCT6795D.TEMP0").Name);
            Assert.AreEqual("CPU"        , mapped.Single(reading => reading.SensorID == "NCT6795D.TEMP1").Name);
            Assert.AreEqual("Vcore"      , mapped.Single(reading => reading.SensorID == "NCT6795D.VIN0").Name );

            if (vin1IsFiveVolt)
            {
                Assert.AreEqual("+5V", mapped.Single(reading => reading.SensorID == "NCT6795D.VIN1").Name);
                Assert.AreEqual(5.0, mapped.Single(reading => reading.SensorID == "NCT6795D.VIN1").Value.Value, 0.0001);
                Assert.AreEqual("+12V", mapped.Single(reading => reading.SensorID == "NCT6795D.VIN4").Name);
                Assert.AreEqual(12.0, mapped.Single(reading => reading.SensorID == "NCT6795D.VIN4").Value.Value, 0.0001);
            }
            else
            {
                Assert.AreEqual("+12V", mapped.Single(reading => reading.SensorID == "NCT6795D.VIN1").Name);
                Assert.AreEqual(12.0, mapped.Single(reading => reading.SensorID == "NCT6795D.VIN1").Value.Value, 0.0001);
                Assert.AreEqual("+5V", mapped.Single(reading => reading.SensorID == "NCT6795D.VIN4").Name);
                Assert.AreEqual(5.0, mapped.Single(reading => reading.SensorID == "NCT6795D.VIN4").Value.Value, 0.0001);
            }

            Assert.AreEqual("Chassis1", mapped.Single(reading => reading.SensorID == "NCT6795D.FAN1").Name);
            Assert.AreEqual("CPU"     , mapped.Single(reading => reading.SensorID == "NCT6795D.FAN2").Name);
            Assert.AreEqual("Power"   , mapped.Single(reading => reading.SensorID == "NCT6795D.FAN3").Name);
            Assert.AreEqual("Chassis2", mapped.Single(reading => reading.SensorID == "NCT6795D.FAN4").Name);
        }

        /// <summary>
        /// Asserts ASUS legacy VIN 1 twelve voltages.
        /// </summary>
        /// <param name="mapped">The mapped used by the operation.</param>
        private static void AssertAsusLegacyVin1TwelveVoltages(MainboardSensorReading[] mapped)
        {
            Assert.AreEqual("Vcore", mapped.Single(reading => reading.SensorID == "NCT6795D.VIN0").Name);
            Assert.AreEqual("+12V" , mapped.Single(reading => reading.SensorID == "NCT6795D.VIN1").Name);
            Assert.AreEqual(12.0, mapped.Single(reading => reading.SensorID == "NCT6795D.VIN1").Value.Value, 0.0001);
            Assert.AreEqual("+5V", mapped.Single(reading => reading.SensorID == "NCT6795D.VIN4").Name);
            Assert.AreEqual(5.0, mapped.Single(reading => reading.SensorID == "NCT6795D.VIN4").Value.Value, 0.0001);
        }

        /// <summary>
        /// Asserts the MSI Pro B860M fan layout mappings.
        /// </summary>
        /// <param name="mapped">The mapped used by the operation.</param>
        private static void AssertMsiProB860MFanLayout(MainboardSensorReading[] mapped)
        {
            CollectionAssert.AreEqual(
                new[]
                {
                    "NCT6687D.FAN1",
                    "NCT6687D.FAN2",
                    "NCT6687D.FAN3",
                },
                mapped.Select(reading => reading.SensorID).ToArray());

            Assert.AreEqual("CPU Fan"      , mapped[0].Name);
            Assert.AreEqual("System Fan #1", mapped[1].Name);
            Assert.AreEqual("System Fan #2", mapped[2].Name);
        }

        /// <summary>
        /// Asserts MSIB460 NCT6797 reference mapping.
        /// </summary>
        /// <param name="profile">The hardware or device profile that controls interpretation of the data.</param>
        /// <param name="productName">The product name used by the operation.</param>
        private static void AssertMsiB460Nct6797ReferenceMapping(ISuperIOBoardProfile profile, string productName)
        {
            var mapped = ApplyMsiNct6797DProfile(
                profile,
                productName,
                CreateTemperatureReading("NCT6795D.TEMP0"),
                CreateTemperatureReading("NCT6795D.TEMP1"),
                CreateTemperatureReading("NCT6795D.TEMP2"),
                CreateTemperatureReading("NCT6795D.TEMP4"),
                CreateVoltageReading("NCT6795D.VIN10"),
                CreateVoltageReading("NCT6795D.VIN12"),
                CreateVoltageReading("NCT6795D.VIN13"),
                CreateVoltageReading("NCT6795D.VIN9"),
                CreateFanReading("NCT6795D.FAN7"),
                CreateFanReading("NCT6795D.FAN8"));

            CollectionAssert.AreEqual(
                new[]
                {
                    "NCT6795D.TEMP0",
                    "NCT6795D.TEMP1",
                    "NCT6795D.TEMP2",
                    "NCT6795D.TEMP4",
                    "NCT6795D.VIN10",
                    "NCT6795D.VIN12",
                    "NCT6795D.VIN13",
                    "NCT6795D.FAN7",
                },
                mapped.Select(reading => reading.SensorID).ToArray());

            Assert.AreEqual("System"  , mapped[0].Name);
            Assert.AreEqual("CPU"     , mapped[1].Name);
            Assert.AreEqual("VR MOS"  , mapped[2].Name);
            Assert.AreEqual("Chipset" , mapped[3].Name);
            Assert.AreEqual("DIMM C/D", mapped[4].Name);
            Assert.AreEqual(2.0, mapped[4].Value.Value, 0.0001);
            Assert.AreEqual("CPU NB/SoC", mapped[5].Name);
            Assert.AreEqual("DIMM A/B"  , mapped[6].Name);
            Assert.AreEqual(2.0, mapped[6].Value.Value, 0.0001);
            Assert.AreEqual("Chipset Fan", mapped[7].Name);
        }

        /// <summary>
        /// Asserts the MSI Intel 300-series NCT6797 sensor mapping mappings.
        /// </summary>
        /// <param name="profile">The hardware or device profile that controls interpretation of the data.</param>
        /// <param name="productName">The product name used by the operation.</param>
        private static void AssertMsiIntel300Nct6797SensorMapping(ISuperIOBoardProfile profile, string productName)
        {
            var mapped = ApplySupportedMsiNct6797DProfile(
                profile,
                productName,
                CreateTemperatureReading("NCT6795D.TEMP0"),
                CreateTemperatureReading("NCT6795D.TEMP1"),
                CreateTemperatureReading("NCT6795D.TEMP2"),
                CreateTemperatureReading("NCT6795D.TEMP3"),
                CreateTemperatureReading("NCT6795D.TEMP4"),
                CreateTemperatureReading("NCT6795D.TEMP7"),
                CreateTemperatureReading("NCT6795D.TEMP8"),
                CreateVoltageReading("NCT6795D.VIN0"),
                CreateVoltageReading("NCT6795D.VIN1"),
                CreateVoltageReading("NCT6795D.VIN2"),
                CreateVoltageReading("NCT6795D.VIN4"),
                CreateVoltageReading("NCT6795D.VIN6"),
                CreateVoltageReading("NCT6795D.VIN10"),
                CreateVoltageReading("NCT6795D.VIN11"),
                CreateVoltageReading("NCT6795D.VIN12"),
                CreateVoltageReading("NCT6795D.VIN13"),
                CreateFanReading("NCT6795D.FAN1"),
                CreateFanReading("NCT6795D.FAN2"),
                CreateFanReading("NCT6795D.FAN3"),
                CreateFanReading("NCT6795D.FAN4"),
                CreateFanReading("NCT6795D.FAN5"),
                CreateFanReading("NCT6795D.FAN6"),
                CreateFanReading("NCT6795D.FAN7"),
                CreateFanReading("NCT6795D.FAN8"));

            CollectionAssert.AreEqual(
                new[]
                {
                    "NCT6795D.TEMP0",
                    "NCT6795D.TEMP1",
                    "NCT6795D.TEMP4",
                    "NCT6795D.TEMP8",
                    "NCT6795D.VIN0",
                    "NCT6795D.VIN1",
                    "NCT6795D.VIN4",
                    "NCT6795D.VIN6",
                    "NCT6795D.VIN10",
                    "NCT6795D.VIN11",
                    "NCT6795D.VIN12",
                    "NCT6795D.VIN13",
                    "NCT6795D.FAN1",
                    "NCT6795D.FAN2",
                    "NCT6795D.FAN3",
                    "NCT6795D.FAN4",
                    "NCT6795D.FAN5",
                    "NCT6795D.FAN6",
                    "NCT6795D.FAN7",
                },
                mapped.Select(reading => reading.SensorID).ToArray());

            Assert.AreEqual("System"    , mapped.Single(reading => reading.SensorID == "NCT6795D.TEMP0").Name);
            Assert.AreEqual("MOS"       , mapped.Single(reading => reading.SensorID == "NCT6795D.TEMP1").Name);
            Assert.AreEqual("CPU Socket", mapped.Single(reading => reading.SensorID == "NCT6795D.TEMP4").Name);
            Assert.AreEqual("CPU Core"  , mapped.Single(reading => reading.SensorID == "NCT6795D.TEMP8").Name);
            Assert.AreEqual("Vcore"     , mapped.Single(reading => reading.SensorID == "NCT6795D.VIN0").Name );
            Assert.AreEqual(5.0 , mapped.Single(reading => reading.SensorID == "NCT6795D.VIN1").Value.Value, 0.0001);
            Assert.AreEqual(12.0, mapped.Single(reading => reading.SensorID == "NCT6795D.VIN4").Value.Value, 0.0001);
            Assert.AreEqual("CPU I/O", mapped.Single(reading => reading.SensorID == "NCT6795D.VIN6").Name );
            Assert.AreEqual("VCCSA"  , mapped.Single(reading => reading.SensorID == "NCT6795D.VIN10").Name);
            Assert.AreEqual("iGPU"   , mapped.Single(reading => reading.SensorID == "NCT6795D.VIN11").Name);
            Assert.AreEqual("PCH"    , mapped.Single(reading => reading.SensorID == "NCT6795D.VIN12").Name);
            Assert.AreEqual("DRAM"   , mapped.Single(reading => reading.SensorID == "NCT6795D.VIN13").Name);
            Assert.AreEqual(2.0, mapped.Single(reading => reading.SensorID == "NCT6795D.VIN13").Value.Value, 0.0001);
            Assert.AreEqual("PUMPFAN/System 1", mapped.Single(reading => reading.SensorID == "NCT6795D.FAN1").Name);
            Assert.AreEqual("CPU Fan"         , mapped.Single(reading => reading.SensorID == "NCT6795D.FAN2").Name);
            Assert.AreEqual("System Fan #5"   , mapped.Single(reading => reading.SensorID == "NCT6795D.FAN7").Name);
        }

        /// <summary>
        /// Asserts the MSI Z370 NCT6795 fan-order mapping mappings.
        /// </summary>
        /// <param name="profile">The hardware or device profile that controls interpretation of the data.</param>
        /// <param name="productName">The product name used by the operation.</param>
        /// <param name="fan3Name">The fan 3 name used by the operation.</param>
        /// <param name="fan4Name">The fan 4 name used by the operation.</param>
        /// <param name="fan5Name">The fan 5 name used by the operation.</param>
        /// <param name="fan6Name">The fan 6 name used by the operation.</param>
        private static void AssertMsiZ370Nct6795FanOrderMapping(
            ISuperIOBoardProfile profile,
            string productName,
            string fan3Name,
            string fan4Name,
            string fan5Name,
            string fan6Name)
        {
            var mapped = ApplySupportedMsiNct6795DProfile(
                profile,
                productName,
                CreateTemperatureReading("NCT6795D.TEMP0"),
                CreateTemperatureReading("NCT6795D.TEMP1"),
                CreateTemperatureReading("NCT6795D.TEMP2"),
                CreateTemperatureReading("NCT6795D.TEMP8"),
                CreateVoltageReading("NCT6795D.VIN0"),
                CreateVoltageReading("NCT6795D.VIN1"),
                CreateVoltageReading("NCT6795D.VIN4"),
                CreateVoltageReading("NCT6795D.VIN6"),
                CreateVoltageReading("NCT6795D.VIN10"),
                CreateVoltageReading("NCT6795D.VIN11"),
                CreateVoltageReading("NCT6795D.VIN12"),
                CreateVoltageReading("NCT6795D.VIN13"),
                CreateFanReading("NCT6795D.FAN1"),
                CreateFanReading("NCT6795D.FAN2"),
                CreateFanReading("NCT6795D.FAN3"),
                CreateFanReading("NCT6795D.FAN4"),
                CreateFanReading("NCT6795D.FAN5"),
                CreateFanReading("NCT6795D.FAN6"),
                CreateFanReading("NCT6795D.FAN7"));

            CollectionAssert.AreEqual(
                new[]
                {
                    "NCT6795D.TEMP0",
                    "NCT6795D.TEMP1",
                    "NCT6795D.TEMP8",
                    "NCT6795D.VIN0",
                    "NCT6795D.VIN1",
                    "NCT6795D.VIN4",
                    "NCT6795D.VIN6",
                    "NCT6795D.VIN10",
                    "NCT6795D.VIN11",
                    "NCT6795D.VIN12",
                    "NCT6795D.VIN13",
                    "NCT6795D.FAN1",
                    "NCT6795D.FAN2",
                    "NCT6795D.FAN3",
                    "NCT6795D.FAN4",
                    "NCT6795D.FAN5",
                    "NCT6795D.FAN6",
                },
                mapped.Select(reading => reading.SensorID).ToArray());

            Assert.AreEqual("System", mapped.Single(reading => reading.SensorID == "NCT6795D.TEMP0").Name);
            Assert.AreEqual("MOS"   , mapped.Single(reading => reading.SensorID == "NCT6795D.TEMP1").Name);
            Assert.AreEqual("CPU"   , mapped.Single(reading => reading.SensorID == "NCT6795D.TEMP8").Name);
            Assert.AreEqual("Vcore" , mapped.Single(reading => reading.SensorID == "NCT6795D.VIN0").Name );
            Assert.AreEqual(5.0 , mapped.Single(reading => reading.SensorID == "NCT6795D.VIN1").Value.Value, 0.0001);
            Assert.AreEqual(12.0, mapped.Single(reading => reading.SensorID == "NCT6795D.VIN4").Value.Value, 0.0001);
            Assert.AreEqual("CPU I/O", mapped.Single(reading => reading.SensorID == "NCT6795D.VIN6").Name );
            Assert.AreEqual("VCCSA"  , mapped.Single(reading => reading.SensorID == "NCT6795D.VIN10").Name);
            Assert.AreEqual("iGPU"   , mapped.Single(reading => reading.SensorID == "NCT6795D.VIN11").Name);
            Assert.AreEqual("PCH"    , mapped.Single(reading => reading.SensorID == "NCT6795D.VIN12").Name);
            Assert.AreEqual("DIMM"   , mapped.Single(reading => reading.SensorID == "NCT6795D.VIN13").Name);
            Assert.AreEqual(2.0, mapped.Single(reading => reading.SensorID == "NCT6795D.VIN13").Value.Value, 0.0001);
            Assert.AreEqual("PUMPFAN", mapped.Single(reading => reading.SensorID == "NCT6795D.FAN1").Name);
            Assert.AreEqual("CPU Fan", mapped.Single(reading => reading.SensorID == "NCT6795D.FAN2").Name);
            Assert.AreEqual(fan3Name , mapped.Single(reading => reading.SensorID == "NCT6795D.FAN3").Name);
            Assert.AreEqual(fan4Name , mapped.Single(reading => reading.SensorID == "NCT6795D.FAN4").Name);
            Assert.AreEqual(fan5Name , mapped.Single(reading => reading.SensorID == "NCT6795D.FAN5").Name);
            Assert.AreEqual(fan6Name , mapped.Single(reading => reading.SensorID == "NCT6795D.FAN6").Name);
        }

        /// <summary>
        /// Asserts the MSI X399 NCT6795 sensor mapping mappings.
        /// </summary>
        /// <param name="profile">The hardware or device profile that controls interpretation of the data.</param>
        /// <param name="productName">The product name used by the operation.</param>
        private static void AssertMsiX399Nct6795SensorMapping(ISuperIOBoardProfile profile, string productName)
        {
            var mapped = ApplySupportedMsiNct6795DProfile(
                profile,
                productName,
                CreateTemperatureReading("NCT6795D.TEMP0"),
                CreateTemperatureReading("NCT6795D.TEMP1"),
                CreateTemperatureReading("NCT6795D.TEMP2"),
                CreateTemperatureReading("NCT6795D.TEMP4"),
                CreateVoltageReading("NCT6795D.VIN0"),
                CreateVoltageReading("NCT6795D.VIN1"),
                CreateVoltageReading("NCT6795D.VIN4"),
                CreateVoltageReading("NCT6795D.VIN10"),
                CreateVoltageReading("NCT6795D.VIN12"),
                CreateVoltageReading("NCT6795D.VIN13"),
                CreateFanReading("NCT6795D.FAN1"),
                CreateFanReading("NCT6795D.FAN2"),
                CreateFanReading("NCT6795D.FAN3"),
                CreateFanReading("NCT6795D.FAN4"),
                CreateFanReading("NCT6795D.FAN5"),
                CreateFanReading("NCT6795D.FAN6"),
                CreateFanReading("NCT6795D.FAN7"));

            CollectionAssert.AreEqual(
                new[]
                {
                    "NCT6795D.TEMP0",
                    "NCT6795D.TEMP1",
                    "NCT6795D.VIN0",
                    "NCT6795D.VIN1",
                    "NCT6795D.VIN4",
                    "NCT6795D.VIN10",
                    "NCT6795D.VIN12",
                    "NCT6795D.VIN13",
                    "NCT6795D.FAN1",
                    "NCT6795D.FAN2",
                    "NCT6795D.FAN3",
                    "NCT6795D.FAN4",
                    "NCT6795D.FAN5",
                    "NCT6795D.FAN6",
                },
                mapped.Select(reading => reading.SensorID).ToArray());

            Assert.AreEqual("System", mapped.Single(reading => reading.SensorID == "NCT6795D.TEMP0").Name);
            Assert.AreEqual("CPU"   , mapped.Single(reading => reading.SensorID == "NCT6795D.TEMP1").Name);
            Assert.AreEqual("Vcore" , mapped.Single(reading => reading.SensorID == "NCT6795D.VIN0").Name );
            Assert.AreEqual(5.0 , mapped.Single(reading => reading.SensorID == "NCT6795D.VIN1").Value.Value, 0.0001);
            Assert.AreEqual(12.0, mapped.Single(reading => reading.SensorID == "NCT6795D.VIN4").Value.Value, 0.0001);
            Assert.AreEqual("DRAM CH_C/D", mapped.Single(reading => reading.SensorID == "NCT6795D.VIN10").Name);
            Assert.AreEqual(2.0, mapped.Single(reading => reading.SensorID == "NCT6795D.VIN10").Value.Value, 0.0001);
            Assert.AreEqual("VDD_SOC"    , mapped.Single(reading => reading.SensorID == "NCT6795D.VIN12").Name);
            Assert.AreEqual("DRAM CH_A/B", mapped.Single(reading => reading.SensorID == "NCT6795D.VIN13").Name);
            Assert.AreEqual(2.0, mapped.Single(reading => reading.SensorID == "NCT6795D.VIN13").Value.Value, 0.0001);
            Assert.AreEqual("CPU 2/PUMPFAN1", mapped.Single(reading => reading.SensorID == "NCT6795D.FAN1").Name);
            Assert.AreEqual("CPU 1"         , mapped.Single(reading => reading.SensorID == "NCT6795D.FAN2").Name);
            Assert.AreEqual("System Fan #4" , mapped.Single(reading => reading.SensorID == "NCT6795D.FAN6").Name);
        }

        /// <summary>
        /// Asserts the MSI B450 NCT6797 fan-order mapping mappings.
        /// </summary>
        /// <param name="profile">The hardware or device profile that controls interpretation of the data.</param>
        /// <param name="productName">The product name used by the operation.</param>
        /// <param name="fan5Name">The fan 5 name used by the operation.</param>
        /// <param name="fan6Name">The fan 6 name used by the operation.</param>
        private static void AssertMsiB450Nct6797FanOrderMapping(
            ISuperIOBoardProfile profile,
            string productName,
            string fan5Name,
            string fan6Name)
        {
            var mapped = ApplySupportedMsiNct6797DProfile(
                profile,
                productName,
                CreateTemperatureReading("NCT6795D.TEMP0"),
                CreateTemperatureReading("NCT6795D.TEMP1"),
                CreateTemperatureReading("NCT6795D.TEMP2"),
                CreateTemperatureReading("NCT6795D.TEMP4"),
                CreateTemperatureReading("NCT6795D.TEMP5"),
                CreateVoltageReading("NCT6795D.VIN0"),
                CreateVoltageReading("NCT6795D.VIN1"),
                CreateVoltageReading("NCT6795D.VIN4"),
                CreateVoltageReading("NCT6795D.VIN9"),
                CreateVoltageReading("NCT6795D.VIN10"),
                CreateVoltageReading("NCT6795D.VIN11"),
                CreateVoltageReading("NCT6795D.VIN12"),
                CreateVoltageReading("NCT6795D.VIN13"),
                CreateFanReading("NCT6795D.FAN1"),
                CreateFanReading("NCT6795D.FAN2"),
                CreateFanReading("NCT6795D.FAN3"),
                CreateFanReading("NCT6795D.FAN4"),
                CreateFanReading("NCT6795D.FAN5"),
                CreateFanReading("NCT6795D.FAN6"),
                CreateFanReading("NCT6795D.FAN7"));

            CollectionAssert.AreEqual(
                new[]
                {
                    "NCT6795D.TEMP0",
                    "NCT6795D.TEMP1",
                    "NCT6795D.TEMP2",
                    "NCT6795D.TEMP4",
                    "NCT6795D.VIN0",
                    "NCT6795D.VIN1",
                    "NCT6795D.VIN4",
                    "NCT6795D.VIN9",
                    "NCT6795D.VIN10",
                    "NCT6795D.VIN12",
                    "NCT6795D.VIN13",
                    "NCT6795D.FAN1",
                    "NCT6795D.FAN2",
                    "NCT6795D.FAN3",
                    "NCT6795D.FAN4",
                    "NCT6795D.FAN5",
                    "NCT6795D.FAN6",
                },
                mapped.Select(reading => reading.SensorID).ToArray());

            Assert.AreEqual("System"    , mapped.Single(reading => reading.SensorID == "NCT6795D.TEMP0").Name);
            Assert.AreEqual("CPU"       , mapped.Single(reading => reading.SensorID == "NCT6795D.TEMP1").Name);
            Assert.AreEqual("VR MOS"    , mapped.Single(reading => reading.SensorID == "NCT6795D.TEMP2").Name);
            Assert.AreEqual("PCH"       , mapped.Single(reading => reading.SensorID == "NCT6795D.TEMP4").Name);
            Assert.AreEqual("CPU +1.8V" , mapped.Single(reading => reading.SensorID == "NCT6795D.VIN9").Name );
            Assert.AreEqual("CPU VDDP"  , mapped.Single(reading => reading.SensorID == "NCT6795D.VIN10").Name);
            Assert.AreEqual("CPU NB/SoC", mapped.Single(reading => reading.SensorID == "NCT6795D.VIN12").Name);
            Assert.AreEqual("DIMM"      , mapped.Single(reading => reading.SensorID == "NCT6795D.VIN13").Name);
            Assert.AreEqual(2.0, mapped.Single(reading => reading.SensorID == "NCT6795D.VIN13").Value.Value, 0.0001);
            Assert.AreEqual("PUMP"   , mapped.Single(reading => reading.SensorID == "NCT6795D.FAN1").Name);
            Assert.AreEqual("CPU Fan", mapped.Single(reading => reading.SensorID == "NCT6795D.FAN2").Name);
            Assert.AreEqual(fan5Name , mapped.Single(reading => reading.SensorID == "NCT6795D.FAN5").Name);
            Assert.AreEqual(fan6Name , mapped.Single(reading => reading.SensorID == "NCT6795D.FAN6").Name);
        }

        /// <summary>
        /// Asserts MSI X570 S NCT6687 reference mapping.
        /// </summary>
        /// <param name="profile">The hardware or device profile that controls interpretation of the data.</param>
        /// <param name="productName">The product name used by the operation.</param>
        /// <param name="vin5Name">The VIN 5 name used by the operation.</param>
        /// <param name="exposesSystemFan6">The exposes system fan 6 used by the operation.</param>
        private static void AssertMsiX570SNct6687ReferenceMapping(
            ISuperIOBoardProfile profile,
            string productName,
            string vin5Name,
            bool exposesSystemFan6)
        {
            var mapped = ApplyMsiNct6687DProfile(
                profile,
                productName,
                CreateTemperatureReading("NCT6687D.TEMP1"),
                CreateVoltageReading("NCT6687D.VIN3"),
                CreateVoltageReading("NCT6687D.VIN5"),
                CreateVoltageReading("NCT6687D.V0"),
                CreateFanReading("NCT6687D.FAN6"),
                CreateFanReading("NCT6687D.FAN7"),
                CreateFanReading("NCT6687D.FAN8"));

            var expectedSensorIDs = exposesSystemFan6
                ? new[]
                {
                    "NCT6687D.TEMP1",
                    "NCT6687D.VIN3",
                    "NCT6687D.VIN5",
                    "NCT6687D.FAN6",
                    "NCT6687D.FAN7",
                    "NCT6687D.FAN8",
                }
                : new[]
                {
                    "NCT6687D.TEMP1",
                    "NCT6687D.VIN3",
                    "NCT6687D.VIN5",
                    "NCT6687D.FAN6",
                };

            CollectionAssert.AreEqual(expectedSensorIDs, mapped.Select(reading => reading.SensorID).ToArray());

            Assert.AreEqual("CPU" , mapped.Single(reading => reading.SensorID == "NCT6687D.TEMP1").Name);
            Assert.AreEqual("DRAM", mapped.Single(reading => reading.SensorID == "NCT6687D.VIN3").Name );
            Assert.AreEqual(2.0, mapped.Single(reading => reading.SensorID == "NCT6687D.VIN3").Value.Value, 0.0001);
            Assert.AreEqual(vin5Name, mapped.Single(reading => reading.SensorID == "NCT6687D.VIN5").Name);
        }

        /// <summary>
        /// Checks the DRAM voltage scaling. It also checks the mapped channels and fan labels.
        /// </summary>
        /// <param name="profile">The hardware or device profile that controls interpretation of the data.</param>
        /// <param name="productName">The product name used by the operation.</param>
        /// <param name="exposesCpu18v">Indicates whether the CPU 1.8 V rail is exposed.</param>
        private static void AssertMsiB550Nct6687DramAndFanMappings(
            ISuperIOBoardProfile profile,
            string productName,
            bool exposesCpu18v)
        {
            var mapped = ApplyMsiNct6687DProfile(
                profile,
                productName,
                CreateVoltageReading("NCT6687D.VIN3"),
                CreateVoltageReading("NCT6687D.VIN9"),
                CreateVoltageReading("NCT6687D.V0"),
                CreateFanReading("NCT6687D.FAN2"),
                CreateFanReading("NCT6687D.FAN8"));

            var expectedSensorIDs = exposesCpu18v
                ? new[]
                {
                    "NCT6687D.VIN3",
                    "NCT6687D.VIN9",
                    "NCT6687D.FAN2",
                    "NCT6687D.FAN8",
                }
                : new[]
                {
                    "NCT6687D.VIN3",
                    "NCT6687D.FAN2",
                    "NCT6687D.FAN8",
                };

            CollectionAssert.AreEqual(expectedSensorIDs, mapped.Select(reading => reading.SensorID).ToArray());

            Assert.AreEqual("DRAM", mapped.Single(reading => reading.SensorID == "NCT6687D.VIN3").Name);
            Assert.AreEqual(2.0, mapped.Single(reading => reading.SensorID == "NCT6687D.VIN3").Value.Value, 0.0001);
            Assert.AreEqual("PUMPFAN"      , mapped.Single(reading => reading.SensorID == "NCT6687D.FAN2").Name);
            Assert.AreEqual("System Fan #6", mapped.Single(reading => reading.SensorID == "NCT6687D.FAN8").Name);
        }

        /// <summary>
        /// Checks the mapped channels, voltage scaling and sensor labels for the B550M BAZOOKA.
        /// </summary>
        /// <param name="profile">The hardware or device profile that controls interpretation of the data.</param>
        /// <param name="productName">The product name used by the operation.</param>
        private static void AssertMsiB550MBazookaNct6687Mappings(ISuperIOBoardProfile profile, string productName)
        {
            var mapped = ApplyMsiNct6687DProfile(
                profile,
                productName,
                CreateVoltageReading("NCT6687D.VIN3"),
                CreateVoltageReading("NCT6687D.VIN9"),
                CreateVoltageReading("NCT6687D.V0"),
                CreateFanReading("NCT6687D.FAN2"),
                CreateFanReading("NCT6687D.FAN4"),
                CreateFanReading("NCT6687D.FAN8"));

            CollectionAssert.AreEqual(
                new[]
                {
                    "NCT6687D.VIN3",
                    "NCT6687D.VIN9",
                    "NCT6687D.FAN2",
                    "NCT6687D.FAN4",
                },
                mapped.Select(reading => reading.SensorID).ToArray());

            Assert.AreEqual("DRAM", mapped[0].Name);
            Assert.AreEqual(2.0, mapped[0].Value.Value, 0.0001);
            Assert.AreEqual("CPU +1.8V", mapped[1].Name);
            Assert.AreEqual("PUMPFAN"  , mapped[2].Name);
            Assert.AreEqual("Chipset"  , mapped[3].Name);
        }

        /// <summary>
        /// Checks the DRAM voltage scaling and system fan label for the A520M layout.
        /// </summary>
        /// <param name="profile">The hardware or device profile that controls interpretation of the data.</param>
        /// <param name="productName">The product name used by the operation.</param>
        private static void AssertMsiA520MNct6687Mappings(ISuperIOBoardProfile profile, string productName)
        {
            var mapped = ApplyMsiNct6687DProfile(
                profile,
                productName,
                CreateVoltageReading("NCT6687D.VIN3"),
                CreateVoltageReading("NCT6687D.VIN9"),
                CreateVoltageReading("NCT6687D.V0"),
                CreateFanReading("NCT6687D.FAN2"),
                CreateFanReading("NCT6687D.FAN3"));

            CollectionAssert.AreEqual(
                new[]
                {
                    "NCT6687D.VIN3",
                    "NCT6687D.FAN3",
                },
                mapped.Select(reading => reading.SensorID).ToArray());

            Assert.AreEqual("DRAM", mapped[0].Name);
            Assert.AreEqual(2.0, mapped[0].Value.Value, 0.0001);
            Assert.AreEqual("System Fan #1", mapped[1].Name);
        }

        /// <summary>
        /// Checks the chipset temperature labels. It also checks voltage scaling and fan labels.
        /// </summary>
        /// <param name="profile">The hardware or device profile that controls interpretation of the data.</param>
        /// <param name="productName">The product name used by the operation.</param>
        private static void AssertMsiProAndTomahawkX670Nct6687Mappings(ISuperIOBoardProfile profile, string productName)
        {
            var mapped = ApplyMsiNct6687DProfile(
                profile,
                productName,
                CreateTemperatureReading("NCT6687D.TEMP4"),
                CreateTemperatureReading("NCT6687D.TEMP5"),
                CreateTemperatureReading("NCT6687D.TEMP6"),
                CreateVoltageReading("NCT6687D.VIN3"),
                CreateVoltageReading("NCT6687D.V0"),
                CreateVoltageReading("NCT6687D.V1"),
                CreateVoltageReading("NCT6687D.V2"),
                CreateVoltageReading("NCT6687D.V3"),
                CreateFanReading("NCT6687D.FAN8"));

            CollectionAssert.AreEqual(
                new[]
                {
                    "NCT6687D.TEMP4",
                    "NCT6687D.TEMP6",
                    "NCT6687D.VIN3",
                    "NCT6687D.V0",
                    "NCT6687D.V1",
                    "NCT6687D.V2",
                    "NCT6687D.V3",
                    "NCT6687D.FAN8",
                },
                mapped.Select(reading => reading.SensorID).ToArray());

            Assert.AreEqual("Chipset A", mapped[0].Name);
            Assert.AreEqual("Chipset B", mapped[1].Name);
            Assert.AreEqual("CPU VDDIO", mapped[2].Name);
            Assert.AreEqual(2.0, mapped[2].Value.Value, 0.0001);

            AssertMsiNct6687DCommonStandbyVoltages(mapped, 3);

            Assert.AreEqual("System Fan #6", mapped[7].Name);
        }

        /// <summary>
        /// Checks the mapped channels, CPU VDDIO scaling and pump label for the X670E layout.
        /// </summary>
        /// <param name="profile">The hardware or device profile that controls interpretation of the data.</param>
        /// <param name="productName">The product name used by the operation.</param>
        private static void AssertMsiMegAndCarbonX670ENct6687Mappings(ISuperIOBoardProfile profile, string productName)
        {
            var mapped = ApplyMsiNct6687DProfile(
                profile,
                productName,
                CreateVoltageReading("NCT6687D.VIN3"),
                CreateVoltageReading("NCT6687D.VIN5"),
                CreateVoltageReading("NCT6687D.VIN6"),
                CreateVoltageReading("NCT6687D.VIN7"),
                CreateVoltageReading("NCT6687D.VIN8"),
                CreateVoltageReading("NCT6687D.V0"),
                CreateVoltageReading("NCT6687D.V1"),
                CreateVoltageReading("NCT6687D.V2"),
                CreateVoltageReading("NCT6687D.V3"),
                CreateFanReading("NCT6687D.FAN9"));

            CollectionAssert.AreEqual(
                new[]
                {
                    "NCT6687D.VIN3",
                    "NCT6687D.VIN8",
                    "NCT6687D.V0",
                    "NCT6687D.V1",
                    "NCT6687D.V2",
                    "NCT6687D.V3",
                    "NCT6687D.FAN9",
                },
                mapped.Select(reading => reading.SensorID).ToArray());

            Assert.AreEqual("CPU VDDIO", mapped[0].Name);
            Assert.AreEqual(2.0, mapped[0].Value.Value, 0.0001);
            Assert.AreEqual("+3.3V", mapped[1].Name);

            AssertMsiNct6687DCommonStandbyVoltages(mapped, 2);

            Assert.AreEqual("PUMPFAN2", mapped[6].Name);
        }

        /// <summary>
        /// Checks the mapped channels, voltage scaling and fan labels for the mainstream AM5 layout.
        /// </summary>
        /// <param name="profile">The hardware or device profile that controls interpretation of the data.</param>
        /// <param name="productName">The product name used by the operation.</param>
        private static void AssertMsiAm5MainstreamNct6687Mappings(ISuperIOBoardProfile profile, string productName)
        {
            var mapped = ApplyMsiNct6687DProfile(
                profile,
                productName,
                CreateVoltageReading("NCT6687D.VIN3"),
                CreateVoltageReading("NCT6687D.VIN5"),
                CreateVoltageReading("NCT6687D.VIN6"),
                CreateVoltageReading("NCT6687D.VIN7"),
                CreateVoltageReading("NCT6687D.V0"),
                CreateFanReading("NCT6687D.FAN2"),
                CreateFanReading("NCT6687D.FAN3"),
                CreateFanReading("NCT6687D.FAN5"),
                CreateFanReading("NCT6687D.FAN11"));

            CollectionAssert.AreEqual(
                new[]
                {
                    "NCT6687D.VIN3",
                    "NCT6687D.VIN5",
                    "NCT6687D.VIN6",
                    "NCT6687D.FAN3",
                    "NCT6687D.FAN5",
                },
                mapped.Select(reading => reading.SensorID).ToArray());

            Assert.AreEqual("CPU VDDIO", mapped[0].Name);
            Assert.AreEqual(2.0, mapped[0].Value.Value, 0.0001);
            Assert.AreEqual("CPU +1.8V", mapped[1].Name);
            Assert.AreEqual(2.0, mapped[1].Value.Value, 0.0001);
            Assert.AreEqual("VDD MISC"     , mapped[2].Name);
            Assert.AreEqual("System Fan #1", mapped[3].Name);
            Assert.AreEqual("System Fan #3", mapped[4].Name);
        }

        /// <summary>
        /// Checks the mapped channels, CPU VDDIO scaling and system fan label for the X870E GODLIKE.
        /// </summary>
        /// <param name="profile">The hardware or device profile that controls interpretation of the data.</param>
        /// <param name="productName">The product name used by the operation.</param>
        private static void AssertMsiX870EGodlikeNct6687Mappings(ISuperIOBoardProfile profile, string productName)
        {
            var mapped = ApplyMsiNct6687DProfile(
                profile,
                productName,
                CreateVoltageReading("NCT6687D.VIN3"),
                CreateVoltageReading("NCT6687D.VIN5"),
                CreateVoltageReading("NCT6687D.V0"),
                CreateVoltageReading("NCT6687D.V1"),
                CreateVoltageReading("NCT6687D.V2"),
                CreateVoltageReading("NCT6687D.V3"),
                CreateFanReading("NCT6687D.FAN10"));

            CollectionAssert.AreEqual(
                new[]
                {
                    "NCT6687D.VIN3",
                    "NCT6687D.V0",
                    "NCT6687D.V1",
                    "NCT6687D.V2",
                    "NCT6687D.V3",
                    "NCT6687D.FAN10",
                },
                mapped.Select(reading => reading.SensorID).ToArray());

            Assert.AreEqual("CPU VDDIO", mapped[0].Name);
            Assert.AreEqual(2.0, mapped[0].Value.Value, 0.0001);

            AssertMsiNct6687DCommonStandbyVoltages(mapped, 1);

            Assert.AreEqual("System Fan #7", mapped[5].Name);
        }

        /// <summary>
        /// Checks the mapped channels, CPU VDDIO scaling and sensor labels for the X870E CARBON.
        /// </summary>
        /// <param name="profile">The hardware or device profile that controls interpretation of the data.</param>
        /// <param name="productName">The product name used by the operation.</param>
        private static void AssertMsiX870ECarbonNct6687Mappings(ISuperIOBoardProfile profile, string productName)
        {
            var mapped = ApplyMsiNct6687DProfile(
                profile,
                productName,
                CreateTemperatureReading("NCT6687D.TEMP7"),
                CreateTemperatureReading("NCT6687D.TEMP8"),
                CreateVoltageReading("NCT6687D.VIN3"),
                CreateVoltageReading("NCT6687D.VIN5"),
                CreateVoltageReading("NCT6687D.V0"),
                CreateVoltageReading("NCT6687D.V1"),
                CreateVoltageReading("NCT6687D.V2"),
                CreateVoltageReading("NCT6687D.V3"),
                CreateFanReading("NCT6687D.FAN10"));

            CollectionAssert.AreEqual(
                new[]
                {
                    "NCT6687D.TEMP7",
                    "NCT6687D.VIN3",
                    "NCT6687D.V0",
                    "NCT6687D.V1",
                    "NCT6687D.V2",
                    "NCT6687D.V3",
                    "NCT6687D.FAN10",
                },
                mapped.Select(reading => reading.SensorID).ToArray());

            Assert.AreEqual("T_SEN1"   , mapped[0].Name);
            Assert.AreEqual("CPU VDDIO", mapped[1].Name);
            Assert.AreEqual(2.0, mapped[1].Value.Value, 0.0001);

            AssertMsiNct6687DCommonStandbyVoltages(mapped, 2);

            Assert.AreEqual("System Fan #7", mapped[6].Name);
        }

        /// <summary>
        /// Checks the mapped channels, CPU VDDIO scaling and sensor labels for the X870E layout.
        /// </summary>
        /// <param name="profile">The hardware or device profile that controls interpretation of the data.</param>
        /// <param name="productName">The product name used by the operation.</param>
        private static void AssertMsiX870EAceAndUnifyNct6687Mappings(ISuperIOBoardProfile profile, string productName)
        {
            var mapped = ApplyMsiNct6687DProfile(
                profile,
                productName,
                CreateTemperatureReading("NCT6687D.TEMP5"),
                CreateTemperatureReading("NCT6687D.TEMP8"),
                CreateVoltageReading("NCT6687D.VIN3"),
                CreateVoltageReading("NCT6687D.VIN5"),
                CreateVoltageReading("NCT6687D.V0"),
                CreateVoltageReading("NCT6687D.V1"),
                CreateVoltageReading("NCT6687D.V2"),
                CreateVoltageReading("NCT6687D.V3"),
                CreateFanReading("NCT6687D.FAN10"));

            CollectionAssert.AreEqual(
                new[]
                {
                    "NCT6687D.TEMP5",
                    "NCT6687D.VIN3",
                    "NCT6687D.V0",
                    "NCT6687D.V1",
                    "NCT6687D.V2",
                    "NCT6687D.V3",
                    "NCT6687D.FAN10",
                },
                mapped.Select(reading => reading.SensorID).ToArray());

            Assert.AreEqual("T_SEN2"   , mapped[0].Name);
            Assert.AreEqual("CPU VDDIO", mapped[1].Name);
            Assert.AreEqual(2.0, mapped[1].Value.Value, 0.0001);

            AssertMsiNct6687DCommonStandbyVoltages(mapped, 2);

            Assert.AreEqual("System Fan #7", mapped[6].Name);
        }

        /// <summary>
        /// Checks the mapped channels and CPU VDDIO scaling for the mainstream AMD 800 layout.
        /// </summary>
        /// <param name="profile">The hardware or device profile that controls interpretation of the data.</param>
        /// <param name="productName">The product name used by the operation.</param>
        private static void AssertMsiAmd800MainstreamNct6687Mappings(ISuperIOBoardProfile profile, string productName)
        {
            var mapped = ApplyMsiNct6687DProfile(
                profile,
                productName,
                CreateTemperatureReading("NCT6687D.TEMP5"),
                CreateVoltageReading("NCT6687D.VIN3"),
                CreateVoltageReading("NCT6687D.VIN5"),
                CreateVoltageReading("NCT6687D.V0"),
                CreateVoltageReading("NCT6687D.V1"),
                CreateVoltageReading("NCT6687D.V2"),
                CreateVoltageReading("NCT6687D.V3"),
                CreateFanReading("NCT6687D.FAN10"),
                CreateFanReading("NCT6687D.FAN11"));

            CollectionAssert.AreEqual(
                new[]
                {
                    "NCT6687D.VIN3",
                    "NCT6687D.V0",
                    "NCT6687D.V1",
                    "NCT6687D.V2",
                    "NCT6687D.V3",
                    "NCT6687D.FAN10",
                    "NCT6687D.FAN11",
                },
                mapped.Select(reading => reading.SensorID).ToArray());

            Assert.AreEqual("CPU VDDIO", mapped[0].Name);
            Assert.AreEqual(2.0, mapped[0].Value.Value, 0.0001);

            AssertMsiNct6687DCommonStandbyVoltages(mapped, 1);

            Assert.AreEqual("Chipset Fan"  , mapped[5].Name);
            Assert.AreEqual("System Fan #1", mapped[6].Name);
        }

        /// <summary>
        /// Asserts MSI NCT6687D common standby voltages.
        /// </summary>
        /// <param name="mapped">The mapped used by the operation.</param>
        /// <param name="startIndex">The start index used by the operation.</param>
        private static void AssertMsiNct6687DCommonStandbyVoltages(MainboardSensorReading[] mapped, int startIndex)
        {
            Assert.AreEqual("3VSB", mapped[startIndex].Name    );
            Assert.AreEqual("AVSB", mapped[startIndex + 1].Name);
            Assert.AreEqual("VTT" , mapped[startIndex + 2].Name);
            Assert.AreEqual("VBAT", mapped[startIndex + 3].Name);
        }

        /// <summary>
        /// Verifies that create voltage readings.
        /// </summary>
        /// <param name="prefix">The prefix used by the operation.</param>
        /// <param name="count">The number of entries to process.</param>
        /// <returns>The newly created voltage readings entries.</returns>
        private static MainboardSensorReading[] CreateVoltageReadings(string prefix, int count)
        {
            return Enumerable.Range(0, count)
                .Select(index => CreateVoltageReading(prefix + index))
                .ToArray();
        }

        /// <summary>
        /// Asserts sensor IDs.
        /// </summary>
        /// <param name="mapped">The mapped used by the operation.</param>
        /// <param name="sensorIDs">The sensor IDs used by the operation.</param>
        private static void AssertSensorIDs(MainboardSensorReading[] mapped, params string[] sensorIDs)
        {
            CollectionAssert.AreEqual(sensorIDs, mapped.Select(reading => reading.SensorID).ToArray());
        }

        /// <summary>
        /// Asserts sensor names.
        /// </summary>
        /// <param name="mapped">The mapped used by the operation.</param>
        /// <param name="sensorIDs">The sensor IDs used by the operation.</param>
        /// <param name="names">The names used by the operation.</param>
        private static void AssertSensorNames(MainboardSensorReading[] mapped, string[] sensorIDs, string[] names)
        {
            Assert.AreEqual(sensorIDs.Length, names.Length);

            for (int index = 0; index < sensorIDs.Length; index++)
            {
                Assert.AreEqual(names[index], mapped.Single(reading => reading.SensorID == sensorIDs[index]).Name);
            }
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
        /// Verifies that create temperature reading.
        /// </summary>
        /// <param name="sensorID">The sensor identifier.</param>
        /// <returns>A new temperature reading instance.</returns>
        private static MainboardSensorReading CreateTemperatureReading(string sensorID)
        {
            return new MainboardSensorReading
            {
                SensorType = MainboardSensorType.Temperature,
                SensorID   = sensorID,
                Name       = sensorID.Substring(sensorID.LastIndexOf('.') + 1),
                Value      = 25.0,
                Unit       = "°C",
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

        /// <summary>
        /// Verifies that create flow reading.
        /// </summary>
        /// <param name="sensorID">The sensor identifier.</param>
        /// <returns>A new flow reading instance.</returns>
        private static MainboardSensorReading CreateFlowReading(string sensorID)
        {
            return new MainboardSensorReading
            {
                SensorType = MainboardSensorType.Flow,
                SensorID   = sensorID,
                Name       = sensorID.Substring(sensorID.LastIndexOf('.') + 1),
                Value      = 40.0,
                Unit       = "l/m",
            };
        }

        #endregion
    }
}
