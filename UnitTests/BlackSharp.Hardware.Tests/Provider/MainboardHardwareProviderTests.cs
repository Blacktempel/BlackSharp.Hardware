// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Driver.Interop.Enums;
using BlackSharp.Driver.Interop.Structures;
using BlackSharp.Driver.Mainboard;
using BlackSharp.Driver.Models;
using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Abstractions.Logging;
using BlackSharp.Hardware.EmbeddedController.Reader;
using BlackSharp.Hardware.Provider;
using BlackSharp.Hardware.SuperIO.Access;
using BlackSharp.Hardware.SuperIO.Identity;
using BlackSharp.Hardware.SuperIO.Reader;

namespace BlackSharp.Hardware.Tests.Provider
{
    /// <summary>
    /// Verifies mainboard provider orchestration using simulated device access.
    /// </summary>
    [TestClass]
    public sealed class MainboardHardwareProviderTests
    {
        #region Public

        /// <summary>
        /// Verifies constructor validation and empty Windows/Linux discovery paths.
        /// </summary>
        [TestMethod]
        public void ProviderHandlesEmptyDriverAndLinuxSources()
        {
            // Arrange
            var options = new MainboardHardwareProviderOptions
            {
                IncludeEmbeddedController = true,
                IncludeSuperIO            = true,
                LinuxHwmonPath            = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N")),
                MainboardIdentityProvider = NullMainboardIdentityProvider.Instance,
            };
            var access = new EmptyMainboardChipAccess();

            // Act and assert
            Assert.ThrowsExactly<ArgumentNullException>(() => new MainboardHardwareProvider((MainboardHardwareProviderOptions)null));
            Assert.ThrowsExactly<ArgumentNullException>(() => new MainboardHardwareProvider((IMainboardChipAccess)null, options));
            Assert.ThrowsExactly<ArgumentNullException>(() => new MainboardHardwareProvider(access, null));

            var driverlessProvider = new MainboardHardwareProvider(options);
            var accessProvider     = new MainboardHardwareProvider(access, options);

            Assert.AreEqual(0, driverlessProvider.DiscoverHardware().Count                           );
            Assert.AreEqual(0, driverlessProvider.DiscoverLinuxHardware().Count                      );
            Assert.AreEqual(0, driverlessProvider.DiscoverLinuxHardware(options.LinuxHwmonPath).Count);

            Assert.AreEqual(0, accessProvider.DiscoverHardware().Count);

            options.IncludeSuperIO = false;

            var noSuperIOProvider = new MainboardHardwareProvider(access, options);

            Assert.AreEqual(0, noSuperIOProvider.DiscoverHardware().Count);

            var unsupportedChip = new MainboardChipDevice(
                0,
                new MainboardChipInfo(),
                new MainboardChipIdentity(
                    MainboardChipVendor.Unknown,
                    MainboardChipModel.Unknown,
                    "Unknown",
                    "Unknown"));
            var unsupportedProvider = new MainboardHardwareProvider(
                new EmptyMainboardChipAccess(unsupportedChip),
                new MainboardHardwareProviderOptions
                {
                    IncludeEmbeddedController = true,
                    IncludeSuperIO            = true,
                    LinuxHwmonPath            = options.LinuxHwmonPath,
                    MainboardIdentityProvider = NullMainboardIdentityProvider.Instance,
                });

            Assert.AreEqual(0, unsupportedProvider.DiscoverHardware().Count);
        }

        /// <summary>
        /// Verifies that the enabled chip categories produce the corresponding hardware type.
        /// </summary>
        /// <param name="includeEmbeddedController">Whether EC discovery is enabled.</param>
        /// <param name="includeSuperIO">Whether Super I/O discovery is enabled.</param>
        [TestMethod]
        [DataRow(true, true)]
        [DataRow(false, true)]
        [DataRow(true, false)]
        [DataRow(false, false)]
        public void RegisterDiscoveryHonorsTheEnabledHardwareCategories(bool includeEmbeddedController, bool includeSuperIO)
        {
            // Arrange
            var ecChip = new MainboardChipDevice(
                0,
                new MainboardChipInfo(),
                new MainboardChipIdentity(
                    MainboardChipVendor.AsusEmbeddedController, MainboardChipModel.AsusAS99127, "ASUS", "AS99127"));

            var superIOChip = new MainboardChipDevice(
                1,
                new MainboardChipInfo(),
                new MainboardChipIdentity(
                    MainboardChipVendor.NuvotonWinbond, MainboardChipModel.NuvotonNCT6795D, "Nuvoton", "NCT6795D"));

            var provider = new MainboardHardwareProvider(
                new EmptyMainboardChipAccess(ecChip, superIOChip),
                new MainboardHardwareProviderOptions
                {
                    IncludeEmbeddedController = includeEmbeddedController,
                    IncludeSuperIO            = includeSuperIO,
                    MainboardIdentityProvider = NullMainboardIdentityProvider.Instance,
                    LinuxHwmonPath            = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N")),
                });

            // Act
            var hardware = provider.DiscoverHardware();

            // Assert
            Assert.AreEqual(includeEmbeddedController ? 1 : 0, hardware.Count(item => item.HardwareType == HardwareType.EmbeddedController));
            Assert.AreEqual(includeSuperIO ? 1 : 0, hardware.Count(item => item.HardwareType == HardwareType.SuperIO));
            Assert.HasCount((includeEmbeddedController ? 1 : 0) + (includeSuperIO ? 1 : 0), hardware);
        }

        /// <summary>
        /// Verifies that aggregate mainboard discovery configures each participating assembly's log file.
        /// </summary>
        [TestMethod]
        [DoNotParallelize]
        public void MainboardOptionsConfigureChildAssemblyLogFiles()
        {
            // Arrange
            var mainboardPath          = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".log");
            var embeddedControllerPath = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".log");
            var superIOPath            = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".log");

            var options = new MainboardHardwareProviderOptions
            {
                IncludeEmbeddedController     = true,
                IncludeSuperIO                = true,
                LogFilePath                   = mainboardPath,
                EmbeddedControllerLogFilePath = embeddedControllerPath,
                SuperIOLogFilePath            = superIOPath,
            };

            try
            {
                // Act
                _ = new MainboardHardwareProvider(options);

                // Assert
                Assert.AreEqual(mainboardPath         , HardwareAssemblyLog<MainboardHardwareProvider>.Logger.FilePath);
                Assert.AreEqual(embeddedControllerPath, HardwareAssemblyLog<EmbeddedControllerReader >.Logger.FilePath);
                Assert.AreEqual(superIOPath           , HardwareAssemblyLog<SuperIOReader            >.Logger.FilePath);
            }
            finally
            {
                HardwareAssemblyLog<MainboardHardwareProvider>.ConfigureFilePath(null);
                HardwareAssemblyLog<EmbeddedControllerReader >.ConfigureFilePath(null);
                HardwareAssemblyLog<SuperIOReader            >.ConfigureFilePath(null);
            }
        }

        #endregion

        #region Nested Types

        /// <summary>
        /// Provides an empty mainboard register source.
        /// </summary>
        sealed class EmptyMainboardChipAccess : IMainboardChipAccess
        {
            #region Constructor

            public EmptyMainboardChipAccess(params MainboardChipDevice[] chips)
            {
                _chips = chips ?? Array.Empty<MainboardChipDevice>();
            }

            #endregion

            #region Fields

            readonly IReadOnlyList<MainboardChipDevice> _chips;

            #endregion

            #region Public

            public bool TryGetMainboardChips(out IReadOnlyList<MainboardChipDevice> chips, out DriverIoctlFailure? failure)
            {
                failure = null;
                chips   = _chips;

                return true;
            }

            public bool TryReadRegister(
                uint chipIndex,
                MainboardChipRegisterSpace space,
                byte registerIndex,
                byte bank,
                MainboardChipRegisterAccessFlags flags,
                out byte value,
                out DriverIoctlFailure? failure)
            {
                failure = null;
                value   = 0;

                return true;
            }

            public bool TryWriteRegister(
                uint chipIndex,
                MainboardChipRegisterSpace space,
                byte registerIndex,
                byte value,
                byte bank,
                MainboardChipRegisterAccessFlags flags,
                out DriverIoctlFailure? failure)
            {
                failure = null;

                return true;
            }

            #endregion
        }

        #endregion
    }
}
