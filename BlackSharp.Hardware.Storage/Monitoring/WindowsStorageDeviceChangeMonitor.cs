// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Interop.Windows.Structures;
using BlackSharp.Hardware.Storage.Constants;
using BlackSharp.Hardware.Storage.Core;
using BlackSharp.Hardware.Storage.Native;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;
using Kernel32 = BlackSharp.Core.Interop.Windows.Native.Kernel32;

namespace BlackSharp.Hardware.Storage.Monitoring
{
    /// <summary>
    /// Monitors Windows storage device change state and reports relevant changes.
    /// </summary>
    [ExcludeFromCodeCoverage]
    internal static class WindowsStorageDeviceChangeMonitor
    {
        #region Fields

        /// <summary>
        /// Defines the fixed message window class name value used by this component.
        /// </summary>
        private const string MessageWindowClassName = nameof(Storage) + "TopLevelHiddenWindowClass";

        /// <summary>
        /// Defines the fixed message window title value used by this component.
        /// </summary>
        private const string MessageWindowTitle = nameof(Storage) + "MessageWindow";

        /// <summary>
        /// Defines the fixed stop monitoring message value used by this component.
        /// </summary>
        private const uint StopMonitoringMessage = User32Native.WM_APP + 0x03D1;

        /// <summary>
        /// Synchronizes access to state shared by concurrent operations.
        /// </summary>
        private static readonly object SyncRoot = new();

        /// <summary>
        /// Stores the shared message window state used across component instances.
        /// </summary>
        private static IntPtr _messageWindow;

        /// <summary>
        /// Stores the shared volume notification handle state used across component instances.
        /// </summary>
        private static IntPtr _volumeNotificationHandle;

        /// <summary>
        /// Stores the shared disk notification handle state used across component instances.
        /// </summary>
        private static IntPtr _diskNotificationHandle;

        /// <summary>
        /// Stores the shared window proc delegate state used across component instances.
        /// </summary>
        private static WindowProcedure _windowProcDelegate;

        /// <summary>
        /// Signals the active storage runtime that the device list may have changed.
        /// </summary>
        private static AutoResetEvent _rescanSignal;

        #endregion

        #region Public

        /// <summary>
        /// Processes run for the Windows storage device change component.
        /// </summary>
        /// <param name="stopSignal">The stop signal used by the operation.</param>
        /// <param name="rescanSignal">The event that wakes the storage scan.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="stopSignal"/> is <see langword="null"/>.
        /// </exception>
        public static void Run(WaitHandle stopSignal, AutoResetEvent rescanSignal)
        {
            // Own the hidden notification window on this thread so messages and native handle cleanup share one loop.
            if (stopSignal == null)
            {
                throw new ArgumentNullException(nameof(stopSignal));
            }

            if (rescanSignal == null)
            {
                throw new ArgumentNullException(nameof(rescanSignal));
            }

            lock (SyncRoot)
            {
                _rescanSignal = rescanSignal;

                if (_windowProcDelegate == null)
                {
                    _windowProcDelegate = WindowProc;
                }
            }

            if (!CreateMessageWindow())
            {
                ResetState();

                return;
            }

            try
            {
                // Pump native storage-change messages until the monitor is stopped.
                while (!stopSignal.WaitOne(0) && User32Native.GetMessage(out var msg, GetMessageWindow(), 0, 0) > 0)
                {
                    User32Native.TranslateMessage(ref msg);

                    User32Native.DispatchMessage(ref msg);
                }
            }
            finally
            {
                DestroyMessageWindow();

                ResetState();
            }
        }

        /// <summary>
        /// Processes request stop for the Windows storage device change component.
        /// </summary>
        public static void RequestStop()
        {
            var messageWindow = GetMessageWindow();

            if (messageWindow != IntPtr.Zero)
            {
                User32Native.PostMessage(messageWindow, StopMonitoringMessage, UIntPtr.Zero, IntPtr.Zero);
            }
        }

        #endregion

        #region Internal

        /// <summary>
        /// Retrieves message window.
        /// </summary>
        /// <returns>The requested message window.</returns>
        internal static IntPtr GetMessageWindow()
        {
            lock (SyncRoot)
            {
                return _messageWindow;
            }
        }

        /// <summary>
        /// Retrieves the event registered by the active storage runtime.
        /// </summary>
        /// <returns>The requested queue rescan.</returns>
        internal static AutoResetEvent GetRescanSignal()
        {
            lock (SyncRoot)
            {
                return _rescanSignal;
            }
        }

        /// <summary>
        /// Unregisters storage notifications.
        /// </summary>
        internal static void UnregisterStorageNotifications()
        {
            if (_volumeNotificationHandle != IntPtr.Zero)
            {
                User32Native.UnregisterDeviceNotification(_volumeNotificationHandle);

                _volumeNotificationHandle = IntPtr.Zero;
            }

            if (_diskNotificationHandle != IntPtr.Zero)
            {
                User32Native.UnregisterDeviceNotification(_diskNotificationHandle);

                _diskNotificationHandle = IntPtr.Zero;
            }
        }

        /// <summary>
        /// Registers device interface notification.
        /// </summary>
        /// <param name="classGuid">The class guid used by the operation.</param>
        /// <returns>The value produced by register device interface notification.</returns>
        internal static IntPtr RegisterDeviceInterfaceNotification(Guid classGuid)
        {
            var messageWindow = GetMessageWindow();

            if (messageWindow == IntPtr.Zero)
            {
                return IntPtr.Zero;
            }

            var filter = new DeviceBroadcastDeviceInterface();

            filter.Size       = Marshal.SizeOf<DeviceBroadcastDeviceInterface>();
            filter.DeviceType = User32Native.DBT_DEVTYP_DEVICEINTERFACE;
            filter.Reserved   = 0;
            filter.ClassGuid  = classGuid;
            filter.Name       = 0;

            var filterPtr = Marshal.AllocHGlobal(filter.Size);

            try
            {
                Marshal.StructureToPtr(filter, filterPtr, false);

                return User32Native.RegisterDeviceNotification(messageWindow, filterPtr, User32Native.DEVICE_NOTIFY_WINDOW_HANDLE);
            }
            finally
            {
                Marshal.FreeHGlobal(filterPtr);
            }
        }

        /// <summary>
        /// Resets state.
        /// </summary>
        internal static void ResetState()
        {
            lock (SyncRoot)
            {
                _messageWindow            = IntPtr.Zero;
                _volumeNotificationHandle = IntPtr.Zero;
                _diskNotificationHandle   = IntPtr.Zero;
                _rescanSignal              = null;
            }
        }

        #endregion

        #region Private

        /// <summary>
        /// Creates message window.
        /// </summary>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool CreateMessageWindow()
        {
            var wnd = new WindowClassEx();

            wnd.Size            = (uint)Marshal.SizeOf<WindowClassEx>();
            wnd.WindowProcedure = _windowProcDelegate;
            wnd.ClassName       = MessageWindowClassName;
            wnd.Instance        = Kernel32.GetModuleHandle(null);

            //RegisterClassEx returns 0 when the class is already registered in this process.
            //CreateWindowEx below is the authoritative success check and also keeps restart-after-stop working.
            User32Native.RegisterClassEx(ref wnd);

            var messageWindow = User32Native.CreateWindowEx(
                0,
                wnd.ClassName,
                MessageWindowTitle,
                0,
                0,
                0,
                0,
                0,
                IntPtr.Zero,
                IntPtr.Zero,
                wnd.Instance,
                IntPtr.Zero);

            if (messageWindow == IntPtr.Zero)
            {
                return false;
            }

            lock (SyncRoot)
            {
                _messageWindow = messageWindow;
            }

            RegisterStorageNotifications();

            return true;
        }

        /// <summary>
        /// Processes destroy message window for the Windows storage device change component.
        /// </summary>
        private static void DestroyMessageWindow()
        {
            UnregisterStorageNotifications();

            IntPtr messageWindow;

            lock (SyncRoot)
            {
                messageWindow  = _messageWindow;
                _messageWindow = IntPtr.Zero;
            }

            if (messageWindow != IntPtr.Zero)
            {
                User32Native.DestroyWindow(messageWindow);
            }
        }

        /// <summary>
        /// Processes window proc for the Windows storage device change component.
        /// </summary>
        /// <param name="hWnd">The h wnd used by the operation.</param>
        /// <param name="msg">The msg used by the operation.</param>
        /// <param name="wParam">The w param used by the operation.</param>
        /// <param name="lParam">The l param used by the operation.</param>
        /// <returns>The value produced by window proc.</returns>
        private static IntPtr WindowProc(IntPtr hWnd, uint msg, UIntPtr wParam, IntPtr lParam)
        {
            if (msg == User32Native.WM_DEVICECHANGE)
            {
                uint eventCode = unchecked((uint)wParam.ToUInt64());

                if (eventCode == User32Native.DBT_DEVICEARRIVAL
                 || eventCode == User32Native.DBT_DEVICEREMOVECOMPLETE
                 || eventCode == User32Native.DBT_DEVNODES_CHANGED)
                {
                    SystemStoragePlatform.SignalStorageChange(GetRescanSignal());
                }
            }

            return User32Native.DefWindowProc(hWnd, msg, wParam, lParam);
        }

        /// <summary>
        /// Registers storage notifications.
        /// </summary>
        private static void RegisterStorageNotifications()
        {
            UnregisterStorageNotifications();

            //Register for volume and disk interface notifications
            _volumeNotificationHandle = RegisterDeviceInterfaceNotification(DeviceInterfaceGuids.Volume);
            _diskNotificationHandle   = RegisterDeviceInterfaceNotification(DeviceInterfaceGuids.Disk);
        }

        #endregion
    }
}
