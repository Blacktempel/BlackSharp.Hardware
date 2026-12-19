// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Interop.Windows.Enums;
using Microsoft.Win32.SafeHandles;
using OS = BlackSharp.Core.Platform.OperatingSystem;

namespace BlackSharp.Hardware.Storage.Core.Windows
{
    /// <summary>
    /// Provides the open device request implementation used by the hardware monitoring system.
    /// </summary>
    internal sealed class OpenDeviceRequest : IDisposable
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="OpenDeviceRequest"/> class.
        /// </summary>
        /// <param name="path">The platform path identifying the target resource.</param>
        /// <param name="desiredAccess">The desired access used by the operation.</param>
        /// <param name="shareMode">The share mode used by the operation.</param>
        /// <param name="creationDisposition">The creation disposition used by the operation.</param>
        /// <param name="flagsAndAttributes">The flags and attributes used by the operation.</param>
        /// <exception cref="PlatformNotSupportedException">Thrown when the operation cannot be completed.</exception>
        public OpenDeviceRequest(string path, DesiredAccess desiredAccess, FileShareMode shareMode, FileCreationDisposition creationDisposition, FileFlagsAndAttributes flagsAndAttributes)
        {
            if (!OS.IsWindows())
            {
                throw new PlatformNotSupportedException();
            }

            Path                = path;
            DesiredAccess       = desiredAccess;
            ShareMode           = shareMode;
            CreationDisposition = creationDisposition;
            FlagsAndAttributes  = flagsAndAttributes;
        }

        #endregion

        #region Fields

        /// <summary>
        /// Stores the completed state associated with this instance.
        /// </summary>
        private readonly ManualResetEvent _completed = new(false);

        /// <summary>
        /// Synchronizes access to state shared by concurrent operations.
        /// </summary>
        private readonly object _syncRoot = new();

        /// <summary>
        /// Stores the completed state state associated with this instance.
        /// </summary>
        private bool _completedState;

        /// <summary>
        /// Stores the timed out state associated with this instance.
        /// </summary>
        private bool _timedOut;

        /// <summary>
        /// Stores the disposed state associated with this instance.
        /// </summary>
        private bool _disposed;

        #endregion

        #region Properties

        /// <summary>
        /// Gets the path.
        /// </summary>
        public string Path { get; }

        /// <summary>
        /// Gets the desired access.
        /// </summary>
        public DesiredAccess DesiredAccess { get; }

        /// <summary>
        /// Gets the share mode.
        /// </summary>
        public FileShareMode ShareMode { get; }

        /// <summary>
        /// Gets the creation disposition.
        /// </summary>
        public FileCreationDisposition CreationDisposition { get; }

        /// <summary>
        /// Gets the flags and attributes.
        /// </summary>
        public FileFlagsAndAttributes FlagsAndAttributes { get; }

        /// <summary>
        /// Gets or sets the result.
        /// </summary>
        public SafeFileHandle Result { get; private set; }

        /// <summary>
        /// Gets the Win32 error from the device open.
        /// </summary>
        public int ErrorCode { get; private set; }

        /// <summary>
        /// Gets or sets the exception.
        /// </summary>
        public Exception Exception { get; private set; }

        #endregion

        #region Public

        /// <summary>
        /// Processes wait for the open device request component.
        /// </summary>
        /// <param name="timeoutMilliseconds">The timeout milliseconds used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        public bool Wait(int timeoutMilliseconds)
        {
            return _completed.WaitOne(timeoutMilliseconds);
        }

        /// <summary>
        /// Processes mark timed out for the open device request component.
        /// </summary>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        public bool MarkTimedOut()
        {
            lock (_syncRoot)
            {
                if (_completedState)
                {
                    return false;
                }

                _timedOut = true;

                return true;
            }
        }

        /// <summary>
        /// Stores the open result and signals completion.
        /// </summary>
        /// <param name="result">The result produced by the operation.</param>
        /// <param name="exception">The exception that describes the reported failure.</param>
        /// <param name="errorCode">The Win32 error from the open, or zero if none was captured.</param>
        public void Complete(SafeFileHandle result, Exception exception, int errorCode = 0)
        {
            lock (_syncRoot)
            {
                // A late worker result belongs to a timed-out request and must never escape to the caller.
                if (_timedOut)
                {
                    result?.Dispose();

                    return;
                }

                Result          = result;
                Exception       = exception;
                ErrorCode       = errorCode;

                _completedState = true;

                // Signal completion only while the caller owns the wait handle.
                if (!_disposed)
                {
                    _completed.Set();
                }
            }
        }

        /// <summary>
        /// Closes the request's completion signal.
        /// </summary>
        public void Dispose()
        {
            lock (_syncRoot)
            {
                if (_disposed)
                {
                    return;
                }

                _disposed = true;
                _completed.Dispose();
            }
        }

        #endregion
    }
}
