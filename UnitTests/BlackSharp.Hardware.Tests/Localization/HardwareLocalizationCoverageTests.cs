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
            var previousCulture = HardwareLocalization.Culture;

            try
            {
                HardwareLocalization.Culture = CultureInfo.GetCultureInfo("de-DE");

                foreach (HardwareTextKey key in Enum.GetValues(typeof(HardwareTextKey)))
                {
                    Assert.IsFalse(string.IsNullOrWhiteSpace(HardwareTextTranslation.GetText(key)));
                    Assert.IsFalse(string.IsNullOrWhiteSpace(HardwareTextTranslation.GetInvariantText(key)));
                }

                foreach (SensorNameKey key in Enum.GetValues(typeof(SensorNameKey)))
                {
                    Assert.IsFalse(string.IsNullOrWhiteSpace(SensorNameTranslation.GetText(key)));
                    Assert.IsFalse(string.IsNullOrWhiteSpace(SensorNameTranslation.GetInvariantText(key)));
                }

                Assert.IsFalse(string.IsNullOrWhiteSpace(HardwareTextTranslation.GetBoolean(true )));
                Assert.IsFalse(string.IsNullOrWhiteSpace(HardwareTextTranslation.GetBoolean(false)));

                Assert.AreEqual(string.Empty, SensorNameTranslation.GetTextByDefaultText(null));

                Assert.IsFalse(string.IsNullOrWhiteSpace(SensorNameTranslation.GetTextByDefaultText("Fan #1")));
                Assert.IsFalse(string.IsNullOrWhiteSpace(SensorNameTranslation.GetTextByDefaultText("CPU CCD1")));

                Assert.AreEqual("Unmapped 1", SensorNameTranslation.GetTextByDefaultText("Unmapped 1"));

                LocalizedSensorName byKey     = SensorNameKey.Fan;
                LocalizedSensorName byDefault = "Fan #2";
                var composed = new LocalizedSensorName(
                    SensorNameKey.Fan,
                    byDefault,
                    SensorNameKey.Temperature,
                    3);

                Assert.IsFalse(string.IsNullOrWhiteSpace(byKey.Text));
                Assert.IsFalse(string.IsNullOrWhiteSpace(byDefault.ToString()));
                Assert.IsFalse(string.IsNullOrWhiteSpace(composed.Text));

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
