// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions;

namespace BlackSharp.Hardware.Tests.Abstractions
{
    /// <summary>
    /// Verifies the behavior of hardware ID utilities.
    /// </summary>
    [TestClass]
    public sealed class HardwareIDUtilitiesTests
    {
        #region Public

        /// <summary>
        /// Verifies that combines segments with central separator.
        /// </summary>
        [TestMethod]
        public void CombinesSegmentsWithCentralSeparator()
        {
            // Act and assert
            Assert.AreEqual("GPU/Control/Fan/2", HardwareIDUtilities.CombineSegments("GPU", "Control", "Fan", "2"));
            Assert.AreEqual("GPU/Control/"     , HardwareIDUtilities.CreatePrefix("GPU", "Control")               );
        }

        /// <summary>
        /// Verifies that sanitize path segment preserves portable characters.
        /// </summary>
        [TestMethod]
        public void SanitizePathSegment_PreservesPortableCharacters()
        {
            // Act and assert
            Assert.AreEqual(string.Empty           , HardwareIDUtilities.SanitizePathSegment(null)                    );
            Assert.AreEqual("PCI_VEN-10DE.DEV_2684", HardwareIDUtilities.SanitizePathSegment(@"PCI\VEN-10DE.DEV_2684"));
        }

        /// <summary>
        /// Verifies that sanitize segment collapses separators and uses fallback.
        /// </summary>
        [TestMethod]
        public void SanitizeSegment_CollapsesSeparatorsAndUsesFallback()
        {
            // Act and assert
            Assert.AreEqual("Value"                , HardwareIDUtilities.SanitizeSegment(null)                    );
            Assert.AreEqual("Display"              , HardwareIDUtilities.SanitizeSegment(" / ", "Display")        );
            Assert.AreEqual("PCI_VEN_10DE_DEV_2684", HardwareIDUtilities.SanitizeSegment(@"PCI\VEN 10DE&DEV_2684"));
        }

        #endregion
    }
}
