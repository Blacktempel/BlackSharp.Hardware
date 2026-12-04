// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Interop.Linux.Native;
using BlackSharp.Core.Interop.Linux.Structures;
using System.Diagnostics.CodeAnalysis;

namespace BlackSharp.Hardware.Network.Platform
{
    /// <summary>
    /// Owns the native socket used for generic-netlink datagrams.
    /// </summary>
    [ExcludeFromCodeCoverage]
    internal sealed class LinuxNetlinkSocket : ILinuxNetlinkSocket
    {
        #region Constructor

        /// <summary>
        /// Takes ownership of the bound file descriptor.
        /// </summary>
        /// <param name="descriptor">The Linux generic-netlink socket descriptor.</param>
        /// <param name="kernelAddress">The native address of the netlink kernel endpoint.</param>
        private LinuxNetlinkSocket(int descriptor, byte[] kernelAddress)
        {
            _descriptor    = descriptor;
            _kernelAddress = kernelAddress;
        }

        #endregion

        #region Fields

        /// <summary>
        /// Identifies the Linux AF_NETLINK address family.
        /// </summary>
        private const int AddressFamilyNetlink = 16;

        /// <summary>
        /// Selects raw datagram handling for generic netlink.
        /// </summary>
        private const int SocketTypeRaw = 3;

        /// <summary>
        /// Selects the NETLINK_GENERIC socket protocol.
        /// </summary>
        private const int NetlinkGeneric = 16;

        /// <summary>
        /// The byte size of the Linux sockaddr_nl structure.
        /// </summary>
        private const int NetlinkAddressLength = 12;

        /// <summary>
        /// Holds the active socket descriptor, or a negative value after closing.
        /// </summary>
        private int             _descriptor;

        /// <summary>
        /// Stores the address passed to native sendto calls.
        /// </summary>
        private readonly byte[] _kernelAddress;

        #endregion

        #region Public

        /// <summary>
        /// Resolves the named interface and binds a generic-netlink socket.
        /// </summary>
        /// <param name="interfaceName">The target Linux interface name.</param>
        /// <param name="interfaceIndex">Receives the Linux interface index.</param>
        /// <returns>The open socket, or <see langword="null"/> when the interface or socket is unavailable.</returns>
        public static LinuxNetlinkSocket Open(string interfaceName, out uint interfaceIndex)
        {
            interfaceIndex = LibC.if_nametoindex(interfaceName);

            if (interfaceIndex == 0)
            {
                return null;
            }

            var address = new byte[NetlinkAddressLength];
            BitConverter.GetBytes((ushort)AddressFamilyNetlink).CopyTo(address, 0);

            int descriptor = LibC.socket(AddressFamilyNetlink, SocketTypeRaw, NetlinkGeneric);

            if (descriptor < 0)
            {
                return null;
            }

            LinuxNetlinkSocket socket = null;

            try
            {
                if (LibC.bind(descriptor, address, (uint)address.Length) == 0)
                {
                    socket = new LinuxNetlinkSocket(descriptor, address);
                }

                return socket;
            }
            finally
            {
                if (socket == null)
                {
                    LibC.close(descriptor);
                }
            }
        }

        /// <inheritdoc/>
        public bool Send(byte[] request)
        {
            return LibC.sendto(_descriptor, request, new UIntPtr((uint)request.Length), 0, _kernelAddress, (uint)_kernelAddress.Length).ToInt64()
                == request.Length;
        }

        /// <inheritdoc/>
        public int Receive(byte[] buffer, int timeoutMilliseconds)
        {
            var pollFD = new PollFd { FileDescriptor = _descriptor, Events = LibC.POLLIN };

            if (LibC.poll(ref pollFD, new UIntPtr(1), timeoutMilliseconds) <= 0
             || (pollFD.ReturnedEvents & LibC.POLLIN) == 0)
            {
                return 0;
            }

            return (int)LibC.read(_descriptor, buffer, new UIntPtr((uint)buffer.Length)).ToInt64();
        }

        /// <inheritdoc/>
        public void Dispose()
        {
            if (_descriptor >= 0)
            {
                LibC.close(_descriptor);
                _descriptor = -1;
            }
        }

        #endregion
    }
}
