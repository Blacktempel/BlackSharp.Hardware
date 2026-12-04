// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.Network.Platform
{
    /// <summary>
    /// Calls Windows Runtime interfaces used to resolve wireless connection profiles.
    /// </summary>
    internal interface IWindowsWirelessNetworkNameApi
    {
        #region Public

        /// <summary>
        /// Initializes the calling thread for Windows Runtime.
        /// </summary>
        /// <param name="apartmentType">The requested Windows Runtime apartment model.</param>
        /// <returns>The initialization HRESULT.</returns>
        int Initialize(uint apartmentType);

        /// <summary>
        /// Balances a successful initialization on the calling thread.
        /// </summary>
        void Uninitialize();

        /// <summary>
        /// Opens the requested activation factory.
        /// </summary>
        /// <param name="className">The Windows Runtime class name.</param>
        /// <param name="interfaceID">The factory interface identifier.</param>
        /// <param name="factory">Receives the factory interface pointer.</param>
        /// <returns>Whether the requested factory was obtained.</returns>
        bool TryGetFactory(string className, Guid interfaceID, out IntPtr factory);

        /// <summary>
        /// Reads an interface or string handle from a Windows Runtime property.
        /// </summary>
        /// <param name="instance">The interface pointer used for the call.</param>
        /// <param name="slot">The method's virtual table index.</param>
        /// <param name="value">Receives the returned handle.</param>
        /// <returns>Whether the call succeeded with a nonzero handle.</returns>
        bool TryReadPointer(IntPtr instance, int slot, out IntPtr value);

        /// <summary>
        /// Reads an unsigned property from a Windows Runtime interface.
        /// </summary>
        /// <param name="instance">The interface pointer used for the call.</param>
        /// <param name="slot">The method's virtual table index.</param>
        /// <param name="value">Receives the property value.</param>
        /// <returns>Whether the property was read.</returns>
        bool TryReadUInt32(IntPtr instance, int slot, out uint value);

        /// <summary>
        /// Reads an adapter identifier from a Windows Runtime interface.
        /// </summary>
        /// <param name="instance">The interface pointer used for the call.</param>
        /// <param name="slot">The method's virtual table index.</param>
        /// <param name="value">Receives the identifier.</param>
        /// <returns>Whether the identifier was read.</returns>
        bool TryReadGuid(IntPtr instance, int slot, out Guid value);

        /// <summary>
        /// Retrieves one interface pointer from a Windows Runtime collection.
        /// </summary>
        /// <param name="instance">The collection interface pointer.</param>
        /// <param name="slot">The method's virtual table index.</param>
        /// <param name="index">The zero-based entry index.</param>
        /// <param name="value">Receives the entry pointer.</param>
        /// <returns>Whether a nonzero entry pointer was read.</returns>
        bool TryReadAt(IntPtr instance, int slot, uint index, out IntPtr value);

        /// <summary>
        /// Queries a COM object for another interface.
        /// </summary>
        /// <param name="instance">The existing interface pointer.</param>
        /// <param name="interfaceID">The requested interface identifier.</param>
        /// <param name="value">Receives the requested interface pointer.</param>
        /// <returns>Whether the requested interface was obtained.</returns>
        bool TryQueryInterface(IntPtr instance, Guid interfaceID, out IntPtr value);

        /// <summary>
        /// Calls a COM method that takes no additional arguments.
        /// </summary>
        /// <param name="instance">The interface pointer used for the call.</param>
        /// <param name="slot">The method's virtual table index.</param>
        void Invoke(IntPtr instance, int slot);

        /// <summary>
        /// Retrieves the UTF-16 buffer owned by a Windows Runtime string.
        /// </summary>
        /// <param name="value">The HSTRING handle.</param>
        /// <param name="length">Receives its length in UTF-16 code units.</param>
        /// <returns>The string buffer pointer.</returns>
        IntPtr GetStringBuffer(IntPtr value, out uint length);

        /// <summary>
        /// Releases a Windows Runtime string.
        /// </summary>
        /// <param name="value">The nonzero HSTRING handle.</param>
        void DeleteString(IntPtr value);

        /// <summary>
        /// Releases one reference to a COM interface.
        /// </summary>
        /// <param name="instance">The nonzero interface pointer.</param>
        void Release(IntPtr instance);

        #endregion
    }
}
