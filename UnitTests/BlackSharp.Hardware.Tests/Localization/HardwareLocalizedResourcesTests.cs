// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Display.Localization;
using BlackSharp.Hardware.Localization;
using BlackSharp.Hardware.Memory.Localization;
using BlackSharp.Hardware.Network.Localization;
using BlackSharp.Hardware.SMBIOS.Enums;
using System.Collections;
using System.Globalization;
using System.Resources;
using System.Text.RegularExpressions;
using StorageFacade = BlackSharp.Hardware.Storage.Storage;

namespace BlackSharp.Hardware.Tests.Localization
{
    /// <summary>
    /// Verifies the neutral resources and satellite translations shipped by the hardware assemblies.
    /// </summary>
    [TestClass]
    public sealed class HardwareLocalizedResourcesTests
    {
        #region Fields

        /// <summary>
        /// Lists the cultures shipped in hardware resource satellites.
        /// </summary>
        private static readonly string[] s_satelliteCultureNames =
        [
            "cs-CZ", "da-DK", "de-DE", "es-ES", "fi-FI", "fr-FR", "id-ID", "it-IT", "ja-JP", "ko-KR",
            "nb-NO", "nl-NL", "pl-PL", "pt-PT", "ro-RO", "ru-RU", "sv-SE", "th-TH", "tr-TR", "uk-UA",
            "vi-VN", "zh-CN", "zh-TW",
        ];

        /// <summary>
        /// Matches the numeric placeholders in composite resource strings.
        /// </summary>
        private static readonly Regex s_formatPlaceholder = new(@"\{\d+(?::[^}]+)?\}", RegexOptions.CultureInvariant);

        #endregion

        #region Public

        /// <summary>
        /// Verifies that every sensor name key has a neutral string resource.
        /// </summary>
        [TestMethod]
        public void EverySensorNameKeyHasANeutralResource()
        {
            // Arrange
            var resourceManager = new ResourceManager(
                "BlackSharp.Hardware.Localization.Resources.SensorNames",
                typeof(SensorNameTranslation).Assembly);

            // Act
            var neutralResources = GetResourceValues(resourceManager, CultureInfo.InvariantCulture);

            // Assert
            CollectionAssert.AreEquivalent(Enum.GetNames(typeof(SensorNameKey)), neutralResources.Keys.ToArray());
        }

        /// <summary>
        /// Verifies that every hardware text key has a neutral string resource.
        /// </summary>
        [TestMethod]
        public void EveryHardwareTextKeyHasANeutralResource()
        {
            // Arrange
            var resourceManager = new ResourceManager(
                "BlackSharp.Hardware.Localization.Resources.HardwareTexts",
                typeof(HardwareTextTranslation).Assembly);

            // Act
            var neutralResources = GetResourceValues(resourceManager, CultureInfo.InvariantCulture);

            // Assert
            CollectionAssert.AreEquivalent(Enum.GetNames(typeof(HardwareTextKey)), neutralResources.Keys.ToArray());
        }

        /// <summary>
        /// Verifies that each satellite contains the neutral resource keys and placeholders.
        /// </summary>
        [TestMethod]
        public void EverySatelliteResourceMatchesTheNeutralKeysAndPlaceholders()
        {
            // Arrange
            var resourceManagers = GetResourceManagers();

            Assert.IsNotEmpty(resourceManagers);

            // Act and assert
            // Read the neutral strings from each hardware resource set.
            foreach (var resourceManager in resourceManagers)
            {
                var neutralResources = GetResourceValues(resourceManager, CultureInfo.InvariantCulture);

                // Compare the satellite resource keys for each supported culture.
                foreach (var cultureName in s_satelliteCultureNames)
                {
                    var translatedResources = GetResourceValues(resourceManager, CultureInfo.GetCultureInfo(cultureName));

                    CollectionAssert.AreEquivalent(
                        neutralResources.Keys.ToArray(),
                        translatedResources.Keys.ToArray(),
                        $"{resourceManager.BaseName}/{cultureName}");

                    // Compare the format placeholders in each neutral string and its translation.
                    foreach (var resource in neutralResources)
                    {
                        CollectionAssert.AreEquivalent(
                            GetPlaceholders(resource.Value),
                            GetPlaceholders(translatedResources[resource.Key]),
                            $"{resourceManager.BaseName}/{cultureName}/{resource.Key}");
                    }
                }
            }
        }

        /// <summary>
        /// Verifies that neutral resources have no unexpected duplicate strings.
        /// </summary>
        [TestMethod]
        public void NeutralResourcesDoNotContainUnexpectedDuplicateValues()
        {
            // Arrange
            var resourceManagers = GetResourceManagers();

            Assert.IsNotEmpty(resourceManagers);

            // Act and assert
            // Check each hardware resource set for duplicate neutral values.
            foreach (var resourceManager in resourceManagers)
            {
                var duplicates = GetResourceValues(resourceManager, CultureInfo.InvariantCulture)
                    .GroupBy(resource => resource.Value, StringComparer.Ordinal)
                    .Where(group => group.Count() > 1)
                    .Where(group => !IsSharedStorageStatus(resourceManager.BaseName, group.Select(resource => resource.Key)))
                    .Select(group => group.Key + ": " + string.Join(", ", group.Select(resource => resource.Key).OrderBy(key => key, StringComparer.Ordinal)))
                    .ToArray();

                Assert.IsEmpty(duplicates, resourceManager.BaseName + ": " + string.Join("; ", duplicates));
            }
        }

        #endregion

        #region Private

        /// <summary>
        /// Creates one resource manager for each embedded string resource set in the selected assemblies.
        /// </summary>
        /// <returns>The hardware resource managers.</returns>
        private static ResourceManager[] GetResourceManagers()
        {
            var assemblies = new[]
            {
                typeof(DisplayTextTranslation).Assembly,
                typeof(HardwareTextTranslation).Assembly,
                typeof(MemoryTextTranslation).Assembly,
                typeof(NetworkTextTranslation).Assembly,
                typeof(SMBIOSStructureType).Assembly,
                typeof(StorageFacade).Assembly,
            };

            const string ResourceSuffix = ".resources";

            return assemblies
                .SelectMany(assembly => assembly
                    .GetManifestResourceNames()
                    .Where(name => name.EndsWith(ResourceSuffix, StringComparison.Ordinal))
                    .Select(name => new ResourceManager(name.Substring(0, name.Length - ResourceSuffix.Length), assembly)))
                .OrderBy(resourceManager => resourceManager.BaseName, StringComparer.Ordinal)
                .ToArray();
        }

        /// <summary>
        /// Reads an exact resource set. Checks that its keys and values are nonempty strings.
        /// </summary>
        /// <param name="resourceManager">The resource manager to read.</param>
        /// <param name="culture">The culture of the requested resource set.</param>
        /// <returns>The string values indexed by resource key.</returns>
        private static Dictionary<string, string> GetResourceValues(ResourceManager resourceManager, CultureInfo culture)
        {
            string source = $"{resourceManager.BaseName}/{culture.Name}";
            var resourceSet = resourceManager.GetResourceSet(culture, createIfNotExists: true, tryParents: false);

            Assert.IsNotNull(resourceSet, source);

            var values = new Dictionary<string, string>(StringComparer.Ordinal);

            // Validate each string resource entry and index it by key.
            foreach (DictionaryEntry resource in resourceSet)
            {
                var key   = resource.Key as string;
                var value = resource.Value as string;

                Assert.IsFalse(string.IsNullOrWhiteSpace(key)  , source);
                Assert.IsFalse(string.IsNullOrWhiteSpace(value), $"{source}/{key}");

                values.Add(key, value);
            }

            Assert.IsNotEmpty(values, source);

            return values;
        }

        /// <summary>
        /// Gets the numeric format placeholders from a composite string.
        /// </summary>
        /// <param name="value">The resource string to check.</param>
        /// <returns>The placeholders in the string.</returns>
        private static string[] GetPlaceholders(string value)
        {
            return s_formatPlaceholder.Matches(value).Cast<Match>().Select(match => match.Value).ToArray();
        }

        /// <summary>
        /// Checks whether an identical storage label belongs to the two unknown status keys.
        /// </summary>
        /// <param name="resourceName">The qualified resource set name.</param>
        /// <param name="keys">The keys that share the same label.</param>
        /// <returns>Whether the keys are the storage health and operational unknown statuses.</returns>
        private static bool IsSharedStorageStatus(string resourceName, IEnumerable<string> keys)
        {
            return resourceName == "BlackSharp.Hardware.Storage.Resources.Resources"
                && keys.OrderBy(key => key, StringComparer.Ordinal)
                    .SequenceEqual(["StorageSpaces.HealthUnknown", "StorageSpaces.OperationalUnknown"], StringComparer.Ordinal);
        }

        #endregion
    }
}
