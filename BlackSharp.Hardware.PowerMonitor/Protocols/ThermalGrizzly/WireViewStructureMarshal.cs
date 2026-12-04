// SPDX-License-Identifier: MPL-2.0

using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.PowerMonitor.Protocols.ThermalGrizzly
{
    /// <summary>
    /// Converts between WireView protocol structures and their packed byte representation.
    /// </summary>
    internal static class WireViewStructureMarshal
    {
        #region Public

        /// <summary>
        /// Gets the unmanaged size of a packed WireView structure.
        /// </summary>
        /// <typeparam name="T">The packed structure type.</typeparam>
        /// <returns>The unmanaged structure size in bytes.</returns>
        public static int SizeOf<T>() where T : struct
        {
            return Marshal.SizeOf(typeof(T));
        }

        /// <summary>
        /// Attempts to decode an exact-size byte buffer as a packed WireView structure.
        /// </summary>
        /// <typeparam name="T">The packed structure type.</typeparam>
        /// <param name="data">The packed structure bytes.</param>
        /// <param name="value">Receives the decoded structure.</param>
        /// <returns><see langword="true"/> when the buffer has the expected size and was decoded; otherwise, <see langword="false"/>.</returns>
        public static bool TryRead<T>(byte[] data, out T value) where T : struct
        {
            value = default;

            if (data == null || data.Length != SizeOf<T>())
            {
                return false;
            }

            // Pin the managed buffer so the marshaler can read its layout without an intermediate copy.
            var handle = GCHandle.Alloc(data, GCHandleType.Pinned);

            try
            {
                value = (T)Marshal.PtrToStructure(handle.AddrOfPinnedObject(), typeof(T));

                return true;
            }
            finally
            {
                handle.Free();
            }
        }

        /// <summary>
        /// Encodes a WireView structure using its unmanaged packed layout.
        /// </summary>
        /// <typeparam name="T">The packed structure type.</typeparam>
        /// <param name="value">The structure to encode.</param>
        /// <returns>The packed structure bytes.</returns>
        public static byte[] Write<T>(T value) where T : struct
        {
            int size = SizeOf<T>();
            var data = new byte[size];
            var pointer = Marshal.AllocHGlobal(size);

            // Marshal through unmanaged memory so fixed arrays and explicit packing follow the protocol declarations.
            try
            {
                Marshal.StructureToPtr(value, pointer, false);
                Marshal.Copy(pointer, data, 0, size);

                return data;
            }
            finally
            {
                Marshal.FreeHGlobal(pointer);
            }
        }

        #endregion
    }
}
