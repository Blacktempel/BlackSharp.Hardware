// SPDX-License-Identifier: MPL-2.0

using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.Network.Platform
{
    /// <summary>
    /// Invokes the native Windows Runtime functions used by the wireless profile reader.
    /// </summary>
    [ExcludeFromCodeCoverage]
    internal sealed class WindowsWirelessNetworkNameApi : IWindowsWirelessNetworkNameApi
    {
        #region Constructor

        /// <summary>
        /// Initializes the stateless ABI adapter.
        /// </summary>
        private WindowsWirelessNetworkNameApi()
        {
        }

        #endregion

        #region Properties

        /// <summary>
        /// Gets the production Windows Runtime API adapter.
        /// </summary>
        internal static WindowsWirelessNetworkNameApi Instance { get; } = new();

        #endregion

        #region Public

        /// <inheritdoc/>
        public int Initialize(uint apartmentType)
        {
            return Combase.RoInitialize(apartmentType);
        }

        /// <inheritdoc/>
        public void Uninitialize()
        {
            Combase.RoUninitialize();
        }

        /// <inheritdoc/>
        public bool TryGetFactory(string className, Guid interfaceID, out IntPtr factory)
        {
            var name = IntPtr.Zero;
            factory  = IntPtr.Zero;

            try
            {
                return Combase.WindowsCreateString(className, (uint)className.Length, out name) >= 0
                    && Combase.RoGetActivationFactory(name, ref interfaceID, out factory) >= 0
                    && factory != IntPtr.Zero;
            }
            finally
            {
                if (name != IntPtr.Zero)
                {
                    Combase.WindowsDeleteString(name);
                }
            }
        }

        /// <inheritdoc/>
        public bool TryReadPointer(IntPtr instance, int slot, out IntPtr value)
        {
            return GetMethod<ReadPointerValue>(instance, slot)(instance, out value) >= 0
                && value != IntPtr.Zero;
        }

        /// <inheritdoc/>
        public bool TryReadUInt32(IntPtr instance, int slot, out uint value)
        {
            return GetMethod<ReadUInt32>(instance, slot)(instance, out value) >= 0;
        }

        /// <inheritdoc/>
        public bool TryReadGuid(IntPtr instance, int slot, out Guid value)
        {
            return GetMethod<ReadGuid>(instance, slot)(instance, out value) >= 0;
        }

        /// <inheritdoc/>
        public bool TryReadAt(IntPtr instance, int slot, uint index, out IntPtr value)
        {
            return GetMethod<ReadAt>(instance, slot)(instance, index, out value) >= 0
                && value != IntPtr.Zero;
        }

        /// <inheritdoc/>
        public bool TryQueryInterface(IntPtr instance, Guid interfaceID, out IntPtr value)
        {
#if NET8_0_OR_GREATER
            var result = Marshal.QueryInterface(instance, in interfaceID, out value);
#else
            var result = Marshal.QueryInterface(instance, ref interfaceID, out value);
#endif

            return result >= 0 && value != IntPtr.Zero;
        }

        /// <inheritdoc/>
        public void Invoke(IntPtr instance, int slot)
        {
            GetMethod<InvokeMethod>(instance, slot)(instance);
        }

        /// <inheritdoc/>
        public IntPtr GetStringBuffer(IntPtr value, out uint length)
        {
            return Combase.WindowsGetStringRawBuffer(value, out length);
        }

        /// <inheritdoc/>
        public void DeleteString(IntPtr value)
        {
            Combase.WindowsDeleteString(value);
        }

        /// <inheritdoc/>
        public void Release(IntPtr instance)
        {
            Marshal.Release(instance);
        }

        #endregion

        #region Private

        /// <summary>
        /// Wraps a Windows Runtime interface method in a callable delegate.
        /// </summary>
        /// <typeparam name="T">The native method's managed delegate type.</typeparam>
        /// <param name="instance">The interface pointer whose virtual table contains the method.</param>
        /// <param name="slot">The zero-based method index in the interface's virtual table.</param>
        /// <returns>A delegate for the given interface method.</returns>
        private static T GetMethod<T>(IntPtr instance, int slot) where T : Delegate
        {
            var table  = Marshal.ReadIntPtr(instance);
            var method = Marshal.ReadIntPtr(table, slot * IntPtr.Size);

            return Marshal.GetDelegateForFunctionPointer<T>(method);
        }

        #endregion

        #region Delegates

        /// <summary>
        /// Calls a method with an interface pointer and no additional arguments.
        /// </summary>
        /// <param name="instance">The interface pointer used for the call.</param>
        /// <returns>The method HRESULT.</returns>
        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        private delegate int InvokeMethod(IntPtr instance);

        /// <summary>
        /// Calls a method that returns a pointer.
        /// </summary>
        /// <param name="instance">The interface pointer used for the call.</param>
        /// <param name="value">Receives the method output.</param>
        /// <returns>The method HRESULT.</returns>
        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        private delegate int ReadPointerValue(IntPtr instance, out IntPtr value);

        /// <summary>
        /// Calls a method that returns a 32-bit value.
        /// </summary>
        /// <param name="instance">The interface pointer used for the call.</param>
        /// <param name="value">Receives the method output.</param>
        /// <returns>The method HRESULT.</returns>
        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        private delegate int ReadUInt32(IntPtr instance, out uint value);

        /// <summary>
        /// Calls a method that returns a GUID.
        /// </summary>
        /// <param name="instance">The interface pointer used for the call.</param>
        /// <param name="value">Receives the method output.</param>
        /// <returns>The method HRESULT.</returns>
        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        private delegate int ReadGuid(IntPtr instance, out Guid value);

        /// <summary>
        /// Gets an element from a Windows Runtime vector view.
        /// </summary>
        /// <param name="instance">The IVectorView interface pointer.</param>
        /// <param name="index">The zero-based index to read.</param>
        /// <param name="value">Receives the referenced element interface pointer.</param>
        /// <returns>The method HRESULT.</returns>
        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        private delegate int ReadAt(IntPtr instance, uint index, out IntPtr value);

        #endregion
    }
}
