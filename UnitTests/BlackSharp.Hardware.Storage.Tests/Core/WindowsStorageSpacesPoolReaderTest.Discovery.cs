// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Interop.Windows;
using BlackSharp.Hardware.Storage.Core;
using BlackSharp.Hardware.Storage.Devices;
using BlackSharp.Hardware.Storage.StorageSpaces;
using Microsoft.Win32.SafeHandles;
using OS = BlackSharp.Core.Platform.OperatingSystem;

namespace BlackSharp.Hardware.Storage.Tests.Core
{
    public partial class WindowsStorageSpacesPoolReaderTest
    {
        #region Public

        /// <summary>
        /// Verifies that discovery keeps valid, non-primordial pools and resolves their members.
        /// The reported repair progress comes from the largest valid task.
        /// </summary>
        [TestMethod]
        public void Enumerate_RetainsConcretePoolsAndResolvesMembersAndRepairProgress()
        {
            RequireWindows();

            // Arrange
            var poolID       = Guid.NewGuid();
            var invalidID    = Guid.NewGuid();
            var primordialID = Guid.NewGuid();
            var memberID     = Guid.NewGuid();
            var duplicateID  = Guid.NewGuid();
            var missingID    = Guid.NewGuid();
            var spaceID      = Guid.NewGuid();
            var invalidSpace = Guid.NewGuid();
            var singleTaskID = Guid.NewGuid();
            var fullTaskID   = Guid.NewGuid();
            var invalidTask  = Guid.NewGuid();

            var member  = new StorageDevice { SerialNumber = " SN 42 " };
            var fixture = new SpaceportFixture();
            fixture.Expect(0xE70004, new byte[4], CreateList(invalidID, primordialID, poolID));
            fixture.Expect(0xE70008, CreateSizedRequest(0x28, invalidID), new byte[4]);
            fixture.Expect(0xE70008, CreateSizedRequest(0x28, primordialID), CreatePool(primordialID, true));
            fixture.Expect(0xE70008, CreateSizedRequest(0x28, poolID), CreatePool(poolID, false));
            fixture.Expect(0xE70404, CreateSizedRequest(0x40, poolID), CreateList(memberID, duplicateID, missingID));
            fixture.Expect(0xE70408, CreateSizedRequest(0x28, poolID, memberID), CreateDiskInfo(poolID, memberID, 0xC60, new DiskInfoString(0xA3C, 0xC30, "SN42")));
            fixture.Expect(0xE70408, CreateSizedRequest(0x28, poolID, duplicateID), CreateDiskInfo(poolID, duplicateID, 0xC60, new DiskInfoString(0xA3C, 0xC30, "SN42")));
            fixture.Expect(0xE70408, CreateSizedRequest(0x28, poolID, missingID), null, Win32ErrorCodes.NoSuchDevice);

            var listRequest = CreateSizedRequest(0x44, poolID);
            listRequest[0x14] = 1;
            listRequest[0x15] = 2;

            fixture.Expect(0xE70804, listRequest, CreateList(spaceID, invalidSpace));

            // Supply a complete header whose extent table does not fit in the enumeration buffer.
            var spaceHeader = CreateSpaceInfo(poolID, spaceID, 2, 3);
            PutUInt32(spaceHeader, 4, (uint)spaceHeader.Length + 512);

            fixture.Expect(0xE70808, CreateSizedRequest(0x28, poolID, spaceID), spaceHeader, Win32ErrorCodes.MoreData);
            fixture.Expect(0xE70C04, CreateTaskRequest(poolID, spaceID), CreateList(singleTaskID, invalidTask, fullTaskID));
            fixture.Expect(0xE70C08, CreateTaskRequest(poolID, singleTaskID), CreateTask(poolID, singleTaskID, 500, 1000));
            fixture.Expect(0xE70C08, CreateTaskRequest(poolID, invalidTask), new byte[4]);
            fixture.Expect(0xE70C08, CreateTaskRequest(poolID, fullTaskID), CreateTask(poolID, fullTaskID, 1500, 2000));
            fixture.Expect(0xE70808, CreateSizedRequest(0x28, poolID, invalidSpace), null, Win32ErrorCodes.NoSuchDevice);

            // Act
            var pools = WindowsStorageSpacesPoolReader.Enumerate(new[] { member }, fixture.IoControl);

            // Assert
            fixture.AssertComplete();

            var pool = pools.Single();
            Assert.AreEqual(poolID, pool.ID);
            Assert.AreEqual("Fixture Pool", pool.Name);
            Assert.IsTrue(pool.MemberInformationAvailable);
            Assert.IsTrue(pool.SpaceInformationAvailable);
            CollectionAssert.AreEqual(new[] { memberID, duplicateID, missingID }, pool.MemberDiskIDs.ToArray());
            Assert.AreSame(member, pool.Members.Single());

            var space = pool.Spaces.Single();
            Assert.AreEqual(spaceID, space.ID);
            Assert.AreEqual(StorageSpacesHealthStatus.Warning, space.HealthStatus);
            Assert.AreEqual(1500ul, space.RepairProgress.ProcessedBytes);
            Assert.AreEqual(2000ul, space.RepairProgress.TotalBytes);
            Assert.AreEqual(75.0, space.RepairProgress.PercentComplete);
        }

        /// <summary>
        /// Verifies explicit extent reads resize for a complete header and map only uniquely resolved disks.
        /// </summary>
        [TestMethod]
        public void ReadSpaceExtents_RetriesWithRequiredSizeAndMapsKnownDisks()
        {
            RequireWindows();

            // Arrange
            var poolID  = Guid.NewGuid();
            var spaceID = Guid.NewGuid();
            var diskID  = Guid.NewGuid();
            var aliasID = Guid.NewGuid();
            var absent  = Guid.NewGuid();
            var disk    = new StorageDevice { SerialNumber = "fixture" };
            var pool    = new StoragePool(poolID, "Pool", string.Empty, false, 3, 3, 0, 0);
            pool.SetMembers(new List<Guid> { diskID, aliasID, absent }, new List<StorageDevice> { disk },
                new Dictionary<Guid, StorageDevice> { [diskID] = disk, [aliasID] = disk });

            var header = CreateSpaceInfo(poolID, spaceID, 3);
            Assert.IsTrue(WindowsStorageSpacesPoolReader.TryParseSpaceInfo(header, header.Length, poolID, spaceID, out var space));

            var table = new byte[0xB48 + 4 * 0x90];
            header.CopyTo(table, 0);
            PutUInt32(table, 4, (uint)table.Length);
            PutUInt32(table, 0xB30, 4);
            PutGuid(table, 0xB48 + 0x64, diskID);
            PutGuid(table, 0xB48 + 0x90 + 0x64, diskID);
            PutGuid(table, 0xB48 + 0x120 + 0x64, aliasID);
            PutGuid(table, 0xB48 + 0x1B0 + 0x64, absent);

            var fixture = new SpaceportFixture();
            var request = CreateSizedRequest(0x28, poolID, spaceID);
            fixture.Expect(0xE70808, request, table.Take(header.Length).ToArray(), Win32ErrorCodes.MoreData, header.Length);
            fixture.Expect(0xE70808, request, table, 0, table.Length);

            // Act
            var succeeded = WindowsStorageSpacesPoolReader.TryReadSpaceExtents(pool, space, fixture.IoControl, table.Length, out var extents);

            // Assert
            fixture.AssertComplete();
            Assert.IsTrue(succeeded);
            Assert.AreEqual(4u, extents.ExtentCount);
            CollectionAssert.AreEquivalent(new[] { diskID, aliasID, absent }, extents.DiskIDs.ToArray());
            Assert.AreSame(disk, extents.Disks.Single());
        }

        /// <summary>
        /// Verifies that unrelated or oversized extent headers terminate the read after the first request.
        /// </summary>
        /// <param name="wrongSpace">Whether the response describes a different space.</param>
        /// <param name="exceedsLimit">Whether the advertised response exceeds the limit.</param>
        [TestMethod]
        [DataRow(true, false)]
        [DataRow(false, true)]
        public void ReadSpaceExtents_RejectsUnsafeResize(bool wrongSpace, bool exceedsLimit)
        {
            RequireWindows();

            // Arrange
            const int limit = 0x1200;
            var poolID = Guid.NewGuid();
            var spaceID = Guid.NewGuid();
            var pool = new StoragePool(poolID, "Pool", string.Empty, false, 3, 3, 0, 0);
            var header = CreateSpaceInfo(poolID, spaceID, 3);
            Assert.IsTrue(WindowsStorageSpacesPoolReader.TryParseSpaceInfo(header, header.Length, poolID, spaceID, out var space));

            PutUInt32(header, 4, exceedsLimit ? limit + 1u : limit);

            if (wrongSpace)
            {
                PutGuid(header, 0x18, Guid.NewGuid());
            }

            var fixture = new SpaceportFixture();
            fixture.Expect(0xE70808, CreateSizedRequest(0x28, poolID, spaceID), header, Win32ErrorCodes.MoreData, header.Length);

            // Act
            var succeeded = WindowsStorageSpacesPoolReader.TryReadSpaceExtents(pool, space, fixture.IoControl, limit, out var extents);

            // Assert
            fixture.AssertComplete();
            Assert.IsFalse(succeeded);
            Assert.IsNull(extents);
        }

        #endregion

        #region Private

        /// <summary>
        /// Skips fixture scenarios behind the production reader's Windows platform check.
        /// </summary>
        private static void RequireWindows()
        {
            if (!OS.IsWindows())
            {
                Assert.Inconclusive("The Spaceport reader is enabled only on Windows.");
            }
        }

        /// <summary>
        /// Creates a fixed pool response with the selected primordial flag.
        /// </summary>
        /// <param name="id">The pool identifier.</param>
        /// <param name="primordial">Whether Windows reports a primordial pool.</param>
        /// <returns>The encoded pool response.</returns>
        private static byte[] CreatePool(Guid id, bool primordial)
        {
            var buffer = new byte[0xB10];
            PutUInt32(buffer, 0, 0xB10);
            PutUInt32(buffer, 4, 0xB10);
            PutGuid(buffer, 8, id);
            PutText(buffer, 0x18, "Fixture Pool");
            buffer[0xA18] = primordial ? (byte)1 : (byte)0;
            PutUInt32(buffer, 0xA20, 3);
            PutUInt32(buffer, 0xA24, 3);
            return buffer;
        }

        /// <summary>
        /// Creates a returned count followed by the corresponding identifiers.
        /// </summary>
        /// <param name="ids">The identifiers in returned order.</param>
        /// <returns>The encoded GUID list.</returns>
        private static byte[] CreateList(params Guid[] ids)
        {
            var buffer = new byte[sizeof(uint) + ids.Length * 16];
            PutUInt32(buffer, 0, (uint)ids.Length);

            // Encode each identifier directly after the count field.
            for (int i = 0; i < ids.Length; ++i)
            {
                PutGuid(buffer, sizeof(uint) + i * 16, ids[i]);
            }

            return buffer;
        }

        /// <summary>
        /// Creates a running repair-task response.
        /// </summary>
        /// <param name="poolID">The affected pool identifier.</param>
        /// <param name="taskID">The repair-task identifier.</param>
        /// <param name="processed">The repaired byte count.</param>
        /// <param name="total">The repair byte count.</param>
        /// <returns>The encoded repair-task response.</returns>
        private static byte[] CreateTask(Guid poolID, Guid taskID, ulong processed, ulong total)
        {
            var buffer = new byte[0x270];
            PutUInt32(buffer, 0, 0x270);
            PutUInt32(buffer, 4, 0x270);
            PutGuid(buffer, 8, poolID);
            PutGuid(buffer, 0x18, taskID);
            PutUInt32(buffer, 0x23C, 5);
            PutUInt32(buffer, 0x240, 2);
            PutUInt32(buffer, 0x248, (uint)(processed * 100 / total));
            PutUInt64(buffer, 0x250, processed);
            PutUInt64(buffer, 0x258, total);
            return buffer;
        }

        /// <summary>
        /// Creates the expected size-prefixed fixture request.
        /// </summary>
        /// <param name="length">The expected input buffer length.</param>
        /// <param name="poolID">The selected pool identifier.</param>
        /// <param name="memberID">The optional selected disk or space identifier.</param>
        /// <returns>The expected IOCTL input.</returns>
        private static byte[] CreateSizedRequest(int length, Guid poolID, Guid? memberID = null)
        {
            var buffer = new byte[length];
            PutUInt32(buffer, 0, (uint)length);
            PutGuid(buffer, 4, poolID);

            if (memberID.HasValue)
            {
                PutGuid(buffer, 20, memberID.Value);
            }

            return buffer;
        }

        /// <summary>
        /// Creates the expected input for a task list or task detail query.
        /// </summary>
        /// <param name="poolID">The selected pool identifier.</param>
        /// <param name="selector">The space or task identifier.</param>
        /// <returns>The expected IOCTL input.</returns>
        private static byte[] CreateTaskRequest(Guid poolID, Guid selector)
        {
            var buffer = new byte[32];
            PutGuid(buffer, 0, poolID);
            PutGuid(buffer, 16, selector);
            return buffer;
        }

        #endregion

        #region Nested Types

        /// <summary>
        /// Holds the requests and responses for a simulated Spaceport handle.
        /// </summary>
        private sealed class SpaceportFixture
        {
            #region Constructor

            /// <summary>
            /// Configures the fake control to use the scripted replies.
            /// </summary>
            public SpaceportFixture()
            {
                IoControl = new StorageProbeTestIoControl
                {
                    OpenDeviceHandler = _ => _handle,
                    RawIoControlHandler = Exchange,
                };
            }

            #endregion

            #region Fields

            /// <summary>
            /// Stores the non-owning sentinel handle returned to the reader.
            /// </summary>
            private readonly SafeFileHandle _handle = new(new IntPtr(1), false);

            /// <summary>
            /// Stores each remaining request and its simulated reply.
            /// </summary>
            private readonly Queue<SpaceportExchange> _steps = new();

            #endregion

            #region Properties

            /// <summary>
            /// Gets the storage control that supplies the fixture responses.
            /// </summary>
            public StorageProbeTestIoControl IoControl { get; }

            #endregion

            #region Public

            /// <summary>
            /// Queues one expected request and response.
            /// </summary>
            /// <param name="code">The expected IOCTL code.</param>
            /// <param name="input">The expected request bytes.</param>
            /// <param name="output">The bytes to return, or null for an empty response.</param>
            /// <param name="error">The native failure code, or zero for success.</param>
            /// <param name="capacity">The expected output capacity, or null to accept any sufficient buffer.</param>
            public void Expect(uint code, byte[] input, byte[] output, int error = 0, int? capacity = null)
            {
                _steps.Enqueue(new SpaceportExchange
                {
                    Code     = code,
                    Input    = input,
                    Output   = output ?? Array.Empty<byte>(),
                    Error    = error,
                    Capacity = capacity,
                });
            }

            /// <summary>
            /// Asserts the simulated device was queried as expected and closed.
            /// </summary>
            public void AssertComplete()
            {
                Assert.AreEqual(@"\\.\Spaceport", IoControl.LastOpenedPath);
                Assert.AreEqual(1, IoControl.OpenDeviceCallCount);
                Assert.IsEmpty(_steps);
                Assert.IsTrue(_handle.IsClosed);
            }

            #endregion

            #region Private

            /// <summary>
            /// Validates the next request then writes its scripted response into the caller's buffer.
            /// </summary>
            /// <param name="handle">The fake device handle used by the caller.</param>
            /// <param name="input">The IOCTL input.</param>
            /// <param name="output">The buffer supplied for the IOCTL output.</param>
            /// <param name="returned">Receives the response byte count.</param>
            /// <returns>Whether the scripted IOCTL succeeds.</returns>
            private bool Exchange(SafeFileHandle handle, byte[] input, byte[] output, out int returned)
            {
                var response = _steps.Dequeue();
                Assert.AreSame(_handle, handle);
                Assert.AreEqual(response.Code, IoControl.LastRawIoControlCode);
                CollectionAssert.AreEqual(response.Input, input);

                if (response.Capacity.HasValue)
                {
                    Assert.AreEqual(response.Capacity.Value, output.Length);
                }

                IoControl.LastIoControlError = response.Error;
                response.Output.CopyTo(output, 0);
                returned = response.Output.Length;
                return response.Error == 0;
            }

            #endregion
        }

        /// <summary>
        /// Describes one simulated Spaceport query result.
        /// </summary>
        private sealed class SpaceportExchange
        {
            #region Properties

            /// <summary>
            /// Gets or initializes the expected IOCTL code.
            /// </summary>
            public uint Code { get; set; }

            /// <summary>
            /// Gets or initializes the expected request bytes.
            /// </summary>
            public byte[] Input { get; set; }

            /// <summary>
            /// Gets or initializes the synthetic result bytes.
            /// </summary>
            public byte[] Output { get; set; }

            /// <summary>
            /// Gets or initializes the error code returned with the result bytes.
            /// </summary>
            public int Error { get; set; }

            /// <summary>
            /// Gets or initializes the expected output capacity if specified.
            /// </summary>
            public int? Capacity { get; set; }

            #endregion
        }

        #endregion
    }
}
