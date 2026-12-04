// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Interop;
using BlackSharp.Core.Interop.Windows.Structures;
using System.Diagnostics.CodeAnalysis;
using WindowsUser32 = BlackSharp.Core.Interop.Windows.Native.User32;

namespace BlackSharp.Hardware.Storage.Native
{
    /// <summary>
    /// Provides the user 32 native implementation used by the hardware monitoring system.
    /// </summary>
    [ExcludeFromCodeCoverage]
    internal static class User32Native
    {
        #region Fields

        /// <summary>
        /// Defines the fixed WM DEVICECHANGE value used by this component.
        /// </summary>
        public const uint WM_DEVICECHANGE = 0x0219;

        /// <summary>
        /// Defines the fixed WM APP value used by this component.
        /// </summary>
        public const uint WM_APP = 0x8000;

        /// <summary>
        /// Defines the fixed DBT DEVICEARRIVAL value used by this component.
        /// </summary>
        public const uint DBT_DEVICEARRIVAL = 0x8000;

        /// <summary>
        /// Defines the fixed DBT DEVICEREMOVECOMPLETE value used by this component.
        /// </summary>
        public const uint DBT_DEVICEREMOVECOMPLETE = 0x8004;

        /// <summary>
        /// Defines the fixed DBT DEVNODES CHANGED value used by this component.
        /// </summary>
        public const uint DBT_DEVNODES_CHANGED = 0x0007;

        /// <summary>
        /// Defines the fixed DBT DEVTYP DEVICEINTERFACE value used by this component.
        /// </summary>
        public const int DBT_DEVTYP_DEVICEINTERFACE = 0x00000005;

        /// <summary>
        /// Defines the fixed DEVICE NOTIFY WINDOW HANDLE value used by this component.
        /// </summary>
        public const uint DEVICE_NOTIFY_WINDOW_HANDLE = 0x00000000;

        #endregion

        #region Public

        /// <summary>
        /// Registers class ex.
        /// </summary>
        /// <param name="windowClass">The window class used by the operation.</param>
        /// <returns>The value produced by register class ex.</returns>
        public static ushort RegisterClassEx(ref WindowClassEx windowClass)
        {
            return MarshalUtilities.Invoke(ref windowClass, WindowsUser32.RegisterClassEx);
        }

        /// <summary>
        /// Creates window ex.
        /// </summary>
        /// <param name="extendedStyle">The extended style used by the operation.</param>
        /// <param name="className">The class name used by the operation.</param>
        /// <param name="windowName">The window name used by the operation.</param>
        /// <param name="style">The style used by the operation.</param>
        /// <param name="x">The x used by the operation.</param>
        /// <param name="y">The y used by the operation.</param>
        /// <param name="width">The width used by the operation.</param>
        /// <param name="height">The height used by the operation.</param>
        /// <param name="parentWindow">The parent window used by the operation.</param>
        /// <param name="menu">The menu used by the operation.</param>
        /// <param name="instance">The instance used by the operation.</param>
        /// <param name="parameter">The parameter used by the operation.</param>
        /// <returns>A new window ex instance.</returns>
        public static IntPtr CreateWindowEx(
            uint extendedStyle,
            string className,
            string windowName,
            uint style,
            int x,
            int y,
            int width,
            int height,
            IntPtr parentWindow,
            IntPtr menu,
            IntPtr instance,
            IntPtr parameter)
        {
            return WindowsUser32.CreateWindowEx(
                extendedStyle,
                className,
                windowName,
                style,
                x,
                y,
                width,
                height,
                parentWindow,
                menu,
                instance,
                parameter);
        }

        /// <summary>
        /// Retrieves message.
        /// </summary>
        /// <param name="message">When this method returns, contains the message result.</param>
        /// <param name="window">The window used by the operation.</param>
        /// <param name="minimumMessage">The minimum message used by the operation.</param>
        /// <param name="maximumMessage">The maximum message used by the operation.</param>
        /// <returns>The requested message.</returns>
        public static int GetMessage(out WindowMessage message, IntPtr window, uint minimumMessage, uint maximumMessage)
        {
            message = default;

            return MarshalUtilities.Invoke(
                ref message,
                pointer => WindowsUser32.GetMessage(pointer, window, minimumMessage, maximumMessage));
        }

        /// <summary>
        /// Processes translate message for the user 32 native component.
        /// </summary>
        /// <param name="message">The message used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        public static bool TranslateMessage(ref WindowMessage message)
        {
            return MarshalUtilities.Invoke(ref message, WindowsUser32.TranslateMessage);
        }

        /// <summary>
        /// Processes dispatch message for the user 32 native component.
        /// </summary>
        /// <param name="message">The message used by the operation.</param>
        /// <returns>The value produced by dispatch message.</returns>
        public static IntPtr DispatchMessage(ref WindowMessage message)
        {
            return MarshalUtilities.Invoke(ref message, WindowsUser32.DispatchMessage);
        }

        /// <summary>
        /// Processes post message for the user 32 native component.
        /// </summary>
        /// <param name="window">The window used by the operation.</param>
        /// <param name="message">The message used by the operation.</param>
        /// <param name="wParam">The w param used by the operation.</param>
        /// <param name="lParam">The l param used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        public static bool PostMessage(IntPtr window, uint message, UIntPtr wParam, IntPtr lParam)
        {
            return WindowsUser32.PostMessage(window, message, wParam, lParam);
        }

        /// <summary>
        /// Processes def window proc for the user 32 native component.
        /// </summary>
        /// <param name="window">The window used by the operation.</param>
        /// <param name="message">The message used by the operation.</param>
        /// <param name="wParam">The w param used by the operation.</param>
        /// <param name="lParam">The l param used by the operation.</param>
        /// <returns>The value produced by def window proc.</returns>
        public static IntPtr DefWindowProc(IntPtr window, uint message, UIntPtr wParam, IntPtr lParam)
        {
            return WindowsUser32.DefWindowProc(window, message, wParam, lParam);
        }

        /// <summary>
        /// Processes destroy window for the user 32 native component.
        /// </summary>
        /// <param name="window">The window used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        public static bool DestroyWindow(IntPtr window)
        {
            return WindowsUser32.DestroyWindow(window);
        }

        /// <summary>
        /// Registers device notification.
        /// </summary>
        /// <param name="recipient">The recipient used by the operation.</param>
        /// <param name="notificationFilter">The notification filter used by the operation.</param>
        /// <param name="flags">The flags used by the operation.</param>
        /// <returns>The value produced by register device notification.</returns>
        public static IntPtr RegisterDeviceNotification(IntPtr recipient, IntPtr notificationFilter, uint flags)
        {
            return WindowsUser32.RegisterDeviceNotification(recipient, notificationFilter, flags);
        }

        /// <summary>
        /// Unregisters device notification.
        /// </summary>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        public static bool UnregisterDeviceNotification(IntPtr handle)
        {
            return WindowsUser32.UnregisterDeviceNotification(handle);
        }

        #endregion
    }
}
