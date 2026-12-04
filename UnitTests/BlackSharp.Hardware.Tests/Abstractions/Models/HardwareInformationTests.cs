// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Abstractions.Models;

namespace BlackSharp.Hardware.Tests.Abstractions.Models
{
    /// <summary>
    /// Verifies the behavior of hardware information values.
    /// </summary>
    [TestClass]
    public sealed class HardwareInformationTests
    {
        #region Public

        /// <summary>
        /// Verifies that the display value is retained when no separate raw representation exists.
        /// </summary>
        [TestMethod]
        public void Constructor_UsesValueAsRawValueFallback()
        {
            // Act
            var information = new HardwareInformation(
                "Information/Test",
                "Test",
                "Category",
                HardwareInformationKind.Text,
                "Value");

            // Assert
            Assert.AreEqual("Value", information.RawValue);
        }

        /// <summary>
        /// Verifies that numeric information requires a separate unformatted value.
        /// </summary>
        [TestMethod]
        public void Constructor_RejectsNumericInformationWithoutRawValue()
        {
            // Act and assert
            Assert.ThrowsExactly<ArgumentException>(
                () => new HardwareInformation(
                    "Information/Test",
                    "Test",
                    "Category",
                    HardwareInformationKind.Number,
                    "1.5 V"));
        }

        #endregion
    }
}
