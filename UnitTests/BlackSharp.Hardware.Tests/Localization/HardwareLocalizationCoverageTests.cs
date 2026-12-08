// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Extensions;
using BlackSharp.Hardware.Localization;
using System.Globalization;
using System.Resources;

namespace BlackSharp.Hardware.Tests.Localization
{
    /// <summary>
    /// Verifies common, fallback and composed hardware localization paths.
    /// </summary>
    [TestClass]
    public sealed class HardwareLocalizationCoverageTests
    {
        #region Public

        /// <summary>
        /// Verifies every declared key and all public fallback paths.
        /// </summary>
        [TestMethod]
        [DoNotParallelize]
        public void TranslationAPIsResolveKeysFallbacksAndComposedNames()
        {
            // Arrange
            var previousCulture = HardwareLocalization.Culture;
            var germanCulture   = CultureInfo.GetCultureInfo("de-DE");

            try
            {
                // Act and assert
                SensorNameTranslation.Culture = germanCulture;

                Assert.AreEqual(germanCulture, SensorNameTranslation.Culture);
                Assert.AreEqual(germanCulture, HardwareLocalization.Culture);

                // Resolve each hardware text key in German and invariant English.
                foreach (HardwareTextKey key in Enum.GetValues(typeof(HardwareTextKey)))
                {
                    Assert.IsFalse(string.IsNullOrWhiteSpace(HardwareTextTranslation.GetText(key)));
                    Assert.IsFalse(string.IsNullOrWhiteSpace(HardwareTextTranslation.GetInvariantText(key)));
                }

                // Resolve each sensor name key in German and invariant English.
                foreach (SensorNameKey key in Enum.GetValues(typeof(SensorNameKey)))
                {
                    Assert.IsFalse(string.IsNullOrWhiteSpace(SensorNameTranslation.GetText(key)));
                    Assert.IsFalse(string.IsNullOrWhiteSpace(SensorNameTranslation.GetInvariantText(key)));
                }

                Assert.IsFalse(string.IsNullOrWhiteSpace(HardwareTextTranslation.GetBoolean(true )));
                Assert.IsFalse(string.IsNullOrWhiteSpace(HardwareTextTranslation.GetBoolean(false)));

                Assert.AreEqual("Lüfter #7", SensorNameTranslation.GetText(SensorNameKey.FanNumber, 7));
                Assert.AreEqual("Fan #7"   , SensorNameTranslation.GetInvariantText(SensorNameKey.FanNumber, 7));
                Assert.AreEqual("Temperatur", SensorNameTranslation.GetText(SensorNameKey.Temperature, Array.Empty<object>()));

                Assert.AreEqual(string.Empty, SensorNameTranslation.GetTextByDefaultText(null));
                Assert.AreEqual(string.Empty, SensorNameTranslation.GetTextByDefaultText(" "));
                Assert.AreEqual("Temperatur", SensorNameTranslation.GetTextByDefaultText("Temperature"));
                Assert.AreEqual("Lüfter #12", SensorNameTranslation.GetTextByDefaultText("Fan #12"));
                Assert.AreEqual("Kern12 Temperatur", SensorNameTranslation.GetTextByDefaultText("Core12 Temperature"));

                Assert.IsFalse(string.IsNullOrWhiteSpace(SensorNameTranslation.GetTextByDefaultText("Fan #1")));
                Assert.IsFalse(string.IsNullOrWhiteSpace(SensorNameTranslation.GetTextByDefaultText("CPU CCD1")));

                Assert.AreEqual("Unmapped 1", SensorNameTranslation.GetTextByDefaultText("Unmapped 1"));
                Assert.AreEqual("Unknown #12 Suffix", SensorNameTranslation.GetTextByDefaultText("Unknown #12 Suffix"));
                Assert.AreEqual("Completely unknown", SensorNameTranslation.GetTextByDefaultText("Completely unknown"));

                LocalizedSensorName byKey     = SensorNameKey.Fan;
                LocalizedSensorName byDefault = "Fan #2";
                var composed = new LocalizedSensorName(
                    SensorNameKey.Fan,
                    byDefault,
                    SensorNameKey.Temperature,
                    3);

                Assert.AreEqual("Lüfter", byKey.Text);
                Assert.AreEqual(byKey.Text, byKey.ToString());
                Assert.AreEqual("Lüfter #2", byDefault.Text);
                Assert.AreEqual(byDefault.Text, byDefault.ToString());
                Assert.IsFalse(string.IsNullOrWhiteSpace(composed.Text));
                Assert.AreEqual(string.Empty, LocalizedSensorName.FromDefaultText(null).Text);

                var combined = new LocalizedSensorName(SensorNameKey.CombinedName, byKey, SensorNameKey.Temperature);

                Assert.AreEqual("Lüfter Temperatur", combined.Text);

                var missing = new ResourceManager(
                    "BlackSharp.Hardware.Localization.Resources.HardwareTexts",
                    typeof(HardwareTextTranslation).Assembly);

                Assert.AreEqual("MissingKey", missing.GetStringOrKey("MissingKey", CultureInfo.InvariantCulture));
                Assert.AreEqual(string.Empty, missing.GetStringOrKey(string.Empty, CultureInfo.InvariantCulture));

                Assert.ThrowsExactly<ArgumentNullException>(() => ResourceManagerExtensions.GetStringOrKey(
                    null,
                    "Key",
                    CultureInfo.InvariantCulture));

                HardwareLocalization.Culture = null;

                Assert.IsNotNull(HardwareLocalization.CurrentCulture);
            }
            finally
            {
                HardwareLocalization.Culture = previousCulture;
            }
        }

        #endregion
    }
}
