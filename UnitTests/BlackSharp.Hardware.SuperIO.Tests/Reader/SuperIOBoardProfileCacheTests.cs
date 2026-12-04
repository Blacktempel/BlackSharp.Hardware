// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Driver.Interop.Enums;
using BlackSharp.Driver.Interop.Structures;
using BlackSharp.Driver.Mainboard;
using BlackSharp.Driver.Models;
using BlackSharp.Hardware.SuperIO.Access;
using BlackSharp.Hardware.SuperIO.Identity;
using BlackSharp.Hardware.SuperIO.Models;
using BlackSharp.Hardware.SuperIO.Profiles;
using BlackSharp.Hardware.SuperIO.Provider;
using BlackSharp.Hardware.SuperIO.Reader;

namespace BlackSharp.Hardware.SuperIO.Tests.Reader
{
    /// <summary>
    /// Verifies that profile selection is cached.
    /// </summary>
    [TestClass]
    public sealed class SuperIOBoardProfileCacheTests
    {
        #region Public

        /// <summary>
        /// Verifies profile reuse for the same chip across driver handles.
        /// </summary>
        [TestMethod]
        public void ReadSensors_ReusesProfileButReadsCurrentValues()
        {
            // Arrange
            var provider = new CountingSensorProvider();
            var profile  = new CountingBoardProfile();
            var reader   = CreateReader(provider, profile);

            // Act
            var first  = reader.ReadSensors(CreateChip(0, MainboardChipModel.NuvotonNCT6795D, 1));
            var second = reader.ReadSensors(CreateChip(0, MainboardChipModel.NuvotonNCT6795D, 2));

            // Assert
            Assert.AreEqual(1, profile.SupportsCount);
            Assert.AreEqual(2, profile.ApplyCount);
            Assert.AreEqual(2, provider.ReadCount);
            Assert.AreEqual(1.0, first.Single().Value.Value);
            Assert.AreEqual(2.0, second.Single().Value.Value);
        }

        /// <summary>
        /// Verifies that changing the chip or mainboard invalidates the cached selection.
        /// </summary>
        [TestMethod]
        public void ReadSensors_ReselectsProfileWhenChipOrMainboardChanges()
        {
            // Arrange
            var provider  = new CountingSensorProvider();
            var profile   = new CountingBoardProfile();
            var mainboard = new MainboardIdentity("Test vendor", "Board A");
            var reader    = CreateReader(provider, profile, mainboard);

            // Act
            reader.ReadSensors(CreateChip(0, MainboardChipModel.NuvotonNCT6795D, 1));
            reader.ReadSensors(CreateChip(0, MainboardChipModel.NuvotonNCT6687D, 1));

            mainboard.ProductName = "Board B";

            reader.ReadSensors(CreateChip(0, MainboardChipModel.NuvotonNCT6687D, 1));

            // Assert
            Assert.AreEqual(3, profile.SupportsCount);
            Assert.AreEqual(3, profile.ApplyCount);
            Assert.AreEqual(3, provider.ReadCount);
        }

        /// <summary>
        /// Verifies that distinct chip indexes and changes to the profile catalog receive fresh selections.
        /// </summary>
        [TestMethod]
        public void ReadSensors_SelectsForEachChipAndChangedCatalog()
        {
            // Arrange
            var provider = new CountingSensorProvider();
            var first    = new CountingBoardProfile();
            var second   = new CountingBoardProfile();
            var third    = new CountingBoardProfile();
            var profiles = new ISuperIOBoardProfile[] { first };

            var options  = new SuperIOReaderOptions
            {
                Mainboard     = new MainboardIdentity("Test vendor", "Test board"),
                BoardProfiles = profiles,
            };

            var reader = new SuperIOReader(new EmptyMainboardChipAccess(), new ISuperIOSensorProvider[] { provider }, options);

            // Act
            reader.ReadSensors(CreateChip(0, MainboardChipModel.NuvotonNCT6795D, 1));
            reader.ReadSensors(CreateChip(1, MainboardChipModel.NuvotonNCT6795D, 1));

            profiles[0] = second;

            reader.ReadSensors(CreateChip(0, MainboardChipModel.NuvotonNCT6795D, 1));

            options.BoardProfiles = new ISuperIOBoardProfile[] { third };

            reader.ReadSensors(CreateChip(0, MainboardChipModel.NuvotonNCT6795D, 1));

            // Assert
            Assert.AreEqual(2, first.SupportsCount);
            Assert.AreEqual(1, second.SupportsCount);
            Assert.AreEqual(1, third.SupportsCount);
            Assert.AreEqual(2, first.ApplyCount);
            Assert.AreEqual(1, second.ApplyCount);
            Assert.AreEqual(1, third.ApplyCount);
        }

        #endregion

        #region Private

        /// <summary>
        /// Creates a reader with one tracking provider and one tracking profile.
        /// </summary>
        /// <param name="provider">The sensor provider.</param>
        /// <param name="profile">The board profile.</param>
        /// <param name="mainboard">The optional mainboard identity.</param>
        /// <returns>The configured reader.</returns>
        private static SuperIOReader CreateReader(
            CountingSensorProvider provider,
            CountingBoardProfile profile,
            MainboardIdentity mainboard = null)
        {
            var options = new SuperIOReaderOptions
            {
                Mainboard     = mainboard ?? new MainboardIdentity("Test vendor", "Test board"),
                BoardProfiles = new ISuperIOBoardProfile[] { profile },
            };

            return new SuperIOReader(new EmptyMainboardChipAccess(), new ISuperIOSensorProvider[] { provider }, options);
        }

        /// <summary>
        /// Creates a test chip with a generation-bound driver handle.
        /// </summary>
        /// <param name="index">The chip index.</param>
        /// <param name="model">The chip model.</param>
        /// <param name="handle">The driver handle.</param>
        /// <returns>The test chip.</returns>
        private static MainboardChipDevice CreateChip(uint index, MainboardChipModel model, uint handle)
        {
            var info = new MainboardChipInfo
            {
                Vendor     = MainboardChipVendor.NuvotonWinbond,
                RawChipID  = 0x6795,
                ChipHandle = handle,
            };

            var identity = new MainboardChipIdentity(MainboardChipVendor.NuvotonWinbond, model, "Test vendor", model.ToString());

            return new MainboardChipDevice(index, info, identity);
        }

        #endregion

        #region Nested Types

        /// <summary>
        /// Produces a different reading on each invocation.
        /// </summary>
        private sealed class CountingSensorProvider : ISuperIOSensorProvider
        {
            #region Properties

            /// <summary>
            /// Gets the number of sensor reads.
            /// </summary>
            internal int ReadCount { get; private set; }

            #endregion

            #region Public

            /// <inheritdoc/>
            public bool Supports(MainboardChipDevice chip)
            {
                return true;
            }

            /// <inheritdoc/>
            public IReadOnlyList<MainboardSensorReading> ReadSensors(IMainboardChipAccess access, MainboardChipDevice chip)
            {
                ++ReadCount;

                return new[]
                {
                    MainboardSensorReading.Create(
                        chip,
                        MainboardSensorType.Temperature,
                        "TEST.TEMPERATURE",
                        "Test temperature",
                        0,
                        0,
                        ReadCount,
                        string.Empty),
                };
            }

            #endregion
        }

        /// <summary>
        /// Counts profile compatibility checks and sensor mappings.
        /// </summary>
        private sealed class CountingBoardProfile : ISuperIOBoardProfile
        {
            #region Properties

            /// <inheritdoc/>
            public string Name => "Test profile";

            /// <summary>
            /// Gets the number of compatibility checks.
            /// </summary>
            internal int SupportsCount { get; private set; }

            /// <summary>
            /// Gets the number of sensor mappings.
            /// </summary>
            internal int ApplyCount { get; private set; }

            #endregion

            #region Public

            /// <inheritdoc/>
            public bool Supports(MainboardIdentity mainboard, MainboardChipDevice chip)
            {
                ++SupportsCount;

                return true;
            }

            /// <inheritdoc/>
            public IReadOnlyList<MainboardSensorReading> Apply(
                MainboardIdentity mainboard,
                MainboardChipDevice chip,
                IReadOnlyList<MainboardSensorReading> readings,
                bool includeHiddenSensors = false)
            {
                ++ApplyCount;

                return readings;
            }

            #endregion
        }

        /// <summary>
        /// Supplies no direct register access for reader-only tests.
        /// </summary>
        private sealed class EmptyMainboardChipAccess : IMainboardChipAccess
        {
            #region Public

            /// <inheritdoc/>
            public bool TryGetMainboardChips(out IReadOnlyList<MainboardChipDevice> chips, out DriverIoctlFailure? failure)
            {
                failure = null;
                chips   = Array.Empty<MainboardChipDevice>();

                return true;
            }

            /// <inheritdoc/>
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

                return false;
            }

            /// <inheritdoc/>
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

                return false;
            }

            #endregion
        }

        #endregion
    }
}
