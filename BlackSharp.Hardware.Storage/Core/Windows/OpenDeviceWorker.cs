// SPDX-License-Identifier: MPL-2.0

using Microsoft.Win32.SafeHandles;
using OS = BlackSharp.Core.Platform.OperatingSystem;

namespace BlackSharp.Hardware.Storage.Core.Windows
{
    /// <summary>
    /// Provides the open device worker implementation used by the hardware monitoring system.
    /// </summary>
    internal sealed class OpenDeviceWorker
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="OpenDeviceWorker"/> class.
        /// </summary>
        /// <param name="id">The worker identifier.</param>
        /// <param name="ioControl">The device opener, or <see langword="null"/> to use the native Windows device opener.</param>
        /// <exception cref="PlatformNotSupportedException">Thrown outside Windows.</exception>
        public OpenDeviceWorker(int id, IStorageIoControl ioControl = null)
        {
            if (!OS.IsWindows())
            {
                throw new PlatformNotSupportedException();
            }

            ID         = id;
            _ioControl = ioControl;

            _thread = new Thread(ProcessRequests)
            {
                IsBackground = true,
                Name = $"{nameof(WindowsStorageIoControl)}.{nameof(OpenDeviceWorker)}"
            };

            _thread.Start();
        }

        #endregion

        #region Fields

        /// <summary>
        /// Synchronizes access to state shared by concurrent operations.
        /// </summary>
        private readonly object _syncRoot = new();

        /// <summary>
        /// Stores the request available state associated with this instance.
        /// </summary>
        private readonly AutoResetEvent _requestAvailable = new(false);

        /// <summary>
        /// Stores the optional device opener used by the worker.
        /// </summary>
        private readonly IStorageIoControl _ioControl;

        /// <summary>
        /// Stores the thread state associated with this instance.
        /// </summary>
        private readonly Thread _thread;

        /// <summary>
        /// Stores the request state associated with this instance.
        /// </summary>
        private OpenDeviceRequest _request;

        /// <summary>
        /// Stores the abandoned state associated with this instance.
        /// </summary>
        private bool _abandoned;

        #endregion

        #region Properties

        /// <summary>
        /// Gets the stable identifier associated with this instance.
        /// </summary>
        public int ID { get; }

        /// <summary>
        /// Gets a value indicating whether accept work can be performed.
        /// </summary>
        public bool CanAcceptWork
        {
            get
            {
                lock (_syncRoot)
                {
                    return !_abandoned;
                }
            }
        }

        #endregion

        #region Public

        /// <summary>
        /// Attempts to enqueue.
        /// </summary>
        /// <param name="request">The request used by the operation.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        public bool TryEnqueue(OpenDeviceRequest request)
        {
            lock (_syncRoot)
            {
                if (_abandoned || _request != null)
                {
                    return false;
                }

                _request = request;

                _requestAvailable.Set();

                return true;
            }
        }

        /// <summary>
        /// Marks the worker as abandoned, preventing further work from being accepted and allowing the worker to terminate.
        /// </summary>
        public void MarkAbandoned()
        {
            lock (_syncRoot)
            {
                if (!_abandoned)
                {
                    _abandoned = true;
                    _requestAvailable.Set();
                }
            }
        }

        #endregion

        #region Internal

        /// <summary>
        /// Waits for the worker thread to terminate.
        /// </summary>
        /// <param name="timeoutMilliseconds">The wait limit in milliseconds.</param>
        /// <returns>Whether the worker terminated within the wait limit.</returns>
        internal bool WaitForExit(int timeoutMilliseconds)
        {
            return _thread.Join(timeoutMilliseconds);
        }

        #endregion

        #region Private

        /// <summary>
        /// Processes process requests for the open device worker component.
        /// </summary>
        private void ProcessRequests()
        {
            try
            {
                // Process blocking device opens until shutdown and complete each queued request exactly once.
                while (true)
                {
                    _requestAvailable.WaitOne();

                    OpenDeviceRequest request;

                    lock (_syncRoot)
                    {
                        request  = _request;
                        _request = null;
                    }

                    if (request != null)
                    {
                        ProcessRequest(request);
                    }

                    lock (_syncRoot)
                    {
                        if (_abandoned)
                        {
                            break;
                        }
                    }
                }
            }
            finally
            {
                lock (_syncRoot)
                {
                    _abandoned = true;
                    _requestAvailable.Dispose();
                }
            }
        }

        /// <summary>
        /// Opens the device and completes the queued request.
        /// </summary>
        /// <param name="request">The queued device open request.</param>
        private void ProcessRequest(OpenDeviceRequest request)
        {
            SafeFileHandle result    = null;
            Exception      exception = null;
            int            errorCode = 0;

            try
            {
                result = _ioControl == null
                    ? WindowsStorageIoControl.OpenDeviceCore(
                        request.Path,
                        request.DesiredAccess,
                        request.ShareMode,
                        request.CreationDisposition,
                        request.FlagsAndAttributes,
                        out errorCode)
                    : _ioControl.OpenDevice(request.Path,
                        request.DesiredAccess,
                        request.ShareMode,
                        request.CreationDisposition,
                        request.FlagsAndAttributes);
            }
            catch (Exception ex)
            {
                exception = ex;
            }

            request.Complete(result, exception, errorCode);
        }

        #endregion
    }
}
