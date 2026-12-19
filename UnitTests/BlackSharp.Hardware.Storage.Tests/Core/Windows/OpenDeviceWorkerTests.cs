// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Interop.Windows.Enums;
using BlackSharp.Hardware.Storage.Core.Windows;
using Microsoft.Win32.SafeHandles;
using OS = BlackSharp.Core.Platform.OperatingSystem;

namespace BlackSharp.Hardware.Storage.Tests.Core.Windows
{
    /// <summary>
    /// Verifies the behavior of open device worker.
    /// </summary>
    [TestClass]
    public sealed class OpenDeviceWorkerTests
    {
        #region Public

        /// <summary>
        /// Verifies that request completes signals and rejects timeout after completion.
        /// </summary>
        [TestMethod]
        public void RequestCompletesSignalsAndRejectsTimeoutAfterCompletion()
        {
            // Act
            if (!OS.IsWindows())
            {
                return;
            }

            var request = new OpenDeviceRequest(
                "test-path",
                DesiredAccess.FileReadData,
                FileShareMode.Write,
                FileCreationDisposition.OpenExisting,
                FileFlagsAndAttributes.System);

            using var result = new SafeFileHandle(new IntPtr(1), false);

            // Assert
            Assert.AreEqual("test-path"                         , request.Path               );
            Assert.AreEqual(DesiredAccess.FileReadData          , request.DesiredAccess      );
            Assert.AreEqual(FileShareMode.Write                 , request.ShareMode          );
            Assert.AreEqual(FileCreationDisposition.OpenExisting, request.CreationDisposition);
            Assert.AreEqual(FileFlagsAndAttributes.System       , request.FlagsAndAttributes );

            Assert.IsFalse(request.Wait(0));

            request.Complete(result, null);

            Assert.IsTrue(request.Wait(0));

            Assert.AreSame(result, request.Result);

            Assert.IsNull(request.Exception);

            Assert.IsFalse(request.MarkTimedOut());

            request.Dispose();
            request.Dispose();

            Assert.ThrowsExactly<ObjectDisposedException>(() => request.Wait(0));
        }

        /// <summary>
        /// Verifies that a failed open publishes the captured native error.
        /// </summary>
        [TestMethod]
        [DataRow(55)]
        [DataRow(1167)]
        public void FailedOpenPublishesItsErrorCode(int errorCode)
        {
            // Arrange
            if (!OS.IsWindows())
            {
                return;
            }

            using var request = new OpenDeviceRequest("fixture-device", DesiredAccess.None, FileShareMode.None, default, FileFlagsAndAttributes.None);
            using var invalid = new SafeFileHandle(new IntPtr(-1), false);

            // Act
            request.Complete(invalid, null, errorCode);

            // Assert
            Assert.IsTrue(request.Wait(0));
            Assert.AreSame(invalid, request.Result);
            Assert.AreEqual(errorCode, request.ErrorCode);
        }

        /// <summary>
        /// Verifies that disposing a timed-out request closes its completion signal.
        /// </summary>
        [TestMethod]
        public void DisposingTimedOutRequestClosesSignalBeforeLateCompletion()
        {
            // Arrange
            if (!OS.IsWindows())
            {
                return;
            }

            using var request    = new OpenDeviceRequest("fixture-device", DesiredAccess.None, FileShareMode.None, default, FileFlagsAndAttributes.None);
            using var lateResult = new SafeFileHandle(new IntPtr(1), false);

            Assert.IsTrue(request.MarkTimedOut());

            // Act
            request.Dispose();

            // Assert
            Assert.ThrowsExactly<ObjectDisposedException>(() => request.Wait(0));

            // Act
            request.Complete(lateResult, new InvalidOperationException("late"));

            // Assert
            Assert.IsTrue(lateResult.IsClosed);
            Assert.IsNull(request.Result);
            Assert.IsNull(request.Exception);
        }

        /// <summary>
        /// Verifies late-result disposal and signal state after a request timeout.
        /// </summary>
        [TestMethod]
        public void TimedOutRequestDisposesLateResultAndNeverSignals()
        {
            // Arrange
            if (!OS.IsWindows())
            {
                return;
            }

            using var request    = new OpenDeviceRequest("timeout", DesiredAccess.None, FileShareMode.None, default, FileFlagsAndAttributes.None);
            using var lateResult = new SafeFileHandle(new IntPtr(1), false);

            Assert.IsTrue(request.MarkTimedOut());
            Assert.IsTrue(request.MarkTimedOut());

            // Act
            request.Complete(lateResult, new InvalidOperationException("late"));

            // Assert
            Assert.IsTrue(lateResult.IsClosed);

            Assert.IsFalse(request.Wait(0));

            Assert.IsNull(request.Result);
            Assert.IsNull(request.Exception);

            request.Dispose();

            Assert.ThrowsExactly<ObjectDisposedException>(() => request.Wait(0));
        }

        /// <summary>
        /// Verifies that dispose before completion keeps result but disposes completion handle.
        /// </summary>
        [TestMethod]
        public void Dispose_BeforeCompletionKeepsResultButDisposesCompletionHandle()
        {
            // Arrange
            if (!OS.IsWindows())
            {
                return;
            }

            var request = new OpenDeviceRequest("disposed", DesiredAccess.None, FileShareMode.None, default, FileFlagsAndAttributes.None);

            using var result = new SafeFileHandle(new IntPtr(1), false);

            var failure = new InvalidOperationException("captured");

            request.Dispose();

            Assert.ThrowsExactly<ObjectDisposedException>(() => request.Wait(0));

            // Act
            request.Complete(result, failure);

            // Assert
            Assert.AreSame(result , request.Result   );
            Assert.AreSame(failure, request.Exception);

            Assert.IsFalse(request.MarkTimedOut());
        }

        /// <summary>
        /// Verifies that an enqueued open publishes the synthetic result and the worker terminates when abandoned.
        /// </summary>
        [TestMethod]
        public void WorkerProcessesOneRequestAndStopsAfterBeingAbandoned()
        {
            // Arrange
            if (!OS.IsWindows())
            {
                return;
            }

            using var handle = new SafeFileHandle(new IntPtr(1), false);

            var io = new StorageProbeTestIoControl
            {
                OpenDeviceHandler = _ => handle,
            };

            var worker = new OpenDeviceWorker(17, io);

            using var request = new OpenDeviceRequest(
                "fixture-device",
                DesiredAccess.None,
                FileShareMode.ReadWrite,
                FileCreationDisposition.OpenExisting,
                FileFlagsAndAttributes.None);

            // Act and assert
            try
            {
                Assert.AreEqual(17, worker.ID);
                Assert.IsTrue(worker.CanAcceptWork);
                Assert.IsTrue(worker.TryEnqueue(request));
                Assert.IsTrue(request.Wait(10_000));

                Assert.AreEqual(1, io.OpenDeviceCallCount);
                Assert.IsNull(request.Exception);
                Assert.AreSame(handle, request.Result);
            }
            finally
            {
                worker.MarkAbandoned();
                Assert.IsTrue(worker.WaitForExit(10_000), "The abandoned worker did not terminate.");
            }
        }

        /// <summary>
        /// Verifies that abandonment wakes an idle worker and permanently rejects new requests.
        /// </summary>
        [TestMethod]
        public void AbandoningIdleWorkerStopsItAndRejectsNewRequests()
        {
            // Arrange
            if (!OS.IsWindows())
            {
                return;
            }

            var io     = new StorageProbeTestIoControl { OpenDeviceSucceeds = false };
            var worker = new OpenDeviceWorker(18, io);

            using var request = new OpenDeviceRequest("fixture-device", DesiredAccess.None, FileShareMode.None, default, FileFlagsAndAttributes.None);

            // Act
            worker.MarkAbandoned();
            var exited = worker.WaitForExit(10_000);
            worker.MarkAbandoned();

            // Assert
            Assert.IsTrue(exited, "The idle worker did not wake up and terminate.");
            Assert.IsFalse(worker.CanAcceptWork);
            Assert.IsFalse(worker.TryEnqueue(request));
            Assert.IsFalse(request.Wait(0));

            Assert.AreEqual(0, io.OpenDeviceCallCount);
        }

        #endregion
    }
}
