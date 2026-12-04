// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Battery.Devices.Logitech;
using System.Globalization;

namespace BlackSharp.Hardware.Battery.Tests.Devices.Logitech
{
    /// <summary>
    /// Verifies model lookup, voltage interpolation and rejection of invalid voltage values.
    /// </summary>
    [TestClass]
    public sealed class LogitechBatteryProfileTests
    {
        #region Public

        /// <summary>
        /// Verifies product IDs select the expected calibration model. Checks charging/discharging estimate ranges.
        /// </summary>
        /// <param name="productID">The peripheral's transport identifier.</param>
        /// <param name="model">The expected calibration model.</param>
        [TestMethod]
        [DataRow(0x407C, "g915")]
        [DataRow(0xC33E, "g915")]
        [DataRow(0xAAE3, "g915")]
        [DataRow(0xB354, "g915")]
        [DataRow(0x408E, "g915_tkl")]
        [DataRow(0xC343, "g915_tkl")]
        [DataRow(0xAAFB, "g915_tkl")]
        [DataRow(0xB35F, "g915_tkl")]
        [DataRow(0x4053, "g900/g903/g903_hero")]
        [DataRow(0x4067, "g900/g903/g903_hero")]
        [DataRow(0x4087, "g900/g903/g903_hero")]
        [DataRow(0xAABA, "g900/g903/g903_hero")]
        [DataRow(0xAAD8, "g900/g903/g903_hero")]
        [DataRow(0xAAF7, "g900/g903/g903_hero")]
        [DataRow(0xC081, "g900/g903/g903_hero")]
        [DataRow(0xC086, "g900/g903/g903_hero")]
        [DataRow(0xC091, "g900/g903/g903_hero")]
        [DataRow(0x405D, "g403_wireless/g703")]
        [DataRow(0x4070, "g403_wireless/g703")]
        [DataRow(0xC082, "g403_wireless/g703")]
        [DataRow(0xC087, "g403_wireless/g703")]
        [DataRow(0x4079, "g502_wireless/pro_wireless_mouse")]
        [DataRow(0x407F, "g502_wireless/pro_wireless_mouse")]
        [DataRow(0xAADF, "g502_wireless/pro_wireless_mouse")]
        [DataRow(0xAAEF, "g502_wireless/pro_wireless_mouse")]
        [DataRow(0xC088, "g502_wireless/pro_wireless_mouse")]
        [DataRow(0xC08D, "g502_wireless/pro_wireless_mouse")]
        [DataRow(0x4086, "g703_hero")]
        [DataRow(0xAAF6, "g703_hero")]
        [DataRow(0xC090, "g703_hero")]
        [DataRow(0x0A5B, "g933/g935")]
        [DataRow(0x0A87, "g933/g935")]
        [DataRow(0x0AC4, "g535")]
        [DataRow(0x0A66, "g533")]
        [DataRow(0x0AB5, "g733_0ab5")]
        [DataRow(0x0B1F, "g733_0b1f")]
        [DataRow(0x0AFE, "g733_0afe")]
        [DataRow(0x0AD8, "g735")]
        [DataRow(0x0ABA, "pro_71_gaming_wireless_headset")]
        public void TransportAliasesResolveCalibratedModels(int productID, string model)
        {
            // Arrange
            var ids = new[] { (ushort)productID };

            // Act
            var profile = LogitechBatteryProfiles.Find(ids);

            // Assert
            Assert.IsNotNull(profile);

            Assert.AreEqual(model, profile.Name);

            Assert.IsTrue(profile.Estimate(3800, false, false) is >= 0 and <= 100);
            Assert.IsTrue(profile.Estimate(4000, true, false) is >= 0 and <= 99);
        }

        /// <summary>
        /// Verifies unresolved receiver IDs plus rejection of conflicting model identities. Checks consistent aliases.
        /// </summary>
        [TestMethod]
        public void UnknownReceiverAndConflictingModelIDsDoNotSelectACurve()
        {
            // Arrange
            var receiverIDs = new ushort[] { 0xC539, 0xC547, 0xFFFF };
            var conflictingIDs = new ushort[] { 0x407C, 0x4087 };

            // Act
            var receiver    = LogitechBatteryProfiles.Find(receiverIDs);
            var conflicting = LogitechBatteryProfiles.Find(conflictingIDs);
            var consistent  = LogitechBatteryProfiles.Find(new ushort[] { 0x407C, 0xC33E });

            // Assert
            Assert.IsNull(receiver);
            Assert.IsNull(conflicting);
            Assert.IsNotNull(consistent);

            Assert.AreEqual("g915", consistent.Name);
        }

        /// <summary>
        /// Verifies duplicate-voltage interpolation with separate charging curves.
        /// Checks endpoint clamping plus rejection of invalid voltages.
        /// </summary>
        [TestMethod]
        public void InterpolationCombinesDuplicatePointsAndKeepsChargingSeparate()
        {
            // Arrange
            var profile = new LogitechBatteryProfile("test",
                new[] { Point(4000, 100), Point(3000, 0), Point(3500, 40), Point(3500, 60) },
                new[] { Point(3000, 0), Point(4000, 80) });

            // Act
            var discharging  = profile.Estimate(3500, false, false);
            var interpolated = profile.Estimate(3750, false, false);
            var charging     = profile.Estimate(3500, true, false);
            var full         = profile.Estimate(4000, true, true);

            // Assert
            Assert.AreEqual(50.0, discharging);
            Assert.AreEqual(75.0, interpolated);
            Assert.AreEqual(40.0, charging);
            Assert.AreEqual(100.0, full);
            Assert.AreEqual(0.0, profile.Estimate(2700, false, false));
            Assert.AreEqual(80.0, profile.Estimate(4500, true, false));

            Assert.IsNull(profile.Estimate(0, false, false));
            Assert.IsNull(profile.Estimate(uint.MaxValue, false, false));
        }

        /// <summary>
        /// Verifies G915/G903 voltage estimates under the German numeric culture.
        /// </summary>
        [TestMethod]
        public void OfficialCalibrationKnotsAreNotReplacedByAGenericCurve()
        {
            // Arrange
            var previousCulture = CultureInfo.CurrentCulture;

            try
            {
                CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("de-DE");

                var keyboard = LogitechBatteryProfiles.Find(new ushort[] { 0x407C });
                var mouse    = LogitechBatteryProfiles.Find(new ushort[] { 0x4087 });

                // Act
                var keyboardDischarging = keyboard.Estimate(3830, false, false);
                var keyboardCharging    = keyboard.Estimate(4000, true, false);
                var mouseDischarging    = mouse   .Estimate(2997, false, false);

                // Assert
                Assert.IsTrue(keyboardDischarging is > 50 and < 60);
                Assert.IsTrue(keyboardCharging is >= 0 and <= 99);

                Assert.AreEqual(0.0, mouseDischarging);
                Assert.AreNotEqual(keyboardDischarging, mouse.Estimate(3830, false, false));
            }
            finally
            {
                CultureInfo.CurrentCulture = previousCulture;
            }
        }

        #endregion

        #region Private

        /// <summary>
        /// Creates one synthetic voltage/state-of-charge calibration point.
        /// </summary>
        /// <param name="millivolts">The calibration voltage, in millivolts.</param>
        /// <param name="percentage">The corresponding state of charge, in percent.</param>
        /// <returns>The calibration point.</returns>
        private static KeyValuePair<double, double> Point(double millivolts, double percentage)
        {
            return new KeyValuePair<double, double>(millivolts, percentage);
        }

        #endregion
    }
}
