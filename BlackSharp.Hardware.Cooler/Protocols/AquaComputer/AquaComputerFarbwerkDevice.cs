// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Cooler.Models;
using BlackSharp.Hardware.Cooler.Provider;
using BlackSharp.IO.HID;

namespace BlackSharp.Hardware.Cooler.Protocols.AquaComputer
{
    /// <summary>
    /// Provides the aqua computer farbwerk device implementation used by the hardware monitoring system.
    /// </summary>
    internal sealed class AquaComputerFarbwerkDevice : AquaComputerFarbwerkDeviceBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="AquaComputerFarbwerkDevice"/> class.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="options">The options that control the operation.</param>
        public AquaComputerFarbwerkDevice(HIDDevice device, CoolerHardwareProviderOptions options)
            : base(device, options, "Farbwerk", "Aqua Computer Farbwerk", CoolerProtocol.AquaComputerFarbwerk, 27, 40)
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed product ID value used by this component.
        /// </summary>
        public const int ProductID = 0xF00A;

        #endregion
    }
}
