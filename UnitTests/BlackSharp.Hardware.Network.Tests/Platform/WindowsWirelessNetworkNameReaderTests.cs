// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Network.Platform;
using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.Network.Tests.Platform
{
    /// <summary>
    /// Verifies selection and release of WinRT wireless profiles through scripted interface handles.
    /// </summary>
    [TestClass]
    public sealed class WindowsWirelessNetworkNameReaderTests
    {
        #region Fields

        /// <summary>
        /// Identifies the adapter selected by these test fixtures.
        /// </summary>
        private static readonly Guid s_adapterID = new("8aeb1128-5a4d-4a0d-9de3-e25826a152c8");

        /// <summary>
        /// Identifies the interface supplying WLAN profile details.
        /// </summary>
        private static readonly Guid s_profile2ID = new("E2045145-4C9F-400C-9150-7EC7D6E2888A");

        /// <summary>
        /// Identifies the interface supplying status for an asynchronous operation.
        /// </summary>
        private static readonly Guid s_asyncInfoID = new("00000036-0000-0000-C000-000000000046");

        #endregion

        #region Public

        /// <summary>
        /// Verifies that a matching preferred profile supplies the SSID even on an already initialized apartment.
        /// </summary>
        /// <param name="changedApartment">Whether initialization reports an existing apartment.</param>
        [TestMethod]
        [DataRow(false)]
        [DataRow(true)]
        public void MatchingPreferredProfileSuppliesTheWirelessName(bool changedApartment)
        {
            // Arrange
            using var api = new ScriptedProfileApi
            {
                InitializationResult = changedApartment ? unchecked((int)0x80010106) : 0,
            };
            api.Pointers[new SlotKey(1, 7)]   = 10;
            api.Pointers[new SlotKey(10, 11)] = 11;
            api.Identifiers[11]    = s_adapterID;
            AddProfile(api, 10);

            // Act
            var name = WindowsWirelessNetworkNameReader.ReadSSID(s_adapterID, api);

            // Assert
            Assert.AreEqual("Café test", name);
            Assert.AreEqual(!changedApartment, api.Uninitialized);
            CollectionAssert.AreEqual(new[] { 103 }, api.DeletedStrings);
            CollectionAssert.AreEqual(new[] { 11, 102, 101, 10, 1 }, api.ReleasedHandles);
        }

        /// <summary>
        /// Verifies that an IP entry for the requested adapter is used when the preferred profile belongs to another adapter.
        /// </summary>
        [TestMethod]
        public void SecondaryProfileSkipsUnrelatedEntriesAndReturnsTheMatchingNetwork()
        {
            // Arrange
            using var api = new ScriptedProfileApi();
            api.Pointers[new SlotKey(1, 7)]   = 10;
            api.Pointers[new SlotKey(10, 11)] = 11;
            api.Identifiers[11]    = Guid.Empty;
            AddSecondaryAdapter(api);
            api.Numbers[new SlotKey(41, 7)]  = 1;
            api.Pointers[new SlotKey(40, 8)] = 50;
            AddProfile(api, 50);

            // Act
            var name = WindowsWirelessNetworkNameReader.ReadSSID(s_adapterID, api);

            // Assert
            Assert.AreEqual("Café test", name);
            Assert.IsTrue(api.Uninitialized);
            CollectionAssert.AreEquivalent(new[] { 103 }, api.DeletedStrings);
            CollectionAssert.AreEquivalent(new[] { 1, 10, 11, 20, 21, 31, 32, 33, 40, 41, 50, 101, 102 }, api.ReleasedHandles);
        }

        /// <summary>
        /// Verifies that the reader releases a failed or stalled operation and returns no network name.
        /// </summary>
        /// <param name="stalled">Whether the operation remains in progress until cancelled.</param>
        [TestMethod]
        [DataRow(false)]
        [DataRow(true)]
        public void UnavailableSecondaryProfileReleasesItsOperation(bool stalled)
        {
            // Arrange
            using var api = new ScriptedProfileApi();
            AddSecondaryAdapter(api);
            api.Numbers[new SlotKey(41, 7)] = stalled ? 0U : 3U;

            // Act
            var name = WindowsWirelessNetworkNameReader.ReadSSID(s_adapterID, api);

            // Assert
            Assert.AreEqual(string.Empty, name);
            Assert.IsTrue(api.Uninitialized);
            CollectionAssert.AreEqual(stalled ? new[] { new SlotKey(41, 9) } : Array.Empty<SlotKey>(), api.Invocations);
            CollectionAssert.AreEquivalent(new[] { 1, 20, 21, 31, 32, 33, 40, 41 }, api.ReleasedHandles);
            Assert.IsEmpty(api.DeletedStrings);
        }

        /// <summary>
        /// Verifies that activation is skipped after an unusable Windows Runtime initialization result.
        /// </summary>
        [TestMethod]
        public void FailedInitializationDoesNotActivateAProfileFactory()
        {
            // Arrange
            using var api = new ScriptedProfileApi { InitializationResult = -1 };

            // Act
            var name = WindowsWirelessNetworkNameReader.ReadSSID(s_adapterID, api);

            // Assert
            Assert.AreEqual(string.Empty, name);
            Assert.IsFalse(api.FactoryRequested);
            Assert.IsFalse(api.Uninitialized);
            Assert.IsEmpty(api.ReleasedHandles);
        }

        #endregion

        #region Private

        /// <summary>
        /// Registers a profile that exposes a WLAN details interface.
        /// </summary>
        /// <param name="api">The scripted Windows Runtime API.</param>
        /// <param name="profile">The profile handle associated with the details.</param>
        private static void AddProfile(ScriptedProfileApi api, int profile)
        {
            api.Interfaces[new InterfaceKey(profile, s_profile2ID)] = 101;
            api.Pointers[new SlotKey(101, 9)]                       = 102;
            api.Pointers[new SlotKey(102, 6)]                       = 103;
        }

        /// <summary>
        /// Registers one incomplete host and one host attached to the requested adapter.
        /// </summary>
        /// <param name="api">The scripted Windows Runtime API.</param>
        private static void AddSecondaryAdapter(ScriptedProfileApi api)
        {
            api.Pointers[new SlotKey(1, 9)]                     = 20;
            api.Numbers[new SlotKey(20, 7)]                     = 2;
            api.Entries[new EntryKey(20, 0U)]                   = 21;
            api.Entries[new EntryKey(20, 1U)]                   = 31;
            api.Pointers[new SlotKey(31, 6)]                    = 32;
            api.Pointers[new SlotKey(32, 6)]                    = 33;
            api.Identifiers[33                 ]                = s_adapterID;
            api.Pointers[new SlotKey(33, 11)]                   = 40;
            api.Interfaces[new InterfaceKey(40, s_asyncInfoID)] = 41;
        }

        #endregion

        #region Nested Types

        /// <summary>
        /// Identifies a scripted call by its interface handle and slot.
        /// </summary>
        private readonly record struct SlotKey
        {
            #region Constructor

            /// <summary>
            /// Initializes a value that identifies a scripted call by its interface handle and slot.
            /// </summary>
            /// <param name="instance">The synthetic interface handle.</param>
            /// <param name="slot">The virtual table slot.</param>
            public SlotKey(int instance, int slot)
            {
                Instance = instance;
                Slot     = slot;
            }

            #endregion

            #region Properties

            /// <summary>
            /// Gets the synthetic interface handle.
            /// </summary>
            public int Instance { get; }

            /// <summary>
            /// Gets the virtual table slot.
            /// </summary>
            public int Slot { get; }

            #endregion
        }

        /// <summary>
        /// Identifies an entry in a scripted collection.
        /// </summary>
        private readonly record struct EntryKey
        {
            #region Constructor

            /// <summary>
            /// Initializes a value that identifies an entry in a scripted collection.
            /// </summary>
            /// <param name="instance">The synthetic collection handle.</param>
            /// <param name="index">The zero-based entry index.</param>
            public EntryKey(int instance, uint index)
            {
                Instance = instance;
                Index    = index;
            }

            #endregion

            #region Properties

            /// <summary>
            /// Gets the synthetic collection handle.
            /// </summary>
            public int Instance { get; }

            /// <summary>
            /// Gets the zero-based entry index.
            /// </summary>
            public uint Index { get; }

            #endregion
        }

        /// <summary>
        /// Identifies an interface query on a scripted object.
        /// </summary>
        private readonly record struct InterfaceKey
        {
            #region Constructor

            /// <summary>
            /// Initializes a value that identifies an interface query on a scripted object.
            /// </summary>
            /// <param name="instance">The synthetic object handle.</param>
            /// <param name="interfaceID">The requested interface identifier.</param>
            public InterfaceKey(int instance, Guid interfaceID)
            {
                Instance    = instance;
                InterfaceID = interfaceID;
            }

            #endregion

            #region Properties

            /// <summary>
            /// Gets the synthetic object handle.
            /// </summary>
            public int Instance { get; }

            /// <summary>
            /// Gets the requested interface identifier.
            /// </summary>
            public Guid InterfaceID { get; }

            #endregion
        }

        /// <summary>
        /// Supplies scripted WinRT handles and property values.
        /// </summary>
        private sealed class ScriptedProfileApi : IWindowsWirelessNetworkNameApi, IDisposable
        {
            #region Fields

            /// <summary>
            /// Stores synthetic UTF-16 data returned for the WLAN name.
            /// </summary>
            private readonly IntPtr _stringBuffer = Marshal.StringToHGlobalUni("Café test");

            #endregion

            #region Properties

            /// <summary>
            /// Gets or sets the HRESULT returned when initializing.
            /// </summary>
            public int InitializationResult { get; set; }

            /// <summary>
            /// Gets whether factory activation was requested.
            /// </summary>
            public bool FactoryRequested { get; private set; }

            /// <summary>
            /// Gets whether apartment initialization was balanced.
            /// </summary>
            public bool Uninitialized { get; private set; }

            /// <summary>
            /// Gets the properties that return interface pointers or string handles.
            /// </summary>
            public Dictionary<SlotKey, int> Pointers { get; } = new();

            /// <summary>
            /// Gets the unsigned properties queried on collection and asynchronous interfaces.
            /// </summary>
            public Dictionary<SlotKey, uint> Numbers { get; } = new();

            /// <summary>
            /// Gets the device identifiers associated with adapter handles.
            /// </summary>
            public Dictionary<int, Guid> Identifiers { get; } = new();

            /// <summary>
            /// Gets the child handles returned by indexed collection access.
            /// </summary>
            public Dictionary<EntryKey, int> Entries { get; } = new();

            /// <summary>
            /// Gets the interface handles returned by interface queries.
            /// </summary>
            public Dictionary<InterfaceKey, int> Interfaces { get; } = new();

            /// <summary>
            /// Gets the recorded calls to argument-free methods.
            /// </summary>
            public List<SlotKey> Invocations { get; } = new();

            /// <summary>
            /// Gets the released interface handles in release order.
            /// </summary>
            public List<int> ReleasedHandles { get; } = new();

            /// <summary>
            /// Gets the released string handles in release order.
            /// </summary>
            public List<int> DeletedStrings { get; } = new();

            #endregion

            #region Public

            /// <inheritdoc/>
            public int Initialize(uint apartmentType)
            {
                return InitializationResult;
            }

            /// <inheritdoc/>
            public void Uninitialize()
            {
                Uninitialized = true;
            }

            /// <inheritdoc/>
            public bool TryGetFactory(string className, Guid interfaceID, out IntPtr factory)
            {
                FactoryRequested = true;
                Assert.AreEqual("Windows.Networking.Connectivity.NetworkInformation", className);
                Assert.AreEqual(new Guid("5074F851-950D-4165-9C15-365619481EEA"), interfaceID);

                factory = new IntPtr(1);

                return true;
            }

            /// <inheritdoc/>
            public bool TryReadPointer(IntPtr instance, int slot, out IntPtr value)
            {
                var found = Pointers.TryGetValue(new SlotKey(instance.ToInt32(), slot), out var handle);
                value = new IntPtr(handle);

                return found;
            }

            /// <inheritdoc/>
            public bool TryReadUInt32(IntPtr instance, int slot, out uint value)
            {
                return Numbers.TryGetValue(new SlotKey(instance.ToInt32(), slot), out value);
            }

            /// <inheritdoc/>
            public bool TryReadGuid(IntPtr instance, int slot, out Guid value)
            {
                Assert.AreEqual(10, slot);

                return Identifiers.TryGetValue(instance.ToInt32(), out value);
            }

            /// <inheritdoc/>
            public bool TryReadAt(IntPtr instance, int slot, uint index, out IntPtr value)
            {
                Assert.AreEqual(6, slot);

                var found = Entries.TryGetValue(new EntryKey(instance.ToInt32(), index), out var handle);
                value = new IntPtr(handle);

                return found;
            }

            /// <inheritdoc/>
            public bool TryQueryInterface(IntPtr instance, Guid interfaceID, out IntPtr value)
            {
                var found = Interfaces.TryGetValue(new InterfaceKey(instance.ToInt32(), interfaceID), out var handle);
                value = new IntPtr(handle);

                return found;
            }

            /// <inheritdoc/>
            public void Invoke(IntPtr instance, int slot)
            {
                Invocations.Add(new SlotKey(instance.ToInt32(), slot));
            }

            /// <inheritdoc/>
            public IntPtr GetStringBuffer(IntPtr value, out uint length)
            {
                Assert.AreEqual(new IntPtr(103), value);
                length = 9;

                return _stringBuffer;
            }

            /// <inheritdoc/>
            public void DeleteString(IntPtr value)
            {
                DeletedStrings.Add(value.ToInt32());
            }

            /// <inheritdoc/>
            public void Release(IntPtr instance)
            {
                ReleasedHandles.Add(instance.ToInt32());
            }

            /// <inheritdoc/>
            public void Dispose()
            {
                Marshal.FreeHGlobal(_stringBuffer);
            }

            #endregion
        }

        #endregion
    }
}
