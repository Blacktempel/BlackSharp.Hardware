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
        }

        /// <summary>
        /// Verifies late-result disposal and signal state after a request timeout.
        /// </summary>
        [TestMethod]
        public void TimedOutRequestDisposesLateResultAndNeverSignals()
        {
            // Act
            if (!OS.IsWindows())
            {
                return;
            }

            var request    = new OpenDeviceRequest("timeout", DesiredAccess.None, FileShareMode.None, default, FileFlagsAndAttributes.None);
            var lateResult = new SafeFileHandle(new IntPtr(1), false);

            // Assert
            Assert.IsTrue(request.MarkTimedOut());
            Assert.IsTrue(request.MarkTimedOut());

            request.Complete(lateResult, new InvalidOperationException("late"));

            Assert.IsTrue(lateResult.IsClosed);

            Assert.IsFalse(request.Wait(0));

            Assert.IsNull(request.Result);
            Assert.IsNull(request.Exception);

            request.Dispose();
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

            // Act
            request.Complete(result, failure);

            // Assert
            Assert.AreSame(result , request.Result   );
            Assert.AreSame(failure, request.Exception);

            Assert.IsFalse(request.MarkTimedOut());
        }

        /// <summary>
        /// Verifies that worker processes one request and stops after being abandoned.
        /// </summary>
        [TestMethod]
        public void WorkerProcessesOneRequestAndStopsAfterBeingAbandoned()
        {
            // Act
            if (!OS.IsWindows())
            {
                return;
            }

            var worker = new OpenDeviceWorker(17);

            using var request = new OpenDeviceRequest(
                @"\\.\BlackSharpMissingCoverageDevice",
                DesiredAccess.None,
                FileShareMode.ReadWrite,
                FileCreationDisposition.OpenExisting,
                FileFlagsAndAttributes.None);

            using var rejected = new OpenDeviceRequest("rejected", DesiredAccess.None, FileShareMode.None, default, FileFlagsAndAttributes.None);

            // Assert
            Assert.AreEqual(17, worker.ID);

            Assert.IsTrue(worker.CanAcceptWork);
            Assert.IsTrue(worker.TryEnqueue(request));

            worker.MarkAbandoned();

            Assert.IsFalse(worker.CanAcceptWork);
            Assert.IsFalse(worker.TryEnqueue(rejected));

            Assert.IsTrue(request.Wait(5000));

            Assert.IsNull(request.Exception);

            Assert.IsNotNull(request.Result);

            Assert.IsTrue(request.Result.IsInvalid);
        }

        #endregion
    }
}
