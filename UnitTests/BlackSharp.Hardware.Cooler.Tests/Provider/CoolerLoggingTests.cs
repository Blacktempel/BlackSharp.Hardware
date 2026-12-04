// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Logging;
using BlackSharp.Hardware.Abstractions.Logging;
using BlackSharp.Hardware.Cooler.Provider;
using BlackSharp.Hardware.Cooler.Tests.TestInfrastructure;

namespace BlackSharp.Hardware.Cooler.Tests.Provider
{
    /// <summary>
    /// Verifies default cooler logging with standalone provider instances.
    /// </summary>
    [TestClass]
    [DoNotParallelize]
    public sealed class CoolerLoggingTests
    {
        #region Public

        /// <summary>
        /// Verifies that the provider options select a file and that the severity can change after construction.
        /// </summary>
        [TestMethod]
        public void ProviderOwnsCoreLoggerAndSupportsLiveSeverityChanges()
        {
            // Arrange
            var filePath      = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".log");
            var previousLevel = HardwareAssemblyLog<CoolerHardwareProvider>.LogLevel;

            try
            {
                var enumerator = new ScriptedCoolerDeviceEnumerator();

                using var provider = new CoolerHardwareProvider(
                    new CoolerHardwareProviderOptions { LogFilePath = filePath },
                    enumerator,
                    enumerator);

                // Act
                HardwareAssemblyLog<CoolerHardwareProvider>.LogLevel = LogLevel.Debug;
                HardwareAssemblyLog<CoolerHardwareProvider>.Debug("Cooler logging test.");

                var firstLength = new FileInfo(filePath).Length;

                HardwareAssemblyLog<CoolerHardwareProvider>.LogLevel = LogLevel.Error;
                HardwareAssemblyLog<CoolerHardwareProvider>.Debug("Filtered cooler logging test.");

                // Assert
                Assert.AreEqual(filePath, HardwareAssemblyLog<CoolerHardwareProvider>.Logger.FilePath);

                StringAssert.Contains(File.ReadAllText(filePath), "Cooler logging test.");

                Assert.AreEqual(firstLength, new FileInfo(filePath).Length);
            }
            finally
            {
                HardwareAssemblyLog<CoolerHardwareProvider>.ConfigureFilePath(null);
                HardwareAssemblyLog<CoolerHardwareProvider>.LogLevel = previousLevel;

                File.Delete(filePath);
            }
        }

        #endregion
    }
}
