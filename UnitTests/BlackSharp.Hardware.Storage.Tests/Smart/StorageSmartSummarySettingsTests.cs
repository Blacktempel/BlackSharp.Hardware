// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Storage.Devices;
using BlackSharp.Hardware.Storage.Smart;

namespace BlackSharp.Hardware.Storage.Tests.Smart
{
    /// <summary>
    /// Verifies the behavior of storage SMART summary settings.
    /// </summary>
    [TestClass]
    public sealed class StorageSmartSummarySettingsTests
    {
        #region Public

        /// <summary>
        /// Verifies that resolve handles null and uses display name as model fallback.
        /// </summary>
        [TestMethod]
        public void Resolve_HandlesNullAndUsesDisplayNameAsModelFallback()
        {
            // Act
            var empty = SmartAttributeSummarySettingsResolver.Resolve(null);

            // Assert
            Assert.AreEqual(SmartAttributeProfile.Unknown    , empty.Profile          );
            Assert.AreEqual(SmartHostReadWriteUnit.Unknown   , empty.HostReadWriteUnit);
            Assert.AreEqual(SmartNandWriteUnit.Unknown       , empty.NandWriteUnit    );
            Assert.AreEqual(SmartLifeInterpretationFlags.None, empty.LifeFlags        );

            var fallback = Resolve(SmartAttributeProfile.Corsair, null, null, "Corsair Voyager GTX");

            Assert.AreEqual(SmartHostReadWriteUnit.Unit1MiB, fallback.HostReadWriteUnit);
        }

        /// <summary>
        /// Verifies that resolve maps direct profiles to expected units and flags.
        /// </summary>
        /// <param name="profile">The hardware or device profile that controls interpretation of the data.</param>
        /// <param name="model">The model used by the operation.</param>
        /// <param name="firmware">The firmware used by the operation.</param>
        /// <param name="expectedUnit">The expected unit used by the operation.</param>
        /// <param name="expectedFlags">The expected flags used by the operation.</param>
        [TestMethod]
        [DataRow(SmartAttributeProfile.AdataIndustrial, "ADATA", null, SmartHostReadWriteUnit.Unit512Bytes, SmartLifeInterpretationFlags.None)]
        [DataRow(SmartAttributeProfile.Samsung, "Samsung", null, SmartHostReadWriteUnit.Unit512Bytes, SmartLifeInterpretationFlags.None)]
        [DataRow(SmartAttributeProfile.WDC, "WDC SA530", null, SmartHostReadWriteUnit.Unit16MiB, SmartLifeInterpretationFlags.None)]
        [DataRow(SmartAttributeProfile.WDC, "WDC Blue", null, SmartHostReadWriteUnit.UnitGigabytes, SmartLifeInterpretationFlags.None)]
        [DataRow(SmartAttributeProfile.Seagate, "Seagate", null, SmartHostReadWriteUnit.UnitGigabytes, SmartLifeInterpretationFlags.RawValue)]
        [DataRow(SmartAttributeProfile.SeagateBarraCuda, "BarraCuda", null, SmartHostReadWriteUnit.UnitGigabytes, SmartLifeInterpretationFlags.RawValue)]
        [DataRow(SmartAttributeProfile.SeagateIronWolf, "IronWolf", null, SmartHostReadWriteUnit.UnitGigabytes, SmartLifeInterpretationFlags.None)]
        [DataRow(SmartAttributeProfile.Toshiba, "TOSHIBA THNSNC", null, SmartHostReadWriteUnit.Unit32MiB, SmartLifeInterpretationFlags.None)]
        [DataRow(SmartAttributeProfile.Toshiba, "TOSHIBA Q300", null, SmartHostReadWriteUnit.UnitGigabytes, SmartLifeInterpretationFlags.None)]
        [DataRow(SmartAttributeProfile.Kioxia, "KIOXIA", null, SmartHostReadWriteUnit.Unit32MiB, SmartLifeInterpretationFlags.None)]
        [DataRow(SmartAttributeProfile.Intel, "INTEL", null, SmartHostReadWriteUnit.Unit32MiB, SmartLifeInterpretationFlags.None)]
        [DataRow(SmartAttributeProfile.SandForce, "SandForce", null, SmartHostReadWriteUnit.UnitGigabytes, SmartLifeInterpretationFlags.None)]
        [DataRow(SmartAttributeProfile.JMicron60x, "JMicron", null, SmartHostReadWriteUnit.Unit512Bytes, SmartLifeInterpretationFlags.None)]
        [DataRow(SmartAttributeProfile.JMicron61x, "JMicron", null, SmartHostReadWriteUnit.Unit512Bytes, SmartLifeInterpretationFlags.None)]
        [DataRow(SmartAttributeProfile.JMicron66x, "JMicron", null, SmartHostReadWriteUnit.Unit512Bytes, SmartLifeInterpretationFlags.None)]
        [DataRow(SmartAttributeProfile.MicronMU03, "MICRON_M600", null, SmartHostReadWriteUnit.Unit512Bytes, SmartLifeInterpretationFlags.None)]
        [DataRow(SmartAttributeProfile.MicronMU03, "Micron 5300", null, SmartHostReadWriteUnit.Unit32MiB, SmartLifeInterpretationFlags.None)]
        [DataRow(SmartAttributeProfile.Kingston, "KINGSTON", null, SmartHostReadWriteUnit.UnitGigabytes, SmartLifeInterpretationFlags.None)]
        [DataRow(SmartAttributeProfile.KingstonSuv, "KINGSTON SUV", null, SmartHostReadWriteUnit.UnitGigabytes, SmartLifeInterpretationFlags.None)]
        [DataRow(SmartAttributeProfile.KingstonDC500, "KINGSTON DC500", null, SmartHostReadWriteUnit.UnitGigabytes, SmartLifeInterpretationFlags.None)]
        [DataRow(SmartAttributeProfile.KingstonKC600, "KINGSTON KC600", null, SmartHostReadWriteUnit.Unit32MiB, SmartLifeInterpretationFlags.None)]
        [DataRow(SmartAttributeProfile.KingstonSA400, "KINGSTON SA400", null, SmartHostReadWriteUnit.UnitGigabytes, SmartLifeInterpretationFlags.RawValue)]
        [DataRow(SmartAttributeProfile.Corsair, "Corsair MP510", null, SmartHostReadWriteUnit.UnitGigabytes, SmartLifeInterpretationFlags.None)]
        [DataRow(SmartAttributeProfile.Realtek, "Realtek", null, SmartHostReadWriteUnit.UnitGigabytes, SmartLifeInterpretationFlags.None)]
        [DataRow(SmartAttributeProfile.SiliconMotionCVC, "CVC", null, SmartHostReadWriteUnit.UnitGigabytes, SmartLifeInterpretationFlags.None)]
        [DataRow(SmartAttributeProfile.SiliconMotion, "SSD Controller", "FW12", SmartHostReadWriteUnit.Unit32MiB, SmartLifeInterpretationFlags.None)]
        [DataRow(SmartAttributeProfile.SiliconMotion, "WT200", "other", SmartHostReadWriteUnit.Unit32MiB, SmartLifeInterpretationFlags.None)]
        [DataRow(SmartAttributeProfile.SiliconMotion, "Generic", "other", SmartHostReadWriteUnit.Unit32MiB, SmartLifeInterpretationFlags.RawValue)]
        [DataRow(SmartAttributeProfile.Phison, "Phison", "S9FM", SmartHostReadWriteUnit.Unit1MiB, SmartLifeInterpretationFlags.RawValue)]
        [DataRow(SmartAttributeProfile.Phison, "Phison", "S11", SmartHostReadWriteUnit.UnitGigabytes, SmartLifeInterpretationFlags.RawValue)]
        [DataRow(SmartAttributeProfile.Marvell, "LEXAR SSD", "SN03", SmartHostReadWriteUnit.Unit32MiB, SmartLifeInterpretationFlags.None)]
        [DataRow(SmartAttributeProfile.Marvell, "Other SSD", "V6", SmartHostReadWriteUnit.UnitGigabytes, SmartLifeInterpretationFlags.None)]
        [DataRow(SmartAttributeProfile.Maxiotek, "MAXIO SSD", null, SmartHostReadWriteUnit.UnitGigabytes, SmartLifeInterpretationFlags.None)]
        [DataRow(SmartAttributeProfile.Maxiotek, "Other SSD", null, SmartHostReadWriteUnit.Unknown, SmartLifeInterpretationFlags.None)]
        [DataRow(SmartAttributeProfile.Apacer, "Apacer", null, SmartHostReadWriteUnit.Unit512Bytes, SmartLifeInterpretationFlags.RawValue)]
        [DataRow(SmartAttributeProfile.Ymtc, "YMTC", null, SmartHostReadWriteUnit.Unit512Bytes, SmartLifeInterpretationFlags.None)]
        [DataRow(SmartAttributeProfile.Scy, "SCY", null, SmartHostReadWriteUnit.Unit32MiB, SmartLifeInterpretationFlags.None)]
        [DataRow(SmartAttributeProfile.Recadata, "RECADATA", null, SmartHostReadWriteUnit.UnitGigabytes, SmartLifeInterpretationFlags.None)]
        [DataRow(SmartAttributeProfile.Ssstc, "SSSTC", null, SmartHostReadWriteUnit.UnitGigabytes, SmartLifeInterpretationFlags.None)]
        public void Resolve_MapsDirectProfilesToExpectedUnitsAndFlags(
            SmartAttributeProfile profile,
            string model,
            string firmware,
            object expectedUnit,
            object expectedFlags)
        {
            // Act
            var settings = Resolve(profile, model, firmware);

            // Assert
            Assert.AreEqual(profile                   , settings.Profile          );
            Assert.AreEqual(expectedUnit              , settings.HostReadWriteUnit);
            Assert.AreEqual(expectedFlags             , settings.LifeFlags        );
            Assert.AreEqual(SmartNandWriteUnit.Unknown, settings.NandWriteUnit    );
        }

        /// <summary>
        /// Verifies that resolve covers SanDisk model specific settings.
        /// </summary>
        /// <param name="profile">The hardware or device profile that controls interpretation of the data.</param>
        /// <param name="model">The model used by the operation.</param>
        /// <param name="expectedUnit">The expected unit used by the operation.</param>
        /// <param name="expectedFlags">The expected flags used by the operation.</param>
        /// <param name="expectedNandUnit">The expected nand unit used by the operation.</param>
        [TestMethod]
        [DataRow(SmartAttributeProfile.SanDisk, "SanDisk X600 2280", SmartHostReadWriteUnit.Unit512Bytes, SmartLifeInterpretationFlags.SanDiskByte1Remaining, SmartNandWriteUnit.Unknown)]
        [DataRow(SmartAttributeProfile.SanDiskGb, "SanDisk Z400", SmartHostReadWriteUnit.UnitGigabytes, SmartLifeInterpretationFlags.None, SmartNandWriteUnit.Unknown)]
        [DataRow(SmartAttributeProfile.SanDiskHP, "SanDisk 1006", SmartHostReadWriteUnit.Unit16MiB, SmartLifeInterpretationFlags.None, SmartNandWriteUnit.Unknown)]
        [DataRow(SmartAttributeProfile.SanDiskLenovo, "SanDisk G1001 SD9SB", SmartHostReadWriteUnit.UnitGigabytes, SmartLifeInterpretationFlags.SanDiskCurrentValue, SmartNandWriteUnit.Unit1MiB)]
        [DataRow(SmartAttributeProfile.SanDiskLenovoHelenVenus, "SanDisk G1012", SmartHostReadWriteUnit.UnitGigabytes, SmartLifeInterpretationFlags.None, SmartNandWriteUnit.Unknown)]
        [DataRow(SmartAttributeProfile.SanDiskDell, "SanDisk SSD P4", SmartHostReadWriteUnit.Unit512Bytes, SmartLifeInterpretationFlags.SanDiskUsbMemory, SmartNandWriteUnit.Unknown)]
        [DataRow(SmartAttributeProfile.SanDiskHPVenus, "SanDisk iSSD P4", SmartHostReadWriteUnit.Unit512Bytes, SmartLifeInterpretationFlags.SanDiskUsbMemory, SmartNandWriteUnit.Unknown)]
        [DataRow(SmartAttributeProfile.SanDiskCloud, "SanDisk SDSSDP", SmartHostReadWriteUnit.Unit512Bytes, SmartLifeInterpretationFlags.SanDiskHundredthsInTwoBytes, SmartNandWriteUnit.Unknown)]
        [DataRow(SmartAttributeProfile.SanDiskCloud, "SDLF1CRR-123", SmartHostReadWriteUnit.UnitGigabytes, SmartLifeInterpretationFlags.None, SmartNandWriteUnit.Unknown)]
        [DataRow(SmartAttributeProfile.SanDisk, "SanDisk Other", SmartHostReadWriteUnit.UnitGigabytes, SmartLifeInterpretationFlags.SanDiskByte1Remaining, SmartNandWriteUnit.Unknown)]
        public void Resolve_CoversSanDiskModelSpecificSettings(
            SmartAttributeProfile profile,
            string model,
            object expectedUnit,
            object expectedFlags,
            object expectedNandUnit)
        {
            // Act
            var settings = Resolve(profile, model);

            // Assert
            Assert.AreEqual(expectedUnit    , settings.HostReadWriteUnit);
            Assert.AreEqual(expectedFlags   , settings.LifeFlags        );
            Assert.AreEqual(expectedNandUnit, settings.NandWriteUnit    );
        }

        /// <summary>
        /// Verifies that resolve covers sk hynix model specific settings.
        /// </summary>
        /// <param name="model">The model used by the operation.</param>
        /// <param name="expectedUnit">The expected unit used by the operation.</param>
        /// <param name="expectedFlags">The expected flags used by the operation.</param>
        [TestMethod]
        [DataRow("HFS123TND", SmartHostReadWriteUnit.UnitGigabytes, SmartLifeInterpretationFlags.RawValueIncrement)]
        [DataRow("HFS123MND", SmartHostReadWriteUnit.UnitGigabytes, SmartLifeInterpretationFlags.RawValueIncrement)]
        [DataRow("HFS123TNF", SmartHostReadWriteUnit.UnitGigabytes, SmartLifeInterpretationFlags.RawValue)]
        [DataRow("SK hynix SC311", SmartHostReadWriteUnit.Unit512Bytes, SmartLifeInterpretationFlags.RawValue)]
        [DataRow("SK hynix Gold", SmartHostReadWriteUnit.UnitGigabytes, SmartLifeInterpretationFlags.None)]
        public void Resolve_CoversSkHynixModelSpecificSettings(string model, object expectedUnit, object expectedFlags)
        {
            // Act
            var settings = Resolve(SmartAttributeProfile.SKhynix, model);

            // Assert
            Assert.AreEqual(expectedUnit , settings.HostReadWriteUnit);
            Assert.AreEqual(expectedFlags, settings.LifeFlags        );
        }

        /// <summary>
        /// Verifies that resolve covers generic SSD model settings.
        /// </summary>
        /// <param name="model">The model used by the operation.</param>
        /// <param name="expectedUnit">The expected unit used by the operation.</param>
        [TestMethod]
        [DataRow("ADATA SP580", SmartHostReadWriteUnit.Unit512Bytes)]
        [DataRow("LITEON IT LMT-128", SmartHostReadWriteUnit.Unit32MiB)]
        [DataRow("LITEON S960", SmartHostReadWriteUnit.UnitGigabytes)]
        [DataRow("Generic SSD", SmartHostReadWriteUnit.Unknown)]
        public void Resolve_CoversGenericSsdModelSettings(string model, object expectedUnit)
        {
            // Act
            var settings = Resolve(SmartAttributeProfile.SSD, model);

            // Assert
            Assert.AreEqual(expectedUnit                     , settings.HostReadWriteUnit);
            Assert.AreEqual(SmartLifeInterpretationFlags.None, settings.LifeFlags        );
        }

        #endregion

        #region Private

        /// <summary>
        /// Verifies that resolve.
        /// </summary>
        /// <param name="profile">The hardware or device profile that controls interpretation of the data.</param>
        /// <param name="model">The model used by the operation.</param>
        /// <param name="firmware">The firmware used by the operation.</param>
        /// <param name="displayName">The display name used by the operation.</param>
        /// <returns>The SMART summary settings for the fixture device.</returns>
        private static SmartAttributeSummarySettings Resolve(
            SmartAttributeProfile profile,
            string model,
            string firmware = null,
            string displayName = null)
        {
            return SmartAttributeSummarySettingsResolver.Resolve(new StorageDevice
            {
                SmartAttributeProfile = profile,
                ProductName           = model,
                DisplayName           = displayName,
                ProductRevision       = firmware
            });
        }

        #endregion
    }
}
