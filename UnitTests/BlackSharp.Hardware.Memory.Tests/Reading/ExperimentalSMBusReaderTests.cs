// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Driver.Models;
using BlackSharp.Hardware.Memory.Access;
using BlackSharp.Hardware.Memory.Enums;
using BlackSharp.Hardware.Memory.Models;
using BlackSharp.Hardware.Memory.Reading;

namespace BlackSharp.Hardware.Memory.Tests.Reading
{
    /// <summary>
    /// Verifies that unverified SMBus controllers are probed only after an explicit opt-in.
    /// </summary>
    [TestClass]
    public sealed class ExperimentalSMBusReaderTests
    {
        #region Public

        /// <summary>
        /// Ensures the default reader never activates or reads experimental controllers.
        /// </summary>
        [TestMethod]
        public void UnknownControllersRemainUntouchedByDefault()
        {
            var access = new RecordingAccess();
            var reader = new MemoryReader(access, new MemoryReaderOptions { MaximumSlotCount = 1 });

            reader.DiscoverModuleLocations();

            Assert.AreEqual(0, access.ActivationCount);

            CollectionAssert.AreEquivalent(new uint[] { 0 }, access.ReadControllerIndices.Distinct().ToArray());
        }

        /// <summary>
        /// Ensures opt-in probes every experimental controller even when a verified controller exists.
        /// </summary>
        [TestMethod]
        public void OptInProbesEveryUnknownControllerAndActivatesOnlyOnce()
        {
            var access = new RecordingAccess();
            var reader = new MemoryReader(access, new MemoryReaderOptions { MaximumSlotCount = 1 }, true);

            reader.DiscoverModuleLocations();
            reader.DiscoverModuleLocations();

            Assert.AreEqual(1, access.ActivationCount);

            CollectionAssert.AreEquivalent(new uint[] { 0, 1, 2 }, access.ReadControllerIndices.Distinct().ToArray());
        }

        #endregion

        #region Nested Types

        /// <summary>
        /// Records discovery reads.
        /// </summary>
        private sealed class RecordingAccess : IMemorySMBusAccess, IMemoryExperimentalSMBusAccess
        {
            #region Properties

            /// <summary>
            /// Gets the number of activation requests.
            /// </summary>
            public int ActivationCount { get; private set; }

            /// <summary>
            /// Gets the controller indices that received a read attempt.
            /// </summary>
            public List<uint> ReadControllerIndices { get; } = new();

            #endregion

            #region Public

            /// <inheritdoc/>
            public bool TryActivateExperimentalControllers(out DriverIoctlFailure? failure)
            {
                failure = null;

                ++ActivationCount;

                return true;
            }

            /// <inheritdoc/>
            public MemoryType GetSystemMemoryType()
            {
                return MemoryType.DDR3;
            }

            /// <inheritdoc/>
            public bool TryGetSMBusControllers(out IReadOnlyList<MemorySMBusController> controllers, out DriverIoctlFailure? failure)
            {
                failure = null;

                controllers = new[]
                {
                    new MemorySMBusController { Index = 0, Type = MemorySMBusControllerType.IntelI801, IsEnabled = true },
                    new MemorySMBusController { Index = 1, Type = MemorySMBusControllerType.IntelI801, IsEnabled = true, IsExperimental = true },
                    new MemorySMBusController { Index = 2, Type = MemorySMBusControllerType.AmdPiix4 , IsEnabled = true, IsExperimental = true },
                };

                return true;
            }

            /// <inheritdoc/>
            public bool TryReadSMBus(
                uint controllerIndex,
                ushort address,
                ushort command,
                ushort length,
                MemorySMBusAccessKind accessKind,
                MemorySMBusTransferFlags flags,
                out byte[] data,
                out MemoryAccessError error)
            {
                ReadControllerIndices.Add(controllerIndex);

                data  = Array.Empty<byte>();
                error = MemoryAccessError.None;

                return false;
            }

            #endregion
        }

        #endregion
    }
}
