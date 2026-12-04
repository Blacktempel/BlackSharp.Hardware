// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.PSU.Decoding;
using BlackSharp.Hardware.PSU.Interop;
using BlackSharp.Hardware.PSU.Models;

namespace BlackSharp.Hardware.PSU.Tests.Decoding
{
    /// <summary>
    /// Verifies the behavior of PSU power estimator.
    /// </summary>
    [TestClass]
    public sealed class PSUPowerEstimatorTests
    {
        #region Public

        /// <summary>
        /// Rejects efficiency profiles with missing measurements or invalid power limits.
        /// </summary>
        [TestMethod]
        public void EfficiencyProfileRequiresMeasurementsAndPositiveMaximumPower()
        {
            // Arrange
            var measurements = new[] { new PSUEfficiencyPoint(100, 112) };

            // Act
            var empty = Assert.ThrowsExactly<ArgumentException>(
                () => new PSUEfficiencyProfile(measurements, Array.Empty<PSUEfficiencyPoint>()));
            var missing = Assert.ThrowsExactly<ArgumentNullException>(
                () => new PSUEfficiencyProfile(null, measurements));
            var invalidMaximum = Assert.ThrowsExactly<ArgumentOutOfRangeException>(
                () => new PSUEfficiencyProfile(double.PositiveInfinity, measurements, measurements));

            // Assert
            Assert.AreEqual("highLinePoints"     , empty.ParamName         );
            Assert.AreEqual("lowLinePoints"      , missing.ParamName       );
            Assert.AreEqual("maximumOutputPower", invalidMaximum.ParamName);
        }

        /// <summary>
        /// Rejects measurements that would cause negative losses or an invalid interpolation interval.
        /// </summary>
        /// <param name="higherOutput">The DC output of the second measured point, in watts.</param>
        /// <param name="higherInput">The AC input of the second measured point, in watts.</param>
        [TestMethod]
        [DataRow(80D , 100D)]
        [DataRow(100D, 120D)]
        [DataRow(200D, 199D)]
        public void EfficiencyProfileRejectsInvalidMeasurements(double higherOutput, double higherInput)
        {
            // Arrange
            var baseline = new[] { new PSUEfficiencyPoint(100, 112) };
            var invalid  = new[] { baseline[0], new PSUEfficiencyPoint(higherOutput, higherInput) };

            // Act
            var error = Assert.ThrowsExactly<ArgumentException>(() => new PSUEfficiencyProfile(250, baseline, invalid));

            // Assert
            Assert.AreEqual("highLinePoints", error.ParamName);
        }

        /// <summary>
        /// Verifies exact return of measured profile points.
        /// </summary>
        /// <param name="model">The model reported by the PSU.</param>
        /// <param name="productID">The USB product ID, or zero when no ID is available.</param>
        /// <param name="inputVoltage">The measured AC input voltage.</param>
        /// <param name="outputPower">The measured DC output power.</param>
        /// <param name="expectedInputPower">The expected AC input power.</param>
        [TestMethod]
        [DataRow("Corsair AX1600i"       , 0     , 230.0, 799.772 , 839.021 )]
        [DataRow("Corsair HX1000i"       , 0x1C1E, 230.0, 499.196 , 531.350 )]
        [DataRow("Corsair HX1200i"       , 0x1C23, 115.0, 599.248 , 650.700 )]
        [DataRow("Corsair HX1200i"       , 0x1C27, 230.0, 599.338 , 643.168 )]
        [DataRow("Corsair HX1500i"       , 0x1C1F, 230.0, 1499.206, 1649.709)]
        [DataRow("Corsair HX1500i (2022)", 0     , 115.0, 749.645 , 818.733 )]
        public void TryEstimateCorsairInputPower_ReturnsMeasuredProfilePoint(
            string model,
            int productID,
            double inputVoltage,
            double outputPower,
            double expectedInputPower)
        {
            // Act
            bool succeeded = PSUPowerEstimator.TryEstimateCorsairInputPower(
                model,
                productID == 0 ? null : productID,
                inputVoltage,
                outputPower,
                out var estimatedInputPower,
                out var efficiencyPercent);

            // Assert
            Assert.IsTrue(succeeded);

            Assert.AreEqual(expectedInputPower                      , estimatedInputPower, 0.000001);
            Assert.AreEqual(outputPower / expectedInputPower * 100.0, efficiencyPercent  , 0.000001);
        }

        /// <summary>
        /// Verifies the HX550i, HX650i and RM550i profile points.
        /// </summary>
        /// <param name="model">The model reported by the PSU.</param>
        /// <param name="productID">The USB product ID.</param>
        /// <param name="inputVoltage">The measured AC input voltage.</param>
        /// <param name="outputPower">The measured DC output power.</param>
        /// <param name="expectedInputPower">The expected AC input power.</param>
        [TestMethod]
        [DataRow("Corsair HX550i", 0x1C03, 115.0, 275.0, 294.241551)]
        [DataRow("Corsair RM550i", 0x1C09, 230.0, 275.0, 297.922996)]
        [DataRow("Corsair HX650i", 0x1C04, 115.0, 325.0, 352.514003)]
        public void TryEstimateCorsairInputPower_ReturnsHX550iHX650iAndRM550iProfilePoints(
            string model,
            int productID,
            double inputVoltage,
            double outputPower,
            double expectedInputPower)
        {
            // Act
            bool succeeded = PSUPowerEstimator.TryEstimateCorsairInputPower(
                model,
                productID,
                inputVoltage,
                outputPower,
                out var estimatedInputPower,
                out _);

            // Assert
            Assert.IsTrue(succeeded);

            Assert.AreEqual(expectedInputPower, estimatedInputPower, 0.000001);
        }

        /// <summary>
        /// Verifies that product ID selects the correct hardware revision before the generic model name.
        /// </summary>
        [TestMethod]
        public void TryEstimateCorsairInputPower_ProductIDSelectsHardwareRevision()
        {
            // Act
            bool succeeded = PSUPowerEstimator.TryEstimateCorsairInputPower(
                "Corsair HX1200i",
                PSUUSBProductIDs.CorsairHX1200i2025,
                230.0,
                1199.448,
                out var estimatedInputPower,
                out _);

            // Assert
            Assert.IsTrue(succeeded);

            Assert.AreEqual(1303.538, estimatedInputPower, 0.000001);
        }

        /// <summary>
        /// Verifies that unspecified HX1500i revisions use the same measured fallback profile.
        /// </summary>
        [TestMethod]
        public void TryEstimateCorsairInputPower_HX1500iUnspecifiedRevision()
        {
            // Act
            bool firstSucceeded = PSUPowerEstimator.TryEstimateCorsairInputPower(
                "Corsair HX1500i",
                PSUUSBProductIDs.CorsairHX1500i,
                230.0,
                749.493,
                out var firstInputPower,
                out _);
            bool secondSucceeded = PSUPowerEstimator.TryEstimateCorsairInputPower(
                "Corsair HX1500i 2025",
                PSUUSBProductIDs.CorsairHX1500i,
                230.0,
                749.493,
                out var secondInputPower,
                out _);

            // Assert
            Assert.IsTrue(firstSucceeded);
            Assert.IsTrue(secondSucceeded);

            Assert.AreEqual(804.682        , firstInputPower , 0.000001);
            Assert.AreEqual(firstInputPower, secondInputPower, 0.000001);
        }

        /// <summary>
        /// Verifies interpolation of conversion loss across measured load points.
        /// </summary>
        [TestMethod]
        public void TryEstimateCorsairInputPower_InterpolatesConversionLoss()
        {
            // Arrange
            const double lowerOutputPower = 499.196;
            const double lowerInputPower  = 531.350;
            const double upperOutputPower = 599.743;
            const double upperInputPower  = 647.943;
            const double outputPower      = (lowerOutputPower + upperOutputPower) / 2.0;
            const double expectedLoss     = ((lowerInputPower - lowerOutputPower)
                                           + (upperInputPower - upperOutputPower)) / 2.0;

            // Act
            bool succeeded = PSUPowerEstimator.TryEstimateCorsairInputPower(
                "Corsair HX1000i",
                PSUUSBProductIDs.CorsairHX1000i2023,
                230.0,
                outputPower,
                out var estimatedInputPower,
                out _);

            // Assert
            Assert.IsTrue(succeeded);

            Assert.AreEqual(outputPower + expectedLoss, estimatedInputPower, 0.000001);
        }

        /// <summary>
        /// Verifies that conversion loss is interpolated continuously between measurement voltages.
        /// </summary>
        [TestMethod]
        public void TryEstimateCorsairInputPower_InterpolatesBetweenInputVoltages()
        {
            // Arrange
            const double outputPower  = 425.0;
            double lowLineInputPower  = outputPower / 0.9238;
            double highLineInputPower = outputPower / 0.9319;
            double expectedInputPower      = outputPower
                + ((lowLineInputPower - outputPower) + (highLineInputPower - outputPower)) / 2.0;

            // Act
            bool succeeded = PSUPowerEstimator.TryEstimateCorsairInputPower(
                "Corsair HX850i",
                172.5,
                outputPower,
                out var estimatedInputPower,
                out _);

            // Assert
            Assert.IsTrue(succeeded);

            Assert.AreEqual(expectedInputPower, estimatedInputPower, 0.000001);
        }

        /// <summary>
        /// Verifies continuous interpolation across the input-voltage range.
        /// </summary>
        [TestMethod]
        public void TryEstimateCorsairInputPower_InterpolatesAcrossInputVoltages()
        {
            // Act
            bool belowSucceeded = PSUPowerEstimator.TryEstimateCorsairInputPower(
                "Corsair HX850i",
                179.999,
                425.0,
                out var belowInputPower,
                out _);
            bool aboveSucceeded = PSUPowerEstimator.TryEstimateCorsairInputPower(
                "Corsair HX850i",
                180.001,
                425.0,
                out var aboveInputPower,
                out _);

            // Assert
            Assert.IsTrue(belowSucceeded);
            Assert.IsTrue(aboveSucceeded);
            Assert.IsTrue(Math.Abs(aboveInputPower - belowInputPower) < 0.001);
        }

        /// <summary>
        /// Verifies that efficiency changes below the first measured load point.
        /// </summary>
        [TestMethod]
        public void TryEstimateCorsairInputPower_UpdatesBelowFirstLoadPoint()
        {
            // Act
            bool lowerSucceeded = PSUPowerEstimator.TryEstimateCorsairInputPower(
                "Corsair HX1500i",
                PSUUSBProductIDs.CorsairHX1500i,
                230.0,
                50.0,
                out _,
                out var lowerEfficiencyPercent);
            bool upperSucceeded = PSUPowerEstimator.TryEstimateCorsairInputPower(
                "Corsair HX1500i",
                PSUUSBProductIDs.CorsairHX1500i,
                230.0,
                100.0,
                out _,
                out var upperEfficiencyPercent);

            // Assert
            Assert.IsTrue(lowerSucceeded);
            Assert.IsTrue(upperSucceeded);
            Assert.IsTrue(upperEfficiencyPercent > lowerEfficiencyPercent);
        }

        /// <summary>
        /// Verifies curve assignment only for supported PSU models.
        /// </summary>
        [TestMethod]
        public void TryEstimateCorsairInputPower_RejectsUnknownModel()
        {
            // Act
            bool succeeded = PSUPowerEstimator.TryEstimateCorsairInputPower(
                "Corsair Unknown",
                230.0,
                500.0,
                out var estimatedInputPower,
                out var efficiencyPercent);

            // Assert
            Assert.IsFalse(succeeded);

            Assert.AreEqual(0.0, estimatedInputPower);
            Assert.AreEqual(0.0, efficiencyPercent  );
        }

        /// <summary>
        /// Verifies rejection of loads above the measured range.
        /// </summary>
        [TestMethod]
        public void TryEstimateCorsairInputPower_RejectsLoadAboveMeasuredRange()
        {
            // Act
            bool succeeded = PSUPowerEstimator.TryEstimateCorsairInputPower(
                "Corsair HX1000i",
                PSUUSBProductIDs.CorsairHX1000i2023,
                230.0,
                1200.0,
                out var estimatedInputPower,
                out var efficiencyPercent);

            // Assert
            Assert.IsFalse(succeeded);

            Assert.AreEqual(0.0, estimatedInputPower);
            Assert.AreEqual(0.0, efficiencyPercent  );
        }

        /// <summary>
        /// Verifies that efficiency is calculated from the output-to-input power ratio.
        /// </summary>
        [TestMethod]
        public void TryCalculateEfficiency_CalculatesOutputToInputPowerRatio()
        {
            // Act
            bool succeeded = PSUPowerEstimator.TryCalculateEfficiency(500.0, 540.0, out var efficiencyPercent);

            // Assert
            Assert.IsTrue(succeeded);

            Assert.AreEqual(92.5925925925926, efficiencyPercent, 0.0000001);
        }

        /// <summary>
        /// Verifies that calculated efficiency is capped at one hundred percent.
        /// </summary>
        [TestMethod]
        public void TryCalculateEfficiency_ClampsAtOneHundredPercent()
        {
            // Act
            bool succeeded = PSUPowerEstimator.TryCalculateEfficiency(110.0, 100.0, out var efficiencyPercent);

            // Assert
            Assert.IsTrue(succeeded);

            Assert.AreEqual(100.0, efficiencyPercent, 0.0000001);
        }

        /// <summary>
        /// Verifies that input power is calculated from a reported efficiency percentage.
        /// </summary>
        [TestMethod]
        public void TryCalculateInputPowerFromEfficiency_CalculatesInputPower()
        {
            // Act
            bool succeeded = PSUPowerEstimator.TryCalculateInputPowerFromEfficiency(500.0, 92.5, out var inputPower);

            // Assert
            Assert.IsTrue(succeeded);

            Assert.AreEqual(540.5405405405405, inputPower, 0.0000001);
        }

        /// <summary>
        /// Verifies that an efficiency above one hundred percent is rejected.
        /// </summary>
        [TestMethod]
        public void TryCalculateInputPowerFromEfficiency_RejectsPercentageAboveOneHundred()
        {
            // Act
            bool succeeded = PSUPowerEstimator.TryCalculateInputPowerFromEfficiency(500.0, 100.1, out var inputPower);

            // Assert
            Assert.IsFalse(succeeded);

            Assert.AreEqual(0.0, inputPower);
        }

        /// <summary>
        /// Verifies that missing input voltage is rejected.
        /// </summary>
        [TestMethod]
        public void TryEstimateCorsairInputPower_RejectsMissingInputVoltage()
        {
            // Act
            bool succeeded = PSUPowerEstimator.TryEstimateCorsairInputPower(
                "Corsair HX1000i",
                0.0,
                500.0,
                out var estimatedInputPower,
                out var efficiencyPercent);

            // Assert
            Assert.IsFalse(succeeded);

            Assert.AreEqual(0.0, estimatedInputPower);
            Assert.AreEqual(0.0, efficiencyPercent  );
        }

        /// <summary>
        /// Verifies that every explicitly supported USB product identifier resolves a profile.
        /// </summary>
        [TestMethod]
        public void CorsairProfiles_ResolveEverySupportedProductIdentifier()
        {
            // Arrange
            int[] productIDs =
            {
                PSUUSBProductIDs.CorsairHX550i,
                PSUUSBProductIDs.CorsairHX650i,
                PSUUSBProductIDs.CorsairHX750i,
                PSUUSBProductIDs.CorsairHX850i,
                PSUUSBProductIDs.CorsairHX1000i,
                PSUUSBProductIDs.CorsairHX1200i,
                PSUUSBProductIDs.CorsairRM550i,
                PSUUSBProductIDs.CorsairRM650i,
                PSUUSBProductIDs.CorsairRM750i,
                PSUUSBProductIDs.CorsairRM850i,
                PSUUSBProductIDs.CorsairRM1000i,
                PSUUSBProductIDs.CorsairHX1000i2023,
                PSUUSBProductIDs.CorsairHX1500i,
                PSUUSBProductIDs.CorsairHX1200i2023,
                PSUUSBProductIDs.CorsairHX1200i2025,
            };

            // Act and assert
            foreach (var productID in productIDs)
            {
                Assert.IsNotNull(CorsairPSUEfficiencyProfiles.Resolve("Corsair HX1500i", productID));
            }
        }

        /// <summary>
        /// Verifies profile resolution from every documented model-family prefix.
        /// </summary>
        [TestMethod]
        public void CorsairProfiles_ResolveEverySupportedModelPrefix()
        {
            // Arrange
            string[] modelNames =
            {
                "AX1600i",
                "AX1500i",
                "AX1200i",
                "AX860i",
                "AX760i",
                "HX1500i",
                "HX1200i",
                "HX1000i",
                "HX850i",
                "HX750i",
                "HX650i",
                "HX550i",
                "RM1000i",
                "RM850i",
                "RM750i",
                "RM650i",
                "RM550i",
            };

            // Act and assert
            foreach (var modelName in modelNames)
            {
                Assert.IsNotNull(CorsairPSUEfficiencyProfiles.Resolve("  Corsair " + modelName + " test", null));
            }

            Assert.IsNull(CorsairPSUEfficiencyProfiles.Resolve(null, null));
        }

        /// <summary>
        /// Verifies the validation and conversion performed by the profile point factories.
        /// </summary>
        [TestMethod]
        public void CorsairProfiles_PointFactories_ValidateAndConvertInput()
        {
            // Act and assert
            Assert.ThrowsExactly<ArgumentNullException>(() => CorsairPSUEfficiencyProfiles.Points(null));
            Assert.ThrowsExactly<ArgumentException>(() => CorsairPSUEfficiencyProfiles.Points(Array.Empty<double>()));
            Assert.ThrowsExactly<ArgumentException>(() => CorsairPSUEfficiencyProfiles.Points(1.0));

            var points = CorsairPSUEfficiencyProfiles.Points(10.0, 12.5);

            Assert.HasCount(1, points);

            Assert.AreEqual(10.0, points[0].OutputPower);
            Assert.AreEqual(12.5, points[0].InputPower );

            Assert.ThrowsExactly<ArgumentNullException>(() => CorsairPSUEfficiencyProfiles.PointsFromEfficiencies(null, new[] { 90.0 }));
            Assert.ThrowsExactly<ArgumentNullException>(() => CorsairPSUEfficiencyProfiles.PointsFromEfficiencies(new[] { 10.0 }, null));
            Assert.ThrowsExactly<ArgumentException>(() => CorsairPSUEfficiencyProfiles.PointsFromEfficiencies(Array.Empty<double>(), Array.Empty<double>()));
            Assert.ThrowsExactly<ArgumentException>(() => CorsairPSUEfficiencyProfiles.PointsFromEfficiencies(new[] { 10.0 }, new[] { 90.0, 91.0 }));

            var efficiencyPoints = CorsairPSUEfficiencyProfiles.PointsFromEfficiencies(
                new[] { 90.0 },
                new[] { 90.0 });

            Assert.HasCount(1, efficiencyPoints);

            Assert.AreEqual(100.0, efficiencyPoints[0].InputPower, 0.000001);
        }

        #endregion

    }
}
