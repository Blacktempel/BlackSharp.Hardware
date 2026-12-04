// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.GPU.Interop.Nvidia;
using BlackSharp.Hardware.GPU.Interop.Nvidia.Structures;
using System.Buffers.Binary;

namespace BlackSharp.Hardware.GPU.Sensors.Nvidia
{
    /// <summary>
    /// Reads the NVIDIA driver's configured GPU thermal policy target.
    /// </summary>
    internal sealed class NvidiaGpuThermalPolicyReader
    {
        #region Fields

        /// <summary>
        /// Defines the maximum number of thermal policies in the response.
        /// </summary>
        private const int PolicyCapacity = 4;

        /// <summary>
        /// Defines the GPU internal thermal controller ID.
        /// </summary>
        private const int GpuController = 1;

        /// <summary>
        /// Defines the location of the returned policy count.
        /// </summary>
        private const int PolicyCountOffset = 4;

        /// <summary>
        /// Defines the size of the thermal policy packet header.
        /// </summary>
        private const int HeaderSize = 8;

        /// <summary>
        /// Defines the size of one thermal policy record.
        /// </summary>
        private const int PolicySize = 12;

        /// <summary>
        /// Defines the location of the thermal target in a policy record.
        /// </summary>
        private const int TargetOffset = 4;

        /// <summary>
        /// Defines the size of the thermal policy packet.
        /// </summary>
        private const int PacketSize = HeaderSize + PolicyCapacity * PolicySize;

        /// <summary>
        /// Defines the NVAPI thermal policy packet version.
        /// </summary>
        private const int PacketVersion = PacketSize | (2 << 16);

        /// <summary>
        /// Stores the reusable thermal policy packet.
        /// </summary>
        private readonly byte[] _packet = new byte[PacketSize];

        #endregion

        #region Public

        /// <summary>
        /// Reads the active GPU thermal target in degrees Celsius.
        /// </summary>
        /// <param name="handle">The native GPU handle.</param>
        /// <returns>The GPU thermal target, when available.</returns>
        public double? Read(NvidiaPhysicalGpuHandle handle)
        {
            Array.Clear(_packet, 0, _packet.Length);
            BinaryPrimitives.WriteInt32LittleEndian(_packet, PacketVersion);

            return NvidiaGpuNativeMethods.IsOk(NvidiaGpuNativeMethods.GetThermalPolicyStatus(handle, _packet))
                 ? Decode(_packet)
                 : null;
        }

        #endregion

        #region Internal

        /// <summary>
        /// Decodes the target of the GPU's internal thermal controller.
        /// </summary>
        /// <param name="packet">The thermal policy response.</param>
        /// <returns>The GPU thermal target in degrees Celsius, when available.</returns>
        internal static double? Decode(byte[] packet)
        {
            if (packet.Length != PacketSize || BitConverter.ToInt32(packet, 0) != PacketVersion)
            {
                return null;
            }

            uint count = BitConverter.ToUInt32(packet, PolicyCountOffset);

            if (count > PolicyCapacity)
            {
                return null;
            }

            // Locate the policy for the GPU's internal thermal controller.
            for (int i = 0; i < count; ++i)
            {
                int offset = HeaderSize + i * PolicySize;

                if (BitConverter.ToInt32(packet, offset) != GpuController)
                {
                    continue;
                }

                double target = BitConverter.ToInt32(packet, offset + TargetOffset) / 256.0;

                if (target > 0 && GPUValueDecoder.IsTemperatureValid(target))
                {
                    return target;
                }
            }

            return null;
        }

        #endregion
    }
}
